using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Un edificio construido en la ciudad. Genera monedas con el tiempo y se puede mejorar.
    /// </summary>
    public class Building : MonoBehaviour
    {
        public BuildingDefinition Definition { get; private set; }
        public int GridX { get; private set; }
        public int GridY { get; private set; }
        public int Level { get; private set; } = 1;
        public double Stored { get; private set; }
        /// <summary>Etapa 5: pintura (skin) puesta. Vacío = la de siempre. Solo cambia cómo se ve.</summary>
        public string SkinId { get; set; } = "";
        /// <summary>Etapa 5: adorno puesto arriba del edificio. Vacío = ninguno.</summary>
        public string DecorId { get; set; } = "";

        /// <summary>Interior opcional (restaurante, garage). Null si el edificio no tiene.</summary>
        public IBuildingInterior Interior => GetComponent<IBuildingInterior>();

        /// <summary>Se dispara cuando cambia el nivel o lo acumulado de forma visible.</summary>
        public event Action<Building> Changed;

        Transform body;
        GameObject coinIcon;
        GameObject selectionMarker;
        float cellSize;
        float bobTime;

        public void Init(BuildingDefinition def, int x, int y, float cellSize, int level = 1, double stored = 0)
        {
            Definition = def;
            GridX = x;
            GridY = y;
            this.cellSize = cellSize;
            Level = Mathf.Clamp(level, 1, def.MaxLevel);
            Stored = Math.Max(0, stored);
            name = $"{def.DisplayName} ({x},{y})";

            float footprint = def.Size * cellSize;

            // Colisionador para poder tocar el edificio
            var box = gameObject.AddComponent<BoxCollider>();
            float tall = Mathf.Max(0.6f, BuildingVisuals.RoofHeight(def)) * footprint;
            box.size = new Vector3(footprint * 0.95f, tall, footprint * 0.95f);
            box.center = new Vector3(0, tall * 0.5f, 0);

            body = BuildingVisuals.Create(def, transform);
            ApplyLevelVisual();

            // Moneda flotante que avisa que hay para recolectar
            coinIcon = BuildingVisuals.Part(PrimitiveType.Cylinder, transform, Vector3.zero,
                new Vector3(0.45f, 0.05f, 0.45f) * cellSize, new Color(1f, 0.82f, 0.1f), new Vector3(90, 0, 0));
            coinIcon.name = "IconoMoneda";
            coinIcon.SetActive(false);

            // Marco que se ve cuando el edificio está seleccionado
            selectionMarker = BuildingVisuals.Part(PrimitiveType.Cube, transform, new Vector3(0, 0.02f, 0),
                new Vector3(footprint, 0.04f, footprint), new Color(1f, 0.9f, 0.2f));
            selectionMarker.name = "Seleccion";
            selectionMarker.SetActive(false);
        }

        // ---------------- Ingresos ----------------

        public long IncomePerCycle => IncomeAtLevel(Level);

        /// <summary>Ingreso por ciclo en un nivel, con las mejoras de adentro y el bonus de la provincia (Etapa 6).</summary>
        public long IncomeAtLevel(int level)
        {
            float mult = Interior != null ? Interior.IncomeMultiplier : 1f;
            return (long)Mathf.Round(Definition.IncomeAtLevel(level) * mult * RegionMultiplier);
        }

        /// <summary>Etapa 6: bonus de ingreso de la provincia o país donde está la ciudad (1 = sin bonus).</summary>
        public float RegionMultiplier
        {
            get
            {
                var world = GameManager.Instance != null ? GameManager.Instance.World : null;
                return world != null ? world.IncomeMultiplier(Definition.Category) : 1f;
            }
        }

        public long Storage => IncomePerCycle * Definition.StorageCycles;
        public bool IsFull => Stored >= Storage;
        public long CollectableAmount => (long)Math.Floor(Stored);
        public bool HasCoinsReady => IncomePerCycle > 0 && Stored >= IncomePerCycle;

        /// <summary>Monedas por minuto (para mostrar en el panel).</summary>
        public float IncomePerMinute => Definition.CycleSeconds > 0 ? IncomePerCycle * 60f / Definition.CycleSeconds : 0;

        /// <summary>Avanza el tiempo: acumula monedas hasta llenar el depósito.</summary>
        public void Tick(double seconds)
        {
            if (seconds <= 0 || Definition.CycleSeconds <= 0 || IncomePerCycle <= 0) return;
            bool wasReady = HasCoinsReady;
            Stored = Math.Min(Storage, Stored + IncomePerCycle * seconds / Definition.CycleSeconds);
            if (wasReady != HasCoinsReady) Changed?.Invoke(this);
        }

        /// <summary>Retira las monedas enteras acumuladas y las devuelve.</summary>
        public long Collect()
        {
            long amount = CollectableAmount;
            Stored -= amount;
            Changed?.Invoke(this);
            return amount;
        }

        /// <summary>Quita una parte de lo acumulado (cuando roban el banco). Devuelve cuánto se llevaron.</summary>
        public long Steal(float share)
        {
            long amount = (long)Math.Floor(Stored * Mathf.Clamp01(share));
            Stored -= amount;
            Changed?.Invoke(this);
            return amount;
        }

        // ---------------- Mejoras ----------------

        public bool IsMaxLevel => Level >= Definition.MaxLevel;
        public long NextUpgradeCost => Definition.UpgradeCost(Level);

        /// <summary>Sube un nivel (el pago lo hace quien llama, ver CityManager.TryUpgrade).</summary>
        public void LevelUp()
        {
            if (IsMaxLevel) return;
            Level++;
            ApplyLevelVisual();
            Changed?.Invoke(this);
        }

        /// <summary>Vuelve a armar el modelo con la pintura y el adorno elegidos (Etapa 5).</summary>
        public void RefreshLook()
        {
            if (body != null) Destroy(body.gameObject);
            var paint = CosmeticsCatalog.GetSkin(SkinId);
            body = BuildingVisuals.Create(Definition, transform, paint != null ? paint.Color : (Color?)null);
            var decor = CosmeticsCatalog.GetSkin(DecorId);
            if (decor != null) BuildingVisuals.AddDecor(Definition, body, decor);
            ApplyLevelVisual();
        }

        void ApplyLevelVisual()
        {
            float footprint = Definition.Size * cellSize;
            float height = footprint * (1f + 0.08f * (Level - 1));
            body.localScale = new Vector3(footprint, height, footprint);
        }

        public void SetSelected(bool selected)
        {
            if (selectionMarker != null) selectionMarker.SetActive(selected);
        }

        void Update()
        {
            if (coinIcon == null) return;
            bool show = HasCoinsReady;
            if (coinIcon.activeSelf != show) coinIcon.SetActive(show);
            if (!show) return;

            bobTime += Time.deltaTime;
            float top = Definition.Size * cellSize * BuildingVisuals.RoofHeight(Definition) * (1f + 0.08f * (Level - 1)) + 0.7f;
            coinIcon.transform.localPosition = new Vector3(0, top + Mathf.Sin(bobTime * 3f) * 0.15f, 0);
            coinIcon.transform.localRotation = Quaternion.Euler(0, bobTime * 120f, 0) * Quaternion.Euler(90, 0, 0);
            BuildingVisuals.SetColor(coinIcon, IsFull ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.82f, 0.1f));
        }

        public BuildingSave ToSave()
        {
            return new BuildingSave
            {
                defId = Definition.Id,
                x = GridX,
                y = GridY,
                level = Level,
                stored = Stored,
                skinId = SkinId,
                decorId = DecorId,
                interiorJson = Interior != null ? Interior.SaveState() : "",
            };
        }
    }
}
