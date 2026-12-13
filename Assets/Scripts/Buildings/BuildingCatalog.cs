using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Lista de todos los edificios del juego. Es el lugar para balancear precios e ingresos.
    /// Más adelante esto puede pasar a ScriptableObjects o a un archivo descargado del servidor.
    /// </summary>
    public static class BuildingCatalog
    {
        static readonly List<BuildingDefinition> all = new List<BuildingDefinition>
        {
            // ---------- Casas ----------
            new BuildingDefinition {
                Id = "casa", DisplayName = "Casa", Description = "Una casa familiar. Barata y rápida.",
                Category = BuildingCategory.House, Shape = PlaceholderShape.House,
                Color = new Color(0.95f, 0.85f, 0.65f), Size = 1, UnlockLevel = 1,
                BuildCost = 50, IncomePerCycle = 5, CycleSeconds = 15, BuildXp = 10,
            },
            new BuildingDefinition {
                Id = "departamentos", DisplayName = "Departamentos", Description = "Muchos vecinos, buen ingreso.",
                Category = BuildingCategory.House, Shape = PlaceholderShape.Tower,
                Color = new Color(0.75f, 0.8f, 0.95f), Size = 1, UnlockLevel = 3,
                BuildCost = 400, IncomePerCycle = 30, CycleSeconds = 30, BuildXp = 40,
            },

            // ---------- Locales ----------
            new BuildingDefinition {
                Id = "kiosco", DisplayName = "Kiosco", Description = "Golosinas y bebidas.",
                Category = BuildingCategory.Shop, Shape = PlaceholderShape.Shop,
                Color = new Color(0.95f, 0.45f, 0.4f), Size = 1, UnlockLevel = 1,
                BuildCost = 120, IncomePerCycle = 15, CycleSeconds = 30, BuildXp = 20,
            },
            new BuildingDefinition {
                Id = "supermercado", DisplayName = "Supermercado", Description = "Grande y con mucha clientela.",
                Category = BuildingCategory.Shop, Shape = PlaceholderShape.Shop,
                Color = new Color(0.4f, 0.75f, 0.95f), Size = 2, UnlockLevel = 4,
                BuildCost = 900, IncomePerCycle = 90, CycleSeconds = 60, BuildXp = 80,
            },

            // ---------- Fábricas ----------
            new BuildingDefinition {
                Id = "taller", DisplayName = "Taller", Description = "Pequeña producción artesanal.",
                Category = BuildingCategory.Factory, Shape = PlaceholderShape.Factory,
                Color = new Color(0.7f, 0.6f, 0.5f), Size = 1, UnlockLevel = 2,
                BuildCost = 300, IncomePerCycle = 45, CycleSeconds = 60, BuildXp = 35,
            },
            new BuildingDefinition {
                Id = "fabrica", DisplayName = "Fábrica", Description = "Producción en serie. Ingreso alto.",
                Category = BuildingCategory.Factory, Shape = PlaceholderShape.Factory,
                Color = new Color(0.55f, 0.55f, 0.6f), Size = 2, UnlockLevel = 5,
                BuildCost = 2000, IncomePerCycle = 250, CycleSeconds = 120, BuildXp = 150,
            },

            // ---------- Locales con interior (Etapa 2) ----------
            new BuildingDefinition {
                Id = "restaurante", DisplayName = "Restaurante", Description = "Mejoralo por dentro para ganar más.",
                Category = BuildingCategory.Restaurant, Shape = PlaceholderShape.Shop,
                // PRUEBA: nivel 1 y precio 300 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 6, BuildCost = 3000.
                Color = new Color(0.95f, 0.7f, 0.3f), Size = 2, UnlockLevel = 1, MaxCount = 3,
                BuildCost = 300, IncomePerCycle = 300, CycleSeconds = 90, BuildXp = 200,
            },
            // ---------- Garage y carreras (Etapa 3) ----------
            new BuildingDefinition {
                Id = "garage", DisplayName = "Garage", Description = "Comprá y mejorá autos, corré carreras y construí el micro y el avión.",
                Category = BuildingCategory.Garage, Shape = PlaceholderShape.Factory,
                // PRUEBA: nivel 1 y precio 500 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 8, BuildCost = 5000.
                Color = new Color(0.3f, 0.3f, 0.35f), Size = 2, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 500, IncomePerCycle = 400, CycleSeconds = 120, BuildXp = 300,
            },
            // ---------- Banco central, ejército y armería (Etapa 4) ----------
            new BuildingDefinition {
                Id = "banco_central", DisplayName = "Banco Central", Description = "Tu tesoro. Guarda mucho, pero hay que defenderlo.",
                Category = BuildingCategory.CentralBank, Shape = PlaceholderShape.Tower,
                // PRUEBA: nivel 1 y precio 400 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 10, BuildCost = 10000.
                Color = new Color(0.9f, 0.8f, 0.3f), Size = 2, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 400, IncomePerCycle = 200, CycleSeconds = 60, StorageCycles = 30, BuildXp = 500,
            },
            new BuildingDefinition {
                Id = "armeria", DisplayName = "Armería", Description = "Entrená tu ejército para defender y atacar.",
                Category = BuildingCategory.Armory, Shape = PlaceholderShape.Factory,
                // PRUEBA: nivel 1 y precio 400 para poder probarlo desde el principio.
                // Valores pensados para el juego final: UnlockLevel = 10, BuildCost = 8000.
                Color = new Color(0.5f, 0.25f, 0.25f), Size = 2, UnlockLevel = 1, MaxCount = 1,
                BuildCost = 400, IncomePerCycle = 0, CycleSeconds = 60, BuildXp = 400,
            },
        };

        static Dictionary<string, BuildingDefinition> byId;

        public static IReadOnlyList<BuildingDefinition> All => all;

        public static BuildingDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, BuildingDefinition>();
                foreach (var d in all) byId[d.Id] = d;
            }
            byId.TryGetValue(id, out var def);
            if (def == null) Debug.LogWarning($"Edificio desconocido: {id}");
            return def;
        }
    }
}
