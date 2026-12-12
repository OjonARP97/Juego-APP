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

        void CreateGround()
        {
            // Terreno con cuadrícula (textura generada por código, sin archivos de imagen)
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var a = new Color(0.45f, 0.72f, 0.38f);
            var b = new Color(0.41f, 0.67f, 0.35f);
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    tex.SetPixel(x, y, (x + y) % 2 == 0 ? a : b);
            tex.Apply();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Terreno";
            Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(transform, false);
            // El Plane de Unity mide 10x10 unidades
            ground.transform.localScale = new Vector3(Width * CellSize / 10f, 1, Height * CellSize / 10f);
            var mat = ground.GetComponent<Renderer>().material;
            mat.mainTexture = tex;
            mat.color = Color.white;

            // Pasto alrededor de la zona construible
            var outer = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outer.name = "Alrededores";
            Destroy(outer.GetComponent<Collider>());
            outer.transform.SetParent(transform, false);
            outer.transform.localPosition = new Vector3(0, -0.02f, 0);
            outer.transform.localScale = new Vector3(Width * CellSize / 10f * 3f, 1, Height * CellSize / 10f * 3f);
            BuildingVisuals.SetColor(outer, new Color(0.3f, 0.5f, 0.28f));
        }

        void CreateScenery()
        {
            // Árboles decorativos alrededor del terreno (siempre iguales gracias a la semilla)
            var parent = new GameObject("Arboles").transform;
            parent.SetParent(transform, false);
            var rnd = new System.Random(1234);
            float halfW = Width * CellSize * 0.5f, halfH = Height * CellSize * 0.5f;
            for (int i = 0; i < 70; i++)
            {
                float px = (float)(rnd.NextDouble() * 2 - 1) * halfW * 1.6f;
                float pz = (float)(rnd.NextDouble() * 2 - 1) * halfH * 1.6f;
                if (Mathf.Abs(px) < halfW + 1f && Mathf.Abs(pz) < halfH + 1f) continue; // no tapar la grilla
                var tree = new GameObject("Arbol").transform;
                tree.SetParent(parent, false);
                tree.localPosition = new Vector3(px, 0, pz);
                float s = 0.8f + (float)rnd.NextDouble() * 0.7f;
                tree.localScale = Vector3.one * s * CellSize;
                BuildingVisuals.Part(PrimitiveType.Cylinder, tree, new Vector3(0, 0.25f, 0), new Vector3(0.12f, 0.25f, 0.12f), new Color(0.45f, 0.3f, 0.18f));
                BuildingVisuals.Part(PrimitiveType.Sphere, tree, new Vector3(0, 0.7f, 0), new Vector3(0.55f, 0.6f, 0.55f), new Color(0.2f, 0.5f, 0.22f));
            }
        }
    }
}
