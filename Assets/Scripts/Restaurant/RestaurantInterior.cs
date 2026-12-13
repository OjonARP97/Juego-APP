using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Interior del restaurante (Etapa 2). Se agrega solo a los edificios de tipo restaurante.
    ///
    /// Dos formas de ganar:
    /// - Ingreso pasivo del edificio, multiplicado por Mesas, Mozos y Decoración (IncomeMultiplier).
    /// - Cocinar platos en las hornallas y servirlos cuando están listos (ingreso activo).
    /// </summary>
    public class RestaurantInterior : MonoBehaviour, IBuildingInterior
    {
        RestaurantState state = new RestaurantState();
        Building building;

        public event Action Changed;

        void Awake()
        {
            building = GetComponent<Building>();
            Normalize();
        }

        // ================= IBuildingInterior =================

        public string EnterButtonText => ReadyCount > 0 ? $"Entrar\n({ReadyCount} listos)" : "Entrar";

        public float IncomeMultiplier =>
            (1f + 0.2f * (Level(RestaurantUpgrade.Tables) - 1)) *
            (1f + 0.1f * (Level(RestaurantUpgrade.Waiters) - 1)) *
            (1f + 0.1f * (Level(RestaurantUpgrade.Decoration) - 1));

        public string Summary
        {
            get
            {
                int cooking = 0;
                foreach (var s in state.stoves) if (!string.IsNullOrEmpty(s.dishId)) cooking++;
                string mult = $"Mejoras internas: x{IncomeMultiplier:0.00} de ingreso";
                if (ReadyCount > 0) return mult + $"\n<color=#7CFC00>¡{ReadyCount} platos listos para servir!</color>";
                return mult + $"\nHornallas: {cooking}/{StoveCount} cocinando";
            }
        }

        public void Open(Building b)
        {
            building = b;
            RestaurantScreen.Show(this);
        }

        public string SaveState() => JsonUtility.ToJson(state);

        public void LoadState(string json)
        {
            try
            {
                var loaded = JsonUtility.FromJson<RestaurantState>(json);
                if (loaded != null) state = loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo cargar el restaurante: " + e.Message);
                state = new RestaurantState();
            }
            Normalize();
            Changed?.Invoke();
        }

        // ================= Datos =================

        public Building Building => building;
        public long DishesServed => state.dishesServed;

        /// <summary>Asegura que haya un nivel por mejora y tantas hornallas como dice la Cocina.</summary>
        void Normalize()
        {
            int n = Enum.GetValues(typeof(RestaurantUpgrade)).Length;
            while (state.upgradeLevels.Count < n) state.upgradeLevels.Add(1);
            for (int i = 0; i < n; i++)
            {
                var def = RestaurantCatalog.GetUpgrade((RestaurantUpgrade)i);
                state.upgradeLevels[i] = Mathf.Clamp(state.upgradeLevels[i], 1, def.MaxLevel);
            }
            while (state.stoves.Count < StoveCount) state.stoves.Add(new StoveState());
        }

        public int Level(RestaurantUpgrade type) => state.upgradeLevels[(int)type];

        public int StoveCount => Level(RestaurantUpgrade.Kitchen);

        public StoveState Stove(int i) => state.stoves[i];

        /// <summary>Multiplicador de velocidad del chef (menos de 1 = más rápido).</summary>
        public float CookTimeFactor => 1f - 0.1f * (Level(RestaurantUpgrade.Chef) - 1);

        /// <summary>Multiplicador de monedas por plato (nivel del local, mozos y decoración).</summary>
        public float DishCoinFactor =>
            (1f + 0.25f * ((building != null ? building.Level : 1) - 1)) *
            (1f + 0.1f * (Level(RestaurantUpgrade.Waiters) - 1)) *
            (1f + 0.1f * (Level(RestaurantUpgrade.Decoration) - 1));

        public float CookSeconds(DishDefinition d) => d.CookSeconds * CookTimeFactor;
        public long DishCoins(DishDefinition d) => (long)Mathf.Round(d.Coins * DishCoinFactor);
        public bool IsDishUnlocked(DishDefinition d) => Level(RestaurantUpgrade.Menu) >= d.MenuLevel;

        public static DishDefinition GetDish(string id)
        {
            foreach (var d in RestaurantCatalog.Dishes) if (d.Id == id) return d;
            return null;
        }

        /// <summary>Segundos que faltan para que esté listo (0 = listo). -1 si la hornalla está libre.</summary>
        public float RemainingSeconds(int stove)
        {
            var s = state.stoves[stove];
            var dish = GetDish(s.dishId);
            if (dish == null) return -1;
            double elapsed = (DateTime.UtcNow - new DateTime(s.startUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            return Mathf.Max(0f, (float)(CookSeconds(dish) - elapsed));
        }

        public bool IsReady(int stove) => RemainingSeconds(stove) == 0f;

        public int ReadyCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < state.stoves.Count; i++) if (IsReady(i)) n++;
                return n;
            }
        }

        // ================= Acciones =================

        public bool StartCooking(int stove, DishDefinition dish)
        {
            if (stove < 0 || stove >= StoveCount) return false;
            if (!string.IsNullOrEmpty(state.stoves[stove].dishId)) return false;
            if (!IsDishUnlocked(dish)) { GameEvents.RaiseToast($"Mejorá el Menú a nivel {dish.MenuLevel}"); return false; }
            state.stoves[stove].dishId = dish.Id;
            state.stoves[stove].startUtcTicks = DateTime.UtcNow.Ticks;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Sirve el plato listo de esa hornalla. Devuelve las monedas ganadas.</summary>
        public long Serve(int stove)
        {
            if (!IsReady(stove)) return 0;
            var dish = GetDish(state.stoves[stove].dishId);
            long coins = DishCoins(dish);
            state.stoves[stove].dishId = "";
            state.stoves[stove].startUtcTicks = 0;
            state.dishesServed++;

            var gm = GameManager.Instance;
            gm.Wallet.Add(CurrencyType.Coins, coins);
            gm.Progress.AddXp(Math.Max(1, coins / 25));
            GameEvents.RaiseMission(MissionKeys.ServeDish);
            Changed?.Invoke();
            return coins;
        }

        public long ServeAll()
        {
            long total = 0;
            for (int i = 0; i < state.stoves.Count; i++) total += Serve(i);
            GameEvents.RaiseToast(total > 0 ? $"¡Platos servidos! +{UIUtil.Money(total)} monedas" : "No hay platos listos");
            return total;
        }

        public bool CanUpgrade(RestaurantUpgradeDefinition def, out string reason)
        {
            if (Level(def.Type) >= def.MaxLevel) { reason = "Nivel máximo"; return false; }
            if (building != null && building.Level < def.UnlockBuildingLevel)
            { reason = $"Mejorá el restaurante a nivel {def.UnlockBuildingLevel}"; return false; }
            reason = null;
            return true;
        }

        public bool TryUpgrade(RestaurantUpgradeDefinition def)
        {
            if (!CanUpgrade(def, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            long cost = def.CostAt(Level(def.Type));
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }

            state.upgradeLevels[(int)def.Type]++;
            Normalize(); // si fue la Cocina, agrega la hornalla nueva
            long xp = 20 + 15 * Level(def.Type);
            gm.Progress.AddXp(xp);
            GameEvents.RaiseToast($"{def.DisplayName} subió a nivel {Level(def.Type)}. +{xp} XP");
            Changed?.Invoke();
            GameEvents.RaiseCityChanged(); // el ingreso del edificio cambió
            return true;
        }
    }
}
