using System;
using UnityEngine;

namespace JuegoApp
{
    public enum RaceMode
    {
        Bots,      // Carrera contra 3 autos manejados por la computadora
        TimeTrial, // Contrarreloj: solo, contra el reloj (después se comparan tiempos con amigos)
    }

    /// <summary>
    /// Interior del garage (Etapa 3). Se agrega solo a los edificios de tipo garage.
    ///
    /// - Comprás autos y mejorás sus piezas (motor, turbo, neumáticos, suspensión).
    /// - Corrés con el auto elegido: contra bots o contrarreloj. Las carreras dan monedas.
    /// - Cuantos más autos y mejoras, más ingreso pasivo da el garage.
    /// </summary>
    public class GarageInterior : MonoBehaviour, IBuildingInterior
    {
        GarageState state = new GarageState();
        Building building;

        public event Action Changed;

        void Awake()
        {
            building = GetComponent<Building>();
            Normalize();
        }

        // ================= IBuildingInterior =================

        public string EnterButtonText => "Abrir garage";

        public float IncomeMultiplier
        {
            get
            {
                int upgrades = 0;
                foreach (var c in state.cars) foreach (var l in c.partLevels) upgrades += l - 1;
                return 1f + 0.15f * (state.cars.Count - 1) + 0.02f * upgrades;
            }
        }

        public string Summary =>
            $"Autos: {state.cars.Count}/{GarageCatalog.Cars.Count}   Auto elegido: {SelectedCar.DisplayName}\n" +
            $"Carreras: {state.racesRun} corridas, {state.racesWon} ganadas   (x{IncomeMultiplier:0.00} de ingreso)";

        public void Open(Building b)
        {
            building = b;
            GarageView3D.Show(this);
        }

        public string SaveState() => JsonUtility.ToJson(state);

        public void LoadState(string json)
        {
            try
            {
                var loaded = JsonUtility.FromJson<GarageState>(json);
                if (loaded != null) state = loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo cargar el garage: " + e.Message);
                state = new GarageState();
            }
            Normalize();
            Changed?.Invoke();
        }

        // ================= Datos =================

        public Building Building => building;
        public int BuildingLevel => building != null ? building.Level : 1;
        public int RacesRun => state.racesRun;
        public int RacesWon => state.racesWon;

        /// <summary>Asegura que tengas el auto de regalo y que cada auto tenga un nivel por pieza.</summary>
        void Normalize()
        {
            state.cars.RemoveAll(c => c == null || GarageCatalog.GetCar(c.carId) == null);
            if (FindCar(GarageCatalog.StarterCarId) == null)
                state.cars.Insert(0, new CarState { carId = GarageCatalog.StarterCarId });
            int n = Enum.GetValues(typeof(CarPart)).Length;
            foreach (var c in state.cars)
            {
                if (c.partLevels == null) c.partLevels = new System.Collections.Generic.List<int>();
                while (c.partLevels.Count < n) c.partLevels.Add(1);
                for (int i = 0; i < n; i++)
                    c.partLevels[i] = Mathf.Clamp(c.partLevels[i], 1, GarageCatalog.GetPart((CarPart)i).MaxLevel);
            }
            if (FindCar(state.selectedCarId) == null) state.selectedCarId = GarageCatalog.StarterCarId;
            if (state.records == null) state.records = new System.Collections.Generic.List<CircuitRecord>();
            if (state.tools == null) state.tools = new System.Collections.Generic.List<string>();
            if (state.crafted == null) state.crafted = new System.Collections.Generic.List<string>();
            foreach (var t in GarageCatalog.Tools)
                if (t.Price == 0 && !state.tools.Contains(t.Id)) state.tools.Add(t.Id);
            if (!state.tools.Contains(state.equippedTool ?? "")) state.equippedTool = state.tools.Count > 0 ? state.tools[0] : "";
            if (state.spares < 0) state.spares = 0;
        }

        CarState FindCar(string id)
        {
            foreach (var c in state.cars) if (c.carId == id) return c;
            return null;
        }

        public bool Owns(CarDefinition car) => FindCar(car.Id) != null;
        public CarDefinition SelectedCar => GarageCatalog.GetCar(state.selectedCarId);
        public bool IsSelected(CarDefinition car) => state.selectedCarId == car.Id;

        public int PartLevel(CarDefinition car, CarPart part)
        {
            var c = FindCar(car.Id);
            return c != null ? c.partLevels[(int)part] : 1;
        }

