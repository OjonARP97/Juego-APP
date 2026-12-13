using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// La grilla de la ciudad: el terreno donde se construye y qué casillero está ocupado.
    /// El casillero (0,0) es la esquina de abajo a la izquierda.
    /// </summary>
    public class CityGrid : MonoBehaviour
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize { get; private set; }

        Building[,] cells;
        GameObject outerGround;
        Transform trees;
        // Colores del lugar donde estás (Etapa 6). Por defecto, la llanura verde de siempre.
        Color groundA = new Color(0.45f, 0.72f, 0.38f), groundB = new Color(0.41f, 0.67f, 0.35f);
        Color outerColor = new Color(0.3f, 0.5f, 0.28f), leaves = new Color(0.2f, 0.5f, 0.22f), trunk = new Color(0.45f, 0.3f, 0.18f);

        public void Init(int width, int height, float cellSize)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            cells = new Building[width, height];
            CreateGround();
            CreateScenery();
        }

        public Vector3 Origin => new Vector3(-Width * CellSize * 0.5f, 0, -Height * CellSize * 0.5f);

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// <summary>¿Se puede construir algo de tamaño size con esquina en (x,y)?</summary>
        public bool IsAreaFree(int x, int y, int size)
        {
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    int cx = x + i, cy = y + j;
                    if (!InBounds(cx, cy) || cells[cx, cy] != null) return false;
                }
            return true;
        }

        public void Occupy(Building b, int x, int y, int size)
        {
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                    cells[x + i, y + j] = b;
        }

        public void Free(int x, int y, int size)
        {
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                    if (InBounds(x + i, y + j)) cells[x + i, y + j] = null;
        }

        /// <summary>Centro en el mundo 3D de un edificio de tamaño size con esquina en (x,y).</summary>
        public Vector3 AreaCenter(int x, int y, int size)
        {
            return Origin + new Vector3((x + size * 0.5f) * CellSize, 0, (y + size * 0.5f) * CellSize);
        }

        /// <summary>Casillero que hay debajo de un punto del mundo (puede estar fuera de la grilla).</summary>
        public Vector2Int WorldToCell(Vector3 world)
        {
            var local = world - Origin;
            return new Vector2Int(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(local.z / CellSize));
        }

        // ================= Cómo se ve: suelo, calles y alrededores =================

        Transform ground;            // terreno, cuadrícula, calles y veredas
        Color sky = new Color(0.55f, 0.72f, 0.9f);

        // Medidas (en unidades del mundo) de lo que rodea a la zona construible
        const float InnerWalk = 1.4f;  // vereda pegada a la zona construible
        const float RoadWidth = 4f;    // avenida que rodea la ciudad
        const float OuterWalk = 1.4f;  // vereda de enfrente

        void CreateGround()
        {
            if (ground != null) { ground.gameObject.SetActive(false); Destroy(ground.gameObject); }
            var kit = new MeshKit();
            float hw = Width * CellSize * 0.5f, hh = Height * CellSize * 0.5f;

            // Zona construible: pasto con una cuadrícula suave para ubicar los edificios
            var grass = Look.Mat(Look.Grass, Tint(groundA), 0.02f);
            kit.Quad(grass, new Vector3(-hw, 0, -hh), new Vector3(hw, 0, -hh), new Vector3(hw, 0, hh), new Vector3(-hw, 0, hh), 6f);
            var line = Look.Plain(Color.Lerp(groundB, Color.black, 0.25f), 0.02f);
            const float lw = 0.035f, ly = 0.004f;
            for (int i = 0; i <= Width; i++)
            {
                float x = -hw + i * CellSize;
                kit.Quad(line, new Vector3(x - lw, ly, -hh), new Vector3(x + lw, ly, -hh), new Vector3(x + lw, ly, hh), new Vector3(x - lw, ly, hh), 1f);
            }
            for (int j = 0; j <= Height; j++)
            {
                float z = -hh + j * CellSize;
                kit.Quad(line, new Vector3(-hw, ly, z - lw), new Vector3(hw, ly, z - lw), new Vector3(hw, ly, z + lw), new Vector3(-hw, ly, z + lw), 1f);
            }

            // Avenida alrededor con veredas, cordón, líneas y sendas peatonales
            var walk = Look.SidewalkMat;
            var curb = Look.Mat(Look.Concrete, new Color(0.85f, 0.84f, 0.8f), 0.05f);
            var asphalt = Look.Mat(Look.Asphalt, new Color(0.78f, 0.78f, 0.8f), 0.12f);
            var paint = Look.Plain(new Color(0.95f, 0.93f, 0.85f), 0.2f);
            var yellow = Look.Plain(new Color(0.95f, 0.78f, 0.2f), 0.2f);
            float r0 = hw, r1 = r0 + InnerWalk, r2 = r1 + RoadWidth, r3 = r2 + OuterWalk;
            Ring(kit, walk, r0, r1, 0.1f, 1.2f);
            Ring(kit, curb, r1 - 0.12f, r1, 0.12f, 1f);
            Ring(kit, asphalt, r1, r2, 0.0f, 5f);
            Ring(kit, curb, r2, r2 + 0.12f, 0.12f, 1f, RoadWidth * 0.5f);
            Ring(kit, walk, r2, r3, 0.1f, 1.2f, RoadWidth * 0.5f);
            float mid = (r1 + r2) * 0.5f;
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                for (float t = -mid + 1f; t < mid - 1f; t += 2.4f)
                {
                    if (Mathf.Abs(t) < RoadWidth) continue; // cruce con la calle que sale
                    var p = rot * new Vector3(t, 0.012f, -mid);
                    kit.Box(yellow, p, new Vector3(1.2f, 0.004f, 0.12f), 1f, side * 90);
                }
                // calle que sale hacia afuera, con su senda peatonal
                for (float d = r2 + 0.01f; d < 90f; d += 6f)
                {
                    var a = rot * new Vector3(-RoadWidth * 0.5f, 0, -d); var b = rot * new Vector3(RoadWidth * 0.5f, 0, -d);
                    var c = rot * new Vector3(RoadWidth * 0.5f, 0, -d - 6f); var e = rot * new Vector3(-RoadWidth * 0.5f, 0, -d - 6f);
                    kit.Quad(asphalt, e, c, b, a, 5f);
                    kit.Box(yellow, rot * new Vector3(0, 0.012f, -d - 3f), new Vector3(0.12f, 0.004f, 1.2f), 1f, side * 90);
                }
                for (int k = -3; k <= 3; k++)
                    kit.Box(paint, rot * new Vector3(k * 0.55f, 0.012f, -(r3 + 1.2f)), new Vector3(0.3f, 0.004f, 1.4f), 1f, side * 90);
            }

            // Pasto de afuera (grande, hasta el horizonte)
            var outer = Look.Mat(Look.Grass, Tint(outerColor), 0.02f);
            float far = 220f;
            kit.Quad(outer, new Vector3(-far, -0.03f, -far), new Vector3(far, -0.03f, -far), new Vector3(far, -0.03f, far), new Vector3(-far, -0.03f, far), 8f);

            ground = kit.Build(transform, "Suelo", castShadows: false);
            outerGround = ground.gameObject;
        }

        /// <summary>Anillo cuadrado entre dos distancias al centro (inner, outer), a una altura h.
        /// gap = mitad del hueco que se deja en el medio de cada lado (para las calles que salen).</summary>
        static void Ring(MeshKit kit, Material m, float inner, float outer, float h, float tile, float gap = 0f)
        {
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                // cada lado va de -outer a +inner para que las esquinas no se pisen
                if (gap > 0f)
                {
                    Strip(kit, m, rot, -outer, -gap, inner, outer, h, tile);
                    Strip(kit, m, rot, gap, inner, inner, outer, h, tile);
                }
                else Strip(kit, m, rot, -outer, inner, inner, outer, h, tile);
            }
        }

        static void Strip(MeshKit kit, Material m, Quaternion rot, float x0, float x1, float inner, float outer, float h, float tile)
        {
            kit.Quad(m, rot * new Vector3(x0, h, -outer), rot * new Vector3(x1, h, -outer), rot * new Vector3(x1, h, -inner), rot * new Vector3(x0, h, -inner), tile);
            if (h <= 0.001f) return;
            // cara de afuera (mira a la calle) y cara de adentro
            kit.Quad(m, rot * new Vector3(x0, 0, -outer), rot * new Vector3(x1, 0, -outer), rot * new Vector3(x1, h, -outer), rot * new Vector3(x0, h, -outer), tile);
            kit.Quad(m, rot * new Vector3(x1, 0, -inner), rot * new Vector3(x0, 0, -inner), rot * new Vector3(x0, h, -inner), rot * new Vector3(x1, h, -inner), tile);
        }

        /// <summary>Lleva un color del lugar a un tono para multiplicar la foto del pasto (mantiene el matiz).</summary>
        static Color Tint(Color c)
        {
            float m = Mathf.Max(0.01f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            var t = new Color(c.r / m, c.g / m, c.b / m) * 0.95f;
            return Color.Lerp(t, Color.white, 0.25f);
        }

        /// <summary>
        /// Etapa 6: pinta el terreno, los árboles y el cielo con los colores de la provincia o país.
        /// (Más adelante cada lugar tiene su propio paisaje y sus fachadas.)
        /// </summary>
        public void ApplyTheme(RegionDefinition r)
        {
            if (r == null) return;
            groundA = r.GroundA; groundB = r.GroundB; outerColor = r.Outer; leaves = r.Leaves; trunk = r.Trunk; sky = r.Sky;
            CreateGround();
            if (trees != null) { trees.gameObject.SetActive(false); Destroy(trees.gameObject); }
            int seed = 1234;
            if (r.Id != WorldCatalog.HomeRegionId) foreach (char ch in r.Id) seed = seed * 31 + ch; // fijo para cada lugar
            CreateScenery(seed & 0x7FFFFFFF);
            SkyLook.Apply(Camera.main, sky);
        }

        void CreateScenery(int seed = 1234)
        {
            // Alrededores: barrio de casas y edificios, faroles, autos y árboles (siempre iguales gracias a la semilla)
            var rnd = new System.Random(seed);
            var kit = new MeshKit();
            float hw = Width * CellSize * 0.5f;
            float r1 = hw + InnerWalk, r2 = r1 + RoadWidth, r3 = r2 + OuterWalk;

            // Faroles en la vereda de adentro
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                for (float t = -hw + 2.5f; t < hw; t += 6f)
                    StreetLamp(kit, rot * new Vector3(t, 0.1f, -(r1 - 0.35f)), side * 90);
            }

            // Autos en la avenida
            var carColors = new[] { new Color(0.75f, 0.08f, 0.08f), new Color(0.92f, 0.92f, 0.9f), new Color(0.1f, 0.1f, 0.12f),
                new Color(0.55f, 0.58f, 0.62f), new Color(0.12f, 0.25f, 0.5f), new Color(0.85f, 0.65f, 0.1f) };
            for (int i = 0; i < 14; i++)
            {
                int side = rnd.Next(4);
                var rot = Quaternion.Euler(0, side * 90, 0);
                float t = ((float)rnd.NextDouble() * 2 - 1) * (hw - 2f);
                bool lane = rnd.Next(2) == 0;
                float off = (r1 + r2) * 0.5f + (lane ? -1f : 1f);
                Car(kit, rot * new Vector3(t, 0, -off), side * 90 + (lane ? 90 : -90), carColors[rnd.Next(carColors.Length)], rnd.Next());
            }

            // Barrio de alrededor: una fila de edificios del otro lado de la avenida, mirando a la ciudad
            var fillers = new[] { "casa", "casa", "departamentos", "kiosco", "casa", "departamentos", "supermercado", "taller" };
            var wallColors = new[] { new Color(0.93f, 0.87f, 0.75f), new Color(0.85f, 0.78f, 0.7f), new Color(0.95f, 0.93f, 0.88f),
                new Color(0.8f, 0.6f, 0.5f), new Color(0.75f, 0.8f, 0.82f), new Color(0.9f, 0.8f, 0.55f) };
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                float yaw = side * 90 + 180; // el frente mira hacia el centro
                float t = -r3;
                while (t < r3 - 2f)
                {
                    var def = BuildingCatalog.Get(fillers[rnd.Next(fillers.Length)]);
                    if (def == null) break;
                    float fs = def.Size * CellSize;
                    float center = t + fs * 0.5f;
                    if (Mathf.Abs(center) < RoadWidth * 0.5f + fs * 0.5f + 0.4f) { t = RoadWidth * 0.5f + 1.4f; continue; } // calle que sale
                    var pos = rot * new Vector3(center, 0, -(r3 + 0.3f + fs * 0.5f));
                    BuildingVisuals.AddFiller(kit, def, pos, yaw, wallColors[rnd.Next(wallColors.Length)], rnd.Next());
                    t += fs + 0.3f;
                }
            }

            // Árboles: en las veredas y en el campo de más afuera
            var leafMats = new[] { Look.Plain(leaves, 0.05f), Look.Plain(Color.Lerp(leaves, Color.black, 0.18f), 0.05f), Look.Plain(Color.Lerp(leaves, new Color(0.6f, 0.7f, 0.25f), 0.25f), 0.05f) };
            var trunkMat = Look.Plain(trunk, 0.1f);
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                for (float t = -hw + 5.5f; t < hw - 1f; t += 6f)
                    if (Mathf.Abs(t) > RoadWidth) Tree(kit, rot * new Vector3(t, 0.1f, -(r2 + OuterWalk * 0.5f)), 0.8f, leafMats, trunkMat, rnd);
            }
            float limit = r3 + 9f;
            for (int i = 0; i < 160; i++)
            {
                float px = ((float)rnd.NextDouble() * 2 - 1) * 75f;
                float pz = ((float)rnd.NextDouble() * 2 - 1) * 75f;
                if (Mathf.Abs(px) < limit && Mathf.Abs(pz) < limit) continue;      // no tapar la ciudad ni el barrio
                if (Mathf.Abs(px) < RoadWidth || Mathf.Abs(pz) < RoadWidth) continue; // ni las calles que salen
                Tree(kit, new Vector3(px, 0, pz), 0.9f + (float)rnd.NextDouble() * 0.8f, leafMats, trunkMat, rnd);
            }

            trees = kit.Build(transform, "Alrededores");
        }

        static void Tree(MeshKit kit, Vector3 p, float s, Material[] leafMats, Material trunk, System.Random rnd)
        {
            float h = 1.1f * s;
            kit.Cylinder(trunk, p, 0.09f * s, h, 7, 1f, 0.06f * s);
            int n = 3 + rnd.Next(3);
            for (int i = 0; i < n; i++)
            {
                var off = new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.8f * s, h + ((float)rnd.NextDouble()) * 0.7f * s, ((float)rnd.NextDouble() - 0.5f) * 0.8f * s);
                float r = (0.45f + (float)rnd.NextDouble() * 0.3f) * s;
                kit.Blob(leafMats[rnd.Next(leafMats.Length)], p + off, new Vector3(r, r * 0.85f, r), rnd.Next(), 0.16f, 6, 9);
            }
        }

        static void StreetLamp(MeshKit kit, Vector3 p, float yaw)
        {
            var metal = Look.DarkMetal;
            kit.Cylinder(metal, p, 0.05f, 2.4f, 8, 1f, 0.035f);
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.back;
            kit.Box(metal, p + Vector3.up * 2.35f + dir * 0.35f, new Vector3(0.05f, 0.05f, 0.7f), 1f, yaw);
            kit.Box(Look.Plain(new Color(1f, 0.96f, 0.85f), 0.7f), p + Vector3.up * 2.26f + dir * 0.68f, new Vector3(0.16f, 0.08f, 0.3f), 1f, yaw);
        }

        static void Car(MeshKit kit, Vector3 p, float yaw, Color color, int seed)
        {
            var paint = Look.Plain(color, 0.8f, 0.35f);
            var glass = Look.GlassDark;
            var tire = Look.Plain(new Color(0.07f, 0.07f, 0.07f), 0.2f);
            var r = Quaternion.Euler(0, yaw, 0);
            bool tall = (seed & 3) == 0; // algunas camionetas
            float len = tall ? 1.9f : 1.75f, wid = 0.78f;
            kit.Box(paint, p + Vector3.up * 0.14f, new Vector3(wid, 0.34f, len), 1f, yaw);
            kit.Box(glass, p + Vector3.up * 0.48f + r * new Vector3(0, 0, tall ? 0.15f : 0.05f), new Vector3(wid * 0.92f, tall ? 0.34f : 0.26f, len * (tall ? 0.62f : 0.5f)), 1f, yaw);
            kit.Box(paint, p + Vector3.up * (tall ? 0.82f : 0.74f) + r * new Vector3(0, 0, tall ? 0.15f : 0.05f), new Vector3(wid * 0.9f, 0.03f, len * (tall ? 0.6f : 0.46f)), 1f, yaw);
            for (int i = 0; i < 4; i++)
            {
                var w = p + r * new Vector3((i % 2 - 0.5f) * (wid + 0.02f), 0.16f, (i / 2 - 0.5f) * len * 0.62f);
                kit.Box(tire, w - Vector3.up * 0.16f, new Vector3(0.12f, 0.32f, 0.32f), 1f, yaw);
            }
        }
    }
}
