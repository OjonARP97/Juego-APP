using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Interior del banco central (Etapa 4). El banco junta monedas como los demás edificios,
    /// pero guarda mucho más (es tu tesoro). Cada tanto llegan bandidos a robarlo:
    /// lo defienden tu ejército (de la armería) y la torreta del banco. Si ganan los bandidos,
    /// se llevan una parte de lo que el banco tenía sin recolectar.
    /// Mejorar el banco en la ciudad le da más vida y una torreta más fuerte.
    ///
    /// Los ataques de otros jugadores llegan con el modo online (etapa 7).
    /// </summary>
    public class CentralBankInterior : MonoBehaviour, IBuildingInterior
    {
        const int MaxOfflineRaids = 2; // Con el juego cerrado se resuelven como mucho 2 ataques

        BankState state = new BankState();
        Building building;
        float checkTimer;

        public event Action Changed;

        void Awake()
        {
            building = GetComponent<Building>();
        }

        // ================= IBuildingInterior =================

        public string EnterButtonText => "Entrar al banco";
        public float IncomeMultiplier => 1f;

        public string Summary =>
            $"Defensa: poder {DefensePower}   Próximos bandidos en {UIUtil.Duration(SecondsToNextRaid)}\n" +
            $"Ataques: {state.raidsDefended} defendidos, {state.raidsLost} perdidos";

        public void Open(Building b)
        {
            building = b;
            CentralBankScreen.Show(this);
        }

        public string SaveState() => JsonUtility.ToJson(state);

        public void LoadState(string json)
        {
            try
            {
                var loaded = JsonUtility.FromJson<BankState>(json);
                if (loaded != null) state = loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo cargar el banco: " + e.Message);
                state = new BankState();
            }
            if (state.lastRaidText == null) state.lastRaidText = "";
            Changed?.Invoke();
        }

        // ================= Datos =================

        public Building Building => building;
        public int BuildingLevel => building != null ? building.Level : 1;
        public float BankHp => ArmyCatalog.BankHp(BuildingLevel);
        public float TurretDamage => ArmyCatalog.BankTurretDamage(BuildingLevel);
        public string LastRaidText => state.lastRaidText;
        public int RaidsDefended => state.raidsDefended;
        public int RaidsLost => state.raidsLost;
        public long TotalStolen => state.totalStolen;

        /// <summary>Poder de las defensas construidas dentro de la fortaleza (torres, murallas, ballestas...).</summary>
        public static int DefenseBuildings
        {
            get
            {
                var city = GameManager.Instance != null ? GameManager.Instance.City : null;
                if (city == null) return 0;
                int sum = 0;
                foreach (var b in city.Buildings) if (b != null && b.Definition.IsDefense) sum += b.Definition.Defense;
                return sum;
            }
        }

        /// <summary>Tu ejército (si tenés armería), la torreta del banco y las defensas de la fortaleza, en un solo número.</summary>
        public int DefensePower
        {
            get
            {
                var armory = ArmoryInterior.Find();
                int army = armory != null ? armory.Power : 0;
                return army + Mathf.RoundToInt(Mathf.Sqrt(BankHp * TurretDamage) * 1.5f) + DefenseBuildings;
            }
        }

        public UnitCount[] NextRaidArmy => ArmyCatalog.RaidArmy(GameManager.Instance.Progress.Level, state.raidCount);
        public int NextRaidPower => ArmyCatalog.Power(NextRaidArmy);

        public float SecondsToNextRaid
        {
            get
            {
                if (state.nextRaidTicks <= 0) return ArmyCatalog.RaidIntervalMinutes * 60f;
                return Mathf.Max(0, (float)(new DateTime(state.nextRaidTicks, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds);
            }
        }

        // ================= Ataques de bandidos =================

        void Update()
        {
            checkTimer -= Time.unscaledDeltaTime;
            if (checkTimer > 0) return;
            checkTimer = 1f;

            var gm = GameManager.Instance;
            if (gm == null || BattleView.IsOpen || RaceManager.IsRacing) return; // Esperar a que termine lo que estás jugando

            var now = DateTime.UtcNow;
            if (state.nextRaidTicks <= 0)
            {
                ScheduleNext(now);
                return;
            }
            int resolved = 0;
            while (now.Ticks >= state.nextRaidTicks && resolved < MaxOfflineRaids)
            {
                ResolveRaid();
                resolved++;
                ScheduleNext(new DateTime(state.nextRaidTicks, DateTimeKind.Utc));
            }
            if (now.Ticks >= state.nextRaidTicks) ScheduleNext(now); // Si pasó mucho tiempo, no se acumulan más
        }

        void ScheduleNext(DateTime from)
        {
            state.nextRaidTicks = from.AddMinutes(ArmyCatalog.RaidIntervalMinutes).Ticks;
        }

        BattleSim NewRaidBattle(int seed)
        {
            var armory = ArmoryInterior.Find();
            return new BattleSim(NextRaidArmy, armory != null ? armory.Army() : null, BankHp, TurretDamage, seed);
        }

        /// <summary>Resuelve un ataque de bandidos sin mirarlo. En defensa no se pierden tropas.</summary>
        public void ResolveRaid()
        {
            var sim = NewRaidBattle(state.raidsDefended + state.raidsLost + 1);
            sim.RunToEnd();
            if (sim.AttackersWon)
            {
                state.raidCount = Mathf.Max(0, state.raidCount - 1);
                long stolen = building != null ? building.Steal(ArmyCatalog.RaidStealShare) : 0;
                state.raidsLost++;
                state.totalStolen += stolen;
                state.lastRaidText = $"Los bandidos ganaron y se llevaron {UIUtil.Money(stolen)} monedas del banco.";
            }
            else
            {
                state.raidsDefended++;
                GameEvents.RaiseMission(MissionKeys.DefendBank);
                state.raidCount++;
                state.lastRaidText = "¡Defendiste el banco de los bandidos!";
            }
            Debug.Log("[Juego] Ataque de bandidos: " + state.lastRaidText);
            GameEvents.RaiseToast("Ataque al banco: " + state.lastRaidText);
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
        }

        /// <summary>Mirar en 3D cómo sería el próximo ataque. Es un simulacro: no pasa nada de verdad.</summary>
        public void WatchDrill(float speed = 1f)
        {
            CentralBankScreen.Hide();
            var sim = NewRaidBattle(Environment.TickCount);
            BattleView.Show(sim, "Simulacro: bandidos atacan tu banco", new Color(0.4f, 0.55f, 0.35f), false, speed,
                s => s.AttackersWon
                    ? "Los bandidos ganaron el simulacro.\nEntrená más tropas o mejorá el banco."
                    : "¡Tu defensa aguantó el simulacro!",
                () => CentralBankScreen.Show(this));
        }

        /// <summary>Para probar: que los bandidos lleguen ya.</summary>
        public void RaidNow()
        {
            state.nextRaidTicks = DateTime.UtcNow.Ticks;
            checkTimer = 0;
        }
    }
}
