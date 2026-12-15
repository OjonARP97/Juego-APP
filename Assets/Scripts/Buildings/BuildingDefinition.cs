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
        Decoration,  // Decoración de Valdoria: no sube de nivel, suma felicidad al barrio
        Espionage,   // Centro de espionaje (antes "Investigación")
    }

    /// <summary>
    /// Un modelo (dibujo) para elegir de un edificio o decoración. Por ejemplo la casa de Valdoria
    /// tiene cabaña, iglú y casa de piedra; la decoración tiene varios modelos que se desbloquean por nivel.
    /// </summary>
    public class ModelOption
    {
        public string Id;          // Parte del nombre del dibujo (se guarda en la partida, no cambiarlo)
        public string Name;        // Lo que ve el jugador
        public int UnlockLevel = 1; // Nivel del jugador necesario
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
        public int Size = 1;           // Ocupa Size x Size casilleros (o Size x Depth si Depth > 0)
        public int Depth;              // Solo para terrenos no cuadrados (la cancha de fútbol es 3x2)
        public string Art;             // Nombre base del dibujo en Resources/Valdoria (por ejemplo "casa")
        public ModelOption[] Models;   // Modelos para elegir (null = uno solo)
        public int Happiness;          // Decoración: % de monedas que suma a los edificios cerca
        public int HappinessRadius;    // Decoración: hasta cuántas casillas llega
        public int Defense;            // Defensas del banco: poder que suma (solo se ponen dentro de la fortaleza)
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

        public int SizeX => Size;
        public int SizeZ => Depth > 0 ? Depth : Size;
        public bool IsDecoration => Category == BuildingCategory.Decoration;
        public bool IsDefense => Defense > 0;
        public bool HasModels => Models != null && Models.Length > 0;
        public string DefaultModel => HasModels ? Models[0].Id : "";

        public ModelOption GetModel(string id)
        {
            if (!HasModels) return null;
            foreach (var m in Models) if (m.Id == id) return m;
            return Models[0];
        }

        public int ModelIndex(string id)
        {
            if (!HasModels) return 0;
            for (int i = 0; i < Models.Length; i++) if (Models[i].Id == id) return i;
            return 0;
        }

        /// <summary>Precio según el modelo (en la decoración, los modelos de más nivel cuestan más).</summary>
        public long CostFor(string model) => IsDecoration ? BuildCost * (1 + ModelIndex(model)) : BuildCost;

        /// <summary>Felicidad que suma una decoración (los modelos de más nivel suman un poco más).</summary>
        public int HappinessFor(string model) => IsDecoration ? Happiness + 2 * ModelIndex(model) : 0;

        /// <summary>
        /// Dibujo que corresponde a un modelo y nivel. Los edificios cambian de dibujo en los niveles 1, 4, 7 y 10.
        /// La decoración no sube de nivel: cada modelo es un dibujo.
        /// </summary>
        public string SpritePath(string model, int level)
        {
            if (string.IsNullOrEmpty(Art)) return null;
            if (IsDefense) return $"Gemini/Defensas/{Art}";
            if (IsDecoration) return $"Valdoria/Decoracion/{Art}-{(string.IsNullOrEmpty(model) ? DefaultModel : model)}";
            int tier = DrawingTier(level);
            string suffix = HasModels ? "-" + (GetModel(model)?.Id ?? DefaultModel) : "";
            return $"Valdoria/Edificios/{Art}-n{tier}{suffix}";
        }

        /// <summary>Nivel del dibujo que se usa: 1, 4, 7 o 10.</summary>
        public static int DrawingTier(int level) => level >= 10 ? 10 : level >= 7 ? 7 : level >= 4 ? 4 : 1;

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
