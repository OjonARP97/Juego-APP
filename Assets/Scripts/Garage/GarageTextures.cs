using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Texturas dibujadas por código para el taller en 3D (ladrillo, madera, piedra, piso, nieve...).
    /// Se hacen una sola vez y son chiquitas: se repiten sobre las paredes.
    /// </summary>
    public static class GarageTextures
    {
        static Texture2D brick, wood, stone, floor, snow, pegboard, blueprint;

        public static Texture2D Brick => brick != null ? brick : brick = Make(128, 128, BrickPixel);
        public static Texture2D Wood => wood != null ? wood : wood = Make(128, 128, WoodPixel);
        public static Texture2D Stone => stone != null ? stone : stone = Make(128, 64, StonePixel);
        public static Texture2D Floor => floor != null ? floor : floor = Make(128, 128, FloorPixel);
        public static Texture2D Snow => snow != null ? snow : snow = Make(64, 64, SnowPixel);
        public static Texture2D Pegboard => pegboard != null ? pegboard : pegboard = Make(64, 64, PegPixel);
        public static Texture2D Blueprint => blueprint != null ? blueprint : blueprint = Make(64, 64, BlueprintPixel);

        static Texture2D Make(int w, int h, System.Func<int, int, Color32> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x, y);
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Número "al azar" fijo para cada (x, y) entre 0 y 1.</summary>
        static float Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        static Color32 Shade(int r, int g, int b, float k)
        {
            return new Color32((byte)Mathf.Clamp(r * k, 0, 255), (byte)Mathf.Clamp(g * k, 0, 255), (byte)Mathf.Clamp(b * k, 0, 255), 255);
        }

        // Ladrillo terracota con junta clara
        static Color32 BrickPixel(int x, int y)
        {
            int row = y / 16;
            int xs = x + (row % 2 == 0 ? 0 : 16);
            int col = (xs / 32) % 4;
            bool mortar = y % 16 < 2 || xs % 32 < 2;
            if (mortar) return Shade(214, 196, 170, 0.95f + Hash(x, y, 1) * 0.1f);
            float k = 0.85f + Hash(col, row, 2) * 0.3f + (Hash(x, y, 3) - 0.5f) * 0.08f;
            return Shade(176, 80, 54, k);
        }

        // Tablas de roble miel con veta
        static Color32 WoodPixel(int x, int y)
        {
            int plank = y / 32;
            if (y % 32 < 2) return new Color32(92, 54, 24, 255);
            float grain = Mathf.Sin((x + Hash(plank, 0, 4) * 200f) * 0.09f + Mathf.Sin(x * 0.023f + plank) * 3f + (y % 32) * 0.35f);
            float k = 0.9f + grain * 0.08f + Hash(plank, 1, 5) * 0.15f + (Hash(x, y, 6) - 0.5f) * 0.05f;
            return Shade(168, 107, 56, k);
        }

        // Piedra gris del zócalo
        static Color32 StonePixel(int x, int y)
        {
            int row = y / 32;
            int off = (int)(Hash(row, 7, 7) * 30);
            int xs = x + off;
            int block = xs / 36;
            bool gap = y % 32 < 3 || xs % 36 < 3;
            if (gap) return new Color32(74, 72, 68, 255);
            float k = 0.8f + Hash(block, row, 8) * 0.35f + (Hash(x, y, 9) - 0.5f) * 0.12f;
            return Shade(132, 130, 124, k);
        }

        // Piso de cemento claro con baldosas grandes
        static Color32 FloorPixel(int x, int y)
        {
            if (x % 64 < 2 || y % 64 < 2) return new Color32(146, 142, 134, 255);
            float k = 0.95f + (Hash(x, y, 10) - 0.5f) * 0.08f + (Hash(x / 16, y / 16, 11) - 0.5f) * 0.06f;
            return Shade(200, 196, 186, k);
        }

        static Color32 SnowPixel(int x, int y)
        {
            float k = 0.96f + (Hash(x, y, 12) - 0.5f) * 0.06f + (Hash(x / 8, y / 8, 13) - 0.5f) * 0.05f;
            return Shade(236, 243, 250, k);
        }

        // Tablero amarillo con agujeritos para colgar herramientas
        static Color32 PegPixel(int x, int y)
        {
            int dx = x % 8 - 4, dy = y % 8 - 4;
            if (dx * dx + dy * dy <= 2) return new Color32(90, 60, 25, 255);
            return Shade(214, 166, 74, 0.95f + (Hash(x, y, 14) - 0.5f) * 0.08f);
        }

        // Planos azules con líneas blancas
        static Color32 BlueprintPixel(int x, int y)
        {
            if (x % 16 == 0 || y % 16 == 0) return new Color32(140, 180, 235, 255);
            if ((x > 10 && x < 54 && (y == 20 || y == 44)) || (y > 20 && y < 44 && (x == 10 || x == 54))) return new Color32(245, 250, 255, 255);
            return new Color32(38, 88, 168, 255);
        }

        /// <summary>Cono (para montañas y pinos): base de radio 0.5 en y = 0 y punta en y = 1.</summary>
        public static Mesh Cone
        {
            get
            {
                if (cone != null) return cone;
                const int n = 8;
                var v = new Vector3[n * 6];
                var tris = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                    int k = i * 6;
                    // Costado (con caras planas, estilo dibujo)
                    v[k] = p0; v[k + 1] = Vector3.up; v[k + 2] = p1;
                    // Base
                    v[k + 3] = p0; v[k + 4] = p1; v[k + 5] = Vector3.zero;
                    for (int j = 0; j < 6; j++) tris[k + j] = k + j;
                }
                cone = new Mesh { name = "Cono", vertices = v, triangles = tris };
                cone.RecalculateNormals();
                cone.RecalculateBounds();
                return cone;
            }
        }
        static Mesh cone;
    }
}