        public CarStats StatsOf(CarDefinition car)
        {
            var c = FindCar(car.Id);
            return GarageCatalog.WithCrafted(GarageCatalog.StatsFor(car, c?.partLevels), state.crafted);
        }

        /// <summary>Color de tu auto: la pintura elegida en el taller o la de fábrica.</summary>
        public Color CarColor(CarDefinition car)
        {
            var p = PaintOf(car);
            return p != null ? p.Color : car.Color;
        }

        public PaintDefinition PaintOf(CarDefinition car)
        {
            var c = FindCar(car.Id);
            return c != null && !string.IsNullOrEmpty(c.paintId) ? GarageCatalog.Paints.Find(p => p.Id == c.paintId) : null;
        }

        public void SetPaint(CarDefinition car, PaintDefinition paint)
        {
            var c = FindCar(car.Id);
            if (c == null) { GameEvents.RaiseToast("Comprá el auto primero"); return; }
            c.paintId = paint != null ? paint.Id : "";
            Changed?.Invoke();
        }

        // ----- Herramientas y mesa de trabajo -----

        public int Spares => state.spares;
        public bool OwnsTool(ToolDefinition t) => state.tools.Contains(t.Id);
        public ToolDefinition EquippedTool => GarageCatalog.GetTool(state.equippedTool);
        public bool HasEffect(ToolEffect e) => EquippedTool != null && EquippedTool.Effect == e;
        public bool IsCrafted(RecipeDefinition r) => state.crafted.Contains(r.Id);

        /// <summary>Costo de subir una pieza, con la ayuda de la llave dinamométrica si está equipada.</summary>
        public long UpgradeCost(CarDefinition car, CarPartDefinition part)
        {
            long cost = GarageCatalog.PartCost(car, part, PartLevel(car, part.Type));
            return HasEffect(ToolEffect.CheaperUpgrades) ? (long)Math.Round(cost * 0.9 / 10) * 10 : cost;
        }

        public long CraftCoins(RecipeDefinition r) => HasEffect(ToolEffect.CheaperCrafting) ? (long)Math.Round(r.Coins * 0.75 / 10) * 10 : r.Coins;
        public int CraftSpares(RecipeDefinition r) => HasEffect(ToolEffect.CheaperCrafting) ? Mathf.CeilToInt(r.Spares * 0.75f) : r.Spares;

        /// <summary>Compra la herramienta si no la tenés y la deja equipada.</summary>
        public bool TryEquipTool(ToolDefinition t)
        {
            if (!OwnsTool(t))
            {
                if (!GameManager.Instance.Wallet.TrySpend(CurrencyType.Coins, t.Price)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
                state.tools.Add(t.Id);
                GameManager.Instance.Progress.AddXp(20 + t.Price / 100);
                GameEvents.RaiseToast($"¡Compraste: {t.DisplayName}!");
            }
            state.equippedTool = t.Id;
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            return true;
        }

        public bool TryCraft(RecipeDefinition r)
        {
            if (IsCrafted(r)) return false;
            int spares = CraftSpares(r);
            long coins = CraftCoins(r);
            if (state.spares < spares) { GameEvents.RaiseToast($"Te faltan repuestos ({state.spares}/{spares}). Se ganan corriendo carreras."); return false; }
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, coins)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            state.spares -= spares;
            state.crafted.Add(r.Id);
            gm.Progress.AddXp(40);
            GameEvents.RaiseToast($"¡Fabricaste: {r.DisplayName}! Ya está puesta en todos tus autos.");
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            return true;
        }

        public CircuitRecord Record(CircuitDefinition circuit)
        {
            foreach (var r in state.records) if (r.circuitId == circuit.Id) return r;
            return null;
        }

        public bool IsCircuitUnlocked(CircuitDefinition c) => BuildingLevel >= c.UnlockGarageLevel;

        /// <summary>Premio por puesto: el premio del circuito, +10% por cada nivel del garage.</summary>
        public long RewardFor(CircuitDefinition c, int place)
        {
            int i = Mathf.Clamp(place - 1, 0, GarageCatalog.PlaceRewardShare.Length - 1);
            return (long)Mathf.Round(c.Reward * GarageCatalog.PlaceRewardShare[i] * (1f + 0.1f * (BuildingLevel - 1)));
        }

        // ================= Acciones =================

