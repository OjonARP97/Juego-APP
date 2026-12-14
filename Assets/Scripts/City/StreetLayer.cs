using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Dibuja las calles y los cercos que pone el jugador. Cada calle se une sola con las vecinas
    /// (veredas nevadas en los costados, línea amarilla en el medio, sendas peatonales en los cruces)
    /// y en cada esquina donde se juntan 3 o 4 calles aparece un semáforo automático.
    /// </summary>
    public class StreetLayer : MonoBehaviour
    {
        CityGrid grid;
        float cs;
        readonly Dictionary<int, GameObject> objs = new Dictionary<int, GameObject>();
        readonly Material[] roadMats = new Material[16];
        Material wood, snowCap, pole, lampOff;
        public int TrafficLightCount { get; private set; }

        const int E = 1, N = 2, W = 4, S = 8;

        public void Init(CityGrid grid)
        {
            this.grid = grid;
            cs = grid.CellSize;
            wood = IsoView.NewMaterial(new Color(0.48f, 0.32f, 0.19f));
            snowCap = IsoView.NewMaterial(new Color(0.95f, 0.97f, 1f));
            pole = IsoView.NewMaterial(new Color(0.22f, 0.23f, 0.26f));
            lampOff = IsoView.NewMaterial(new Color(0.15f, 0.15f, 0.15f));
        }

        public void RefreshAll()
        {
            foreach (var o in objs.Values) if (o != null) { o.SetActive(false); Destroy(o); }
            objs.Clear();
            TrafficLightCount = 0;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (grid.StreetAt(x, y) != StreetKind.None) RefreshTile(x, y);
        }

        public void RefreshAround(int x, int y)
        {
            RefreshTile(x, y);
            RefreshTile(x + 1, y);
            RefreshTile(x - 1, y);
            RefreshTile(x, y + 1);
            RefreshTile(x, y - 1);
        }

        int Mask(int x, int y, StreetKind kind)
        {
            int m = 0;
            if (grid.StreetAt(x + 1, y) == kind) m |= E;
            if (grid.StreetAt(x, y + 1) == kind) m |= N;
            if (grid.StreetAt(x - 1, y) == kind) m |= W;
            if (grid.StreetAt(x, y - 1) == kind) m |= S;
            return m;
        }

        static int Count(int m) => (m & 1) + ((m >> 1) & 1) + ((m >> 2) & 1) + ((m >> 3) & 1);

        void RefreshTile(int x, int y)
        {
            if (!grid.InBounds(x, y)) return;
            int key = y * grid.Width + x;
            if (objs.TryGetValue(key, out var old) && old != null)
            {
                if (old.GetComponentInChildren<TrafficLight>() != null || old.GetComponentInChildren<TrafficMark>() != null) TrafficLightCount--;
                old.SetActive(false);
                Destroy(old);
            }
            objs.Remove(key);

            var kind = grid.StreetAt(x, y);
            if (kind == StreetKind.None) return;

            var root = new GameObject(kind == StreetKind.Road ? $"Calle ({x},{y})" : $"Cerco ({x},{y})");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = grid.CellCorner(x, y);
            objs[key] = root;

            if (kind == StreetKind.Road) BuildRoad(root.transform, Mask(x, y, StreetKind.Road));
            else BuildFence(root.transform, Mask(x, y, StreetKind.Fence));
        }

        // ---------------- Calles ----------------

        /// <summary>
        /// Baldosa de calle del estilo nuevo (Gemini) según hacia dónde sigue. Las baldosas vienen en una sola
        /// orientación y se espejan: E = +x (arriba a la derecha en la pantalla), N = +z (arriba a la izquierda),
        /// O = -x (abajo a la izquierda), S = -z (abajo a la derecha).
        /// </summary>
        static bool GeminiTile(int mask, out string tile, out bool flipX, out bool flipY)
        {
            flipX = flipY = false;
            switch (mask)
            {
                case E | W: case E: case W: case 0: tile = "calle-veredas"; return true;
                case N | S: case N: case S: tile = "calle-veredas"; flipX = true; return true;
                case W | S: tile = "curva"; return true;
                case N | E: tile = "curva"; flipY = true; return true;
                case N | W | S: tile = "calle-t"; return true;
                case E | W | S: tile = "calle-t"; flipX = true; return true;
                case N | E | W: tile = "calle-t"; flipY = true; return true;
                case N | E | S: tile = "calle-t"; flipX = flipY = true; return true;
                default: tile = "cruce"; return true; // cruce de 4, y las curvas que no salen espejando
            }
        }

        void BuildRoad(Transform root, int mask)
        {
            if (GeminiTile(mask, out var tileName, out bool fx, out bool fy))
            {
                var sprite = IsoView.Load("Gemini/Piso/" + tileName);
                if (sprite != null)
                {
                    // El dibujo se apoya en la punta de abajo del rombo; espejado de arriba a abajo, en la de arriba
                    var center = new Vector3(0.5f, 0, 0.5f) * cs;
                    var anchor = IsoView.AnchorOffset(1, 1, cs);
                    var sr = IsoView.Billboard("Baldosa", root, sprite, center + (fy ? -anchor : anchor), IsoView.FootprintWidth(1, 1, cs) * 1.012f);
                    sr.flipX = fx;
                    sr.flipY = fy;
                    sr.sortingOrder = -100;
                    if (Count(mask) >= 3)
                    {
                        // El cruce de 4 ya trae semáforos dibujados; en los de 3 se agrega uno en la esquina
                        if (mask != (E | N | W | S))
                        {
                            var light = IsoView.Load("Gemini/Props/semaforo");
                            if (light != null)
                                IsoView.Billboard("Semaforo", root, light, new Vector3(0.12f, 0, 0.12f) * cs,
                                    light.rect.width / 0.75f / 512f * IsoView.FootprintWidth(1, 1, cs) * 0.5f);
                        }
                        root.gameObject.AddComponent<TrafficMark>();
                        TrafficLightCount++;
                    }
                    return;
                }
            }
            if (roadMats[mask] == null) roadMats[mask] = IsoView.NewMaterial(Color.white, RoadTexture(mask));
            var tile = IsoView.FlatRect("Asfalto", root, 0, 0, cs, cs, 0.02f, roadMats[mask]);
            tile.GetComponent<MeshRenderer>().receiveShadows = true;

            if (Count(mask) >= 3)
            {
                // Semáforo automático en la esquina del cruce (la más cercana a la cámara)
                var t = new GameObject("Semaforo").transform;
                t.SetParent(root, false);
                t.localPosition = new Vector3(0.12f * cs, 0, 0.12f * cs);
                float h = 1.1f * cs;
                Piece(PrimitiveType.Cylinder, t, new Vector3(0, h * 0.5f, 0), new Vector3(0.06f * cs, h * 0.5f, 0.06f * cs), pole);
                var head = Piece(PrimitiveType.Cube, t, new Vector3(0, h + 0.2f * cs, 0), new Vector3(0.16f * cs, 0.42f * cs, 0.16f * cs), pole);
                head.transform.localRotation = Quaternion.Euler(0, IsoView.Yaw, 0);
                var lamps = new Renderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var l = Piece(PrimitiveType.Sphere, t, new Vector3(0, h + (0.33f - i * 0.13f) * cs, 0) - new Vector3(0.07f, 0, 0.07f) * cs,
                        Vector3.one * 0.1f * cs, lampOff);
                    lamps[i] = l.GetComponent<Renderer>();
                }
                var tl = t.gameObject.AddComponent<TrafficLight>();
                tl.Init(lamps, lampOff, (root.localPosition.x + root.localPosition.z) * 0.37f);
                TrafficLightCount++;
            }
        }

        static readonly Color Asphalt = new Color(0.36f, 0.37f, 0.41f);
        static readonly Color Sidewalk = new Color(0.84f, 0.86f, 0.9f);
        static readonly Color Curb = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color Yellow = new Color(0.98f, 0.8f, 0.2f);

        /// <summary>Textura de la calle según hacia dónde sigue (E, N, O, S).</summary>
        static Texture2D RoadTexture(int mask)
        {
            const int R = 32;
            var tex = new Texture2D(R, R, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[R * R];
            for (int j = 0; j < R; j++)
                for (int i = 0; i < R; i++)
                {
                    var c = Asphalt;
                    // Un poco de ruido para que no se vea plano
                    float n = ((i * 7 + j * 13) % 5) * 0.006f;
                    c = new Color(c.r + n, c.g + n, c.b + n);
                    bool sideW = (mask & W) == 0 && i < 6, sideE = (mask & E) == 0 && i >= R - 6;
                    bool sideS = (mask & S) == 0 && j < 6, sideN = (mask & N) == 0 && j >= R - 6;
                    // Esquinas de vereda en los cruces, aunque ese lado siga
                    bool corner = (i < 6 || i >= R - 6) && (j < 6 || j >= R - 6);
                    if (sideW || sideE || sideS || sideN || corner)
                    {
                        bool edge = (sideW && i == 5) || (sideE && i == R - 6) || (sideS && j == 5) || (sideN && j == R - 6);
                        c = edge ? Curb : Sidewalk;
                    }
                    px[j * R + i] = c;
                }

            int count = Count(mask);
            if (count >= 3)
            {
                // Sendas peatonales en cada salida del cruce
                for (int k = 8; k < R - 8; k += 3)
                    for (int t = 1; t < 5; t++)
                    {
                        if ((mask & W) != 0) { px[k * R + t] = Color.white; px[(k + 1) * R + t] = Color.white; }
                        if ((mask & E) != 0) { px[k * R + (R - 1 - t)] = Color.white; px[(k + 1) * R + (R - 1 - t)] = Color.white; }
                        if ((mask & S) != 0) { px[t * R + k] = Color.white; px[t * R + k + 1] = Color.white; }
                        if ((mask & N) != 0) { px[(R - 1 - t) * R + k] = Color.white; px[(R - 1 - t) * R + k + 1] = Color.white; }
                    }
            }
            else
            {
                // Línea amarilla punteada del centro hacia cada lado donde sigue la calle
                for (int k = 0; k < R / 2; k++)
                {
                    if ((k / 4) % 2 == 1) continue;
                    for (int w = 15; w <= 16; w++)
                    {
                        if ((mask & E) != 0) px[w * R + (R / 2 + k)] = Yellow;
                        if ((mask & W) != 0) px[w * R + (R / 2 - 1 - k)] = Yellow;
                        if ((mask & N) != 0) px[(R / 2 + k) * R + w] = Yellow;
                        if ((mask & S) != 0) px[(R / 2 - 1 - k) * R + w] = Yellow;
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ---------------- Cercos ----------------

        void BuildFence(Transform root, int mask)
        {
            var fence = IsoView.Load("Gemini/Props/cerco-tablas");
            if (fence != null)
            {
                // Cerco de tablas nevado: a lo largo de x (espejado) o de z
                float width = IsoView.FootprintWidth(1, 1, cs) * 0.62f;
                var center = new Vector3(0.5f, 0, 0.5f) * cs;
                bool alongX = (mask & (E | W)) != 0, alongZ = (mask & (N | S)) != 0;
                if (alongX) IsoView.Billboard("Cerco", root, fence, center, width).flipX = true;
                if (alongZ || !alongX) IsoView.Billboard("Cerco", root, fence, center, width);
                return;
            }
            var c = new Vector3(0.5f, 0, 0.5f) * cs;
            float postH = 0.5f * cs;
            Piece(PrimitiveType.Cube, root, c + Vector3.up * postH * 0.5f, new Vector3(0.12f * cs, postH, 0.12f * cs), wood);
            Piece(PrimitiveType.Cube, root, c + Vector3.up * (postH + 0.02f * cs), new Vector3(0.15f * cs, 0.05f * cs, 0.15f * cs), snowCap);
            if (mask == 0) mask = E | W; // suelto: un tramo derecho
            void Rails(Vector3 dir)
            {
                var mid = c + dir * cs * 0.25f;
                var size = new Vector3(Mathf.Abs(dir.x) > 0 ? 0.5f * cs : 0.06f * cs, 0.06f * cs, Mathf.Abs(dir.z) > 0 ? 0.5f * cs : 0.06f * cs);
                Piece(PrimitiveType.Cube, root, mid + Vector3.up * postH * 0.45f, size, wood);
                Piece(PrimitiveType.Cube, root, mid + Vector3.up * postH * 0.85f, size, wood);
                Piece(PrimitiveType.Cube, root, mid + Vector3.up * (postH * 0.85f + 0.04f * cs), new Vector3(size.x, 0.03f * cs, size.z), snowCap);
            }
            if ((mask & E) != 0) Rails(Vector3.right);
            if ((mask & W) != 0) Rails(Vector3.left);
            if ((mask & N) != 0) Rails(Vector3.forward);
            if ((mask & S) != 0) Rails(Vector3.back);
        }

        static GameObject Piece(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }

    /// <summary>Marca una esquina con semáforo (en el estilo nuevo el semáforo es parte del dibujo).</summary>
    public class TrafficMark : MonoBehaviour { }

    /// <summary>Semáforo: rojo, verde y amarillo, cada uno a su tiempo.</summary>
    public class TrafficLight : MonoBehaviour
    {
        Renderer[] lamps;
        Material off;
        static Material[] on;
        float t;
        int state = -1;

        public void Init(Renderer[] lamps, Material off, float offset)
        {
            this.lamps = lamps;
            this.off = off;
            t = offset;
            if (on != null && on[0] != null) return;
            on = new[]
            {
                IsoView.NewMaterial(new Color(1f, 0.2f, 0.15f)),
                IsoView.NewMaterial(new Color(1f, 0.8f, 0.1f)),
                IsoView.NewMaterial(new Color(0.2f, 0.95f, 0.35f)),
            };
            foreach (var m in on) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m.color * 0.8f); }
        }

        void Update()
        {
            if (lamps == null) return;
            t += Time.deltaTime;
            float cycle = t % 9f;
            int s = cycle < 4f ? 0 : cycle < 8f ? 2 : 1; // rojo 4s, verde 4s, amarillo 1s
            if (s == state) return;
            state = s;
            for (int i = 0; i < 3; i++) lamps[i].sharedMaterial = i == s ? on[i] : off;
        }
    }
}
