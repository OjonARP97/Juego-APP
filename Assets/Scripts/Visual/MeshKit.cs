using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoApp
{
    /// <summary>
    /// Arma modelos por código juntando cajas, techos, cilindros y esferas en una sola malla por material.
    /// Así un edificio entero se dibuja en pocas llamadas (va rápido en el celular) y las texturas
    /// (ladrillo, revoque, asfalto...) se repiten a escala real en vez de estirarse.
    /// </summary>
    public class MeshKit
    {
        class Part
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
        readonly List<Material> order = new List<Material>();

        /// <summary>Cuántas unidades del mundo mide 1 unidad local (para que la textura quede a escala).</summary>
        public float WorldScale = 1f;

        /// <summary>Mueve y gira todo lo que se agrega desde ahora (para armar varias cosas en una sola malla).</summary>
        public Matrix4x4 Placement = Matrix4x4.identity;

        Vector3 Tp(Vector3 v) => Placement.MultiplyPoint3x4(v);
        Vector3 Tn(Vector3 n) => Placement.MultiplyVector(n).normalized;

        Part Get(Material m)
        {
            if (!parts.TryGetValue(m, out var p))
            {
                p = new Part();
                parts[m] = p;
                order.Add(m);
            }
            return p;
        }

        /// <summary>Cara de 4 puntos (en orden, vistos de frente: abajo-izq, abajo-der, arriba-der, arriba-izq).</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile)
        {
            var p = Get(m);
            int i = p.V.Count;
            var n = Vector3.Cross(d - a, b - a).normalized;
            float w = (b - a).magnitude * WorldScale / tile, h = (d - a).magnitude * WorldScale / tile;
            p.V.Add(Tp(a)); p.V.Add(Tp(b)); p.V.Add(Tp(c)); p.V.Add(Tp(d));
            p.N.Add(Tn(n)); p.N.Add(Tn(n)); p.N.Add(Tn(n)); p.N.Add(Tn(n));
            p.UV.Add(new Vector2(0, 0)); p.UV.Add(new Vector2(w, 0)); p.UV.Add(new Vector2(w, h)); p.UV.Add(new Vector2(0, h));
            p.T.Add(i); p.T.Add(i + 2); p.T.Add(i + 1);
            p.T.Add(i); p.T.Add(i + 3); p.T.Add(i + 2);
        }

        public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, float tile)
        {
            var p = Get(m);
            int i = p.V.Count;
            var n = Vector3.Cross(c - a, b - a).normalized;
            float w = (b - a).magnitude * WorldScale / tile;
            float h = Vector3.Cross(b - a, c - a).magnitude / Mathf.Max(0.0001f, (b - a).magnitude) * WorldScale / tile;
            float cx = Vector3.Dot(c - a, (b - a).normalized) * WorldScale / tile;
            p.V.Add(Tp(a)); p.V.Add(Tp(b)); p.V.Add(Tp(c));
            p.N.Add(Tn(n)); p.N.Add(Tn(n)); p.N.Add(Tn(n));
            p.UV.Add(new Vector2(0, 0)); p.UV.Add(new Vector2(w, 0)); p.UV.Add(new Vector2(cx, h));
            p.T.Add(i); p.T.Add(i + 2); p.T.Add(i + 1);
        }

        /// <summary>Caja con base en y = bottom (no en el centro), girada en Y.</summary>
        public void Box(Material m, Vector3 baseCenter, Vector3 size, float tile = 1f, float yaw = 0f, bool bottomFace = false)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            float x = size.x * 0.5f, y = size.y, z = size.z * 0.5f;
            Vector3 P(float px, float py, float pz) => baseCenter + r * new Vector3(px, py, pz);
            var p000 = P(-x, 0, -z); var p100 = P(x, 0, -z); var p110 = P(x, y, -z); var p010 = P(-x, y, -z);
            var p001 = P(-x, 0, z); var p101 = P(x, 0, z); var p111 = P(x, y, z); var p011 = P(-x, y, z);
            Quad(m, p000, p100, p110, p010, tile); // frente (-z)
            Quad(m, p101, p001, p011, p111, tile); // atrás (+z)
            Quad(m, p001, p000, p010, p011, tile); // izquierda (-x)
            Quad(m, p100, p101, p111, p110, tile); // derecha (+x)
            Quad(m, p010, p110, p111, p011, tile); // arriba
            if (bottomFace) Quad(m, p001, p101, p100, p000, tile);
        }

        /// <summary>Techo a dos aguas: la cumbrera va a lo largo del eje X local (yaw gira todo el techo).</summary>
        public void Gable(Material roof, Material wall, Vector3 baseCenter, float width, float depth, float height, float overhang, float tile, float yaw = 0f)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            var c = baseCenter;
            Vector3 P(float px, float py, float pz) => c + r * new Vector3(px, py, pz);
            float x = width * 0.5f + overhang, z = depth * 0.5f + overhang;
            var fl = P(-x, 0, -z); var fr = P(x, 0, -z); var bl = P(-x, 0, z); var br = P(x, 0, z);
            var rl = P(-x, height, 0); var rr = P(x, height, 0);
            Quad(roof, fl, fr, rr, rl, tile);
            Quad(roof, br, bl, rl, rr, tile);
            Quad(roof, fr, fl, bl, br, tile); // parte de abajo del alero
            // Frontones (paredes triangulares)
            float wx = width * 0.5f, wz = depth * 0.5f, gh = height * (wz / z);
            Tri(wall, P(-wx, 0, wz), P(-wx, 0, -wz), P(-wx, gh, 0), tile);
            Tri(wall, P(wx, 0, -wz), P(wx, 0, wz), P(wx, gh, 0), tile);
        }

        /// <summary>Techo en diente de sierra (fábricas): dientes a lo largo de Z, con vidrio mirando a -X.</summary>
        public void Sawtooth(Material roof, Material glass, Material wall, Vector3 baseCenter, float width, float depth, float toothHeight, int teeth, float tile)
        {
            float dx = width / teeth, zd = depth * 0.5f, y0 = baseCenter.y;
            for (int i = 0; i < teeth; i++)
            {
                float x0 = baseCenter.x - width * 0.5f + i * dx, x1 = x0 + dx;
                var a = new Vector3(x1, y0, baseCenter.z - zd); var b = new Vector3(x1, y0, baseCenter.z + zd);
                var cTop = new Vector3(x0, y0 + toothHeight, baseCenter.z + zd); var dTop = new Vector3(x0, y0 + toothHeight, baseCenter.z - zd);
                Quad(roof, a, b, cTop, dTop, tile);
                Quad(glass, new Vector3(x0, y0, baseCenter.z + zd), new Vector3(x0, y0, baseCenter.z - zd), dTop, cTop, tile);
                Tri(wall, new Vector3(x0, y0, baseCenter.z - zd), new Vector3(x1, y0, baseCenter.z - zd), dTop, tile);
                Tri(wall, b, new Vector3(x0, y0, baseCenter.z + zd), cTop, tile);
            }
        }

        public void Cylinder(Material m, Vector3 baseCenter, float radius, float height, int seg = 12, float tile = 1f, float topRadius = -1f)
        {
            if (topRadius < 0) topRadius = radius;
            var p = Get(m);
            float circ = 2 * Mathf.PI * radius * WorldScale / tile;
            int start = p.V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                p.V.Add(Tp(baseCenter + dir * radius)); p.N.Add(Tn(dir)); p.UV.Add(new Vector2(circ * i / seg, 0));
                p.V.Add(Tp(baseCenter + dir * topRadius + Vector3.up * height)); p.N.Add(Tn(dir)); p.UV.Add(new Vector2(circ * i / seg, height * WorldScale / tile));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                p.T.Add(a); p.T.Add(a + 1); p.T.Add(a + 2);
                p.T.Add(a + 1); p.T.Add(a + 3); p.T.Add(a + 2);
            }
            // Tapa de arriba
            int c0 = p.V.Count;
            p.V.Add(Tp(baseCenter + Vector3.up * height)); p.N.Add(Tn(Vector3.up)); p.UV.Add(Vector2.zero);
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                p.V.Add(Tp(baseCenter + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * topRadius + Vector3.up * height));
                p.N.Add(Tn(Vector3.up));
                p.UV.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * topRadius * WorldScale / tile);
            }
            for (int i = 0; i < seg; i++) { p.T.Add(c0); p.T.Add(c0 + i + 2); p.T.Add(c0 + i + 1); }
        }

        /// <summary>Esfera achatada o estirada (copas de árboles, arbustos). bumpy = qué tan irregular.</summary>
        public void Blob(Material m, Vector3 center, Vector3 radius, int seed = 0, float bumpy = 0.12f, int rings = 7, int seg = 10)
        {
            var p = Get(m);
            int start = p.V.Count;
            var rnd = new System.Random(seed);
            var noise = new float[(rings + 1) * (seg + 1)];
            for (int i = 0; i < noise.Length; i++) noise[i] = 1f + ((float)rnd.NextDouble() - 0.5f) * 2f * bumpy;
            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings, phi = v * Mathf.PI;
                for (int s = 0; s <= seg; s++)
                {
                    float th = (float)s / seg * Mathf.PI * 2;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float k = (r == 0 || r == rings) ? 1f : noise[r * (seg + 1) + (s == seg ? 0 : s)];
                    p.V.Add(Tp(center + Vector3.Scale(dir * k, radius)));
                    p.N.Add(Tn(Vector3.Scale(dir, new Vector3(1 / radius.x, 1 / radius.y, 1 / radius.z)).normalized));
                    p.UV.Add(new Vector2((float)s / seg * 2, v));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = start + r * (seg + 1) + s, b = a + seg + 1;
                    p.T.Add(a); p.T.Add(a + 1); p.T.Add(b);
                    p.T.Add(a + 1); p.T.Add(b + 1); p.T.Add(b);
                }
        }

        /// <summary>Crea los objetos con las mallas armadas (uno por material) dentro de parent.</summary>
        public Transform Build(Transform parent, string name, bool castShadows = true)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            foreach (var m in order)
            {
                var p = parts[m];
                if (p.V.Count == 0) continue;
                var mesh = new Mesh { name = name + "_" + m.name };
                if (p.V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(p.V);
                mesh.SetNormals(p.N);
                mesh.SetUVs(0, p.UV);
                mesh.SetTriangles(p.T, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(m.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return root;
        }
    }
}