        public bool CanBuyCar(CarDefinition car, out string reason)
        {
            if (Owns(car)) { reason = "Ya lo tenés"; return false; }
            if (GameManager.Instance.Progress.Level < car.UnlockLevel) { reason = $"Nivel {car.UnlockLevel}"; return false; }
            reason = null;
            return true;
        }

        public bool TryBuyCar(CarDefinition car)
        {
            if (!CanBuyCar(car, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, car.Price)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            state.cars.Add(new CarState { carId = car.Id });
            state.selectedCarId = car.Id;
            Normalize();
            gm.Progress.AddXp(50 + car.Price / 50);
            GameEvents.RaiseToast($"¡Compraste: {car.DisplayName}!");
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            return true;
        }

        public void SelectCar(CarDefinition car)
        {
            if (!Owns(car)) return;
            state.selectedCarId = car.Id;
            Changed?.Invoke();
        }

        public bool CanUpgradePart(CarDefinition car, CarPartDefinition part, out string reason)
        {
            if (!Owns(car)) { reason = "Comprá el auto primero"; return false; }
            if (PartLevel(car, part.Type) >= part.MaxLevel) { reason = "Nivel máximo"; return false; }
            reason = null;
            return true;
        }

        public bool TryUpgradePart(CarDefinition car, CarPartDefinition part)
        {
            if (!CanUpgradePart(car, part, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            long cost = UpgradeCost(car, part);
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            FindCar(car.Id).partLevels[(int)part.Type]++;
            int lvl = PartLevel(car, part.Type);
            long xp = 15 + 10 * lvl;
            gm.Progress.AddXp(xp);
            GameEvents.RaiseToast($"{part.DisplayName} del {car.DisplayName} subió a nivel {lvl}. +{xp} XP");
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            return true;
        }

        /// <summary>
        /// Lo llama la carrera al terminar. Paga el premio y guarda récords. Devuelve un texto para mostrar.
        /// place: puesto (1 a 4) en carrera contra bots. En contrarreloj no se usa.
        /// </summary>
        public string FinishRace(CircuitDefinition c, RaceMode mode, int place, float totalTime, float bestLap)
        {
            var gm = GameManager.Instance;
            state.racesRun++;
            GameEvents.RaiseMission(MissionKeys.Race);
            string text;
            long coins;

            if (mode == RaceMode.Bots)
            {
                if (place == 1) { state.racesWon++; GameEvents.RaiseMission(MissionKeys.WinRace); }
                coins = RewardFor(c, place);
                text = place == 1 ? "¡GANASTE!" : $"Saliste {place}º";
                text += $"\nTiempo: {UIUtil.RaceTime(totalTime)}";
            }
            else
            {
                var rec = Record(c);
                if (rec == null) { rec = new CircuitRecord { circuitId = c.Id }; state.records.Add(rec); }
                bool newLap = bestLap > 0 && (rec.bestLap <= 0 || bestLap < rec.bestLap);
                bool newTotal = totalTime > 0 && (rec.bestTotal <= 0 || totalTime < rec.bestTotal);
                if (newLap) rec.bestLap = bestLap;
                if (newTotal) rec.bestTotal = totalTime;
                // Récord nuevo: medio premio. Si no, un poquito (para que no convenga repetir sin parar).
                coins = (long)Mathf.Round(c.Reward * (newLap || newTotal ? 0.5f : 0.1f));
                text = newLap || newTotal ? "¡RÉCORD NUEVO!" : "Contrarreloj terminada";
                text += $"\nTiempo total: {UIUtil.RaceTime(totalTime)}   Mejor vuelta: {UIUtil.RaceTime(bestLap)}" +
                        $"\nTus récords: vuelta {UIUtil.RaceTime(rec.bestLap)}, total {UIUtil.RaceTime(rec.bestTotal)}";
            }

            if (HasEffect(ToolEffect.MoreRaceCoins)) coins = (long)Math.Round(coins * 1.15);
            // Repuestos para la mesa de trabajo: 1 por correr, 3 si ganás o hacés récord, +2 con el crique
            int spares = coins >= c.Reward / 2 ? 3 : 1;
            if (HasEffect(ToolEffect.MoreSpares)) spares += 2;
            state.spares += spares;
            gm.Wallet.Add(CurrencyType.Coins, coins);
            long xp = Math.Max(5, coins / 20);
            gm.Progress.AddXp(xp);
            text += $"\n+{UIUtil.Money(coins)} monedas, +{spares} repuestos, +{xp} XP";
            Changed?.Invoke();
            gm.Save();
            return text;
        }
    }
}
