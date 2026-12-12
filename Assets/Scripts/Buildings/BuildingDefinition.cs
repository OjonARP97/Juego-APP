using UnityEngine;

namespace JuegoApp
{
    /// <summary>Categorías de edificios. Las marcadas como "etapa X" se activan más adelante.</summary>
    public enum BuildingCategory
    {
        House,       // Casas: baratas, ingreso bajo
        Shop,        // Locales: ingreso medio
        Factory,     // Fábricas: caras, ingreso alto
        Restaurant,  // Etapa 2: restaurante con mejoras internas
        Garage,      // Etapa 3: garage para crear autos (y luego micro y avión)
        CentralBank, // Etapa 4: banco central que se defiende con ejército
        Armory,      // Etapa 4: armería para preparar el ejército
        Decoration,  // Etapa 5: decoraciones y skins
    }

    /// <summary>Formas simples (placeholder) para dibujar cada edificio hasta tener modelos 3D reales.</summary>
    public enum PlaceholderShape
    {
        House,
        Shop,
        Factory,
        Tower,
    }

    /// <summary>
    /// Datos fijos de un tipo de edificio (no cambian durante la partida).
    /// Para agregar un edificio nuevo, sumá una entrada en BuildingCatalog.
    /// </summary>
    public class BuildingDefinition
    {
        public string Id;              // Identificador único (se guarda en la partida, no cambiarlo)
        public string DisplayName;     // Nombre que ve el jugador
        public string Description;
        public BuildingCategory Category;
        public PlaceholderShape Shape;
        public Color Color;
        public int Size = 1;           // Ocupa Size x Size casilleros
        public int UnlockLevel = 1;    // Nivel del jugador necesario
        public int MaxCount = 99;      // Cuántos se pueden construir
        public long BuildCost;         // Precio en monedas
        public long IncomePerCycle;    // Monedas por ciclo en nivel 1
        public float CycleSeconds;     // Duración de un ciclo de ingreso
        public int StorageCycles = 6;  // Cuántos ciclos acumula antes de llenarse
        public int MaxLevel = 10;
        public long BuildXp;           // XP al construir
        public bool ComingSoon;        // true = se muestra en el menú pero todavía no se puede construir
        public string ComingSoonText;

        /// <summary>Ingreso por ciclo para un nivel dado (cada nivel suma +60%).</summary>
        public long IncomeAtLevel(int level)
        {
            return (long)Mathf.Round(IncomePerCycle * (1f + 0.6f * (level - 1)));
        }

        /// <summary>Cuánto cuesta pasar del nivel actual al siguiente.</summary>
        public long UpgradeCost(int currentLevel)
        {
            return (long)Mathf.Round(BuildCost * 0.8f * Mathf.Pow(1.7f, currentLevel - 1));
        }

        /// <summary>Máximo de monedas que guarda el edificio antes de que haya que recolectar.</summary>
        public long StorageAtLevel(int level) => IncomeAtLevel(level) * StorageCycles;

        public long UpgradeXp(int currentLevel) => BuildXp / 2 + 5 * currentLevel;
    }
}
