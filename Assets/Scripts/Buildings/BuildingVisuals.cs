using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Arma el modelo 3D de cada edificio por código, con texturas de fotos (ladrillo, revoque, tejas, chapa)
    /// y detalles: ventanas con marco, balcones, toldos, carteles, techos y equipos en la terraza.
    /// Si más adelante hay modelos hechos en Blender, se reemplaza este archivo sin tocar el resto del juego.
    /// </summary>
    public static class BuildingVisuals
    {
        /// <summary>
        /// Crea el cuerpo del edificio. Afuera, las medidas están en "casilleros" (1 = todo el terreno
        /// del edificio) y el padre se escala con el tamaño real. Adentro el modelo se arma en metros
        /// del juego (un casillero mide GameManager.CellSize) para que las texturas queden a escala.
        /// </summary>
        public static Transform Create(BuildingDefinition def, Transform parent, Color? paint = null)
        {
            var body = new GameObject("Cuerpo").transform;
            body.SetParent(parent, false);

            float f = Footprint(def);
            var c = paint ?? def.Color; // Etapa 5: la pintura (skin) reemplaza el color de siempre
            var kit = new MeshKit();
            Draw(new Builder(kit, f, c, Seed(def)), def);

            var model = kit.Build(body, "Modelo");
            model.localScale = Vector3.one / f;
            return body;
        }

        static void Draw(Builder b, BuildingDefinition def)
        {
            switch (def.Category)
            {
                case BuildingCategory.CentralBank: b.Bank(); break;
                case BuildingCategory.Restaurant: b.Shop(restaurant: true); break;
                case BuildingCategory.Garage: b.Factory(garage: true); break;
                case BuildingCategory.Armory: b.Factory(armory: true); break;
                default:
                    switch (def.Shape)
                    {
                        case PlaceholderShape.House: b.House(); break;
                        case PlaceholderShape.Shop: b.Shop(big: def.Size > 1); break;
                        case PlaceholderShape.Factory: b.Factory(); break;
                        case PlaceholderShape.Tower: b.Tower(); break;
                    }
                    break;
            }
        }

        /// <summary>
        /// Agrega un edificio de decoración (no se puede tocar) a una malla grande, ya ubicado en el mundo.
        /// Se usa para los barrios de alrededor de la ciudad. yaw = hacia dónde mira el frente.
        /// </summary>
        public static void AddFiller(MeshKit kit, BuildingDefinition def, Vector3 position, float yaw, Color color, int seed)
        {
            var old = kit.Placement;
            kit.Placement = old * Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
            Draw(new Builder(kit, Footprint(def), color, seed), def);
            kit.Placement = old;
        }

        static float Footprint(BuildingDefinition def) => def.Size * GameManager.CellSize;

        static int Seed(BuildingDefinition def)
        {
            int s = 17;
            foreach (char ch in def.Id) s = s * 31 + ch;
            return s & 0x7FFFFFFF;
        }

        /// <summary>Altura del techo de cada edificio (en casilleros), para poner adornos y la moneda arriba.</summary>
        public static float RoofHeight(BuildingDefinition def)
        {
            float f = Footprint(def);
            bool big = def.Size > 1;
            float world;
            switch (def.Category)
            {
                case BuildingCategory.CentralBank: world = 2.7f; break;
                case BuildingCategory.Restaurant: world = 2.05f; break;
                case BuildingCategory.Garage:
                case BuildingCategory.Armory: world = 1.6f; break;
                default:
                    switch (def.Shape)
                    {
                        case PlaceholderShape.House: world = 1.72f; break;
                        case PlaceholderShape.Shop: world = big ? 1.45f : 1.6f; break;
                        case PlaceholderShape.Factory: world = big ? 1.85f : 1.32f; break;
                        default: world = 3.23f; break;
                    }
                    break;
            }
            return world / f;
        }

        /// <summary>Altura del techo según la forma, para un edificio de 1 casillero.</summary>
        public static float RoofHeight(PlaceholderShape shape)
        {
            switch (shape)
            {
                case PlaceholderShape.House: return 0.88f;
                case PlaceholderShape.Shop: return 0.85f;
                case PlaceholderShape.Factory: return 0.72f;
                case PlaceholderShape.Tower: return 1.62f;
            }
            return 0.8f;
        }

        /// <summary>Arma cada tipo de edificio con piezas (en metros del juego, centrado y con el frente hacia -Z).</summary>
        class Builder
        {
            readonly MeshKit k;
            readonly float f;      // lado del terreno del edificio
            readonly Color c;      // color principal (o pintura)
            readonly System.Random rnd;
            const float Lot = 0.06f; // altura de la vereda / terreno

            public Builder(MeshKit kit, float footprint, Color color, int seed)
            {
                k = kit; f = footprint; c = color; rnd = new System.Random(seed);
            }

            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            Material WallPaint => Look.Mat(Look.Plaster, Look.Soften(c, 0.25f), 0.05f);

            // ---------- piezas comunes ----------

            void Sidewalk() => k.Box(Look.SidewalkMat, Vector3.zero, new Vector3(f, Lot, f), 0.9f);

            void Yard()
            {
                k.Box(Look.Mat(Look.Grass, new Color(0.72f, 0.85f, 0.6f), 0.02f), Vector3.zero, new Vector3(f, Lot, f), 2.5f);
            }

            /// <summary>Ventana con marco, vidrio, cruz y alféizar. pos = centro de la ventana sobre la pared; yaw = hacia dónde mira la pared (0 = -Z).</summary>
            void Window(Vector3 pos, float yaw, float w, float h, bool cross = true, Material glass = null)
            {
                var r = Quaternion.Euler(0, yaw, 0);
                var outV = r * Vector3.back;
                var down = Vector3.down;
                k.Box(Look.Frame, pos + down * (h * 0.5f + 0.035f) + outV * 0.008f, new Vector3(w + 0.07f, h + 0.07f, 0.016f), 1f, yaw);
                k.Box(glass ?? Look.Glass, pos + down * (h * 0.5f) + outV * 0.02f, new Vector3(w, h, 0.01f), 1f, yaw);
                if (cross)
                {
                    k.Box(Look.Frame, pos + down * (h * 0.5f) + outV * 0.028f, new Vector3(0.02f, h, 0.008f), 1f, yaw);
                    k.Box(Look.Frame, pos + down * 0.01f + outV * 0.028f + Vector3.up * (h * 0.12f), new Vector3(w, 0.02f, 0.008f), 1f, yaw);
                }
                k.Box(Look.ConcreteMat, pos + down * (h * 0.5f + 0.06f) + outV * 0.035f, new Vector3(w + 0.1f, 0.035f, 0.075f), 0.5f, yaw);
            }

            /// <summary>Fila de ventanas sobre una cara de una caja (center = centro de la base de la caja).</summary>
            void WindowRow(Vector3 center, float width, float depth, float y, int cols, float w, float h, bool allSides = true, bool cross = true)
            {
                for (int side = 0; side < 4; side++)
                {
                    if (!allSides && side > 1) break;
                    float yaw = side == 0 ? 0 : side == 1 ? 90 : side == 2 ? 180 : -90;
                    float span = (side % 2 == 0) ? width : depth;
                    float off = (side % 2 == 0) ? depth * 0.5f : width * 0.5f;
                    var r = Quaternion.Euler(0, yaw, 0);
                    for (int i = 0; i < cols; i++)
                    {
                        float t = (i + 0.5f) / cols - 0.5f;
                        var p = center + r * new Vector3(t * span, 0, -off) + Vector3.up * y;
                        Window(p, yaw, w, h, cross);
                    }
                }
            }

            void Door(Vector3 bottomCenter, float yaw, float w, float h, Material mat = null)
            {
                var outV = Quaternion.Euler(0, yaw, 0) * Vector3.back;
                k.Box(Look.Frame, bottomCenter + outV * 0.008f, new Vector3(w + 0.06f, h + 0.04f, 0.016f), 1f, yaw);
                k.Box(mat ?? Look.Wood, bottomCenter + outV * 0.02f, new Vector3(w, h, 0.015f), 0.6f, yaw);
            }

            void Parapet(Vector3 baseCenter, float w, float d, float h, Material m)
            {
                float t = 0.06f;
                k.Box(m, baseCenter + new Vector3(0, 0, -d * 0.5f + t * 0.5f), new Vector3(w, h, t), 1f);
                k.Box(m, baseCenter + new Vector3(0, 0, d * 0.5f - t * 0.5f), new Vector3(w, h, t), 1f);
                k.Box(m, baseCenter + new Vector3(-w * 0.5f + t * 0.5f, 0, 0), new Vector3(t, h, d - 2 * t), 1f);
                k.Box(m, baseCenter + new Vector3(w * 0.5f - t * 0.5f, 0, 0), new Vector3(t, h, d - 2 * t), 1f);
            }

            /// <summary>Equipos de aire, tanque de agua y caja de escalera en una terraza.</summary>
            void RoofStuff(Vector3 baseCenter, float w, float d, bool tank)
            {
                int n = 1 + rnd.Next(3);
                for (int i = 0; i < n; i++)
                {
                    var p = baseCenter + new Vector3(R(-w * 0.3f, w * 0.3f), 0, R(-d * 0.3f, d * 0.3f));
                    k.Box(Look.Steel, p, new Vector3(0.22f, 0.14f, 0.18f), 0.5f);
                    k.Cylinder(Look.DarkMetal, p + new Vector3(0, 0.14f, 0), 0.06f, 0.01f, 10);
                }
                if (tank)
                {
                    var p = baseCenter + new Vector3(w * 0.22f, 0, d * 0.22f);
                    for (int i = 0; i < 4; i++)
                        k.Box(Look.DarkMetal, p + new Vector3((i % 2 - 0.5f) * 0.18f, 0, (i / 2 - 0.5f) * 0.18f), new Vector3(0.03f, 0.18f, 0.03f), 1f);
                    k.Cylinder(Look.Plain(new Color(0.85f, 0.85f, 0.82f), 0.3f), p + Vector3.up * 0.18f, 0.15f, 0.28f, 14);
                    k.Box(Look.ConcreteMat, baseCenter + new Vector3(-w * 0.2f, 0, d * 0.15f), new Vector3(0.36f, 0.3f, 0.3f), 0.8f);
                }
            }

            void Bush(Vector3 p, float s)
            {
                var g = rnd.Next(2) == 0 ? new Color(0.24f, 0.42f, 0.2f) : new Color(0.3f, 0.48f, 0.22f);
                k.Blob(Look.Plain(g, 0.05f), p + Vector3.up * s * 0.6f, new Vector3(s, s * 0.75f, s), rnd.Next(), 0.18f, 5, 8);
            }

            // ---------- casa ----------
            public void House()
            {
                Yard();
                float w = f * 0.68f, d = f * 0.52f, h = f * 0.56f;
                var bc = new Vector3(-f * 0.02f, Lot, f * 0.1f);
                // camino de la puerta
                k.Box(Look.SidewalkMat, new Vector3(-w * 0.22f, Lot, -f * 0.33f), new Vector3(0.32f, 0.012f, f * 0.36f), 0.6f);
                // zócalo de ladrillo y paredes
                k.Box(Look.Mat(Look.Brick, Color.white, 0.05f), bc, new Vector3(w + 0.03f, 0.16f, d + 0.03f), 0.9f);
                k.Box(WallPaint, bc + Vector3.up * 0.16f, new Vector3(w, h - 0.16f, d), 1.4f);
                // techo de tejas con chimenea
                k.Gable(Look.RoofTileMat, WallPaint, bc + Vector3.up * h, w, d, f * 0.27f, 0.12f, 1.1f);
                k.Box(Look.Mat(Look.Brick, Color.white, 0.05f), bc + new Vector3(w * 0.28f, h, d * 0.18f), new Vector3(0.16f, f * 0.36f, 0.16f), 0.9f);
                k.Box(Look.ConcreteMat, bc + new Vector3(w * 0.28f, h + f * 0.36f, d * 0.18f), new Vector3(0.2f, 0.04f, 0.2f), 0.5f);
                // puerta, ventanas y alero de la entrada
                float zf = bc.z - d * 0.5f;
                Door(new Vector3(bc.x - w * 0.22f, Lot + 0.05f, zf), 0, 0.24f, 0.46f);
                k.Box(Look.ConcreteMat, new Vector3(bc.x - w * 0.22f, Lot, zf - 0.08f), new Vector3(0.4f, 0.05f, 0.16f), 0.5f);
                Window(new Vector3(bc.x + w * 0.2f, Lot + 0.42f, zf), 0, 0.34f, 0.3f);
                Window(new Vector3(bc.x - w * 0.22f, Lot + h * 0.8f, zf), 0, 0.26f, 0.24f);
                Window(new Vector3(bc.x + w * 0.2f, Lot + h * 0.8f, zf), 0, 0.26f, 0.24f);
                float xl = bc.x - w * 0.5f;
                Window(new Vector3(xl, Lot + 0.42f, bc.z - d * 0.15f), 90, 0.3f, 0.28f);
                Window(new Vector3(xl, Lot + h * 0.8f, bc.z + d * 0.15f), 90, 0.24f, 0.22f);
                Window(new Vector3(bc.x + w * 0.5f, Lot + 0.42f, bc.z), -90, 0.3f, 0.28f);
                Window(new Vector3(bc.x, Lot + 0.42f, bc.z + d * 0.5f), 180, 0.3f, 0.28f);
                // cerco bajo y plantas
                var hedge = Look.Plain(new Color(0.22f, 0.38f, 0.18f), 0.05f);
                k.Box(hedge, new Vector3(f * 0.2f, Lot, -f * 0.46f), new Vector3(f * 0.5f, 0.14f, 0.1f), 1f);
                k.Box(hedge, new Vector3(-f * 0.44f, Lot, -f * 0.46f), new Vector3(f * 0.1f, 0.14f, 0.1f), 1f);
                Bush(new Vector3(bc.x + w * 0.42f, Lot, zf - 0.12f), 0.13f);
                Bush(new Vector3(bc.x - w * 0.47f, Lot, zf - 0.1f), 0.11f);
                Bush(new Vector3(f * 0.4f, Lot, f * 0.38f), 0.18f);
            }

            // ---------- edificio de departamentos ----------
            public void Tower()
            {
                Sidewalk();
                float w = f * 0.78f, d = f * 0.78f;
                int floors = 6;
                float ground = 0.5f, fh = 0.42f, h = ground + floors * fh;
                var bc = new Vector3(0, Lot, f * 0.04f);
                var brick = Look.Mat(Look.Brick, Color.white, 0.05f);
                // planta baja de ladrillo con entrada vidriada
                k.Box(brick, bc, new Vector3(w, ground, d), 0.9f);
                k.Box(WallPaint, bc + Vector3.up * ground, new Vector3(w, h - ground, d), 1.6f);
                float zf = bc.z - d * 0.5f;
                Door(new Vector3(bc.x, Lot, zf), 0, 0.42f, 0.4f, Look.GlassDark);
                k.Box(Look.DarkMetal, new Vector3(bc.x, Lot + 0.44f, zf - 0.12f), new Vector3(0.6f, 0.03f, 0.25f), 1f);
                Window(new Vector3(bc.x - w * 0.32f, Lot + 0.36f, zf), 0, 0.3f, 0.26f, false);
                Window(new Vector3(bc.x + w * 0.32f, Lot + 0.36f, zf), 0, 0.3f, 0.26f, false);
                var band = Look.ConcreteMat;
                for (int i = 0; i < floors; i++)
                {
                    float y = ground + i * fh;
                    k.Box(band, bc + Vector3.up * y, new Vector3(w + 0.03f, 0.04f, d + 0.03f), 0.8f);
                    WindowRow(bc + Vector3.up * (Lot * 0), w, d, y + fh * 0.78f, 3, 0.26f, 0.26f);
                    // balcones al frente
                    var bp = new Vector3(bc.x, bc.y + y, zf - 0.13f);
                    k.Box(band, bp, new Vector3(w * 0.42f, 0.04f, 0.26f), 0.6f);
                    k.Box(Look.GlassDark, bp + new Vector3(0, 0.04f, -0.12f), new Vector3(w * 0.42f, 0.16f, 0.015f), 1f);
                    k.Box(Look.DarkMetal, bp + new Vector3(0, 0.2f, -0.12f), new Vector3(w * 0.42f, 0.02f, 0.025f), 1f);
                }
                k.Box(band, bc + Vector3.up * h, new Vector3(w + 0.04f, 0.05f, d + 0.04f), 0.8f);
                Parapet(bc + Vector3.up * (h + 0.05f), w, d, 0.1f, Look.ConcreteMat);
                k.Box(Look.Mat(Look.Concrete, new Color(0.6f, 0.6f, 0.6f), 0.05f), bc + Vector3.up * (h + 0.05f), new Vector3(w - 0.1f, 0.01f, d - 0.1f), 1f);
                RoofStuff(bc + Vector3.up * (h + 0.05f), w, d, true);
                Bush(new Vector3(-f * 0.44f, Lot, -f * 0.44f), 0.12f);
            }

            // ---------- locales (kiosco, supermercado, restaurante) ----------
            public void Shop(bool big = false, bool restaurant = false)
            {
                Sidewalk();
                float w = f * (big || restaurant ? 0.86f : 0.82f), d = f * 0.72f;
                var bc = new Vector3(0, Lot, f * 0.1f);
                float gh = big ? 1.25f : 0.78f;      // planta baja (local)
                float uh = restaurant ? 1.05f : big ? 0f : 0.62f; // pisos de arriba
                float h = gh + uh;
                var brick = Look.Mat(Look.Brick, Color.white, 0.05f);
                var wall = restaurant ? brick : WallPaint;
                float zf = bc.z - d * 0.5f;

                k.Box(wall, bc, new Vector3(w, h, d), restaurant ? 0.9f : 1.4f);
                // vidriera
                float vw = w * (big ? 0.84f : 0.72f), vh = gh * 0.62f;
                k.Box(Look.DarkMetal, new Vector3(bc.x, Lot + 0.06f, zf - 0.01f), new Vector3(vw + 0.06f, vh + 0.06f, 0.02f), 1f);
                k.Box(Look.Glass, new Vector3(bc.x, Lot + 0.09f, zf - 0.025f), new Vector3(vw, vh, 0.01f), 1f);
                int mull = big ? 5 : 3;
                for (int i = 1; i < mull; i++)
                    k.Box(Look.DarkMetal, new Vector3(bc.x - vw * 0.5f + vw * i / mull, Lot + 0.09f, zf - 0.033f), new Vector3(0.025f, vh, 0.01f), 1f);
                // cartel con "letras"
                float sy = Lot + gh * 0.74f;
                k.Box(Look.Plain(new Color(0.12f, 0.12f, 0.14f), 0.4f), new Vector3(bc.x, sy, zf - 0.04f), new Vector3(vw * 0.8f, gh * 0.16f, 0.05f), 1f);
                for (int i = 0; i < 6; i++)
                    k.Box(Look.Plain(Color.Lerp(c, Color.white, 0.5f), 0.5f), new Vector3(bc.x - vw * 0.3f + vw * 0.6f * i / 5f, sy + gh * 0.04f, zf - 0.07f),
                        new Vector3(vw * 0.07f, gh * 0.08f, 0.01f), 1f);
                // toldo inclinado
                float ay = Lot + gh * 0.68f, aw = vw + 0.1f, ad = big ? 0.5f : 0.38f;
                var aw0 = new Vector3(bc.x - aw * 0.5f, ay, zf - 0.02f); var aw1 = new Vector3(bc.x + aw * 0.5f, ay, zf - 0.02f);
                var aw2 = new Vector3(bc.x + aw * 0.5f, ay - 0.16f, zf - ad); var aw3 = new Vector3(bc.x - aw * 0.5f, ay - 0.16f, zf - ad);
                var awn = Look.Plain(c, 0.15f);
                k.Quad(awn, aw3, aw2, aw1, aw0, 1f);
                k.Quad(awn, aw0, aw1, aw2, aw3, 1f);
                k.Box(awn, aw3 + new Vector3(aw * 0.5f, -0.08f, 0), new Vector3(aw, 0.08f, 0.012f), 1f);
                // costado con ventanas
                Window(new Vector3(bc.x - w * 0.5f, Lot + gh * 0.55f, bc.z), 90, 0.32f, 0.3f);
                if (uh > 0)
                {
                    k.Box(Look.ConcreteMat, bc + Vector3.up * gh, new Vector3(w + 0.03f, 0.05f, d + 0.03f), 0.8f);
                    int rows = restaurant ? 2 : 1;
                    for (int r = 0; r < rows; r++)
                        WindowRow(bc, w, d, gh + (r + 0.78f) * (uh / rows), restaurant ? 4 : 2, 0.26f, 0.28f);
                }
                k.Box(Look.ConcreteMat, bc + Vector3.up * h, new Vector3(w + 0.05f, 0.06f, d + 0.05f), 0.8f);
                Parapet(bc + Vector3.up * (h + 0.06f), w, d, 0.08f, Look.ConcreteMat);
                RoofStuff(bc + Vector3.up * (h + 0.06f), w, d, false);

                if (restaurant)
                {
                    // mesas afuera con sombrillas
                    for (int i = 0; i < 3; i++)
                    {
                        var p = new Vector3(-f * 0.3f + i * f * 0.3f, Lot, -f * 0.4f);
                        k.Cylinder(Look.DarkMetal, p, 0.02f, 0.2f, 6);
                        k.Cylinder(Look.Plain(new Color(0.95f, 0.94f, 0.9f), 0.3f), p + Vector3.up * 0.2f, 0.12f, 0.015f, 12);
                        k.Cylinder(Look.Steel, p + Vector3.up * 0.2f, 0.012f, 0.32f, 6);
                        k.Cylinder(Look.Plain(i % 2 == 0 ? c : new Color(0.95f, 0.94f, 0.9f), 0.15f), p + Vector3.up * 0.46f, 0.3f, 0.1f, 12, 1f, 0.02f);
                        for (int s = -1; s <= 1; s += 2)
                            k.Box(Look.Wood, p + new Vector3(s * 0.17f, 0, 0), new Vector3(0.08f, 0.12f, 0.08f), 0.5f);
                    }
                }
                else if (big)
                {
                    // carritos y plantas en la entrada
                    Bush(new Vector3(-f * 0.42f, Lot, -f * 0.42f), 0.14f);
                    Bush(new Vector3(f * 0.42f, Lot, -f * 0.42f), 0.14f);
                    for (int i = 0; i < 4; i++)
                        k.Box(Look.Steel, new Vector3(f * 0.25f + i * 0.09f, Lot, -f * 0.4f), new Vector3(0.07f, 0.12f, 0.14f), 0.4f);
                }
            }

            // ---------- fábricas, garage y armería ----------
            public void Factory(bool garage = false, bool armory = false)
            {
                k.Box(Look.ConcreteMat, Vector3.zero, new Vector3(f, Lot, f), 1.5f);
                bool big = f > 2.5f;
                float w = f * 0.82f, d = f * 0.62f, h = big ? 1.35f : 0.95f;
                var bc = new Vector3(f * 0.04f, Lot, f * 0.14f);
                float zf = bc.z - d * 0.5f;
                var metalWall = Look.Mat(Look.Metal, armory ? new Color(0.55f, 0.58f, 0.5f) : Look.Soften(c, 0.3f), 0.25f, 0.3f);
                var wall = armory ? Look.Mat(Look.Concrete, new Color(0.68f, 0.68f, 0.64f), 0.05f) : metalWall;
                k.Box(Look.ConcreteMat, bc, new Vector3(w + 0.02f, 0.14f, d + 0.02f), 1f);
                k.Box(wall, bc + Vector3.up * 0.14f, new Vector3(w, h - 0.14f, d), armory ? 1.4f : 0.6f);
                // techo
                var roof = Look.Mat(Look.Metal, new Color(0.62f, 0.64f, 0.66f), 0.3f, 0.4f);
                if (garage || armory)
                {
                    k.Box(Look.ConcreteMat, bc + Vector3.up * h, new Vector3(w + 0.06f, 0.06f, d + 0.06f), 0.8f);
                    Parapet(bc + Vector3.up * (h + 0.06f), w, d, 0.1f, armory ? wall : Look.ConcreteMat);
                    RoofStuff(bc + Vector3.up * (h + 0.06f), w, d, false);
                }
                else
                {
                    k.Sawtooth(roof, Look.Glass, wall, bc + Vector3.up * h, w, d, big ? 0.42f : 0.3f, big ? 5 : 3, 0.6f);
                }

                // portones
                int doors = garage ? 3 : 1;
                float dw = garage ? w * 0.24f : w * 0.32f, dh = h * (garage ? 0.6f : 0.62f);
                for (int i = 0; i < doors; i++)
                {
                    float x = bc.x + (doors == 1 ? w * 0.15f : (i - 1) * w * 0.3f);
                    k.Box(Look.DarkMetal, new Vector3(x, Lot, zf - 0.008f), new Vector3(dw + 0.06f, dh + 0.04f, 0.016f), 1f);
                    k.Box(Look.Mat(Look.Metal, new Color(0.82f, 0.82f, 0.8f), 0.3f, 0.2f), new Vector3(x, Lot, zf - 0.02f), new Vector3(dw, dh, 0.012f), 0.25f);
                    k.Box(Look.Plain(new Color(0.9f, 0.75f, 0.15f), 0.3f), new Vector3(x, Lot, zf - 0.15f), new Vector3(dw, 0.005f, 0.05f), 1f);
                }

                if (garage)
                {
                    // cartel grande y un auto esperando
                    k.Box(Look.Plain(new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f), 0.4f), new Vector3(bc.x, Lot + h * 0.72f, zf - 0.03f), new Vector3(w * 0.7f, h * 0.18f, 0.04f), 1f);
                    for (int i = 0; i < 7; i++)
                        k.Box(Look.Plain(Color.white, 0.4f), new Vector3(bc.x - w * 0.27f + w * 0.54f * i / 6f, Lot + h * 0.76f, zf - 0.055f), new Vector3(w * 0.05f, h * 0.08f, 0.01f), 1f);
                    Car(new Vector3(-f * 0.22f, Lot, -f * 0.36f), Look.Plain(new Color(0.75f, 0.1f, 0.1f), 0.75f, 0.4f));
                }
                else
                {
                    // oficina de ladrillo adelante a la izquierda
                    var brick = Look.Mat(Look.Brick, Color.white, 0.05f);
                    float ow = w * 0.38f, od = f * 0.2f, oh = h * 0.7f;
                    var oc = new Vector3(bc.x - w * 0.31f, Lot, zf - od * 0.5f);
                    k.Box(brick, oc, new Vector3(ow, oh, od), 0.9f);
                    k.Box(Look.ConcreteMat, oc + Vector3.up * oh, new Vector3(ow + 0.04f, 0.04f, od + 0.04f), 0.8f);
                    Window(new Vector3(oc.x, Lot + oh * 0.62f, oc.z - od * 0.5f), 0, ow * 0.6f, oh * 0.32f, true);
                    Window(new Vector3(oc.x - ow * 0.5f, Lot + oh * 0.62f, oc.z), 90, od * 0.55f, oh * 0.32f, false);
                    // ventanas altas de la nave
                    for (int i = 0; i < (big ? 4 : 2); i++)
                        Window(new Vector3(bc.x - w * 0.5f, Lot + h * 0.72f, bc.z - d * 0.3f + i * d * 0.6f / Mathf.Max(1, (big ? 3 : 1))), 90, 0.32f, 0.14f, false);
                }

                if (armory)
                {
                    // mástil con bandera y bolsas de arena
                    var pole = new Vector3(-f * 0.42f, Lot, -f * 0.42f);
                    k.Cylinder(Look.Steel, pole, 0.02f, 1.5f, 8);
                    k.Box(Look.Plain(new Color(0.45f, 0.65f, 0.9f), 0.2f), pole + new Vector3(0.22f, 1.18f, 0), new Vector3(0.42f, 0.09f, 0.01f), 1f);
                    k.Box(Look.Plain(Color.white, 0.2f), pole + new Vector3(0.22f, 1.27f, 0), new Vector3(0.42f, 0.09f, 0.01f), 1f);
                    k.Box(Look.Plain(new Color(0.45f, 0.65f, 0.9f), 0.2f), pole + new Vector3(0.22f, 1.36f, 0), new Vector3(0.42f, 0.09f, 0.01f), 1f);
                    for (int i = 0; i < 8; i++)
                        k.Blob(Look.Plain(new Color(0.62f, 0.55f, 0.4f), 0.05f), new Vector3(f * 0.12f + (i % 4) * 0.2f, Lot + 0.06f + (i / 4) * 0.1f, -f * 0.44f),
                            new Vector3(0.11f, 0.06f, 0.08f), i, 0.08f, 4, 6);
                }
                else if (!garage)
                {
                    // chimenea y tambores
                    var ch = new Vector3(bc.x + w * 0.36f, Lot, bc.z + d * 0.3f);
                    k.Cylinder(Look.Mat(Look.Brick, Color.white, 0.05f), ch, 0.14f, h + (big ? 1.6f : 1.1f), 12, 0.9f, 0.1f);
                    k.Cylinder(Look.DarkMetal, ch + Vector3.up * (h + (big ? 1.6f : 1.1f)), 0.11f, 0.06f, 12);
                    for (int i = 0; i < 3; i++)
                        k.Cylinder(Look.Plain(i == 1 ? new Color(0.2f, 0.35f, 0.6f) : new Color(0.65f, 0.25f, 0.15f), 0.4f, 0.3f),
                            new Vector3(f * 0.3f + i * 0.13f, Lot, -f * 0.4f), 0.055f, 0.16f, 10);
                }
            }

            void Car(Vector3 p, Material paint)
            {
                k.Box(paint, p + Vector3.up * 0.05f, new Vector3(0.44f, 0.11f, 0.2f), 1f, 90);
                k.Box(Look.GlassDark, p + new Vector3(0, 0.16f, 0.02f), new Vector3(0.24f, 0.08f, 0.18f), 1f, 90);
                for (int i = 0; i < 4; i++)
                    k.Cylinder(Look.Plain(new Color(0.08f, 0.08f, 0.08f), 0.2f), p + new Vector3((i % 2 - 0.5f) * 0.21f, 0, (i / 2 - 0.5f) * 0.28f), 0.05f, 0.1f, 8);
            }

            // ---------- banco central ----------
            public void Bank()
            {
                k.Box(Look.Mat(Look.Concrete, new Color(0.88f, 0.86f, 0.82f), 0.1f), Vector3.zero, new Vector3(f, Lot, f), 1.2f);
                var marble = Look.Mat(Look.Plaster, Look.Soften(c, 0.7f), 0.35f);
                var stone = Look.Mat(Look.Concrete, new Color(0.9f, 0.88f, 0.84f), 0.15f);
                float w = f * 0.8f, d = f * 0.62f;
                var bc = new Vector3(0, Lot, f * 0.1f);
                // escalinata
                for (int i = 0; i < 4; i++)
                    k.Box(stone, new Vector3(0, Lot + i * 0.06f, bc.z - d * 0.5f - 0.36f + i * 0.08f), new Vector3(w * 0.7f, 0.06f, 0.4f), 0.8f);
                // podio y cuerpo
                k.Box(stone, bc, new Vector3(w + 0.1f, 0.26f, d + 0.1f), 1f);
                float h = 1.75f;
                k.Box(marble, bc + new Vector3(0, 0.26f, 0.24f), new Vector3(w, h, d - 0.48f), 1.2f);
                // columnas
                float zc = bc.z - d * 0.5f + 0.18f;
                for (int i = 0; i < 6; i++)
                {
                    float x = -w * 0.42f + i * w * 0.84f / 5f;
                    k.Box(stone, new Vector3(x, Lot + 0.26f, zc), new Vector3(0.2f, 0.06f, 0.2f), 1f);
                    k.Cylinder(marble, new Vector3(x, Lot + 0.32f, zc), 0.08f, h - 0.12f, 14, 1.2f, 0.07f);
                    k.Box(stone, new Vector3(x, Lot + 0.2f + h, zc), new Vector3(0.2f, 0.06f, 0.2f), 1f);
                }
                // dintel, frontón y techo
                k.Box(stone, bc + Vector3.up * (0.26f + h), new Vector3(w + 0.08f, 0.24f, d + 0.08f), 1f);
                k.Box(Look.Plain(new Color(0.78f, 0.62f, 0.2f), 0.6f, 0.8f), new Vector3(0, Lot + 0.33f + h, bc.z - d * 0.5f - 0.045f), new Vector3(w * 0.5f, 0.08f, 0.01f), 1f);
                k.Gable(Look.Mat(Look.Metal, new Color(0.5f, 0.6f, 0.58f), 0.3f, 0.4f), stone, bc + Vector3.up * (0.5f + h), d + 0.08f, w + 0.08f, 0.38f, 0.06f, 0.8f, 90);
                // puerta de bronce y ventanas
                Door(new Vector3(0, Lot + 0.26f, bc.z - d * 0.5f + 0.48f), 0, 0.36f, 0.75f, Look.Plain(new Color(0.55f, 0.4f, 0.18f), 0.6f, 0.8f));
                for (int i = -1; i <= 1; i += 2)
                    Window(new Vector3(i * w * 0.3f, Lot + 1.2f, bc.z - d * 0.5f + 0.48f), 0, 0.24f, 0.5f);
                for (int i = 0; i < 3; i++)
                    Window(new Vector3(-w * 0.5f, Lot + 1.2f, bc.z - d * 0.15f + i * d * 0.3f), 90, 0.22f, 0.5f);
                // faroles
                for (int i = -1; i <= 1; i += 2)
                {
                    var p = new Vector3(i * w * 0.48f, Lot, -f * 0.44f);
                    k.Cylinder(Look.DarkMetal, p, 0.025f, 0.6f, 8);
                    k.Blob(Look.Plain(new Color(1f, 0.95f, 0.8f), 0.6f), p + Vector3.up * 0.65f, new Vector3(0.06f, 0.08f, 0.06f), i, 0f, 5, 8);
                }
            }
        }

        /// <summary>Etapa 5: adorno de cofre arriba del edificio (boceto con cubos). Solo decora.</summary>
        public static void AddDecor(BuildingDefinition def, Transform body, SkinDefinition skin)
        {
            var root = new GameObject("Adorno").transform;
            root.SetParent(body, false);
            float y = RoofHeight(def);
            var c = skin.Color;
            var gray = new Color(0.45f, 0.45f, 0.5f);
            switch (skin.Decor)
            {
                case DecorShape.Flag:
                    Part(PrimitiveType.Cube, root, new Vector3(0.3f, y + 0.25f, 0.3f), new Vector3(0.03f, 0.5f, 0.03f), gray);
                    Part(PrimitiveType.Cube, root, new Vector3(0.3f, y + 0.42f, 0.2f), new Vector3(0.02f, 0.14f, 0.2f), c);
                    Part(PrimitiveType.Cube, root, new Vector3(0.3f, y + 0.42f, 0.2f), new Vector3(0.025f, 0.05f, 0.2f), Color.white);
                    break;
                case DecorShape.Plants:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Part(PrimitiveType.Cylinder, root, new Vector3(i * 0.42f, 0.06f, -0.45f), new Vector3(0.12f, 0.06f, 0.12f), new Color(0.6f, 0.35f, 0.2f));
                        Part(PrimitiveType.Sphere, root, new Vector3(i * 0.42f, 0.18f, -0.45f), new Vector3(0.16f, 0.16f, 0.16f), c);
                    }
                    break;
                case DecorShape.Antenna:
                    Part(PrimitiveType.Cylinder, root, new Vector3(-0.2f, y + 0.25f, 0.2f), new Vector3(0.03f, 0.25f, 0.03f), c);
                    Part(PrimitiveType.Sphere, root, new Vector3(-0.2f, y + 0.52f, 0.2f), new Vector3(0.07f, 0.07f, 0.07f), Color.red);
                    Part(PrimitiveType.Cylinder, root, new Vector3(-0.2f, y + 0.08f, 0.2f), new Vector3(0.2f, 0.02f, 0.2f), c, new Vector3(30, 0, 0));
                    break;
                case DecorShape.Lights:
                    var colors = new[] { Color.red, Color.yellow, Color.green, new Color(0.3f, 0.6f, 1f), new Color(1f, 0.4f, 0.9f) };
                    for (int i = 0; i < 9; i++)
                        Part(PrimitiveType.Sphere, root, new Vector3(-0.44f + i * 0.11f, y - 0.05f - Mathf.Sin(i / 8f * Mathf.PI) * 0.06f, -0.46f),
                            new Vector3(0.06f, 0.06f, 0.06f), colors[i % colors.Length]);
                    break;
                case DecorShape.NeonSign:
                    Part(PrimitiveType.Cube, root, new Vector3(0, y + 0.18f, 0), new Vector3(0.6f, 0.22f, 0.04f), new Color(0.1f, 0.1f, 0.15f));
                    Part(PrimitiveType.Cube, root, new Vector3(0, y + 0.18f, -0.03f), new Vector3(0.5f, 0.06f, 0.02f), c);
                    Part(PrimitiveType.Cube, root, new Vector3(0, y + 0.03f, 0), new Vector3(0.03f, 0.1f, 0.03f), gray);
                    break;
                case DecorShape.Statue:
                    Part(PrimitiveType.Cube, root, new Vector3(0, y + 0.05f, 0), new Vector3(0.22f, 0.1f, 0.22f), new Color(0.85f, 0.85f, 0.85f));
                    Part(PrimitiveType.Capsule, root, new Vector3(0, y + 0.25f, 0), new Vector3(0.1f, 0.12f, 0.1f), c);
                    Part(PrimitiveType.Sphere, root, new Vector3(0, y + 0.43f, 0), new Vector3(0.09f, 0.09f, 0.09f), c);
                    break;
            }
        }

        /// <summary>Crea una pieza (cubo, cilindro...) sin colisionador, con un color.</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            SetColor(go, color);
            return go;
        }

        public static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;
        }

        /// <summary>Pinta todas las piezas de un objeto con un color (para la vista previa verde/roja).</summary>
        public static void TintAll(GameObject root, Color color)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.material.color = color;
        }
    }
}
