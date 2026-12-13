using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Materiales del estilo realista de la ciudad. Las texturas son fotos gratis de Poly Haven
    /// (licencia CC0, se pueden usar sin pedir permiso) guardadas en Assets/Resources/Texturas.
    /// Los materiales se comparten: el mismo color con la misma textura usa un solo material.
    /// </summary>
    public static class Look
    {
        // Nombres de las texturas (archivo en Resources/Texturas, sin extensión)
        public const string Asphalt = "asfalto";
        public const string Grass = "pasto";
        public const string Sidewalk = "vereda";
        public const string Brick = "ladrillo";
        public const string Plaster = "revoque";
        public const string RoofTiles = "tejas";
        public const string Concrete = "hormigon";
        public const string Metal = "chapa";

        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Shader standard;

        public static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!textures.TryGetValue(name, out var t))
            {
                t = Resources.Load<Texture2D>("Texturas/" + name);
                if (t == null) Debug.LogWarning("[Juego] Falta la textura " + name);
                else t.wrapMode = TextureWrapMode.Repeat;
                textures[name] = t;
            }
            return t;
        }

        static Shader Standard
        {
            get
            {
                if (standard != null) return standard;
                standard = Shader.Find("Standard");
                if (standard == null)
                {
                    // Respaldo: el material de una forma básica (siempre está en la versión web)
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    standard = tmp.GetComponent<Renderer>().sharedMaterial.shader;
                    Object.Destroy(tmp);
                }
                return standard;
            }
        }

        /// <summary>Material compartido. smooth = brillo (0 mate, 1 espejo), metal = cuánto parece metal.</summary>
        public static Material Mat(string tex, Color color, float smooth = 0.1f, float metal = 0f)
        {
            string key = $"{tex}|{ColorUtility.ToHtmlStringRGBA(color)}|{smooth:0.00}|{metal:0.00}";
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Standard) { name = (string.IsNullOrEmpty(tex) ? "liso" : tex) + "_" + ColorUtility.ToHtmlStringRGB(color) };
            m.color = color;
            var t = Tex(tex);
            if (t != null) m.mainTexture = t;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            materials[key] = m;
            return m;
        }

        /// <summary>Color liso (sin textura).</summary>
        public static Material Plain(Color color, float smooth = 0.1f, float metal = 0f) => Mat(null, color, smooth, metal);

        // Algunos materiales que se usan mucho
        public static Material Glass => Plain(new Color(0.42f, 0.55f, 0.66f), 0.92f, 0.35f);
        public static Material GlassDark => Plain(new Color(0.22f, 0.3f, 0.38f), 0.9f, 0.4f);
        public static Material Frame => Plain(new Color(0.93f, 0.92f, 0.89f), 0.3f);
        public static Material DarkMetal => Plain(new Color(0.22f, 0.23f, 0.25f), 0.5f, 0.6f);
        public static Material Steel => Plain(new Color(0.72f, 0.74f, 0.76f), 0.55f, 0.7f);
        public static Material Wood => Plain(new Color(0.42f, 0.28f, 0.17f), 0.25f);
        public static Material ConcreteMat => Mat(Concrete, new Color(0.8f, 0.79f, 0.76f), 0.05f);
        public static Material SidewalkMat => Mat(Sidewalk, new Color(0.92f, 0.9f, 0.86f), 0.08f);
        public static Material RoofTileMat => Mat(RoofTiles, new Color(0.95f, 0.85f, 0.8f), 0.15f);

        /// <summary>Mezcla un color con blanco (para que el revoque pintado no quede saturado).</summary>
        public static Color Soften(Color c, float k = 0.35f) => Color.Lerp(c, Color.white, k);
    }
}
