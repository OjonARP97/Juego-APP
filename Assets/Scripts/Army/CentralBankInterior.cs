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
            if (string.IsNullOrEmpty(state.scenario)) state.scenario = "fortaleza";
            if (state.defenses == null) state.defenses = new System.Collections.Generic.List<DefensePlacement>();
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

        // ================= Escenario de defensa =================
        // Los bandidos no entran a tu pueblo: atacan el escenario que armaste adentro del banco.

        public DefenseScenario Scenario => DefenseCatalog.GetScenario(state.scenario);
        public System.Collections.Generic.IReadOnlyList<DefensePlacement> Defenses => state.defenses;

        public int DefensesPower
        {
            get
            {
                int p = 0;
                foreach (var d in state.defenses) { var t = DefenseCatalog.Get(d.id); if (t != null) p += t.Power; }
                return p;
            }
        }

        public DefenseType DefenseAt(int slot)
        {
            foreach (var d in state.defenses) if (d.slot == slot) return DefenseCatalog.Get(d.id);
            return null;
        }

        /// <summary>Pone una defensa en un lugar libre del escenario (se paga con monedas).</summary>
        public bool TryPlaceDefense(int slot, DefenseType t, out string reason)
        {
            reason = null;
            if (t == null) { reason = "Elegí una defensa"; return false; }
            if (!Scenario.HasSlot(slot)) { reason = "Ese lugar no se usa en este escenario"; return false; }
            if (DefenseAt(slot) != null) { reason = "Ese lugar ya tiene una defensa"; return false; }
            var gm = GameManager.Instance;
            if (gm.Progress.Level < t.UnlockLevel) { reason = $"Se abre en nivel {t.UnlockLevel}"; return false; }
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, t.Cost)) { reason = "No te alcanzan las monedas"; return false; }
            state.defenses.Add(new DefensePlacement { slot = slot, id = t.Id });
            Changed?.Invoke();
            return true;
        }

        /// <summary>Saca una defensa y devuelve lo que costó.</summary>
        public bool RemoveDefense(int slot)
        {
            int i = state.defenses.FindIndex(d => d.slot == slot);
            if (i < 0) return false;
            var t = DefenseCatalog.Get(state.defenses[i].id);
            state.defenses.RemoveAt(i);
            if (t != null) GameManager.Instance.Wallet.Add(CurrencyType.Coins, t.Cost);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Cambia de escenario: las defensas que no entran en el nuevo se sacan y se devuelve lo que costaron.</summary>
        public void SetScenario(string id)
        {
            var sc = DefenseCatalog.GetScenario(id);
            if (sc.Id == state.scenario) return;
            if (GameManager.Instance.Progress.Level < sc.UnlockLevel) return;
            state.scenario = sc.Id;
            for (int i = state.defenses.Count - 1; i >= 0; i--)
                if (!sc.HasSlot(state.defenses[i].slot)) RemoveDefense(state.defenses[i].slot);
            Changed?.Invoke();
        }

        /// <summary>Tu ejército (si tenés armería), la torreta del banco y las defensas de la fortaleza, en un solo número.</summary>
        public int DefensePower
        {
            get
            {
                var armory = ArmoryInterior.Find();
                int army = armory != null ? armory.Power : 0;
                return army + Mathf.RoundToInt(Mathf.Sqrt(BankHp * TurretDamage) * 1.5f) + DefensesPower;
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
            var sim = new BattleSim(NextRaidArmy, armory != null ? armory.Army() : null, BankHp, TurretDamage, seed);
            sim.AddStructures(state.defenses);
            return sim;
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
            BattleView.Show(sim, "Simulacro: bandidos atacan tu banco (" + Scenario.Name + ")", Scenario.Ground, false, speed,
                s => s.AttackersWon
                    ? "Los bandidos ganaron el simulacro.\nEntrená más tropas o mejorá el banco."
                    : "¡Tu defensa aguantó el simulacro!",
                () => CentralBankScreen.Show(this), Scenario);
        }

        /// <summary>Para probar: que los bandidos lleguen ya.</summary>
        public void RaidNow()
        {
            state.nextRaidTicks = DateTime.UtcNow.Ticks;
            checkTimer = 0;
        }
    }
}
