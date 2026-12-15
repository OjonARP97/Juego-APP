using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// La batalla en números, sin dibujar nada. La usa BattleView para mostrarla en 3D,
    /// y el banco para resolver los ataques de bandidos sin mirar (también con el juego cerrado).
    ///
    /// El que ataca (equipo 0) gana si destruye el banco del que defiende (equipo 1).
    /// El que defiende gana si se acaban los atacantes o si se termina el tiempo.
    /// Las posiciones son (x, z) en metros: los atacantes llegan desde la izquierda y el banco está a la derecha.
    /// </summary>
    public class BattleSim
    {
        public const int Attackers = 0;
        public const int Defenders = 1;
        const int MaxPerSide = 60; // Tope de tropas dibujadas/simuladas por lado (para que ande en celular)
        const float AggroRange = 18f; // Los defensores salen a pelear cuando un atacante se acerca a esta distancia

        public class Fighter
        {
            public int Team;
            public UnitDefinition Unit;  // null = estructura (el banco o una defensa)
            public DefenseType Structure; // Defensa del escenario (torre, muralla...)
            public int Level = 1;
            public float Hp, MaxHp, Damage, Range, Speed, Interval;
            public float Cooldown;
            public Vector2 Pos, Home;
            public Fighter Target;
            public bool Alive => Hp > 0;
            public bool IsBank => Unit == null && Structure == null;
            public bool IsStatic => Unit == null; // no se mueve (banco o defensa)
            public float LastHitTime = -10f;
        }

        public readonly List<Fighter> Fighters = new List<Fighter>();
        public Fighter Bank { get; private set; }
        public float Time { get; private set; }
        public float TimeLimit = ArmyCatalog.BattleTimeLimit;
        public bool Finished { get; private set; }
        public bool AttackersWon { get; private set; }

        /// <summary>Se dispara cada vez que alguien ataca (para dibujar disparos o golpes).</summary>
        public event System.Action<Fighter, Fighter> Hit;

        readonly System.Random rng;

        public BattleSim(IEnumerable<UnitCount> attackers, IEnumerable<UnitCount> defenders,
                         float bankHp, float turretDamage, int seed = 1)
        {
            rng = new System.Random(seed);
            Bank = new Fighter
            {
                Team = Defenders, Hp = bankHp, MaxHp = bankHp, Damage = turretDamage,
                Range = ArmyCatalog.TurretRange, Speed = 0, Interval = 1f, Pos = new Vector2(28, 0),
            };
            Bank.Home = Bank.Pos;
            Fighters.Add(Bank);
            Spawn(attackers, Attackers, new Vector2(-32, 0), 10f);
            Spawn(defenders, Defenders, new Vector2(18, 0), 8f);
        }

        /// <summary>Pone las defensas del escenario (del lado del banco).</summary>
        public void AddStructures(IEnumerable<DefensePlacement> placements)
        {
            if (placements == null) return;
            foreach (var p in placements)
            {
                var t = DefenseCatalog.Get(p.id);
                if (t == null) continue;
                var pos = DefenseCatalog.SlotPos(p.slot);
                Fighters.Add(new Fighter
                {
                    Team = Defenders, Structure = t, Hp = t.Hp, MaxHp = t.Hp, Damage = t.Damage, Range = t.Range,
                    Speed = 0, Interval = t.Interval, Pos = pos, Home = pos, Cooldown = Rand(0, t.Interval),
                });
            }
        }

        void Spawn(IEnumerable<UnitCount> army, int team, Vector2 center, float spread)
        {
            if (army == null) return;
            int n = 0;
            foreach (var c in army)
            {
                var u = ArmyCatalog.GetUnit(c.unitId);
                if (u == null) continue;
                float f = ArmyCatalog.LevelFactor(Mathf.Max(1, c.level));
                for (int i = 0; i < c.count && n < MaxPerSide; i++, n++)
                {
                    var pos = center + new Vector2(Rand(-spread, spread) * 0.6f, Rand(-spread, spread));
                    Fighters.Add(new Fighter
                    {
                        Team = team, Unit = u, Level = Mathf.Max(1, c.level),
                        Hp = u.Hp * f, MaxHp = u.Hp * f, Damage = u.Damage * f, Range = u.Range,
                        Speed = u.Speed, Interval = u.AttackInterval, Pos = pos, Home = pos,
                        Cooldown = Rand(0, u.AttackInterval),
                    });
                }
            }
        }

        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public int AliveCount(int team, bool includeBank = false)
        {
            int n = 0;
            foreach (var f in Fighters) if (f.Team == team && f.Alive && (includeBank ? f.Structure == null : !f.IsStatic)) n++;
            return n;
        }

        /// <summary>Cuántas tropas de cada tipo siguen vivas en un equipo.</summary>
        public Dictionary<string, int> Survivors(int team)
        {
            var d = new Dictionary<string, int>();
            foreach (var f in Fighters)
            {
                if (f.Team != team || f.IsStatic || !f.Alive) continue;
                d.TryGetValue(f.Unit.Id, out int n);
                d[f.Unit.Id] = n + 1;
            }
            return d;
        }

        /// <summary>Avanza la batalla. Conviene llamarlo con pasos chicos (por ejemplo 0,05 s).</summary>
        public void Step(float dt)
        {
            if (Finished) return;
            Time += dt;

            foreach (var f in Fighters)
            {
                if (!f.Alive) continue;
                f.Cooldown -= dt;

                if (f.Target == null || !f.Target.Alive || (f.Team == Defenders && !f.IsStatic && !InAggro(f.Target)) ||
                    (f.IsStatic && Vector2.Distance(f.Pos, f.Target.Pos) > f.Range))
                    f.Target = FindTarget(f);

                if (f.Target == null)
                {
                    // Sin enemigo cerca: los defensores vuelven a su lugar
                    if (f.Speed > 0) MoveTowards(f, f.Home, 0.2f, dt);
                    continue;
                }

                float dist = Vector2.Distance(f.Pos, f.Target.Pos);
                float reach = f.Range + (f.Target.IsBank ? 2.5f : f.Target.Structure != null ? 1.8f : 0.4f);
                if (f.IsStatic && f.Damage <= 0) continue; // murallas y barricadas no disparan
                if (dist > reach)
                {
                    if (f.Speed > 0) MoveTowards(f, f.Target.Pos, reach * 0.9f, dt);
                }
                else if (f.Cooldown <= 0)
                {
                    f.Cooldown = f.Interval;
                    f.Target.Hp -= f.Damage;
                    f.Target.LastHitTime = Time;
                    Hit?.Invoke(f, f.Target);
                }
            }

            Separate();

            if (!Bank.Alive) { Finish(true); return; }
            if (AliveCount(Attackers) == 0 || Time >= TimeLimit) Finish(false);
        }

        /// <summary>Resuelve la batalla de una sola vez, sin dibujarla.</summary>
        public void RunToEnd(float dt = 0.1f)
        {
            int guard = 0;
            while (!Finished && guard++ < 100000) Step(dt);
        }

        /// <summary>Termina ya. Si el atacante se retira, pierde.</summary>
        public void Retreat() => Finish(false);

        void Finish(bool attackersWon)
        {
            if (Finished) return;
            Finished = true;
            AttackersWon = attackersWon;
        }

        bool InAggro(Fighter target) => Vector2.Distance(target.Pos, Bank.Pos) <= AggroRange + 10f;

        Fighter FindTarget(Fighter f)
        {
            if (f.IsStatic && f.Damage <= 0) return null;
            Fighter best = null;
            float bestD = float.MaxValue;
            foreach (var o in Fighters)
            {
                if (!o.Alive || o.Team == f.Team) continue;
                if (f.Team == Defenders && !f.IsStatic && !InAggro(o)) continue;
                float d = Vector2.Distance(f.Pos, o.Pos);
                if (o.IsBank) d += 6f; // Prefieren pelear con las tropas que tienen cerca antes que con el banco
                if (f.IsStatic && d > f.Range) continue;
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        static void MoveTowards(Fighter f, Vector2 to, float stopAt, float dt)
        {
            var delta = to - f.Pos;
            float d = delta.magnitude;
            if (d <= stopAt) return;
            f.Pos += delta / d * Mathf.Min(f.Speed * dt, d - stopAt);
        }

        /// <summary>Empuja un poco a las tropas que quedan una encima de la otra.</summary>
        void Separate()
        {
            for (int i = 0; i < Fighters.Count; i++)
            {
                var a = Fighters[i];
                if (!a.Alive || a.IsStatic) continue;
                for (int j = i + 1; j < Fighters.Count; j++)
                {
                    var b = Fighters[j];
                    if (!b.Alive || b.IsStatic) continue;
                    float min = 0.5f * (a.Unit.Scale + b.Unit.Scale);
                    var delta = a.Pos - b.Pos;
                    float d = delta.magnitude;
                    if (d >= min) continue;
                    var push = d > 0.001f ? delta / d : new Vector2(0, 1);
                    float amount = (min - d) * 0.5f;
                    a.Pos += push * amount;
                    b.Pos -= push * amount;
                }
            }
        }
    }
}
