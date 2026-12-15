using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Lista de todos los edificios y decoraciones del juego. Es el lugar para balancear precios e ingresos.
    /// Los dibujos son los de Valdoria (estilo-visual/listado-construcciones.md): cada edificio tiene
    /// dibujos en los niveles 1, 4, 7 y 10, y la decoración tiene modelos que se desbloquean por nivel.
    /// </summary>
    public static class BuildingCatalog
    {
        static ModelOption M(string id, string name, int level = 1) => new ModelOption { Id = id, Name = name, UnlockLevel = level };

        /// <summary>Modelos de decoración: uno por cada nivel del jugador en que se desbloquea.</summary>
        static ModelOption[] Levels(params int[] levels)
        {
            var list = new ModelOption[levels.Length];
            for (int i = 0; i < levels.Length; i++)
                list[i] = M("n" + levels[i], $"Modelo {i + 1} (nivel {levels[i]})", levels[i]);
            return list;
        }

        static BuildingDefinition Deco(string id, string name, string art, int size, int depth, long cost, int happiness, int radius, params int[] levels)
        {
            return new BuildingDefinition
            {
                Id = id, DisplayName = name, Art = art, Description = "Decoración: suma felicidad al barrio.",
                Category = BuildingCategory.Decoration, Shape = PlaceholderShape.House, Color = Color.white,
                Size = size, Depth = depth, UnlockLevel = levels[0], BuildCost = cost, BuildXp = 5,
                MaxLevel = 1, IncomePerCycle = 0, CycleSeconds = 0,
                Happiness = happiness, HappinessRadius = radius, Models = Levels(levels),
            };
        }

        /// <summary>Defensa del Banco Central: va solo dentro de la fortaleza y suma poder de defensa.</summary>
        static BuildingDefinition Def(string id, string name, string art, long cost, int power, int unlock)
        {
            return new BuildingDefinition
            {
                Id = id, DisplayName = name, Art = art, Description = "Defensa del Banco Central: va dentro de la fortaleza.",
                Category = BuildingCategory.Decoration, Shape = PlaceholderShape.Tower, Color = Color.white,
                Size = 2, UnlockLevel = unlock, BuildCost = cost, BuildXp = 20, MaxLevel = 1,
                Defense = power, Models = Levels(unlock),
            };
        }

        static readonly List<BuildingDefinition> all = new List<BuildingDefinition>
        {
            // ---------- Viviendas ----------
            new BuildingDefinition {
                Id = "casa", DisplayName = "Casa", Art = "casa", Description = "Una casa familiar. Barata y rápida.",
                Category = BuildingCategory.House, Shape = PlaceholderShape.House,
                Color = new Color(0.95f, 0.85f, 0.65f), Size = 2, UnlockLevel = 1,
                BuildCost = 50, IncomePerCycle = 5, CycleSeconds = 15, BuildXp = 10,
                Models = new[] { M("cabana", "Cabaña"), M("iglu", "Iglú"), M("piedra", "Casa de piedra") },
            },
            new BuildingDefinition {
                Id = "departamentos", DisplayName = "Departamentos", Art = "depto", Description = "Muchos vecinos, buen ingreso.",
                Category = BuildingCategory.House, Shape = PlaceholderShape.Tower,
                Color = new Color(0.75f, 0.8f, 0.95f), Size = 2, UnlockLevel = 3,
                BuildCost = 400, IncomePerCycle = 30, CycleSeconds = 30, BuildXp = 40,
                Models = new[] { M("torre", "Torre"), M("escalonado", "Escalonado"), M("fortaleza", "Fortaleza") },
            },

            // ---------- Comercios ----------
            new BuildingDefinition {
                Id = "supermercado", DisplayName = "Supermercado", Art = "super", Description = "Grande y con mucha clientela.",
                Category = BuildingCategory.Shop, Shape = PlaceholderShape.Shop,
                Color = new Color(0.4f, 0.75f, 0.95f), Size = 3, UnlockLevel = 4,
                BuildCost = 900, IncomePerCycle = 90, CycleSeconds = 60, BuildXp = 80,
            },
            new BuildingDefinition {
                Id = "restaurante", DisplayName = "Restaurante", Art = "resto", Description = "Mejoralo por dentro para ganar más.",
                Category = BuildingCategory.Restaurant, Shape = PlaceholderShape.Shop,
                // PRUEBA: nivel 1 y precio 300 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 6, BuildCost = 3000.
                Color = new Color(0.95f, 0.7f, 0.3f), Size = 3, UnlockLevel = 1, MaxCount = 3,
                BuildCost = 300, IncomePerCycle = 300, CycleSeconds = 90, BuildXp = 200,
            },

            // ---------- Producción ----------
            new BuildingDefinition {
                Id = "taller", DisplayName = "Taller", Art = "taller", Description = "Produce hierro, tornillos y metal.",
                Category = BuildingCategory.Factory, Shape = PlaceholderShape.Factory,
                Color = new Color(0.7f, 0.6f, 0.5f), Size = 4, UnlockLevel = 2, // mismo tamaño que el garage (lo pidió Toto)
                BuildCost = 300, IncomePerCycle = 45, CycleSeconds = 60, BuildXp = 35,
            },
            new BuildingDefinition {
                Id = "fabrica", DisplayName = "Fábrica", Art = "fabrica", Description = "Produce más materiales y más rápido.",
                Category = BuildingCategory.Factory, Shape = PlaceholderShape.Factory,
                Color = new Color(0.55f, 0.55f, 0.6f), Size = 4, UnlockLevel = 4,
                BuildCost = 2000, IncomePerCycle = 250, CycleSeconds = 120, BuildXp = 150,
            },

            // ---------- Especiales ----------
            new BuildingDefinition {
                Id = "garage", DisplayName = "Garage", Art = "garage", Description = "Comprá y mejorá autos, corré carreras y construí el micro y el avión.",
                Category = BuildingCategory.Garage, Shape = PlaceholderShape.Factory,
                // PRUEBA: nivel 1 y precio 500 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 8, BuildCost = 5000.
                Color = new Color(0.3f, 0.3f, 0.35f), Size = 4, UnlockLevel = 1, MaxCount = 1, // mismo tamaño que el taller
                BuildCost = 500, IncomePerCycle = 400, CycleSeconds = 120, BuildXp = 300,
            },
            new BuildingDefinition {
                Id = "armeria", DisplayName = "Armería", Art = "armeria", Description = "Entrená tu ejército para defender y atacar.",
                Category = BuildingCategory.Armory, Shape = PlaceholderShape.Factory,
                // PRUEBA: nivel 1 y precio 400 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 10, BuildCost = 8000.
                Color = new Color(0.5f, 0.25f, 0.25f), Size = 4, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 400, IncomePerCycle = 0, CycleSeconds = 60, BuildXp = 400,
            },
            new BuildingDefinition {
                Id = "banco_central", DisplayName = "Banco Central", Art = "banco",
                Description = "Tu tesoro. Guarda mucho, pero hay que defenderlo. Va en su zona aparte.",
                Category = BuildingCategory.CentralBank, Shape = PlaceholderShape.Tower,
                // PRUEBA: nivel 1 y precio 400 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 10, BuildCost = 10000.
                Color = new Color(0.9f, 0.8f, 0.3f), Size = 4, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 400, IncomePerCycle = 200, CycleSeconds = 60, StorageCycles = 30, BuildXp = 500,
            },
            new BuildingDefinition {
                Id = "espionaje", DisplayName = "Centro de espionaje", Art = "espionaje",
                Description = "Prepara espías para conseguir ítems y skins de otros países (por ahora junta monedas).",
                Category = BuildingCategory.Espionage, Shape = PlaceholderShape.Tower,
                // PRUEBA: nivel 1 y precio 600. El nivel final todavía está a definir.
                Color = new Color(0.35f, 0.35f, 0.45f), Size = 3, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 600, IncomePerCycle = 120, CycleSeconds = 90, BuildXp = 300,
            },

            // ---------- Decoración (no sube de nivel; cada modelo se desbloquea con tu nivel) ----------
            //   id, nombre, dibujo, ancho, fondo (0 = cuadrado), precio base, felicidad %, radio, niveles de los modelos
            Deco("pino",      "Pino alpino",           "pino",      1, 0,  30, 3, 3, 1, 3, 6, 10),
            Deco("frondoso",  "Árbol frondoso",        "frondoso",  1, 0,  30, 3, 3, 1, 3, 6, 10),
            Deco("naranjo",   "Árbol naranja",         "naranjo",   1, 0,  40, 3, 3, 1, 4, 7, 10),
            Deco("cantero",   "Cantero con flores",    "cantero",   1, 0,  20, 2, 2, 1, 3, 5, 8),
            Deco("sendero",   "Sendero",               "sendero",   1, 0,  10, 1, 2, 1, 3, 5, 8),
            Deco("farol",     "Farol",                 "farol",     1, 0,  25, 2, 3, 1, 3, 6, 9),
            Deco("bandera",   "Mástil con bandera",    "bandera",   1, 0,  40, 3, 4, 1, 4, 7, 10),
            Deco("parada",    "Parada de colectivo",   "parada",    1, 0,  50, 3, 3, 1, 3, 6, 10),
            Deco("parrilla",  "Parrilla / quincho",    "parrilla",  1, 0,  50, 3, 3, 1, 3, 6, 9),
            Deco("plaza",     "Plaza",                 "plaza",     2, 0, 150, 8, 6, 1, 3, 6, 10),
            Deco("futbol",    "Cancha de fútbol",      "futbol",    3, 2, 300, 10, 7, 1, 4, 7, 10),
            Deco("diarios",   "Puesto de diarios",     "diarios",   1, 0,  50, 3, 3, 2, 4, 7, 10),
            Deco("estatua",   "Estatua",               "estatua",   1, 0,  80, 4, 4, 2, 5, 8, 10),
            Deco("fuente",    "Fuente de invierno",    "fuente",    1, 0, 100, 5, 4, 2, 4, 7, 10),
            Deco("estanque",  "Estanque con patos",    "estanque",  2, 0, 150, 6, 5, 2, 4, 7, 10),
            Deco("basquet",   "Cancha de básquet",     "basquet",   2, 0, 200, 7, 5, 2, 4, 6, 9),
            Deco("parque",    "Parque de diversiones", "parque",    2, 0, 250, 8, 6, 2, 5, 8, 10),
            Deco("carrusel",  "Carrusel",              "carrusel",  2, 0, 200, 7, 5, 3, 5, 8, 10),

            // ---------- Defensas del Banco Central (dibujos de Gemini de Toto) ----------
            //   id, nombre, dibujo, precio, poder de defensa, nivel
            Def("def_barricada", "Barricada con púas",   "barricada",      150, 15, 1),
            Def("def_muralla",   "Muralla de piedra",    "muralla",        250, 25, 1),
            Def("def_guardia",   "Puesto de guardia",    "guardia",        300, 30, 1),
            Def("def_vigia",     "Torre de vigilancia",  "torre-vigia",    400, 40, 1),
            Def("def_porton",    "Portón de hierro",     "porton",         500, 45, 1),
            Def("def_arqueros",  "Torre de arqueros",    "torre-arqueros", 700, 60, 1),
            Def("def_ballesta",  "Ballesta gigante",     "ballesta",       900, 75, 1),
            Def("def_canon",     "Torre con cañón",      "torre-canon",   1200, 95, 1),
        };

        static Dictionary<string, BuildingDefinition> byId;

        public static IReadOnlyList<BuildingDefinition> All => all;

        /// <summary>Tope de felicidad que puede sumar un edificio (en %).</summary>
        public const int MaxHappiness = 50;

        public static BuildingDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, BuildingDefinition>();
                foreach (var d in all) byId[d.Id] = d;
            }
            byId.TryGetValue(id ?? "", out var def);
            if (def == null) Debug.LogWarning($"Edificio desconocido: {id}");
            return def;
        }
    }
}
