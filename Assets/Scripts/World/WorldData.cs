using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Una provincia o un país ficticio. Cada uno es un mundo aparte con su propia ciudad
    /// (sus propios edificios), pero las monedas, las gemas, el nivel y las skins son los mismos en todos.
    /// </summary>
    public class RegionDefinition
    {
        public string Id;              // Se guarda en la partida, no cambiarlo
        public string DisplayName;
        public string Description;
        public string CountryId;       // Provincias del mismo país: se viaja en micro. Otro país: en avión
        public string CountryName;
        public int UnlockLevel = 1;    // Nivel del jugador necesario para viajar
        // Bonus de la provincia: +X% de ingreso para un tipo de edificio (null = todos los edificios)
        public BuildingCategory? BonusCategory;
        public float IncomeBonus;      // 0,25 = +25%
        // Cómo se ve (boceto: solo colores)
        public Color GroundA, GroundB, Outer, Leaves, Trunk, Sky;
    }

    /// <summary>Vehículos para viajar. Se construyen solo adentro del garage y sirven en todos los mundos.</summary>
    public class TravelVehicleDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public long Price;
        public float BuildSeconds;
        public int UnlockLevel = 1;        // Nivel del personaje necesario
        public int UnlockGarageLevel = 1;  // Nivel del garage (en la ciudad) necesario
    }

    /// <summary>
    /// Todos los números de la Etapa 6 (mundos de provincias y países). Acá se balancea.
    /// Valores de PRUEBA (todo desde el nivel 1, barato y rápido); los finales están anotados al lado.
    /// </summary>
    public static class WorldCatalog
    {
        public const string HomeRegionId = "llanura";
        public const string HomeCountryId = "valdoria";

        public const string BusId = "micro";
        public const string PlaneId = "avion";

        /// <summary>Tope de lo que juntan las ciudades donde no estás (igual que con el juego cerrado).</summary>
        public const double MaxAwayHours = 8;

        public static readonly List<TravelVehicleDefinition> Vehicles = new List<TravelVehicleDefinition>
        {
            // PRUEBA: precio 300, 10 segundos, personaje nivel 1, garage nivel 1.
            // Final: precio 15.000, 1 hora, personaje nivel 12, garage nivel 3.
            new TravelVehicleDefinition { Id = BusId, DisplayName = "Micro",
                Description = "Para viajar a otras provincias de tu país.",
                Price = 300, BuildSeconds = 10, UnlockLevel = 1, UnlockGarageLevel = 1 },
            // PRUEBA: precio 600, 20 segundos, personaje nivel 1, garage nivel 1.
            // Final: precio 80.000, 6 horas, personaje nivel 18, garage nivel 6.
            new TravelVehicleDefinition { Id = PlaneId, DisplayName = "Avión",
                Description = "Para viajar a otros países.",
                Price = 600, BuildSeconds = 20, UnlockLevel = 1, UnlockGarageLevel = 1 },
        };

        public static readonly List<RegionDefinition> Regions = new List<RegionDefinition>
        {
            // ---------- Tu país: Valdoria ----------
            new RegionDefinition { Id = HomeRegionId, DisplayName = "Llanura Serena", CountryId = HomeCountryId, CountryName = "Valdoria",
                Description = "Tu provincia de origen. Campo verde y tranquilo.",
                UnlockLevel = 1, BonusCategory = BuildingCategory.House, IncomeBonus = 0.10f,
                GroundA = new Color(0.45f, 0.72f, 0.38f), GroundB = new Color(0.41f, 0.67f, 0.35f), Outer = new Color(0.3f, 0.5f, 0.28f),
                Leaves = new Color(0.2f, 0.5f, 0.22f), Trunk = new Color(0.45f, 0.3f, 0.18f), Sky = new Color(0.55f, 0.78f, 0.95f) },
            // PRUEBA: nivel 1.  Final: nivel 12.
            new RegionDefinition { Id = "costa", DisplayName = "Costa Dorada", CountryId = HomeCountryId, CountryName = "Valdoria",
                Description = "Playas y turistas: los locales venden más.",
                UnlockLevel = 1, BonusCategory = BuildingCategory.Shop, IncomeBonus = 0.25f,
                GroundA = new Color(0.9f, 0.82f, 0.58f), GroundB = new Color(0.86f, 0.77f, 0.53f), Outer = new Color(0.3f, 0.6f, 0.85f),
                Leaves = new Color(0.3f, 0.65f, 0.3f), Trunk = new Color(0.6f, 0.45f, 0.25f), Sky = new Color(0.5f, 0.82f, 1f) },
            // PRUEBA: nivel 1.  Final: nivel 14.
            new RegionDefinition { Id = "sierras", DisplayName = "Sierras del Viento", CountryId = HomeCountryId, CountryName = "Valdoria",
                Description = "Montañas con minas: las fábricas producen más.",
                UnlockLevel = 1, BonusCategory = BuildingCategory.Factory, IncomeBonus = 0.25f,
                GroundA = new Color(0.52f, 0.6f, 0.4f), GroundB = new Color(0.48f, 0.55f, 0.37f), Outer = new Color(0.5f, 0.47f, 0.42f),
                Leaves = new Color(0.15f, 0.38f, 0.2f), Trunk = new Color(0.4f, 0.28f, 0.18f), Sky = new Color(0.6f, 0.72f, 0.85f) },

            // ---------- Otros países ----------
            // PRUEBA: nivel 1.  Final: nivel 18.
            new RegionDefinition { Id = "nevalia", DisplayName = "Nevalia", CountryId = "nevalia", CountryName = "Nevalia",
                Description = "País de nieve. Con el frío, los restaurantes se llenan.",
                UnlockLevel = 1, BonusCategory = BuildingCategory.Restaurant, IncomeBonus = 0.40f,
                GroundA = new Color(0.93f, 0.95f, 0.98f), GroundB = new Color(0.87f, 0.9f, 0.95f), Outer = new Color(0.8f, 0.85f, 0.92f),
                Leaves = new Color(0.12f, 0.35f, 0.25f), Trunk = new Color(0.35f, 0.25f, 0.18f), Sky = new Color(0.75f, 0.82f, 0.9f) },
            // PRUEBA: nivel 1.  Final: nivel 22.
            new RegionDefinition { Id = "arenal", DisplayName = "Arenal del Sol", CountryId = "arenal", CountryName = "Arenal del Sol",
                Description = "País del desierto, rico en petróleo: todos los edificios ganan más.",
                UnlockLevel = 1, BonusCategory = null, IncomeBonus = 0.15f,
                GroundA = new Color(0.88f, 0.7f, 0.42f), GroundB = new Color(0.84f, 0.66f, 0.39f), Outer = new Color(0.8f, 0.6f, 0.35f),
                Leaves = new Color(0.35f, 0.55f, 0.25f), Trunk = new Color(0.55f, 0.4f, 0.2f), Sky = new Color(0.95f, 0.85f, 0.6f) },
        };

        public static RegionDefinition GetRegion(string id) => Regions.Find(r => r.Id == id);
        public static TravelVehicleDefinition GetVehicle(string id) => Vehicles.Find(v => v.Id == id);
        public static RegionDefinition Home => GetRegion(HomeRegionId);

        /// <summary>Texto del bonus, por ejemplo "+25% de ingreso en locales".</summary>
        public static string BonusText(RegionDefinition r)
        {
            if (r.IncomeBonus <= 0) return "Sin bonus";
            string what = r.BonusCategory switch
            {
                BuildingCategory.House => "casas",
                BuildingCategory.Shop => "locales",
                BuildingCategory.Factory => "fábricas",
                BuildingCategory.Restaurant => "restaurantes",
                BuildingCategory.Garage => "el garage",
                BuildingCategory.CentralBank => "el banco",
                null => "todos los edificios",
                _ => "edificios",
            };
            return $"+{Mathf.RoundToInt(r.IncomeBonus * 100)}% de ingreso en {what}";
        }
    }

    // ================= Lo que se guarda =================

    /// <summary>Etapa 6: mundos. Va en SaveData.world. La ciudad donde estás va en SaveData.buildings como siempre.</summary>
    [Serializable]
    public class WorldSave
    {
        public int version = 1;
        public List<RegionCitySave> cities = new List<RegionCitySave>();     // Ciudades donde NO estás ahora
        public List<VehicleBuildSave> vehicles = new List<VehicleBuildSave>(); // Micro y avión
        public int trips;
    }

    [Serializable]
    public class RegionCitySave
    {
        public string regionId;
        public long leftUtcTicks;   // Cuándo te fuiste (para pagarte lo que juntó mientras no estabas)
        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<int> roads = new List<int>();   // Calles de esa ciudad
        public List<int> fences = new List<int>();  // Cercos de esa ciudad
    }

    [Serializable]
    public class VehicleBuildSave
    {
        public string vehicleId;
        public long readyUtcTicks;  // Cuándo termina de construirse (sigue con el juego cerrado)
    }
}
