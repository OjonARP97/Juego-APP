using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Reglas de la ciudad: construir, mejorar, recolectar. No dibuja UI,
    /// solo cambia datos y avisa con GameEvents.
    /// </summary>
    public class CityManager : MonoBehaviour
    {
        public CityGrid Grid { get; private set; }
        public Wallet Wallet { get; private set; }
        public PlayerProgress Progress { get; private set; }

        readonly List<Building> buildings = new List<Building>();
        public IReadOnlyList<Building> Buildings => buildings;

        Transform buildingsRoot;

        public void Init(CityGrid grid, Wallet wallet, PlayerProgress progress)
        {
            Grid = grid;
            Wallet = wallet;
            Progress = progress;
            buildingsRoot = new GameObject("Edificios").transform;
            buildingsRoot.SetParent(transform, false);
        }

        public int CountOf(BuildingDefinition def)
        {
            int n = 0;
            foreach (var b in buildings) if (b.Definition == def) n++;
            return n;
        }

        /// <summary>¿Se puede empezar a construir este edificio? Si no, reason dice por qué.</summary>
        public bool CanStartBuilding(BuildingDefinition def, out string reason)
        {
            if (def.ComingSoon) { reason = $"Llega en la {def.ComingSoonText}"; return false; }
            if (Progress.Level < def.UnlockLevel) { reason = $"Se desbloquea en nivel {def.UnlockLevel}"; return false; }
            if (CountOf(def) >= def.MaxCount) { reason = $"Máximo {def.MaxCount}"; return false; }
            if (!Wallet.CanAfford(CurrencyType.Coins, def.BuildCost)) { reason = "No te alcanzan las monedas"; return false; }
            reason = null;
            return true;
        }

        public bool TryBuild(BuildingDefinition def, int x, int y)
        {
            if (!CanStartBuilding(def, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            if (!Grid.IsAreaFree(x, y, def.Size)) { GameEvents.RaiseToast("Ese lugar está ocupado"); return false; }
            if (!Wallet.TrySpend(CurrencyType.Coins, def.BuildCost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }

            Spawn(def, x, y, 1, 0);
            Progress.AddXp(def.BuildXp);
            GameEvents.RaiseMission(MissionKeys.Build);
            GameEvents.RaiseToast($"¡{def.DisplayName} construido! +{def.BuildXp} XP");
            GameEvents.RaiseCityChanged();
            return true;
        }

        /// <summary>Crea el edificio en la escena (sin cobrar). Se usa al construir y al cargar la partida.</summary>
        public Building Spawn(BuildingDefinition def, int x, int y, int level, double stored)
        {
            var go = new GameObject(def.DisplayName);
            go.transform.SetParent(buildingsRoot, false);
            go.transform.position = Grid.AreaCenter(x, y, def.Size);
            var b = go.AddComponent<Building>();
            b.Init(def, x, y, Grid.CellSize, level, stored);
            if (def.Category == BuildingCategory.Restaurant) go.AddComponent<RestaurantInterior>();
            if (def.Category == BuildingCategory.Garage) go.AddComponent<GarageInterior>();
            if (def.Category == BuildingCategory.CentralBank) go.AddComponent<CentralBankInterior>();
            if (def.Category == BuildingCategory.Armory) go.AddComponent<ArmoryInterior>();
            Grid.Occupy(b, x, y, def.Size);
            buildings.Add(b);
            return b;
        }

        /// <summary>Arma los edificios guardados (al cargar la partida o al llegar a otra provincia o país).</summary>
        public void LoadBuildings(List<BuildingSave> saves)
        {
            if (saves == null) return;
            foreach (var bs in saves)
            {
                var def = BuildingCatalog.Get(bs.defId);
                if (def == null || !Grid.IsAreaFree(bs.x, bs.y, def.Size)) continue;
                var b = Spawn(def, bs.x, bs.y, bs.level, bs.stored);
                b.SkinId = bs.skinId ?? "";
                b.DecorId = bs.decorId ?? "";
                b.RefreshLook();
                if (b.Interior != null && !string.IsNullOrEmpty(bs.interiorJson)) b.Interior.LoadState(bs.interiorJson);
            }
        }

        /// <summary>Etapa 6: saca todos los edificios de la escena (al viajar). Antes hay que guardarlos.</summary>
        public void ClearAll()
        {
            foreach (var b in buildings)
            {
                if (b == null) continue;
                Grid.Free(b.GridX, b.GridY, b.Definition.Size);
                b.gameObject.SetActive(false); // que no se encuentre más (Destroy recién actúa al final del cuadro)
                Destroy(b.gameObject);
            }
            buildings.Clear();
        }

        public bool TryUpgrade(Building b)
        {
            if (b.IsMaxLevel) { GameEvents.RaiseToast("Ya está en el nivel máximo"); return false; }
            long cost = b.NextUpgradeCost;
            if (!Wallet.TrySpend(CurrencyType.Coins, cost)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            long xp = b.Definition.UpgradeXp(b.Level);
            b.LevelUp();
            Progress.AddXp(xp);
            GameEvents.RaiseMission(MissionKeys.Upgrade);
            GameEvents.RaiseToast($"{b.Definition.DisplayName} subió a nivel {b.Level}. +{xp} XP");
            GameEvents.RaiseCityChanged();
            return true;
        }

        public long Collect(Building b)
        {
            long amount = b.Collect();
            if (amount > 0)
            {
                Wallet.Add(CurrencyType.Coins, amount);
                Progress.AddXp(Math.Max(1, amount / 20));
                GameEvents.RaiseMission(MissionKeys.CollectCoins, amount);
            }
            return amount;
        }

        public long CollectAll()
        {
            long total = 0;
            foreach (var b in buildings) total += Collect(b);
            GameEvents.RaiseToast(total > 0 ? $"+{total} monedas" : "Todavía no hay monedas para recolectar");
            return total;
        }

        /// <summary>Avanza el tiempo en todos los edificios (cada frame y también el tiempo offline).</summary>
        public void Tick(double seconds)
        {
            foreach (var b in buildings) b.Tick(seconds);
        }

        public long TotalIncomePerMinute()
        {
            float total = 0;
            foreach (var b in buildings) total += b.IncomePerMinute;
            return (long)total;
        }

        public Building BuildingAt(int x, int y)
        {
            foreach (var b in buildings)
            {
                int s = b.Definition.Size;
                if (x >= b.GridX && x < b.GridX + s && y >= b.GridY && y < b.GridY + s) return b;
            }
            return null;
        }
    }
}
