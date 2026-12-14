using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// El paisaje fijo alrededor de la ciudad de Valdoria (no se construye encima), como en el boceto de Toto:
    /// río congelado con dos puentes, montañas nevadas con cascada, vía de tren con estación,
    /// entrada de la ruta principal, molinos de viento, central eléctrica y pinos nevados.
    /// </summary>
    public class Landscape : MonoBehaviour
    {
        CityGrid grid;
        float cs;
        int builtSeed = -1;

        public void Build(CityGrid grid, int seed)
        {
            if (seed == builtSeed && transform.childCount > 0) return; // ya está armado igual
            builtSeed = seed;
            this.grid = grid;
            cs = grid.CellSize;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            BuildRiver();
            BuildMountains(new System.Random(77));
            BuildRail();
            BuildHighway();
            BuildWindmills();
            BuildTrees(new System.Random(seed));
        }

        /// <summary>Punto del mundo de una casilla (con decimales).</summary>
        Vector3 P(float x, float y, float h = 0) => grid.Origin + new Vector3(x * cs, h, y * cs);

        GameObject Rect(string name, float x0, float y0, float x1, float y1, float h, Color color)
        {
            var a = P(x0, y0); var b = P(x1, y1);
            return IsoView.FlatRect(name, transform, a.x, a.z, b.x, b.z, h, IsoView.NewMaterial(color));
        }

        GameObject Box(Vector3 center, Vector3 size, Color color, float yaw = 0)
        {
            return BuildingVisuals.Part(PrimitiveType.Cube, transform, center, size, color, new Vector3(0, yaw, 0));
        }

        // ---------------- Río congelado y puentes ----------------

        void BuildRiver()
        {
            int y0 = CityMap.RiverMinY, y1 = CityMap.RiverMaxY;
            Rect("Orilla", -60, y0 - 1, CityMap.Size + 60, y1 + 1, 0.01f, new Color(0.8f, 0.86f, 0.92f));
            Rect("RioCongelado", -60, y0, CityMap.Size + 60, y1, 0.02f, new Color(0.62f, 0.8f, 0.92f));
            // Vetas del hielo
            var rnd = new System.Random(5);
            for (int i = 0; i < 40; i++)
            {
                float x = (float)rnd.NextDouble() * (CityMap.Size + 100) - 50;
                float y = y0 + 0.5f + (float)rnd.NextDouble() * (y1 - y0 - 1);
                float len = 2 + (float)rnd.NextDouble() * 6;
                Rect("Veta", x, y, x + len, y + 0.12f, 0.03f, new Color(0.85f, 0.93f, 0.98f));
            }
            var wood = new Color(0.5f, 0.34f, 0.2f);
            var rail = new Color(0.36f, 0.24f, 0.14f);
            foreach (int bx in CityMap.BridgeX)
            {
                Rect("Puente", bx, y0 - 1.5f, bx + 3, y1 + 1.5f, 0.25f, wood);
                for (int side = 0; side < 2; side++)
                {
                    float x = bx + (side == 0 ? 0.1f : 2.9f);
                    var mid = P(x, (y0 + y1) * 0.5f, 0.55f);
                    Box(mid, new Vector3(0.15f * cs, 0.12f * cs, (y1 - y0 + 3) * cs), rail);
                    for (float y = y0 - 1.5f; y <= y1 + 1.5f; y += 1.5f)
                        Box(P(x, y, 0.4f), new Vector3(0.18f * cs, 0.35f * cs, 0.18f * cs), rail);
                }
            }
        }

        // ---------------- Montañas con cascada ----------------

        void BuildMountains(System.Random rnd)
        {
            var rock = new Color(0.47f, 0.51f, 0.58f);
            var rockDark = new Color(0.4f, 0.44f, 0.5f);
            var snow = new Color(0.97f, 0.98f, 1f);
            Rect("PieDeMontana", CityMap.MountainMinX, -60, CityMap.Size + 60, CityMap.Size + 60, 0.01f, new Color(0.78f, 0.81f, 0.86f));
            for (float y = -20; y < CityMap.Size + 30; y += 6 + (float)rnd.NextDouble() * 5)
            {
                for (int row = 0; row < 2; row++)
                {
                    float x = CityMap.MountainMinX + 10 + row * 16 + (float)rnd.NextDouble() * 5;
                    float baseSize = (10 + (float)rnd.NextDouble() * 6) * (row == 0 ? 1f : 1.5f);
                    float height = baseSize * (0.7f + (float)rnd.NextDouble() * 0.35f);
                    Mountain(P(x, y), baseSize * cs, height * cs, (float)rnd.NextDouble() * 90f, row == 0 ? rock : rockDark, snow);
                }
            }
            // Cascada que cae de la montaña al río, en la punta de arriba
            var fall = new Color(0.7f, 0.88f, 0.98f);
            var top = P(CityMap.MountainMinX + 1, CityMap.RiverMinY + 3, 0);
            BuildingVisuals.Part(PrimitiveType.Cube, transform, top + Vector3.up * 7f * cs, new Vector3(1.2f * cs, 14f * cs, 0.3f * cs), fall, new Vector3(0, 45, 0));
            BuildingVisuals.Part(PrimitiveType.Sphere, transform, top + Vector3.up * 0.2f, new Vector3(3f * cs, 0.6f * cs, 3f * cs), new Color(0.9f, 0.96f, 1f));
        }

        void Mountain(Vector3 pos, float baseSize, float height, float yaw, Color rock, Color snow)
        {
            var m = new GameObject("Montana");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = pos;
            m.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            m.transform.localScale = new Vector3(baseSize, height, baseSize);
            m.AddComponent<MeshFilter>().sharedMesh = IsoView.Pyramid;
            m.AddComponent<MeshRenderer>().sharedMaterial = IsoView.NewMaterial(rock);

            // Nieve en la punta: una pirámide igual pero más chica, un poquito más gruesa para que se vea
            var cap = new GameObject("Nieve");
            cap.transform.SetParent(m.transform, false);
            cap.transform.localPosition = new Vector3(0, 0.58f, 0);
            cap.transform.localScale = new Vector3(0.44f, 0.43f, 0.44f);
            cap.AddComponent<MeshFilter>().sharedMesh = IsoView.Pyramid;
            cap.AddComponent<MeshRenderer>().sharedMaterial = IsoView.NewMaterial(snow);
        }

        // ---------------- Tren y estación ----------------

        void BuildRail()
        {
            float x = CityMap.RailX;
            Rect("Balasto", x - 1, -60, x + 1, CityMap.Size + 60, 0.02f, new Color(0.55f, 0.5f, 0.47f));
            var sleeper = new Color(0.4f, 0.28f, 0.18f);
            var iron = new Color(0.3f, 0.3f, 0.33f);
            for (float y = -40; y < CityMap.Size + 40; y += 0.8f)
                Rect("Durmiente", x - 0.6f, y, x + 0.6f, y + 0.25f, 0.04f, sleeper);
            float length = (CityMap.Size + 120) * cs;
            foreach (float off in new[] { -0.35f, 0.35f })
                Box(P(x + off, CityMap.Size * 0.5f, 0.08f), new Vector3(0.08f * cs, 0.1f, length), iron);

            // Estación: andén, edificio de madera y techo rojo
            var st = CityMap.Station;
            Rect("Anden", st.xMin - 1.2f, st.yMin, st.xMin, st.yMax, 0.15f, new Color(0.7f, 0.7f, 0.72f));
            var center = P(st.center.x, st.center.y, 0);
            float h = 2.2f * cs;
            Box(center + Vector3.up * h * 0.5f, new Vector3(st.width * cs * 0.8f, h, st.height * cs * 0.8f), new Color(0.72f, 0.55f, 0.36f));
            var roof = new GameObject("TechoEstacion");
            roof.transform.SetParent(transform, false);
            roof.transform.localPosition = center + Vector3.up * h;
            roof.transform.localScale = new Vector3(st.width * cs, 1.6f * cs, st.height * cs);
            roof.AddComponent<MeshFilter>().sharedMesh = IsoView.Pyramid;
            roof.AddComponent<MeshRenderer>().sharedMaterial = IsoView.NewMaterial(new Color(0.66f, 0.2f, 0.17f));
            // Nieve en el techo
            var snowRoof = Object.Instantiate(roof, transform);
            snowRoof.transform.localPosition = center + Vector3.up * (h + 1.6f * cs * 0.55f);
            snowRoof.transform.localScale = new Vector3(st.width * cs * 0.47f, 1.6f * cs * 0.46f, st.height * cs * 0.47f);
            snowRoof.GetComponent<MeshRenderer>().sharedMaterial = IsoView.NewMaterial(Color.white);
        }

        // ---------------- Ruta principal ----------------

        void BuildHighway()
        {
            float x0 = CityMap.HighwayX, x1 = CityMap.HighwayX + CityMap.HighwayWidth;
            float yEnd = CityMap.BuildMin;
            Rect("Banquina", x0 - 0.4f, -60, x1 + 0.4f, yEnd, 0.02f, new Color(0.7f, 0.72f, 0.76f));
            Rect("Ruta", x0, -60, x1, yEnd, 0.03f, new Color(0.33f, 0.34f, 0.38f));
            float mid = (x0 + x1) * 0.5f;
            for (float y = -58; y < yEnd - 1; y += 2f)
                Rect("Linea", mid - 0.07f, y, mid + 0.07f, y + 1f, 0.04f, new Color(0.98f, 0.82f, 0.2f));
            Rect("BordeIzq", x0 + 0.1f, -60, x0 + 0.2f, yEnd, 0.04f, Color.white);
            Rect("BordeDer", x1 - 0.2f, -60, x1 - 0.1f, yEnd, 0.04f, Color.white);
            // Cartel de bienvenida
            var post = new Color(0.35f, 0.25f, 0.15f);
            Box(P(x1 + 1.2f, yEnd - 4, 0.9f * cs), new Vector3(0.15f * cs, 1.8f * cs, 0.15f * cs), post);
            Box(P(x1 + 1.2f, yEnd - 4, 1.9f * cs), new Vector3(0.1f * cs, 0.8f * cs, 2.2f * cs), new Color(0.2f, 0.45f, 0.3f));
        }

        // ---------------- Molinos y central eléctrica ----------------

        void BuildWindmills()
        {
            var white = new Color(0.95f, 0.96f, 0.98f);
            var positions = new[] { new Vector2(106, 4), new Vector2(111, 8), new Vector2(116, 3.5f), new Vector2(121, 7), new Vector2(125, 2.5f) };
            foreach (var p in positions)
            {
                var root = new GameObject("Molino").transform;
                root.SetParent(transform, false);
                root.localPosition = P(p.x, p.y);
                float h = 9f * cs * 0.5f;
                BuildingVisuals.Part(PrimitiveType.Cylinder, root, new Vector3(0, h, 0), new Vector3(0.25f * cs, h, 0.25f * cs), white);
                var hub = new GameObject("Aspas").transform;
                hub.SetParent(root, false);
                hub.localPosition = new Vector3(0, h * 2f, 0);
                hub.localRotation = Quaternion.Euler(0, IsoView.Yaw, 0); // las aspas miran a la cámara
                BuildingVisuals.Part(PrimitiveType.Sphere, hub, Vector3.zero, Vector3.one * 0.5f * cs, white);
                for (int i = 0; i < 3; i++)
                {
                    var blade = BuildingVisuals.Part(PrimitiveType.Cube, hub, Vector3.zero, new Vector3(0.22f * cs, 3.2f * cs, 0.05f * cs), white, new Vector3(0, 0, i * 120f));
                    blade.transform.localPosition = blade.transform.localRotation * new Vector3(0, 1.6f * cs, -0.15f * cs);
                }
                hub.gameObject.AddComponent<Spinner>().speed = 40f + p.x % 3 * 8f;
            }

            // Central eléctrica
            var gray = new Color(0.6f, 0.62f, 0.66f);
            var c = P(102, 5, 0);
            Box(c + Vector3.up * 1.5f * cs, new Vector3(5f * cs, 3f * cs, 4f * cs), gray);
            Box(c + Vector3.up * 3.1f * cs, new Vector3(5.2f * cs, 0.2f * cs, 4.2f * cs), Color.white);
            for (int i = 0; i < 2; i++)
                BuildingVisuals.Part(PrimitiveType.Cylinder, transform, c + new Vector3((i - 0.5f) * 2.5f * cs, 4.5f * cs, 1.2f * cs),
                    new Vector3(0.7f * cs, 2.2f * cs, 0.7f * cs), new Color(0.75f, 0.45f, 0.4f));
        }

        // ---------------- Pinos nevados ----------------

        void BuildTrees(System.Random rnd)
        {
            var sprites = new List<Sprite>();
            foreach (var n in new[] { "n1", "n3", "n6", "n10" })
            {
                var s = IsoView.Load("Valdoria/Decoracion/pino-" + n);
                if (s != null) sprites.Add(s);
            }
            if (sprites.Count == 0) return;
            var parent = new GameObject("Pinos").transform;
            parent.SetParent(transform, false);
            var used = new HashSet<int>();
            int placed = 0;
            for (int tries = 0; tries < 6000 && placed < 520; tries++)
            {
                int x = rnd.Next(-14, CityMap.Size + 6);
                int y = rnd.Next(-14, CityMap.Size + 14);
                bool inside = x >= 0 && y >= 0 && x < CityMap.Size && y < CityMap.Size;
                if (inside && (CityMap.UnlockLevelAt(x, y) > 0 || CityMap.IsLandscapeFeature(x, y))) continue;
                if (!inside && (y >= CityMap.RiverMinY - 1 && y <= CityMap.RiverMaxY + 1)) continue;
                if (!inside && x <= 3 && x >= -1) continue;                        // vía del tren
                if (!inside && y < 0 && x >= CityMap.HighwayX - 1 && x <= CityMap.HighwayX + CityMap.HighwayWidth) continue; // ruta
                if (x >= CityMap.MountainMinX + 4) continue;                       // adentro de las montañas
                if (x >= 99 && x <= 127 && y >= 0 && y <= 11) continue;            // molinos y central
                if (!used.Add((y + 100) * 1000 + x + 100)) continue;
                var sprite = sprites[rnd.Next(sprites.Count)];
                float jx = (float)rnd.NextDouble() * 0.6f + 0.2f, jy = (float)rnd.NextDouble() * 0.6f + 0.2f;
                float width = cs * (1.1f + (float)rnd.NextDouble() * 0.6f);
                var sr = IsoView.Billboard("Pino", parent, sprite, P(x + jx, y + jy), width);
                if (rnd.NextDouble() < 0.5) sr.flipX = true;
                placed++;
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
