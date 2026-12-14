using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// El paisaje fijo alrededor del pueblo de Valdoria, con los dibujos nuevos (Resources/Gemini/Borde y Props),
    /// como en la imagen de referencia de Toto: río congelado con puentes de piedra, montañas nevadas detrás,
    /// vía con un tren que pasa, molinos, la ruta principal y bosque de pinos nevados en todo el terreno que
    /// todavía está cerrado (se va talando solo a medida que se abre terreno nuevo).
    /// </summary>
    public class Landscape : MonoBehaviour
    {
        CityGrid grid;
        float cs, tw;
        int builtSeed = -1;
        int forestLevel = -1;
        Transform forest;

        public void Build(CityGrid grid, int seed)
        {
            if (seed == builtSeed && transform.childCount > 0) return; // ya está armado igual
            builtSeed = seed;
            this.grid = grid;
            cs = grid.CellSize;
            tw = IsoView.FootprintWidth(1, 1, cs);
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            forest = null;
            BuildRiver();
            BuildMountains(new System.Random(77));
            BuildRail();
            BuildHighway();
            BuildWindmills();
            int level = forestLevel < 0 ? 1 : forestLevel;
            forestLevel = -1;
            RefreshForest(level);
        }

        /// <summary>Punto del mundo de una casilla (con decimales).</summary>
        Vector3 P(float x, float y) => grid.Origin + new Vector3(x * cs, 0, y * cs);

        /// <summary>Dibujo apoyado sobre un terreno de n x n casillas que empieza en (x, y).</summary>
        SpriteRenderer Tile(string name, Transform parent, float x, float y, int n, float scale = 1f, bool flip = false, int order = 0)
        {
            var sprite = IsoView.Load("Gemini/Borde/" + name);
            if (sprite == null) return null;
            var pos = P(x + n * 0.5f, y + n * 0.5f) + IsoView.AnchorOffset(n, n, cs);
            var sr = IsoView.Billboard(name, parent, sprite, pos, IsoView.FootprintWidth(n, n, cs) * scale);
            sr.flipX = flip;
            sr.sortingOrder = order;
            return sr;
        }

        Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        // ---------------- Río congelado y puentes ----------------

        void BuildRiver()
        {
            var g = Group("Rio");
            int y = CityMap.RiverMinY + 1; // el río ocupa 2 casillas; las orillas son parte del dibujo
            for (int x = -24; x < CityMap.Size + 24; x += 2)
            {
                bool bridge = System.Array.Exists(CityMap.BridgeX, b => b == x || b == x + 1);
                // El puente de la hoja cruza al revés: espejado queda sobre este río
                Tile(bridge ? "puente" : "rio-recto", g, x, y, 2, 1.02f, bridge, -60);
            }
        }

        // ---------------- Montañas ----------------

        void BuildMountains(System.Random rnd)
        {
            var g = Group("Montanas");
            string[] kinds = { "montana-1", "montana-2", "montana-1", "montana-2", "montana-cascada" };
            void Put(float x, float y)
            {
                float s = 0.9f + (float)rnd.NextDouble() * 0.5f;
                Tile(kinds[rnd.Next(kinds.Length)], g, x, y, 8, s, rnd.Next(2) == 0);
            }
            // Detrás del río, de punta a punta
            for (float y = CityMap.MountainMinY; y < CityMap.Size + 30; y += 5.5f)
                for (float x = -30 + (float)rnd.NextDouble() * 3; x < CityMap.Size + 30; x += 6.5f + (float)rnd.NextDouble() * 2)
                    Put(x, y + (float)rnd.NextDouble() * 2);
            // Borde de arriba a la derecha
            for (float x = CityMap.MountainMinX; x < CityMap.Size + 30; x += 6f)
                for (float y = -30 + (float)rnd.NextDouble() * 3; y < CityMap.MountainMinY; y += 6.5f + (float)rnd.NextDouble() * 2)
                    Put(x + (float)rnd.NextDouble() * 2, y);
        }

        // ---------------- Vía del tren ----------------

        void BuildRail()
        {
            var g = Group("Via");
            int y = CityMap.RailMinY + 1;
            for (int x = -24; x < CityMap.Size + 24; x += 2) Tile("via-recta", g, x, y, 2, 1.02f, false, -60);
            var train = Tile("tren", g, 0, y, 3, 1f);
            if (train != null)
            {
                train.name = "Tren";
                train.gameObject.AddComponent<DemoMover>().Init(transform, Vector3.right, 1, 3.2f, P(-24, 0).x, P(CityMap.Size + 24, 0).x);
            }
        }

        // ---------------- Ruta principal ----------------

        void BuildHighway()
        {
            var g = Group("Ruta");
            for (int y = -24; y < CityMap.BuildMin; y += 2)
                if (y + 1 < CityMap.RailMinY || y > CityMap.RailMaxY) Tile("ruta-recta", g, CityMap.HighwayX, y, 2, 1.02f, true, -60);
        }

        // ---------------- Molinos ----------------

        void BuildWindmills()
        {
            var g = Group("Molinos");
            for (int i = 0; i < CityMap.Windmills.Length; i++)
            {
                var w = CityMap.Windmills[i];
                Tile(i % 2 == 0 ? "molino-1" : "molino-2", g, w.x - 1, w.y - 1, 4, 0.8f);
            }
        }

        // ---------------- Bosque en el terreno cerrado ----------------

        /// <summary>
        /// Llena de pinos nevados todo lo que todavía no se puede usar (cerca del terreno abierto, bien tupido).
        /// Cuando se abre terreno nuevo, esa parte del bosque desaparece.
        /// </summary>
        public void RefreshForest(int playerLevel)
        {
            if (grid == null || playerLevel == forestLevel) return;
            forestLevel = playerLevel;
            if (forest != null) { forest.gameObject.SetActive(false); Destroy(forest.gameObject); }
            forest = Group("Bosque");

            string[] trees = { "pino-grande", "pino-medio", "pino-grande", "pino-medio", "pino-chico", "arbol-pelado" };
            var sprites = new List<Sprite>();
            foreach (var t in trees) sprites.Add(IsoView.Load("Gemini/Props/" + t));
            if (sprites.Exists(s => s == null)) return;

            // Medio ancho del terreno abierto
            int h = 0;
            for (int i = 0; i < CityMap.RingLevels.Length; i++) if (playerLevel >= CityMap.RingLevels[i]) h = CityMap.RingHalf[i];
            int c = CityMap.Center;
            for (int y = -20; y < CityMap.MountainMinY; y++)
                for (int x = -20; x < CityMap.Size + 6; x++)
                {
                    if (x >= CityMap.MountainMinX) continue;
                    if (CityMap.IsOpen(x, y, playerLevel)) continue;
                    if (y >= CityMap.RiverMinY && y <= CityMap.RiverMaxY) continue;
                    if (y >= CityMap.RailMinY - 1 && y <= CityMap.RailMaxY) continue;
                    if (CityMap.IsScenery(x, y)) continue; // molinos
                    if (y < CityMap.BuildMin && x >= CityMap.HighwayX - 1 && x <= CityMap.HighwayX + CityMap.HighwayWidth) continue;
                    if (x >= CityMap.BankZone.xMin - 2 && x < CityMap.BankZone.xMax + 2 && y >= CityMap.BankZone.yMin - 2 && y < CityMap.BankZone.yMax + 2) continue;

                    // Más tupido pegado al terreno abierto, más ralo lejos
                    float dist = Mathf.Max(Mathf.Abs(x - c + 0.5f), Mathf.Abs(y - c + 0.5f)) - h;
                    float density = dist < 1.5f ? 0.35f : dist < 10 ? 0.6f : 0.14f;
                    uint hash = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ 0x9E3779B9u;
                    hash ^= hash >> 13; hash *= 0x5bd1e995; hash ^= hash >> 15;
                    if ((hash & 0xFFFF) / 65535f > density) continue;

                    var sprite = sprites[(int)((hash >> 16) % (uint)sprites.Count)];
                    float jx = ((hash >> 4) & 0xFF) / 255f * 0.6f + 0.2f, jy = ((hash >> 12) & 0xFF) / 255f * 0.6f + 0.2f;
                    float scale = 0.85f + ((hash >> 20) & 0xFF) / 255f * 0.35f;
                    float width = sprite.rect.width / 0.75f / 512f * tw * 0.5f * scale;
                    var sr = IsoView.Billboard("Pino", forest, sprite, P(x + jx, y + jy), width);
                    sr.flipX = (hash & 0x100000) != 0;
                }
        }
    }

    /// <summary>Hace girar algo (las aspas de los molinos).</summary>
    public class Spinner : MonoBehaviour
    {
        public float speed = 40f;
        void Update() => transform.Rotate(0, 0, speed * Time.deltaTime, Space.Self);
    }
}
