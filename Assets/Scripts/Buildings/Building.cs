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
        /// <summary>Modelo elegido (por ejemplo cabaña, iglú o piedra; o el modelo de una decoración).</summary>
        public string Model { get; private set; } = "";
        /// <summary>Girado: el dibujo se muestra espejado (mirando para el otro lado).</summary>
        public bool Flipped { get; set; }
        /// <summary>Solo se pueden girar los que ocupan un cuadrado (si no, no coincidiría con su terreno).</summary>
        public bool CanRotate => Definition.SizeX == Definition.SizeZ;
        /// <summary>Felicidad del barrio: % extra de monedas por las decoraciones cerca (lo calcula CityManager).</summary>
        public int HappinessPercent { get; set; }

        /// <summary>Interior opcional (restaurante, garage). Null si el edificio no tiene.</summary>
        public IBuildingInterior Interior => GetComponent<IBuildingInterior>();

        /// <summary>Se dispara cuando cambia el nivel o lo acumulado de forma visible.</summary>
        public event Action<Building> Changed;

        Transform body;
        SpriteRenderer drawing;
        GameObject coinIcon;
        float cellSize;
        float bobTime;
        bool selected;
        float selectTime;
        Color baseTint = Color.white;

        public void Init(BuildingDefinition def, int x, int y, float cellSize, int level = 1, double stored = 0, string model = null)
        {
            Definition = def;
            GridX = x;
            GridY = y;
            this.cellSize = cellSize;
            Level = Mathf.Clamp(level, 1, def.MaxLevel);
            Stored = Math.Max(0, stored);
            Model = def.HasModels ? def.GetModel(model).Id : "";
            name = $"{def.DisplayName} ({x},{y})";

            BuildBody();

            // Moneda flotante que avisa que hay para recolectar
            coinIcon = BuildingVisuals.Part(PrimitiveType.Cylinder, transform, Vector3.zero,
                new Vector3(0.45f, 0.05f, 0.45f) * cellSize, new Color(1f, 0.82f, 0.1f), new Vector3(90, 0, 0));
            coinIcon.name = "IconoMoneda";
            coinIcon.SetActive(false);
        }

        /// <summary>Arma el dibujo según el nivel, el modelo, la pintura y el adorno.</summary>
        void BuildBody()
        {
            if (body != null) { body.name = "CuerpoViejo"; body.gameObject.SetActive(false); Destroy(body.gameObject); }
            var old = GetComponent<BoxCollider>();
            if (old != null) Destroy(old);

            body = BuildingVisuals.CreateDrawing(Definition, Model, Level, transform, cellSize, out drawing);
            var paint = CosmeticsCatalog.GetSkin(SkinId);
            baseTint = paint != null ? Color.Lerp(Color.white, paint.Color, 0.35f) : Color.white;
            if (drawing != null)
            {
                drawing.color = baseTint;
                drawing.flipX = Flipped;
                // Colisionador del tamaño del dibujo, para poder tocarlo
                var box = drawing.gameObject.AddComponent<BoxCollider>();
                var b = drawing.sprite.bounds;
                box.center = b.center;
                box.size = new Vector3(b.size.x * 0.8f, b.size.y * 0.9f, 0.05f);
            }
            else
            {
                // Sin dibujo: formas simples de antes, con su pintura
                if (paint != null) BuildingVisuals.TintAll(body.gameObject, paint.Color);
                float footprint = Definition.Size * cellSize;
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(footprint * 0.95f, footprint * 1.2f, footprint * 0.95f);
                box.center = new Vector3(0, footprint * 0.6f, 0);
            }
            var decor = CosmeticsCatalog.GetSkin(DecorId);
            if (decor != null) BuildingVisuals.AddDecor(Definition, body, decor, cellSize);
        }

        // ---------------- Ingresos ----------------

        public long IncomePerCycle => IncomeAtLevel(Level);

        /// <summary>Ingreso por ciclo en un nivel, con las mejoras de adentro y el bonus de la provincia (Etapa 6).</summary>
        public long IncomeAtLevel(int level)
        {
            float mult = Interior != null ? Interior.IncomeMultiplier : 1f;
            float plain = Definition.IncomeAtLevel(level) * mult * RegionMultiplier;
            long baseIncome = (long)Mathf.Round(plain);
            if (HappinessPercent <= 0 || baseIncome <= 0) return baseIncome;
            // Con felicidad siempre suma algo, aunque el edificio gane poco (+8% de 5 sigue siendo +1)
            long happy = (long)Mathf.Round(plain * (1f + HappinessPercent / 100f));
            return Math.Max(happy, baseIncome + 1);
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
            int oldTier = BuildingDefinition.DrawingTier(Level);
            Level++;
            BuildBody(); // en los niveles 4, 7 y 10 cambia el dibujo; en los del medio se suman accesorios
            if (BuildingDefinition.DrawingTier(Level) != oldTier) bobTime = 0;
            Changed?.Invoke(this);
        }

        /// <summary>Vuelve a armar el dibujo con la pintura y el adorno elegidos (Etapa 5).</summary>
        public void RefreshLook() => BuildBody();

        /// <summary>Cambia la casilla donde está (al mudarlo).</summary>
        public void SetGridPosition(int x, int y) { GridX = x; GridY = y; }

        /// <summary>Gira el edificio (muestra el dibujo espejado).</summary>
        public void Rotate()
        {
            if (!CanRotate) return;
            Flipped = !Flipped;
            if (drawing != null) drawing.flipX = Flipped;
        }

        public void SetSelected(bool selected)
        {
            this.selected = selected;
            selectTime = 0;
            if (!selected && drawing != null) drawing.color = baseTint;
        }

        /// <summary>Alto del dibujo (para poner la moneda arriba).</summary>
        float TopHeight => drawing != null ? IsoView.WorldHeight(drawing) : Definition.Size * cellSize * 1.3f;

        void Update()
        {
            // Seleccionado: el dibujo titila suave en amarillo
            if (selected && drawing != null)
            {
                selectTime += Time.deltaTime;
                float k = 0.5f + 0.5f * Mathf.Sin(selectTime * 5f);
                drawing.color = Color.Lerp(baseTint, new Color(1f, 0.95f, 0.55f), 0.25f + 0.35f * k);
            }

            if (coinIcon == null) return;
            bool show = HasCoinsReady;
            if (coinIcon.activeSelf != show) coinIcon.SetActive(show);
            if (!show) return;

            bobTime += Time.deltaTime;
            Vector3 basePos = drawing != null ? drawing.transform.localPosition : Vector3.zero;
            float top = TopHeight + 0.4f * cellSize + Mathf.Sin(bobTime * 3f) * 0.15f;
            coinIcon.transform.localPosition = basePos + IsoView.SpriteUp * top;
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
                model = Model,
                interiorJson = Interior != null ? Interior.SaveState() : "",
                flipped = Flipped,
            };
        }
    }
}
