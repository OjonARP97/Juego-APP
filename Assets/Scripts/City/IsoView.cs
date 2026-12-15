using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Vista isométrica 2D: la cámara mira siempre desde el mismo ángulo (no gira), y los dibujos
    /// (sprites) se paran mirando a la cámara, apoyados en la punta de abajo del rombo de su terreno.
    /// También carga los dibujos de Assets/Resources/Valdoria y arma mallas planas simples.
    /// </summary>
    public static class IsoView
    {
        /// <summary>30 grados: el rombo del piso queda el doble de ancho que de alto (2:1).</summary>
        public const float ClassicPitch = 30f;
        /// <summary>Isométrico "verdadero" (35,26 grados): el rombo queda de alto = ancho x 0,577, como los dibujos nuevos de Gemini.</summary>
        public const float TruePitch = 35.264f;
        public const float Yaw = 45f;
        public static float Pitch { get; private set; } = TruePitch;
        public static Quaternion Rotation { get; private set; } = Quaternion.Euler(TruePitch, Yaw, 0);

        /// <summary>Cambia el ángulo de la cámara (los dibujos que se creen después miran con el ángulo nuevo).</summary>
        public static void SetPitch(float pitch)
        {
            Pitch = pitch;
            Rotation = Quaternion.Euler(pitch, Yaw, 0);
        }

        /// <summary>Dirección "derecha" de la pantalla, sobre el piso.</summary>
        public static readonly Vector3 ScreenRight = new Vector3(1, 0, -1).normalized;
        /// <summary>Dirección "arriba" del dibujo (perpendicular a la mirada de la cámara).</summary>
        public static Vector3 SpriteUp => Rotation * Vector3.up;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly HashSet<string> missing = new HashSet<string>();

        /// <summary>
        /// Carpeta de dibujos del país donde estás (Resources/Gemini = Valdoria, Resources/Paises/NovaVerde, ...).
        /// Cada dibujo se busca primero en la carpeta del país y, si no está, se usa el de Valdoria.
        /// </summary>
        public static string ArtFolder { get; private set; } = WorldCatalog.ValdoriaArt;

        /// <summary>Cambia el país de los dibujos. Lo que se cree después usa los dibujos del país nuevo.</summary>
        public static void SetArtFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder)) folder = WorldCatalog.ValdoriaArt;
            if (folder == ArtFolder) return;
            ArtFolder = folder;
            cache.Clear();
        }

        /// <summary>El mismo dibujo en la carpeta del país donde estás ("Gemini/Piso/cruce" -> "Paises/NovaVerde/Piso/cruce"), o null en Valdoria.</summary>
        public static string CountryPath(string geminiPath)
        {
            const string g = WorldCatalog.ValdoriaArt + "/";
            if (ArtFolder == WorldCatalog.ValdoriaArt || geminiPath == null || !geminiPath.StartsWith(g)) return null;
            return ArtFolder + "/" + geminiPath.Substring(g.Length);
        }

        /// <summary>Carga una imagen entera (por ejemplo el fondo pintado), primero la del país y si no la de Valdoria.</summary>
        public static Texture2D LoadTexture(string geminiPath)
        {
            var own = CountryPath(geminiPath);
            Texture2D tex = own != null ? Resources.Load<Texture2D>(own) : null;
            return tex != null ? tex : Resources.Load<Texture2D>(geminiPath);
        }

        /// <summary>Carga un dibujo de Resources (por ejemplo "Valdoria/Edificios/casa-n1-cabana"). Null si no existe.</summary>
        public static Sprite Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (cache.TryGetValue(path, out var s)) return s;
            // Dibujos nuevos (estilo Gemini): si hay uno para este edificio o decoración, se usa ese.
            // Si el país donde estás tiene su propia versión (Resources/Paises/...), va primero.
            var gemini = GeminiPath(path) ?? (path.StartsWith(WorldCatalog.ValdoriaArt + "/") ? path : null);
            var own = CountryPath(gemini);
            if (own != null)
            {
                s = Resources.Load<Sprite>(own);
                if (s != null) { cache[path] = s; return s; }
            }
            if (gemini != null && gemini != path)
            {
                s = Resources.Load<Sprite>(gemini);
                if (s != null) { cache[path] = s; return s; }
            }
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                // Por si Unity lo importó como textura común: se arma el sprite a mano
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
            }
            if (s == null && missing.Add(path)) Debug.LogWarning("[Juego] Falta el dibujo " + path);
            cache[path] = s;
            return s;
        }

        /// <summary>
        /// Equivalente en Resources/Gemini de un dibujo viejo de Valdoria. Los edificios nuevos tienen un solo modelo,
        /// así que "casa-n4-iglu" pasa a "casa-n4".
        /// </summary>
        static string GeminiPath(string path)
        {
            const string b = "Valdoria/Edificios/", d = "Valdoria/Decoracion/";
            if (path.StartsWith(d)) return "Gemini/Decoracion/" + path.Substring(d.Length);
            if (!path.StartsWith(b)) return null;
            var name = path.Substring(b.Length);
            int n = name.IndexOf("-n");
            if (n < 0) return null;
            int end = name.IndexOf('-', n + 2);
            return "Gemini/Edificios/" + (end > 0 ? name.Substring(0, end) : name);
        }

        static Material spriteMaterial;

        /// <summary>Material sin luces (el de los dibujos 2D) con una textura: para pisos planos que se vean con sus colores tal cual.</summary>
        public static Material UnlitMaterial(Texture tex, Color? color = null)
        {
            if (spriteMaterial == null)
            {
                var tmp = new GameObject("tmp").AddComponent<SpriteRenderer>();
                spriteMaterial = tmp.sharedMaterial;
                tmp.gameObject.SetActive(false);
                Object.Destroy(tmp.gameObject);
            }
            return new Material(spriteMaterial) { mainTexture = tex, color = color ?? Color.white };
        }

        /// <summary>
        /// Posición (relativa al centro del terreno) donde se apoya el dibujo de algo que ocupa w x d casillas:
        /// la punta de abajo del rombo, corrida al medio de la pantalla si el terreno no es cuadrado.
        /// </summary>
        public static Vector3 AnchorOffset(int w, int d, float cellSize)
        {
            float k = (w + d) * 0.25f * cellSize;
            return new Vector3(-k, 0, -k);
        }

        /// <summary>Ancho en el mundo del rombo de un terreno de w x d casillas, visto por la cámara.</summary>
        public static float FootprintWidth(int w, int d, float cellSize) => (w + d) / Mathf.Sqrt(2f) * cellSize;

        /// <summary>
        /// Crea un dibujo parado mirando a la cámara, con el ancho pedido (en unidades del mundo).
        /// Devuelve el SpriteRenderer (su objeto ya está rotado y escalado).
        /// </summary>
        public static SpriteRenderer Billboard(string name, Transform parent, Sprite sprite, Vector3 localPos, float worldWidth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.rotation = Rotation;
            var sr = go.AddComponent<SpriteRenderer>();
            SetSprite(sr, sprite, worldWidth);
            return sr;
        }

        /// <summary>Cambia el dibujo manteniendo el ancho pedido.</summary>
        public static void SetSprite(SpriteRenderer sr, Sprite sprite, float worldWidth)
        {
            sr.sprite = sprite;
            float w = sprite != null ? sprite.bounds.size.x : 1f;
            float s = w > 0 ? worldWidth / w : 1f;
            sr.transform.localScale = new Vector3(s, s, s);
        }

        /// <summary>Alto en el mundo de un dibujo ya escalado.</summary>
        public static float WorldHeight(SpriteRenderer sr) =>
            sr != null && sr.sprite != null ? sr.sprite.bounds.size.y * sr.transform.localScale.y : 0f;

        // ---------------- Mallas planas ----------------

        static Material baseMaterial;

        /// <summary>Material estándar nuevo (copiado del de las formas básicas, que siempre está en el juego).</summary>
        public static Material NewMaterial(Color color, Texture tex = null)
        {
            if (baseMaterial == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                baseMaterial = tmp.GetComponent<Renderer>().sharedMaterial;
                tmp.SetActive(false);
                Object.Destroy(tmp);
            }
            // La luz del sol más la luz ambiente aclaran casi 1,4 veces: se compensa para que los colores
            // se vean como se eligieron (si no, la nieve y el hielo quedan todos blancos)
            var lit = new Color(color.r * 0.72f, color.g * 0.72f, color.b * 0.72f, color.a);
            var m = new Material(baseMaterial) { color = lit };
            if (tex != null) m.mainTexture = tex;
            m.SetFloat("_Glossiness", 0f);
            return m;
        }

        static Mesh unitQuad;

        /// <summary>Cuadrado plano de 1 x 1 apoyado en el piso (de (0,0) a (1,1) en x,z), mirando hacia arriba.</summary>
        public static Mesh UnitQuad
        {
            get
            {
                if (unitQuad != null) return unitQuad;
                unitQuad = new Mesh { name = "PisoUnitario" };
                unitQuad.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 0, 1), new Vector3(0, 0, 1) };
                unitQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                unitQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                unitQuad.RecalculateNormals();
                unitQuad.RecalculateBounds();
                return unitQuad;
            }
        }

        /// <summary>Rectángulo plano sobre el piso, de (x0,z0) a (x1,z1) en el mundo, a la altura y.</summary>
        public static GameObject FlatRect(string name, Transform parent, float x0, float z0, float x1, float z1, float y, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x0, y, z0);
            go.transform.localScale = new Vector3(x1 - x0, 1, z1 - z0);
            go.AddComponent<MeshFilter>().sharedMesh = UnitQuad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static Mesh pyramid;

        /// <summary>Pirámide de 4 lados (base 1 x 1, alto 1) para las montañas.</summary>
        public static Mesh Pyramid
        {
            get
            {
                if (pyramid != null) return pyramid;
                var top = new Vector3(0, 1, 0);
                var c = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
                var verts = new List<Vector3>();
                var tris = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    int n = verts.Count;
                    verts.Add(c[i]); verts.Add(top); verts.Add(c[(i + 1) % 4]);
                    tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                }
                pyramid = new Mesh { name = "Piramide" };
                pyramid.SetVertices(verts);
                pyramid.SetTriangles(tris, 0);
                pyramid.RecalculateNormals();
                pyramid.RecalculateBounds();
                return pyramid;
            }
        }
    }
}
