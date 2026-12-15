using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    public enum VehicleStatus { None, Building, Ready }

    /// <summary>
    /// Etapa 6: mundos de provincias y países. Lo crea GameManager.
    ///
    /// - Cada provincia o país tiene su propia ciudad. La ciudad donde estás vive en la escena;
    ///   las otras se guardan en WorldSave.cities y siguen juntando monedas mientras no estás (hasta 8 horas).
    /// - Para viajar a otra provincia del mismo país hace falta un micro; para ir a otro país, un avión.
    ///   Se construyen solo adentro del garage, se desbloquean con el nivel del personaje y del garage (tardan un rato, siguen con el juego cerrado) y sirven en todos los mundos.
    /// </summary>
    public class WorldManager
    {
        public WorldSave State { get; private set; }
        public RegionDefinition Current { get; private set; }

        public event Action Changed;

        public WorldManager(WorldSave state, string currentRegionId)
        {
            State = state ?? new WorldSave();
            if (State.cities == null) State.cities = new List<RegionCitySave>();
            if (State.vehicles == null) State.vehicles = new List<VehicleBuildSave>();
            // Partidas viejas: provincias que cambiaron de Id con el plan de 4 países
            foreach (var c in State.cities) if (c != null) c.regionId = WorldCatalog.MigrateRegionId(c.regionId);
            currentRegionId = WorldCatalog.MigrateRegionId(currentRegionId);
            State.cities.RemoveAll(c => c == null || WorldCatalog.GetRegion(c.regionId) == null);
            State.vehicles.RemoveAll(v => v == null || WorldCatalog.GetVehicle(v.vehicleId) == null);
            Current = WorldCatalog.GetRegion(currentRegionId) ?? WorldCatalog.Home;
            State.cities.RemoveAll(c => c.regionId == Current.Id); // por las dudas: la actual no va en la lista
        }

        public bool Unlocked => true; // PRUEBA: desde el nivel 1 (los niveles de cada lugar están en WorldCatalog)

        // ================= Bonus del lugar =================

        /// <summary>Multiplicador de ingreso para un edificio en el lugar donde estás (1 = sin bonus).</summary>
        public float IncomeMultiplier(BuildingCategory category)
        {
            if (Current == null || Current.IncomeBonus <= 0) return 1f;
            if (Current.BonusCategory == null || Current.BonusCategory == category) return 1f + Current.IncomeBonus;
            return 1f;
        }

        // ================= Micro y avión =================

        VehicleBuildSave FindVehicle(string id) => State.vehicles.Find(v => v.vehicleId == id);

        public VehicleStatus StatusOf(TravelVehicleDefinition v)
        {
            var s = FindVehicle(v.Id);
            if (s == null) return VehicleStatus.None;
            return DateTime.UtcNow.Ticks >= s.readyUtcTicks ? VehicleStatus.Ready : VehicleStatus.Building;
        }

        public bool Has(string vehicleId)
        {
            var v = WorldCatalog.GetVehicle(vehicleId);
            return v != null && StatusOf(v) == VehicleStatus.Ready;
        }

        /// <summary>Segundos que faltan para que termine de construirse (0 si no se está construyendo).</summary>
        public float SecondsLeft(TravelVehicleDefinition v)
        {
            var s = FindVehicle(v.Id);
            if (s == null) return 0;
            return Mathf.Max(0, (float)TimeSpan.FromTicks(s.readyUtcTicks - DateTime.UtcNow.Ticks).TotalSeconds);
        }

        /// <summary>
        /// ¿Se puede construir en este garage? Se desbloquea con el nivel del personaje y el del garage.
        /// </summary>
        public bool CanBuildVehicle(TravelVehicleDefinition v, GarageInterior garage, out string reason)
        {
            if (StatusOf(v) != VehicleStatus.None) { reason = StatusOf(v) == VehicleStatus.Ready ? "Ya lo tenés" : "Construyéndose"; return false; }
            int playerLevel = GameManager.Instance.Progress.Level;
            int garageLevel = garage != null ? garage.BuildingLevel : 0;
            if (playerLevel < v.UnlockLevel && garageLevel < v.UnlockGarageLevel)
            { reason = $"Nivel {v.UnlockLevel} y garage nivel {v.UnlockGarageLevel}"; return false; }
            if (playerLevel < v.UnlockLevel) { reason = $"Se desbloquea en nivel {v.UnlockLevel}"; return false; }
            if (garageLevel < v.UnlockGarageLevel) { reason = $"Mejorá el garage a nivel {v.UnlockGarageLevel}"; return false; }
            reason = null;
            return true;
        }

        /// <summary>Empieza a construir el micro o el avión. Solo se llama desde adentro del garage.</summary>
        public bool TryBuildVehicle(TravelVehicleDefinition v, GarageInterior garage)
        {
            if (!CanBuildVehicle(v, garage, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            var gm = GameManager.Instance;
            if (!gm.Wallet.TrySpend(CurrencyType.Coins, v.Price)) { GameEvents.RaiseToast("No te alcanzan las monedas"); return false; }
            State.vehicles.Add(new VehicleBuildSave
            {
                vehicleId = v.Id,
                readyUtcTicks = DateTime.UtcNow.Ticks + TimeSpan.FromSeconds(v.BuildSeconds).Ticks,
            });
            gm.Progress.AddXp(50 + v.Price / 50);
            GameEvents.RaiseToast($"Empezó la construcción del {v.DisplayName}. Tarda {UIUtil.Duration(v.BuildSeconds)}");
            Changed?.Invoke();
            gm.Save();
            return true;
        }

        /// <summary>Solo para la prueba automática: termina al instante los vehículos en construcción.</summary>
        public void DebugFinishVehicles()
        {
            foreach (var v in State.vehicles) v.readyUtcTicks = Math.Min(v.readyUtcTicks, DateTime.UtcNow.Ticks);
            Changed?.Invoke();
        }

        // ================= Viajar =================

        /// <summary>Qué vehículo hace falta para ir a ese lugar desde donde estás.</summary>
        public TravelVehicleDefinition VehicleNeededFor(RegionDefinition r) =>
            WorldCatalog.GetVehicle(r.CountryId == Current.CountryId ? WorldCatalog.BusId : WorldCatalog.PlaneId);

        public bool HasCity(RegionDefinition r) => r == Current || State.cities.Exists(c => c.regionId == r.Id);

        public int BuildingCount(RegionDefinition r)
        {
            if (r == Current) return GameManager.Instance.City.Buildings.Count;
            var c = State.cities.Find(x => x.regionId == r.Id);
            return c != null ? c.buildings.Count : 0;
        }

        public bool CanTravel(RegionDefinition r, out string reason)
        {
            if (r == Current) { reason = "Estás acá"; return false; }
            if (GameManager.Instance.Progress.Level < r.UnlockLevel) { reason = $"Nivel {r.UnlockLevel}"; return false; }
            var v = VehicleNeededFor(r);
            if (!Has(v.Id))
            {
                reason = StatusOf(v) == VehicleStatus.Building ? $"{v.DisplayName} en construcción" : $"Construí un {v.DisplayName.ToLower()} en el garage";
                return false;
            }
            reason = null;
            return true;
        }

        /// <summary>
        /// Viaja a otro lugar: guarda la ciudad donde estás, la saca de la escena y arma la del destino
        /// (vacía si es la primera vez). Te paga lo que juntó el destino mientras no estabas.
        /// </summary>
        public bool TryTravel(RegionDefinition r)
        {
            if (!CanTravel(r, out var reason)) { GameEvents.RaiseToast(reason); return false; }
            var gm = GameManager.Instance;
            var vehicle = VehicleNeededFor(r);

            // 1) Guardar la ciudad actual
            var leaving = new RegionCitySave { regionId = Current.Id, leftUtcTicks = DateTime.UtcNow.Ticks };
            foreach (var b in gm.City.Buildings) leaving.buildings.Add(b.ToSave());
            leaving.roads = gm.City.Grid.StreetList(StreetKind.Road);
            leaving.fences = gm.City.Grid.StreetList(StreetKind.Fence);
            State.cities.RemoveAll(c => c.regionId == Current.Id);
            State.cities.Add(leaving);

            // 2) Sacarla de la escena
            gm.Controller.CancelPlacement();
            gm.Controller.SetTool(StreetTool.None);
            gm.Controller.Select(null);
            gm.City.ClearAll();

            // 3) Armar la del destino
            Current = r;
            gm.City.Grid.ApplyTheme(r);
            var arriving = State.cities.Find(c => c.regionId == r.Id);
            State.cities.RemoveAll(c => c.regionId == r.Id);
            string extra = "";
            if (arriving != null)
            {
                gm.City.Grid.LoadStreets(arriving.roads, arriving.fences);
                gm.City.LoadBuildings(arriving.buildings);
                double away = (DateTime.UtcNow - new DateTime(arriving.leftUtcTicks, DateTimeKind.Utc)).TotalSeconds;
                away = Math.Min(Math.Max(0, away), WorldCatalog.MaxAwayHours * 3600);
                if (away > 5) { gm.City.Tick(away); extra = " Tus edificios de acá juntaron monedas."; }
            }
            else extra = " Es tu primera vez: ¡construí una ciudad nueva!";

            State.trips++;
            gm.Progress.AddXp(30);
            GameEvents.RaiseMission(MissionKeys.Travel);
            GameEvents.RaiseToast($"¡Llegaste a {r.DisplayName} en {vehicle.DisplayName.ToLower()}!{extra}");
            Changed?.Invoke();
            GameEvents.RaiseCityChanged();
            gm.Save();
            return true;
        }
    }
}
