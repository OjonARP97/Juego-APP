using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Interior de la armería (Etapa 4). Acá vive tu ejército:
    /// - Entrenás tropas (soldado, tirador, blindado). Tardan un tiempo y siguen entrenando con el juego cerrado.
    /// - Mejorás cada tipo de tropa (más vida y más daño).
    /// - Atacás bases enemigas con todo el ejército. Las tropas que caen se pierden.
    /// El mismo ejército defiende tu banco central cuando llegan bandidos (en defensa no se pierden tropas).
    /// </summary>
    public class ArmoryInterior : MonoBehaviour, IBuildingInterior
    {
        ArmyState state = new ArmyState();
        Building building;

        public event Action Changed;

        void Awake()
        {
            building = GetComponent<Building>();
            Normalize();
        }

        /// <summary>La armería de la ciudad (hay una sola), o null si todavía no la construiste.</summary>
        public static ArmoryInterior Find()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.City == null) return null;
            foreach (var b in gm.City.Buildings)
            {
                var a = b.GetComponent<ArmoryInterior>();
                if (a != null) return a;
            }
            return null;
        }

        // ================= IBuildingInterior =================

        public string EnterButtonText => "Entrar a la armería";
        public float IncomeMultiplier => 1f;

        public string Summary =>
            $"Ejército: {UsedSpace}/{Capacity} lugares   Poder {Power}" +
            (state.queue.Count > 0 ? $"   Entrenando: {state.queue.Count}" : "") +
            $"\nBatallas: {state.battlesWon} ganadas, {state.battlesLost} perdidas";

        public void Open(Building b)
        {
            building = b;
            ArmoryScreen.Show(this);
        }

        public string SaveState() => JsonUtility.ToJson(state);

        public void LoadState(string json)
        {
            try
            {
                var loaded = JsonUtility.FromJson<ArmyState>(json);
                if (loaded != null) state = loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo cargar la armería: " + e.Message);
                state = new ArmyState();
            }
            Normalize();
            ProcessQueue();
            Changed?.Invoke();
        }

        void Normalize()
        {
            if (state.troops == null) state.troops = new List<UnitCount>();
            if (state.levels == null) state.levels = new List<UnitCount>();
            if (state.queue == null) state.queue = new List<string>();
            if (state.basesBeaten == null) state.basesBeaten = new List<string>();
            state.troops.RemoveAll(t => t == null || ArmyCatalog.GetUnit(t.unitId) == null || t.count <= 0);
            state.queue.RemoveAll(id => ArmyCatalog.GetUnit(id) == null);
            foreach (var u in ArmyCatalog.Units)
            {
                var l = FindIn(state.levels, u.Id);
                if (l == null) state.levels.Add(new UnitCount { unitId = u.Id, level = 1 });
                else l.level = Mathf.Clamp(l.level, 1, ArmyCatalog.MaxUnitLevel);
            }
        }

        static UnitCount FindIn(List<UnitCount> list, string id)
        {
            foreach (var c in list) if (c.unitId == id) return c;
            return null;
        }

        // ================= Datos =================

        public Building Building => building;
        public int BuildingLevel => building != null ? building.Level : 1;
        public int Capacity => ArmyCatalog.ArmyCapacity(BuildingLevel);
        public int BattlesWon => state.battlesWon;
        public int BattlesLost => state.battlesLost;
        public IReadOnlyList<string> Queue => state.queue;

        public int Count(UnitDefinition u) => FindIn(state.troops, u.Id)?.count ?? 0;
        public int UnitLevel(UnitDefinition u) => FindIn(state.levels, u.Id)?.level ?? 1;

        public int UsedSpace
        {
            get
            {
                int s = 0;
                foreach (var t in state.troops) s += t.count * ArmyCatalog.GetUnit(t.unitId).Space;
                return s;
            }
        }

        public int QueuedSpace
        {
            get
            {
                int s = 0;
                foreach (var id in state.queue) s += ArmyCatalog.GetUnit(id).Space;
                return s;
            }
        }

        /// <summary>Tu ejército listo, con el nivel de cada tipo (para mandarlo a una batalla).</summary>
        public List<UnitCount> Army()
        {
            var list = new List<UnitCount>();
            foreach (var u in ArmyCatalog.Units)
            {
                int n = Count(u);
                if (n > 0) list.Add(new UnitCount { unitId = u.Id, count = n, level = UnitLevel(u) });
            }
            return list;
        }

        public int Power => ArmyCatalog.Power(Army());

        public float TrainSeconds(UnitDefinition u) => u.TrainSeconds * ArmyCatalog.TrainSpeedFactor(BuildingLevel);

        /// <summary>Segundos que faltan para que termine la primera tropa de la cola (0 si no hay cola).</summary>
        public float HeadRemaining
        {
            get
            {
                if (state.queue.Count == 0) return 0;
                double elapsed = (DateTime.UtcNow - new DateTime(state.queueHeadStartTicks, DateTimeKind.Utc)).TotalSeconds;
                return Mathf.Max(0, TrainSeconds(ArmyCatalog.GetUnit(state.queue[0])) - (float)elapsed);
            }
        }

        public bool IsBeaten(EnemyBaseDefinition b) => state.basesBeaten.Contains(b.Id);

        public long RewardFor(EnemyBaseDefinition b) =>
            IsBeaten(b) ? (long)Math.Round(b.Reward * ArmyCatalog.RepeatRewardShare) : b.Reward;

        // ================= Entrenamiento =================

        public bool CanTrain(UnitDefinition u, out string reason)
        {
            if (BuildingLevel < u.UnlockArmoryLevel) { reason = $"Armería nivel {u.UnlockArmoryLevel}"; return false; }
            if (state.queue.Count >= ArmyCatalog.MaxQueue) { reason = "Cola llena"; return false; }
            if (UsedSpace + QueuedSpace + u.Space > Capacity) { reason = "Sin lugar"; return false; }
            reason = null;
            return true;
        }

        public bool TryTrain(UnitDefinition u)
        {
            if (!CanTrain(u, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, u.Cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            if (state.queue.Count == 0) state.queueHeadStartTicks = DateTime.UtcNow.Ticks;
            state.queue.Add(u.Id);
            gm.Progress.AddXp(Math.Max(2, u.Cost / 30));
            GameEvents.RaiseMission(MissionKeys.Train);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Pasa al ejército las tropas que ya terminaron de entrenar (también lo que pasó con el juego cerrado).</summary>
        void ProcessQueue()
        {
            bool changed = false;
            var now = DateTime.UtcNow;
            while (state.queue.Count > 0)
            {
                var u = ArmyCatalog.GetUnit(state.queue[0]);
                var start = new DateTime(state.queueHeadStartTicks, DateTimeKind.Utc);
                var done = start.AddSeconds(TrainSeconds(u));
                if (now < done) break;
                state.queue.RemoveAt(0);
                AddTroops(u.Id, 1);
                state.queueHeadStartTicks = done.Ticks;
                changed = true;
            }
            if (changed)
            {
                Changed?.Invoke();
                GameEvents.RaiseCityChanged();
            }
        }

        void AddTroops(string id, int n)
        {
            var t = FindIn(state.troops, id);
            if (t == null) state.troops.Add(new UnitCount { unitId = id, count = n });
            else t.count += n;
        }

        float queueTimer;

        void Update()
        {
            queueTimer -= Time.unscaledDeltaTime;
            if (queueTimer > 0) return;
            queueTimer = 0.5f;
            ProcessQueue();
        }

        // ================= Mejoras de tropas =================

        public bool CanUpgradeUnit(UnitDefinition u, out string reason)
        {
            if (BuildingLevel < u.UnlockArmoryLevel) { reason = $"Armería nivel {u.UnlockArmoryLevel}"; return false; }
            if (UnitLevel(u) >= ArmyCatalog.MaxUnitLevel) { reason = "Nivel máximo"; return false; }
            reason = null;
            return true;
        }

        public bool TryUpgradeUnit(UnitDefinition u)
        {
            if (!CanUpgradeUnit(u, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            long cost = ArmyCatalog.UnitUpgradeCost(u, UnitLevel(u));
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            FindIn(state.levels, u.Id).level++;
            long xp = 20 + cost / 40;
            gm.Progress.AddXp(xp);
            GameEvents.RaiseToast($"{u.DisplayName} subió a nivel {UnitLevel(u)}. +{xp} XP");
            Changed?.Invoke();
            return true;
        }

        // ================= Ataques =================

        public bool CanAttack(EnemyBaseDefinition b, out string reason)
        {
            if (GameManager.Instance.Progress.Level < b.UnlockLevel) { reason = $"Nivel {b.UnlockLevel}"; return false; }
            if (UsedSpace == 0) { reason = "Entrená tropas primero"; return false; }
            reason = null;
            return true;
        }

        /// <summary>Empieza un ataque con todo el ejército. watch = mostrar la batalla en 3D.</summary>
        public void StartAttack(EnemyBaseDefinition b, float speed = 1f)
        {
            if (!CanAttack(b, out var reason)) { GameEvents.RaiseToast(reason); return; }
            ArmoryScreen.Hide();
            var sim = new BattleSim(Army(), b.Defenders, b.BankHp, b.TurretDamage, Environment.TickCount);
            BattleView.Show(sim, $"Ataque: {b.DisplayName}", b.GroundColor, true, speed,
                s => FinishAttack(b, s),
                () => ArmoryScreen.Show(this));
        }

        /// <summary>Lo llama la batalla al terminar: quita las tropas caídas y paga el premio. Devuelve el texto del resultado.</summary>
        public string FinishAttack(EnemyBaseDefinition b, BattleSim sim)
        {
            var gm = GameManager.Instance;
            var alive = sim.Survivors(BattleSim.Attackers);
            int lost = 0;
            foreach (var t in state.troops)
            {
                alive.TryGetValue(t.unitId, out int n);
                lost += t.count - Mathf.Min(t.count, n);
                t.count = Mathf.Min(t.count, n);
            }
            state.troops.RemoveAll(t => t.count <= 0);

            string text;
            if (sim.AttackersWon)
            {
                long coins = RewardFor(b);
                bool first = !IsBeaten(b);
                if (first) state.basesBeaten.Add(b.Id);
                state.battlesWon++;
                GameEvents.RaiseMission(MissionKeys.WinBattle);
                long xp = Math.Max(20, coins / 10);
                gm.Wallet.Add(CurrencyType.Coins, coins);
                gm.Progress.AddXp(xp);
                text = $"¡GANASTE!{(first ? " (primera vez)" : "")}\n+{UIUtil.Money(coins)} monedas, +{xp} XP";
            }
            else
            {
                state.battlesLost++;
                text = "Perdiste la batalla. No hay premio.";
            }
            text += $"\nTropas perdidas: {lost}";
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            gm.Save();
            return text;
        }

        // ================= Para la prueba automática =================

        /// <summary>Termina ya todo el entrenamiento (solo para la prueba).</summary>
        public void DebugFinishTraining()
        {
            foreach (var id in state.queue) AddTroops(id, 1);
            state.queue.Clear();
            Changed?.Invoke();
        }
    }
}
