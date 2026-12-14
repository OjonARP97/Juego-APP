using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Cómo se ve cada edificio: el dibujo 2D isométrico de Valdoria (Assets/Resources/Valdoria),
    /// con accesorios en los niveles del medio. Las formas simples con cubos quedan de respaldo
    /// (si falta un dibujo) y para las piezas 3D chicas (adornos, monedas, carreras).
    /// </summary>
    public static class BuildingVisuals
    {
        /// <summary>
        /// Arma el cuerpo de un edificio o decoración con su dibujo de Valdoria (2D isométrico):
        /// un objeto "Cuerpo" con el "Dibujo" parado mirando a la cámara, apoyado en la punta de abajo del terreno.
        /// Si falta el dibujo, usa las formas simples de antes.
        /// </summary>
        public static Transform CreateDrawing(BuildingDefinition def, string model, int level, Transform parent, float cellSize, out SpriteRenderer drawing)
        {
            drawing = null;
            var sprite = IsoView.Load(def.SpritePath(model, level));
            if (sprite == null)
            {
                var placeholder = Create(def, parent);
                float fp = def.Size * cellSize;
                placeholder.localScale = new Vector3(fp, fp, fp);
                return placeholder;
            }
            var body = new GameObject("Cuerpo").transform;
            body.SetParent(parent, false);
            int w = def.SizeX, d = def.SizeZ;
            // Las decoraciones chicas se dibujan un poco más angostas que su casilla, para que respiren
            float width = IsoView.FootprintWidth(w, d, cellSize) * (def.IsDecoration && w == 1 && d == 1 ? 0.9f : 1f);
            drawing = IsoView.Billboard("Dibujo", body, sprite, IsoView.AnchorOffset(w, d, cellSize), width);
            return body;
        }

        /// <summary>
        /// Crea el cuerpo del edificio con formas simples (lo que se usaba antes de los dibujos).
        /// Las medidas están en "casilleros" (1 = un casillero) y el padre se escala con el tamaño real.
        /// </summary>
        public static Transform Create(BuildingDefinition def, Transform parent, Color? paint = null)
        {
            var body = new GameObject("Cuerpo").transform;
            body.SetParent(parent, false);

            var c = paint ?? def.Color; // Etapa 5: la pintura (skin) reemplaza el color de siempre
            var dark = c * 0.6f; dark.a = 1f;
            var white = new Color(0.95f, 0.95f, 0.95f);

            switch (def.Shape)
            {
                case PlaceholderShape.House:
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.3f, 0), new Vector3(0.75f, 0.6f, 0.75f), c);
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.62f, 0), new Vector3(0.55f, 0.55f, 0.8f), new Color(0.75f, 0.25f, 0.2f), new Vector3(0, 0, 45));
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.15f, -0.38f), new Vector3(0.18f, 0.3f, 0.02f), new Color(0.4f, 0.25f, 0.15f));
                    break;

                case PlaceholderShape.Shop:
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.35f, 0), new Vector3(0.85f, 0.7f, 0.85f), c);
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.5f, -0.48f), new Vector3(0.85f, 0.06f, 0.2f), white, new Vector3(-20, 0, 0));
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.78f, -0.3f), new Vector3(0.6f, 0.15f, 0.05f), dark);
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.2f, -0.43f), new Vector3(0.5f, 0.3f, 0.02f), new Color(0.6f, 0.85f, 0.95f));
                    break;

                case PlaceholderShape.Factory:
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.85f), c);
                    Part(PrimitiveType.Cube, body, new Vector3(-0.2f, 0.65f, 0), new Vector3(0.4f, 0.12f, 0.85f), dark);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.28f, 0.85f, 0.2f), new Vector3(0.15f, 0.3f, 0.15f), new Color(0.35f, 0.3f, 0.3f));
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.2f, -0.43f), new Vector3(0.35f, 0.4f, 0.02f), new Color(0.3f, 0.3f, 0.3f));
                    break;

                case PlaceholderShape.Tower:
                    Part(PrimitiveType.Cube, body, new Vector3(0, 0.75f, 0), new Vector3(0.7f, 1.5f, 0.7f), c);
                    Part(PrimitiveType.Cube, body, new Vector3(0, 1.55f, 0), new Vector3(0.75f, 0.1f, 0.75f), dark);
                    for (int i = 0; i < 4; i++)
                        Part(PrimitiveType.Cube, body, new Vector3(0, 0.3f + i * 0.33f, -0.36f), new Vector3(0.5f, 0.12f, 0.02f), new Color(0.6f, 0.85f, 0.95f));
                    break;
            }
            return body;
        }

        /// <summary>
        /// Accesorios chicos compartidos que se suman en los niveles del medio (2-3, 5-6, 8-9), encima del mismo dibujo:
        /// un farol al subir un nivel y además una bandera al subir dos. Así cada nivel se nota sin dibujar 10 versiones.
        /// </summary>
        public static void AddLevelAccessories(BuildingDefinition def, int level, Transform body, float cellSize)
        {
            if (def.IsDecoration) return;
            int extra = level - BuildingDefinition.DrawingTier(level);
            if (extra <= 0) return;
            var root = new GameObject("Accesorios").transform;
            root.SetParent(body, false);
            int w = def.SizeX, d = def.SizeZ;
            var front = IsoView.AnchorOffset(w, d, cellSize);
            float spread = Mathf.Min(w, d) * cellSize * 0.42f;
            // Un poco hacia la cámara, para que queden delante del dibujo
            var toCamera = new Vector3(-0.25f, 0, -0.25f) * cellSize;
            float size = cellSize * 0.32f * Mathf.Min(w, d);
            var lamp = IsoView.Load("Valdoria/Decoracion/farol-n1");
            if (lamp != null) IsoView.Billboard("Farol", root, lamp, front + toCamera - IsoView.ScreenRight * spread, size);
            if (extra >= 2)
            {
                var flag = IsoView.Load("Valdoria/Decoracion/bandera-n1");
                if (flag != null) IsoView.Billboard("Bandera", root, flag, front + toCamera + IsoView.ScreenRight * spread, size);
            }
        }

        /// <summary>Altura del techo de cada forma (en casilleros), para poner adornos arriba.</summary>
        public static float RoofHeight(PlaceholderShape shape)
        {
            switch (shape)
            {
                case PlaceholderShape.House: return 0.82f;
                case PlaceholderShape.Shop: return 0.7f;
                case PlaceholderShape.Factory: return 0.6f;
                case PlaceholderShape.Tower: return 1.6f;
            }
            return 0.7f;
        }

        /// <summary>Etapa 5: adorno de cofre arriba del edificio (boceto con cubos). Solo decora.</summary>
        public static void AddDecor(BuildingDefinition def, Transform body, SkinDefinition skin, float cellSize)
        {
            var root = new GameObject("Adorno").transform;
            root.SetParent(body, false);
            // Con los dibujos 2D el adorno va delante del edificio, en el piso (en las formas simples, arriba del techo)
            bool drawing = body.Find("Dibujo") != null;
            float footprint = Mathf.Min(def.SizeX, def.SizeZ) * cellSize;
            if (drawing)
            {
                root.localPosition = IsoView.AnchorOffset(def.SizeX, def.SizeZ, cellSize) + new Vector3(-0.15f, 0, -0.15f) * footprint;
                root.localScale = Vector3.one * footprint * 0.6f;
            }
            float y = drawing ? 0f : RoofHeight(def.Shape);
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
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is SpriteRenderer sr) sr.color = color;
                else r.material.color = color;
            }
        }
    }
}
