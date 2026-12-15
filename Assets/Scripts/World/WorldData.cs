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

    /// <summary>Un país: define el estilo de los edificios (cada país tiene sus propios dibujos).</summary>
    public class CountryDefinition
    {
        public string Id;
        public string DisplayName;
        public string Style;
        public string ArtFolder;   // Carpeta en Resources con sus dibujos (misma forma que Resources/Gemini)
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

        /// <summary>
        /// Los 4 países del plan (estilo-visual/listado-construcciones.md). El país define el estilo de los edificios
        /// (sus dibujos van en Resources/{ArtFolder}); la provincia cambia el paisaje y el bonus.
        /// Si a un país le falta un dibujo, se usa el de Valdoria (Resources/Gemini).
        /// </summary>
        public static readonly List<CountryDefinition> Countries = new List<CountryDefinition>
        {
            new CountryDefinition { Id = HomeCountryId, DisplayName = "Valdoria", ArtFolder = ValdoriaArt,
                Style = "Rústico, madera en todos los edificios. Nieve." },
            new CountryDefinition { Id = "novaverde", DisplayName = "Nova Verde", ArtFolder = "Paises/NovaVerde",
                Style = "Ventanales grandes y ladrillos de colores. Bosque." },
            new CountryDefinition { Id = "ferrania", DisplayName = "Ferrania", ArtFolder = "Paises/Ferrania",
                Style = "Moderno y urbano. Ciudad." },
            new CountryDefinition { Id = "solmara", DisplayName = "Solmara", ArtFolder = "Paises/Solmara",
                Style = "Casas de playa: paja, madera y cuarzo. Playa." },
        };

        /// <summary>Carpeta de los dibujos de Valdoria (los de respaldo de todos los países).</summary>
        public const string ValdoriaArt = "Gemini";

        static RegionDefinition R(string id, string name, string countryId, string desc, int unlock, BuildingCategory? bonus, float pct,
            Color ground, Color outer, Color leaves, Color trunk, Color sky)
        {
            var c = GetCountry(countryId);
            return new RegionDefinition
            {
                Id = id, DisplayName = name, CountryId = countryId, CountryName = c != null ? c.DisplayName : countryId,
                Description = desc, UnlockLevel = unlock, BonusCategory = bonus, IncomeBonus = pct,
                GroundA = ground, GroundB = new Color(ground.r * 0.94f, ground.g * 0.94f, ground.b * 0.94f), Outer = outer, Leaves = leaves, Trunk = trunk, Sky = sky,
            };
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        // 4 países con 3 provincias cada uno. Los Id se guardan en la partida: no cambiarlos.
        // PRUEBA: todos desde el nivel 1. Los niveles finales van anotados al lado.
        public static readonly List<RegionDefinition> Regions = new List<RegionDefinition>
        {
            // ---------- Valdoria (tu país): nieve ----------
            // "llanura" es la provincia de origen de siempre (se llamaba Llanura Serena; en el plan nuevo es Nevalia)
            R(HomeRegionId, "Nevalia", HomeCountryId, "Tu provincia de origen. Pueblo nevado y tranquilo.", 1,
                BuildingCategory.House, 0.10f, C(0.93f, 0.95f, 0.98f), C(0.8f, 0.85f, 0.92f), C(0.12f, 0.35f, 0.25f), C(0.35f, 0.25f, 0.18f), C(0.75f, 0.82f, 0.9f)),
            R("lagos", "Lagos Claros", HomeCountryId, "Lagos congelados y pesca: los restaurantes se llenan.", 1, // Final: nivel 12
                BuildingCategory.Restaurant, 0.25f, C(0.88f, 0.93f, 0.97f), C(0.55f, 0.75f, 0.9f), C(0.15f, 0.4f, 0.3f), C(0.35f, 0.25f, 0.18f), C(0.68f, 0.84f, 0.96f)),
            R("sierras", "Sierras del Viento", HomeCountryId, "Montañas con minas: las fábricas producen más.", 1, // Final: nivel 14
                BuildingCategory.Factory, 0.25f, C(0.82f, 0.85f, 0.88f), C(0.5f, 0.47f, 0.42f), C(0.15f, 0.38f, 0.2f), C(0.4f, 0.28f, 0.18f), C(0.6f, 0.72f, 0.85f)),

            // ---------- Nova Verde: bosque ----------
            R("bosque", "Bosque Alto", "novaverde", "Bosque de árboles gigantes: las casas ganan más.", 1, // Final: nivel 18
                BuildingCategory.House, 0.30f, C(0.36f, 0.6f, 0.3f), C(0.2f, 0.42f, 0.2f), C(0.15f, 0.45f, 0.18f), C(0.4f, 0.27f, 0.16f), C(0.6f, 0.82f, 0.95f)),
            R("valle", "Valle Solar", "novaverde", "Valle con sol todo el año: los locales venden más.", 1, // Final: nivel 19
                BuildingCategory.Shop, 0.30f, C(0.52f, 0.72f, 0.34f), C(0.4f, 0.6f, 0.28f), C(0.3f, 0.58f, 0.22f), C(0.45f, 0.3f, 0.18f), C(0.62f, 0.85f, 1f)),
            R("llanura-verde", "Llanura Serena", "novaverde", "Campo verde y tranquilo: todos los edificios ganan un poco más.", 1, // Final: nivel 20
                null, 0.12f, C(0.45f, 0.72f, 0.38f), C(0.3f, 0.5f, 0.28f), C(0.2f, 0.5f, 0.22f), C(0.45f, 0.3f, 0.18f), C(0.55f, 0.78f, 0.95f)),

            // ---------- Ferrania: ciudad ----------
            R("puerto", "Puerto Hierro", "ferrania", "Puerto industrial: las fábricas producen mucho más.", 1, // Final: nivel 24
                BuildingCategory.Factory, 0.40f, C(0.6f, 0.62f, 0.64f), C(0.3f, 0.45f, 0.6f), C(0.25f, 0.5f, 0.3f), C(0.4f, 0.3f, 0.2f), C(0.65f, 0.75f, 0.85f)),
            R("colinas", "Colinas Rojas", "ferrania", "Barrios en las colinas: los departamentos y casas ganan más.", 1, // Final: nivel 25
                BuildingCategory.House, 0.35f, C(0.72f, 0.5f, 0.38f), C(0.55f, 0.35f, 0.25f), C(0.3f, 0.5f, 0.25f), C(0.45f, 0.3f, 0.2f), C(0.95f, 0.8f, 0.65f)),
            R("bahia", "Bahía Cristal", "ferrania", "Centro lleno de gente: los locales venden mucho más.", 1, // Final: nivel 26
                BuildingCategory.Shop, 0.40f, C(0.68f, 0.72f, 0.75f), C(0.25f, 0.55f, 0.8f), C(0.25f, 0.55f, 0.3f), C(0.4f, 0.3f, 0.2f), C(0.55f, 0.8f, 1f)),

            // ---------- Solmara: playa ----------
            R("costa", "Costa Dorada", "solmara", "Playas y turistas: los locales venden más.", 1, // Final: nivel 30
                BuildingCategory.Shop, 0.45f, C(0.9f, 0.82f, 0.58f), C(0.3f, 0.6f, 0.85f), C(0.3f, 0.65f, 0.3f), C(0.6f, 0.45f, 0.25f), C(0.5f, 0.82f, 1f)),
            R("arenal", "Arenal del Sol", "solmara", "Desierto rico en petróleo: todos los edificios ganan más.", 1, // Final: nivel 31
                null, 0.20f, C(0.88f, 0.7f, 0.42f), C(0.8f, 0.6f, 0.35f), C(0.35f, 0.55f, 0.25f), C(0.55f, 0.4f, 0.2f), C(0.95f, 0.85f, 0.6f)),
            R("oasis", "Oasis Ámbar", "solmara", "Oasis con palmeras: los restaurantes se llenan.", 1, // Final: nivel 32
                BuildingCategory.Restaurant, 0.50f, C(0.86f, 0.74f, 0.5f), C(0.3f, 0.65f, 0.6f), C(0.25f, 0.6f, 0.3f), C(0.55f, 0.4f, 0.2f), C(0.9f, 0.85f, 0.65f)),
        };

        /// <summary>Provincias que cambiaron de Id con el plan de 4 países (partidas viejas).</summary>
        public static string MigrateRegionId(string id) => id == "nevalia" ? "lagos" : id;

        public static CountryDefinition GetCountry(string id) => Countries.Find(c => c.Id == id);
        public static CountryDefinition CountryOf(RegionDefinition r) => r != null ? GetCountry(r.CountryId) : null;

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
