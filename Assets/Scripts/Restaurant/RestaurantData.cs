using System;
using System.Collections.Generic;

namespace JuegoApp
{
    /// <summary>Un plato que se puede cocinar en el restaurante.</summary>
    public class DishDefinition
    {
        public string Id;
        public string DisplayName;
        public float CookSeconds;   // Tiempo base de cocción
        public long Coins;          // Monedas base al servirlo
        public int MenuLevel;       // Nivel de "Menú" necesario para desbloquearlo
    }

    /// <summary>Las mejoras internas del restaurante.</summary>
    public enum RestaurantUpgrade
    {
        Kitchen,    // Cocina: más hornallas (más platos a la vez)
        Chef,       // Chef: cocina más rápido
        Tables,     // Mesas: más clientes, más ingreso pasivo
        Waiters,    // Mozos: propinas, más monedas por plato y por ciclo
        Decoration, // Decoración: atrae clientes, más ingreso
        Menu,       // Menú: desbloquea platos nuevos
    }

    public class RestaurantUpgradeDefinition
    {
        public RestaurantUpgrade Type;
        public string DisplayName;
        public string Description;
        public int MaxLevel;
        public long BaseCost;       // Costo para pasar de nivel 1 a 2
        public float CostGrowth;    // Cada nivel cuesta esto más
        public int UnlockBuildingLevel = 1; // Nivel del restaurante (en la ciudad) necesario

        public long CostAt(int currentLevel)
        {
            return (long)Math.Round(BaseCost * Math.Pow(CostGrowth, currentLevel - 1));
        }
    }

    /// <summary>
    /// Todos los números del restaurante. Es el lugar para balancear.
    /// </summary>
    public static class RestaurantCatalog
    {
        public static readonly List<DishDefinition> Dishes = new List<DishDefinition>
        {
            new DishDefinition { Id = "empanadas", DisplayName = "Empanadas", CookSeconds = 20,  Coins = 40,   MenuLevel = 1 },
            new DishDefinition { Id = "milanesa",  DisplayName = "Milanesa con papas", CookSeconds = 60, Coins = 150, MenuLevel = 2 },
            new DishDefinition { Id = "pizza",     DisplayName = "Pizza",     CookSeconds = 180, Coins = 500,  MenuLevel = 3 },
            new DishDefinition { Id = "asado",     DisplayName = "Asado",     CookSeconds = 600, Coins = 2000, MenuLevel = 4 },
            new DishDefinition { Id = "locro",     DisplayName = "Locro",     CookSeconds = 1800, Coins = 6500, MenuLevel = 5 },
        };

        public static readonly List<RestaurantUpgradeDefinition> Upgrades = new List<RestaurantUpgradeDefinition>
        {
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Kitchen, DisplayName = "Cocina",
                Description = "Más hornallas: cocinás más platos a la vez", MaxLevel = 5, BaseCost = 800, CostGrowth = 2.2f },
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Chef, DisplayName = "Chef",
                Description = "Cocina 10% más rápido por nivel", MaxLevel = 5, BaseCost = 1000, CostGrowth = 2.0f },
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Tables, DisplayName = "Mesas",
                Description = "Más clientes: +20% de ingreso del local por nivel", MaxLevel = 5, BaseCost = 600, CostGrowth = 2.0f },
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Waiters, DisplayName = "Mozos",
                Description = "Propinas: +10% por nivel en platos e ingreso", MaxLevel = 5, BaseCost = 900, CostGrowth = 2.0f },
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Decoration, DisplayName = "Decoración",
                Description = "Local más lindo: +10% por nivel en platos e ingreso", MaxLevel = 5, BaseCost = 1200, CostGrowth = 2.1f,
                UnlockBuildingLevel = 2 },
            new RestaurantUpgradeDefinition { Type = RestaurantUpgrade.Menu, DisplayName = "Menú",
                Description = "Desbloquea platos nuevos y más caros", MaxLevel = 5, BaseCost = 1500, CostGrowth = 2.5f },
        };

        public static RestaurantUpgradeDefinition GetUpgrade(RestaurantUpgrade type)
        {
            foreach (var u in Upgrades) if (u.Type == type) return u;
            return null;
        }
    }

    /// <summary>Lo que se guarda del interior del restaurante (va dentro de BuildingSave.interiorJson).</summary>
    [Serializable]
    public class RestaurantState
    {
        public int version = 1;
        public List<int> upgradeLevels = new List<int>();   // Un nivel por RestaurantUpgrade (empiezan en 1)
        public List<StoveState> stoves = new List<StoveState>();
        public long dishesServed;
    }

    [Serializable]
    public class StoveState
    {
        public string dishId = "";      // Vacío = hornalla libre
        public long startUtcTicks;      // Cuándo se empezó a cocinar (sigue cocinando con el juego cerrado)
    }
}
