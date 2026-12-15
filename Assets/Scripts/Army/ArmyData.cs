using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Forma simple (placeholder) de cada tropa en la batalla.</summary>
    public enum UnitShape { Capsule, Cylinder, Cube }

    /// <summary>Un tipo de tropa que se entrena en la armería.</summary>
    public class UnitDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public long Cost;              // Monedas para entrenar una
        public float TrainSeconds;     // Tiempo de entrenamiento (con la armería en nivel 1)
        public int Space = 1;          // Lugar que ocupa en el ejército
        public int UnlockArmoryLevel = 1;
        public float Hp;
        public float Damage;           // Daño por golpe
        public float Range;            // Distancia de ataque en metros
        public float Speed;            // Metros por segundo
        public float AttackInterval = 1f;
        public UnitShape Shape;
        public float Scale = 1f;
    }

    /// <summary>Cuántas tropas de un tipo y en qué nivel (para armar ejércitos enemigos).</summary>
    [Serializable]
    public class UnitCount
    {
        public string unitId;
        public int count;
        public int level = 1;
    }

    /// <summary>Una base enemiga para atacar (modo sin conexión; el ataque a otros jugadores llega con el online).</summary>
    public class EnemyBaseDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int UnlockLevel = 1;    // Nivel del jugador necesario
        public float BankHp;           // Vida del banco enemigo (hay que destruirlo para ganar)
        public float TurretDamage;     // Daño de la torreta del banco
        public long Reward;            // Monedas la primera vez que ganás (después, una parte)
        public Color GroundColor = new Color(0.45f, 0.55f, 0.3f);
        public UnitCount[] Defenders;
    }

    /// <summary>
    /// Todos los números del ejército, la armería, el banco y las batallas. Es el lugar para balancear.
    /// </summary>
    public static class ArmyCatalog
    {
        public static readonly List<UnitDefinition> Units = new List<UnitDefinition>
        {
            // PRUEBA: todas las tropas se pueden entrenar con la armería en nivel 1.
            // Valores pensados para el juego final (UnlockArmoryLevel): soldado 1, tirador 2, blindado 4.
            new UnitDefinition { Id = "soldado", DisplayName = "Soldado", Description = "Barato y rápido. Pelea cuerpo a cuerpo.",
                Cost = 60, TrainSeconds = 10, Space = 1, UnlockArmoryLevel = 1,
                Hp = 100, Damage = 10, Range = 1.5f, Speed = 3.5f, Shape = UnitShape.Capsule, Scale = 0.8f },
            new UnitDefinition { Id = "tirador", DisplayName = "Tirador", Description = "Dispara de lejos, pero aguanta poco.",
                Cost = 150, TrainSeconds = 20, Space = 1, UnlockArmoryLevel = 1,
                Hp = 55, Damage = 15, Range = 8f, Speed = 3f, AttackInterval = 1.2f, Shape = UnitShape.Cylinder, Scale = 0.7f },
            new UnitDefinition { Id = "blindado", DisplayName = "Blindado", Description = "Lento y muy resistente. Pega fuerte.",
                Cost = 600, TrainSeconds = 60, Space = 4, UnlockArmoryLevel = 1,
                Hp = 450, Damage = 35, Range = 5f, Speed = 2f, AttackInterval = 1.5f, Shape = UnitShape.Cube, Scale = 1.5f },
        };

        public const int MaxUnitLevel = 5;
        public const int MaxQueue = 10;

        /// <summary>Lugar en el ejército: 15 con la armería en nivel 1 y +5 por cada nivel.</summary>
        public static int ArmyCapacity(int armoryLevel) => 15 + 5 * (armoryLevel - 1);

        /// <summary>La armería entrena 5% más rápido por cada nivel (hasta la mitad del tiempo).</summary>
        public static float TrainSpeedFactor(int armoryLevel) => Mathf.Max(0.5f, 1f - 0.05f * (armoryLevel - 1));

        /// <summary>Cada nivel de tropa suma +12% de vida y daño.</summary>
        public static float LevelFactor(int unitLevel) => 1f + 0.12f * (unitLevel - 1);

        public static long UnitUpgradeCost(UnitDefinition u, int currentLevel) =>
            (long)Math.Round(u.Cost * 8 * Math.Pow(1.8, currentLevel - 1) / 10) * 10;

        // ----- Banco central -----

        /// <summary>Vida del banco: +30% por nivel del edificio.</summary>
        public static float BankHp(int bankLevel) => 2000f * (1f + 0.3f * (bankLevel - 1));
        /// <summary>Daño de la torreta del banco: +20% por nivel del edificio.</summary>
        public static float BankTurretDamage(int bankLevel) => 18f * (1f + 0.2f * (bankLevel - 1));
        public const float TurretRange = 10f;

        /// <summary>
        /// Cada cuánto llegan bandidos a atacar tu banco.
        /// PRUEBA: cada 10 minutos para verlo rápido. Valor pensado para el juego final: 45 minutos.
        /// </summary>
        public const float RaidIntervalMinutes = 10f;
        /// <summary>Qué parte del tesoro del banco (lo acumulado sin recolectar) se llevan si te ganan.</summary>
        public const float RaidStealShare = 0.4f;

        /// <summary>
        /// Los bandidos se hacen más fuertes con tu nivel y con cada ataque que defendés
        /// (si te ganan, el siguiente viene un poco más débil).
        /// </summary>
        public static UnitCount[] RaidArmy(int playerLevel, int raidCount)
        {
            int lvl = Mathf.Clamp(1 + playerLevel / 6, 1, MaxUnitLevel);
            return new[]
            {
                new UnitCount { unitId = "soldado", count = Mathf.Min(30, 3 + raidCount + playerLevel / 3), level = lvl },
                new UnitCount { unitId = "tirador", count = Mathf.Min(20, raidCount / 2 + playerLevel / 4), level = lvl },
                new UnitCount { unitId = "blindado", count = Mathf.Min(6, raidCount / 4 + playerLevel / 12), level = lvl },
            };
        }

        // ----- Bases enemigas -----

        public static readonly List<EnemyBaseDefinition> EnemyBases = new List<EnemyBaseDefinition>
        {
            // PRUEBA: todas las bases se pueden atacar desde el nivel 1.
            // Valores pensados para el juego final (UnlockLevel): campamento 10, puesto 11, fuerte 12, desierto 14, cuartel 16.
            new EnemyBaseDefinition { Id = "campamento", DisplayName = "Campamento de bandidos", Description = "Pocos guardias. Ideal para empezar.",
                UnlockLevel = 1, BankHp = 800, TurretDamage = 8, Reward = 600,
                Defenders = new[] { new UnitCount { unitId = "soldado", count = 4 } } },
            new EnemyBaseDefinition { Id = "puesto_rio", DisplayName = "Puesto del río", Description = "Tienen tiradores. Llevá soldados adelante.",
                UnlockLevel = 1, BankHp = 1500, TurretDamage = 12, Reward = 1500, GroundColor = new Color(0.4f, 0.6f, 0.45f),
                Defenders = new[] { new UnitCount { unitId = "soldado", count = 6 }, new UnitCount { unitId = "tirador", count = 3 } } },
            new EnemyBaseDefinition { Id = "fuerte_sierras", DisplayName = "Fuerte de las sierras", Description = "Un blindado cuida la entrada.",
                UnlockLevel = 1, BankHp = 2500, TurretDamage = 16, Reward = 3500, GroundColor = new Color(0.5f, 0.5f, 0.35f),
                Defenders = new[] { new UnitCount { unitId = "soldado", count = 8 }, new UnitCount { unitId = "tirador", count = 5 },
                                    new UnitCount { unitId = "blindado", count = 1 } } },
            new EnemyBaseDefinition { Id = "base_desierto", DisplayName = "Base del desierto", Description = "Tropas entrenadas (nivel 2).",
                UnlockLevel = 1, BankHp = 4000, TurretDamage = 22, Reward = 7000, GroundColor = new Color(0.8f, 0.7f, 0.45f),
                Defenders = new[] { new UnitCount { unitId = "soldado", count = 10, level = 2 }, new UnitCount { unitId = "tirador", count = 8, level = 2 },
                                    new UnitCount { unitId = "blindado", count = 2, level = 2 } } },
            new EnemyBaseDefinition { Id = "cuartel", DisplayName = "Cuartel general", Description = "Muy difícil. Tropas de nivel 3.",
                UnlockLevel = 1, BankHp = 6000, TurretDamage = 30, Reward = 15000, GroundColor = new Color(0.4f, 0.4f, 0.4f),
                Defenders = new[] { new UnitCount { unitId = "soldado", count = 14, level = 3 }, new UnitCount { unitId = "tirador", count = 10, level = 3 },
                                    new UnitCount { unitId = "blindado", count = 4, level = 3 } } },
        };

        /// <summary>Si ya ganaste en esa base, la recompensa baja a esta parte.</summary>
        public const float RepeatRewardShare = 0.3f;
        /// <summary>Tiempo máximo de una batalla (segundos). Si se termina, gana el que defiende.</summary>
        public const float BattleTimeLimit = 90f;

        public static UnitDefinition GetUnit(string id)
        {
            foreach (var u in Units) if (u.Id == id) return u;
            return null;
        }

        public static EnemyBaseDefinition GetBase(string id)
        {
            foreach (var b in EnemyBases) if (b.Id == id) return b;
            return null;
        }

        /// <summary>Un número para comparar ejércitos rápido en pantalla.</summary>
        public static int Power(IEnumerable<UnitCount> army)
        {
            float p = 0;
            foreach (var c in army)
            {
                var u = GetUnit(c.unitId);
                if (u == null) continue;
                float f = LevelFactor(c.level);
                p += c.count * Mathf.Sqrt(u.Hp * f * u.Damage * f / u.AttackInterval);
            }
            return Mathf.RoundToInt(p);
        }
    }

    // ================= Lo que se guarda =================

    /// <summary>Lo que se guarda de la armería y el ejército (va dentro de BuildingSave.interiorJson).</summary>
    [Serializable]
    public class ArmyState
    {
        public int version = 1;
        public List<UnitCount> troops = new List<UnitCount>();  // Tropas listas (level no se usa acá)
        public List<UnitCount> levels = new List<UnitCount>();  // Nivel de cada tipo de tropa (count no se usa)
        public List<string> queue = new List<string>();         // Tropas en entrenamiento, en orden
        public long queueHeadStartTicks;                        // Cuándo empezó la primera de la cola (UTC)
        public List<string> basesBeaten = new List<string>();
        public int battlesWon;
        public int battlesLost;
    }

    /// <summary>Lo que se guarda del banco central (va dentro de BuildingSave.interiorJson).</summary>
    [Serializable]
    public class BankState
    {
        public int version = 1;
        public long nextRaidTicks;     // Cuándo llegan los próximos bandidos (UTC). 0 = sin programar
        public int raidCount;          // Dificultad de los bandidos: sube si defendés, baja si te ganan
        public int raidsDefended;
        public int raidsLost;
        public long totalStolen;
        public string lastRaidText = "";
        public string scenario = "fortaleza";                                  // Escenario de defensa elegido
        public List<DefensePlacement> defenses = new List<DefensePlacement>(); // Defensas puestas en el escenario
    }
}
