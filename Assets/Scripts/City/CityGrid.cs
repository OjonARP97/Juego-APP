using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Qué hay en una casilla además de los edificios: calles y cercos (los pone el jugador, gratis).</summary>
    public enum StreetKind : byte { None = 0, Road = 1, Fence = 2 }

    /// <summary>
    /// La grilla de la ciudad: el terreno nevado de Valdoria (128 x 128), qué casillero está ocupado,
    /// las calles y los cercos. La casilla (0,0) es la punta de abajo (la más cercana a la cámara).
    /// El terreno se pinta según el nivel del jugador: lo abierto en blanco nieve, lo que se abre más
    /// adelante en celeste grisáceo, el borde de paisaje fijo y la zona aparte del Banco Central.
    /// </summary>
    public class CityGrid : MonoBehaviour
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize { get; private set; }

        Building[,] cells;
        StreetKind[,] streets;
        int playerLevel = 1;

        Texture2D groundTex;
        Landscape landscape;
        StreetLayer streetLayer;

        public void Init(int width, int height, float cellSize)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            cells = new Building[width, height];
            streets = new StreetKind[width, height];
            CreateGround();
            landscape = new GameObject("Paisaje").AddComponent<Landscape>();
            landscape.transform.SetParent(transform, false);
            landscape.Build(this, 1234);
            streetLayer = new GameObject("Calles").AddComponent<StreetLayer>();
            streetLayer.transform.SetParent(transform, false);
            streetLayer.Init(this);
        }

        public Vector3 Origin => new Vector3(-Width * CellSize * 0.5f, 0, -Height * CellSize * 0.5f);

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        // ---------------- Ocupación ----------------

        /// <summary>¿Está libre (sin edificios, calles ni cercos) un terreno de w x d con esquina en (x,y)?</summary>
        public bool IsAreaFree(int x, int y, int w, int d)
        {
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                {
                    int cx = x + i, cy = y + j;
                    if (!InBounds(cx, cy) || cells[cx, cy] != null || streets[cx, cy] != StreetKind.None) return false;
                }
            return true;
        }

        public bool IsAreaFree(int x, int y, int size) => IsAreaFree(x, y, size, size);

        public void Occupy(Building b, int x, int y, int w, int d)
        {
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                    if (InBounds(x + i, y + j)) cells[x + i, y + j] = b;
        }

        public void Free(int x, int y, int w, int d)
        {
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                    if (InBounds(x + i, y + j)) cells[x + i, y + j] = null;
        }

        public Building BuildingAtCell(int x, int y) => InBounds(x, y) ? cells[x, y] : null;

        /// <summary>Centro en el mundo de un terreno de w x d casillas con esquina en (x,y).</summary>
        public Vector3 AreaCenter(int x, int y, int w, int d)
        {
            return Origin + new Vector3((x + w * 0.5f) * CellSize, 0, (y + d * 0.5f) * CellSize);
        }

        public Vector3 AreaCenter(int x, int y, int size) => AreaCenter(x, y, size, size);

        /// <summary>Esquina (0,0) de una casilla en el mundo.</summary>
        public Vector3 CellCorner(int x, int y) => Origin + new Vector3(x * CellSize, 0, y * CellSize);

        /// <summary>Casillero que hay debajo de un punto del mundo (puede estar fuera de la grilla).</summary>
        public Vector2Int WorldToCell(Vector3 world)
        {
            var local = world - Origin;
            return new Vector2Int(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(local.z / CellSize));
        }

        // ---------------- Calles y cercos ----------------

        public StreetKind StreetAt(int x, int y) => InBounds(x, y) ? streets[x, y] : StreetKind.None;

        /// <summary>Pone o saca una calle o un cerco. Devuelve true si cambió algo.</summary>
        public bool SetStreet(int x, int y, StreetKind kind)
        {
            if (!InBounds(x, y) || streets[x, y] == kind) return false;
            if (kind != StreetKind.None && cells[x, y] != null) return false;
            streets[x, y] = kind;
            streetLayer.RefreshAround(x, y);
            return true;
        }

        public List<int> StreetList(StreetKind kind)
        {
            var list = new List<int>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (streets[x, y] == kind) list.Add(y * Width + x);
            return list;
        }

        public void LoadStreets(List<int> roads, List<int> fences)
        {
            void Apply(List<int> list, StreetKind k)
            {
                if (list == null) return;
                foreach (int i in list)
                {
                    int x = i % Width, y = i / Width;
                    if (InBounds(x, y) && cells[x, y] == null) streets[x, y] = k;
                }
            }
            Apply(roads, StreetKind.Road);
            Apply(fences, StreetKind.Fence);
            streetLayer.RefreshAll();
        }

        public void ClearStreets()
        {
            System.Array.Clear(streets, 0, streets.Length);
            streetLayer.RefreshAll();
        }

        public int TrafficLightCount => streetLayer.TrafficLightCount;

        // ---------------- Terreno ----------------

        /// <summary>Vuelve a pintar el terreno cuando el jugador sube de nivel (se abren anillos nuevos).</summary>
        public void SetPlayerLevel(int level)
        {
            if (level == playerLevel && groundTex != null) return;
            playerLevel = level;
            PaintGround();
        }

        void CreateGround()
        {
            groundTex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "TerrenoValdoria",
            };
            PaintGround();
            var mat = IsoView.NewMaterial(Color.white, groundTex);
            var ground = IsoView.FlatRect("Terreno", transform, Origin.x, Origin.z, -Origin.x, -Origin.z, 0, mat);
            ground.GetComponent<MeshRenderer>().receiveShadows = true;

            // Nieve alrededor del mapa, hasta donde llega la vista
            var outer = IsoView.NewMaterial(new Color(0.86f, 0.9f, 0.95f));
            float far = Width * CellSize * 2f;
            IsoView.FlatRect("Alrededores", transform, -far, -far, far, far, -0.05f, outer);
        }

        static readonly Color SnowA = new Color(0.97f, 0.98f, 1f), SnowB = new Color(0.88f, 0.91f, 0.96f);
        static readonly Color LockedA = new Color(0.76f, 0.82f, 0.92f), LockedB = new Color(0.72f, 0.79f, 0.9f);
        static readonly Color NextA = new Color(0.84f, 0.88f, 0.96f), NextB = new Color(0.8f, 0.85f, 0.94f);
        static readonly Color EdgeA = new Color(0.88f, 0.91f, 0.95f), EdgeB = new Color(0.86f, 0.89f, 0.94f);
        static readonly Color BankA = new Color(0.86f, 0.77f, 0.55f), BankB = new Color(0.82f, 0.73f, 0.5f);
        static readonly Color RingLine = new Color(0.45f, 0.62f, 0.9f);

        void PaintGround()
        {
            if (groundTex == null) return;
            int next = CityMap.NextRingLevel(playerLevel);
            var px = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    bool even = (x + y) % 2 == 0;
                    Color c;
                    int lvl = CityMap.UnlockLevelAt(x, y);
                    if (CityMap.IsBankZone(x, y)) c = even ? BankA : BankB;
                    else if (lvl < 0) c = even ? EdgeA : EdgeB;
                    else if (lvl <= playerLevel) c = even ? SnowA : SnowB;
                    else if (lvl == next) c = even ? NextA : NextB;
                    else c = even ? LockedA : LockedB;
                    // Línea azul en el borde de cada anillo (como en el plano)
                    if (lvl > 0 && IsRingEdge(x, y, lvl)) c = Color.Lerp(c, RingLine, lvl <= playerLevel ? 0.25f : 0.55f);
                    px[y * Width + x] = c;
                }
            groundTex.SetPixels(px);
            groundTex.Apply();
        }

        static bool IsRingEdge(int x, int y, int lvl)
        {
            // La casilla está en el anillo lvl y alguna vecina está en otro anillo (o afuera)
            return CityMap.UnlockLevelAt(x + 1, y) != lvl || CityMap.UnlockLevelAt(x - 1, y) != lvl ||
                   CityMap.UnlockLevelAt(x, y + 1) != lvl || CityMap.UnlockLevelAt(x, y - 1) != lvl;
        }

        /// <summary>
        /// Etapa 6: cada provincia o país tiene su cielo y su paisaje. Por ahora todos usan los dibujos de Valdoria
        /// (los otros 3 países se dibujan más adelante); cambian el cielo y la ubicación de los árboles.
        /// </summary>
        public void ApplyTheme(RegionDefinition r)
        {
            if (r == null) return;
            int seed = 1234;
            if (r.Id != WorldCatalog.HomeRegionId) foreach (char ch in r.Id) seed = seed * 31 + ch; // fijo para cada lugar
            if (landscape != null) landscape.Build(this, seed & 0x7FFFFFFF);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = r.Sky;
        }
    }
}
