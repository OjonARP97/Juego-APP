using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Barrio de muestra con los dibujos nuevos (estilo Gemini, más realista), para ver cómo quedan dentro del juego.
    /// Se abre con "?demo=gemini" en la dirección del juego. No toca la partida: esconde la ciudad
    /// y arma el barrio aparte, con la cámara en isométrico verdadero (el ángulo de los dibujos nuevos).
    /// Piso: Assets/Resources/Gemini/Piso, edificios: Gemini/Edificios, decoración: Gemini/Decoracion, árboles y cosas de la calle: Gemini/Props,
    /// autos y gente: Gemini/Autos.
    /// </summary>
    public static class GeminiDemo
    {
        const int Size = 19;              // casillas del barrio (19 x 19)
        static readonly int[] RoadLines = { 4, 9, 14 };
        static readonly int[] Lots = { 0, 2, 5, 7, 10, 12, 15, 17 }; // lotes de 2 x 2 dentro de las manzanas de 4 x 4
        static readonly Color Background = new Color(0.93f, 0.94f, 0.96f);

        public static IEnumerator Run(GameManager gm)
        {
            yield return null;
            var grid = gm.City.Grid;

            // Se esconde la ciudad de siempre (no se borra nada)
            foreach (var r in grid.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            IsoView.SetPitch(IsoView.TruePitch);
            float cs = GameManager.CellSize;
            int c = CityMap.Center;
            var root = new GameObject("Barrio Gemini").transform;
            root.position = grid.AreaCenter(c - Size / 2, c - Size / 2, 1, 1); // centro de la casilla (0, 0) del barrio
            new Builder(root, cs, new System.Random(11)).Build();

            var cam = Object.FindFirstObjectByType<CityCamera>();
            if (cam != null)
            {
                cam.Cam.backgroundColor = Background;
                cam.LookAt(root.position + new Vector3((Size - 1) * 0.5f * cs, 0, (Size - 1) * 0.5f * cs));
                cam.SetZoom(16f);
            }

            yield return new WaitForSeconds(2f);
            Debug.Log("[Juego] Demo Gemini: foto");
            yield return new WaitForSeconds(3f);
            Debug.Log("[Juego] Demo Gemini lista");
        }

        class Builder
        {
            readonly Transform root;
            readonly float cs;
            readonly float tw; // ancho en pantalla (en el mundo) del rombo de una casilla
            readonly System.Random rnd;
            readonly HashSet<int> roads = new HashSet<int>(RoadLines);

            public Builder(Transform root, float cs, System.Random rnd)
            {
                this.root = root;
                this.cs = cs;
                this.rnd = rnd;
                tw = IsoView.FootprintWidth(1, 1, cs);
            }

            Vector3 Cell(float i, float j) => new Vector3(i * cs, 0, j * cs);
            float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            T Pick<T>(T[] arr) => arr[rnd.Next(arr.Length)];

            SpriteRenderer Put(string path, Vector3 pos, float width, bool flip = false, int order = 0, string name = null)
            {
                var sprite = IsoView.Load("Gemini/" + path);
                if (sprite == null) return null;
                var sr = IsoView.Billboard(name ?? path, root, sprite, pos, width);
                sr.flipX = flip;
                sr.sortingOrder = order;
                return sr;
            }

            /// <summary>Objetos sueltos (árboles, faroles, bancos): a la mitad de la escala de las hojas de dibujo.</summary>
            SpriteRenderer Prop(string name, Vector3 pos, float scale = 1f, bool flip = false)
            {
                var sprite = IsoView.Load("Gemini/Props/" + name);
                if (sprite == null) return null;
                float originalPx = sprite.rect.width / 0.75f; // se achicaron a 3/4 al copiarlos
                return Put("Props/" + name, pos, originalPx / 512f * tw * 0.5f * scale, flip);
            }

            /// <summary>Algo apoyado en un terreno de n x n casillas que empieza en (i, j).</summary>
            SpriteRenderer OnLot(string path, int i, int j, int n, bool flip = false)
            {
                var center = Cell(i + (n - 1) * 0.5f, j + (n - 1) * 0.5f);
                return Put(path, center + IsoView.AnchorOffset(n, n, cs), IsoView.FootprintWidth(n, n, cs), flip);
            }

            public void Build()
            {
                BuildGround();
                BuildLots();
                BuildStreetProps();
                BuildTraffic();
                BuildPeople();
            }

            void BuildGround()
            {
                // Una sola capa de nieve continua debajo de todo el barrio (sin baldosas de nieve sueltas)
                var snow = IsoView.Load("Gemini/Piso/nieve-fondo");
                if (snow != null)
                {
                    var go = new GameObject("Nieve");
                    go.transform.SetParent(root, false);
                    float m = 0.5f * cs;
                    var mesh = new Mesh();
                    mesh.vertices = new[]
                    {
                        new Vector3(-m, -0.02f, -m), new Vector3(-m, -0.02f, (Size - 1) * cs + m),
                        new Vector3((Size - 1) * cs + m, -0.02f, (Size - 1) * cs + m), new Vector3((Size - 1) * cs + m, -0.02f, -m),
                    };
                    mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                    mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    var tmp = new GameObject("tmp").AddComponent<SpriteRenderer>();
                    var mat = new Material(tmp.sharedMaterial) { mainTexture = snow.texture };
                    Object.Destroy(tmp.gameObject);
                    mr.sharedMaterial = mat;
                    mr.sortingOrder = -200;
                }

                // Calles, cruces y algunas huellas encima (con el borde de nieve suavizado)
                var anchor = IsoView.AnchorOffset(1, 1, cs);
                for (int i = 0; i < Size; i++)
                    for (int j = 0; j < Size; j++)
                    {
                        string tile = null;
                        bool flip = false;
                        if (roads.Contains(i) && roads.Contains(j)) tile = "cruce";
                        else if (roads.Contains(i)) { tile = "calle-veredas"; flip = true; } // calle a lo largo de z
                        else if (roads.Contains(j)) tile = "calle-veredas";                 // calle a lo largo de x
                        else if (rnd.Next(9) == 0) tile = "nieve-huellas";
                        if (tile != null) Put("Piso/" + tile, Cell(i, j) + anchor, tw * 1.012f, flip, tile == "nieve-huellas" ? -150 : -100, "Piso");
                    }
            }

            void BuildLots()
            {
                // Todos los edificios aparecen al menos una vez; el resto son casas y departamentos
                var specials = new List<string> { "super", "resto", "taller", "fabrica", "garage", "armeria", "banco", "espionaje", "super", "resto" };
                var parks = new List<string> { "plaza", "parque", "fuente", "futbol", "basquet", "estanque" };
                string[] levels = { "n1", "n4", "n7", "n10" };
                string[] homes = { "casa", "casa", "casa", "depto" };
                var lots = new List<Vector2Int>();
                foreach (int i in Lots) foreach (int j in Lots) lots.Add(new Vector2Int(i, j));
                // Mezclar el orden para repartir los especiales
                for (int k = lots.Count - 1; k > 0; k--) { int r = rnd.Next(k + 1); (lots[k], lots[r]) = (lots[r], lots[k]); }

                int idx = 0;
                foreach (var lot in lots)
                {
                    idx++;
                    if (specials.Count > 0 && idx % 4 == 0)
                    {
                        string s = specials[0]; specials.RemoveAt(0);
                        OnLot($"Edificios/{s}-{Pick(levels)}", lot.x, lot.y, 2, rnd.Next(3) == 0);
                    }
                    else if (parks.Count > 0 && idx % 7 == 3)
                    {
                        string p = parks[0]; parks.RemoveAt(0);
                        OnLot("Decoracion/" + p, lot.x, lot.y, 2);
                    }
                    else if (idx % 9 == 5) Garden(lot.x, lot.y);
                    else OnLot($"Edificios/{Pick(homes)}-{Pick(levels)}", lot.x, lot.y, 2, rnd.Next(3) == 0);
                }
            }

            /// <summary>Lote con árboles, un banco y alguna decoración chica.</summary>
            void Garden(int i, int j)
            {
                string[] trees = { "pino-grande", "pino-medio", "arbol-naranja", "arbol-pelado", "pino-chico" };
                for (int k = 0; k < 3; k++)
                    Prop(Pick(trees), Cell(i + Rand(-0.2f, 1.2f), j + Rand(-0.2f, 1.2f)), Rand(0.85f, 1.1f), rnd.Next(2) == 0);
                OnLot("Decoracion/" + Pick(new[] { "cantero", "bandera", "estatua", "parrilla" }), i + rnd.Next(2), j, 1);
                Prop("banco", Cell(i + 0.5f, j - 0.3f), 0.9f);
            }

            void BuildStreetProps()
            {
                // Faroles en las esquinas de los cruces
                foreach (int a in RoadLines)
                    foreach (int b in RoadLines)
                    {
                        Prop("farol", Cell(a - 0.45f, b - 0.45f));
                        Prop("farol", Cell(a + 0.45f, b + 0.45f));
                    }
                // Faroles, tachos, bancos y paradas a lo largo de las veredas
                foreach (int line in RoadLines)
                    for (int k = 1; k < Size; k += 3)
                    {
                        if (roads.Contains(k)) continue;
                        float side = rnd.Next(2) == 0 ? -0.45f : 0.45f;
                        string prop = Pick(new[] { "farol", "farol", "tacho", "banco", "pino-chico" });
                        if (rnd.Next(2) == 0) Prop(prop, Cell(line + side, k + Rand(-0.3f, 0.3f)), 0.9f);
                        else Prop(prop, Cell(k + Rand(-0.3f, 0.3f), line + side), 0.9f, true);
                    }
                // Algunos árboles sueltos entre los lotes
                string[] trees = { "pino-grande", "pino-medio", "arbol-naranja", "arbol-pelado" };
                for (int k = 0; k < 14; k++)
                {
                    float i = Pick(Lots) + Pick(new[] { -0.45f, 1.45f });
                    float j = Pick(Lots) + Rand(0f, 1f);
                    if (roads.Contains(Mathf.RoundToInt(i))) continue;
                    Prop(Pick(trees), rnd.Next(2) == 0 ? Cell(i, j) : Cell(j, i), Rand(0.8f, 1.05f), rnd.Next(2) == 0);
                }
            }

            void BuildTraffic()
            {
                string[] cars = { "rojo", "azul", "amarillo", "blanco", "camioneta", "furgon" };
                foreach (int line in RoadLines)
                    for (int k = 0; k < 4; k++)
                    {
                        bool alongX = k % 2 == 0;  // calles a lo largo de x o de z
                        bool forward = k >= 2;     // hacia +x / +z (hacia arriba en la pantalla)
                        // "frente" va hacia abajo-izquierda (-x) y "atras" hacia arriba-derecha (+x).
                        // Dados vuelta (espejo) sirven para la otra calle (-z y +z).
                        string view = forward ? "atras" : "frente";
                        float lane = (forward ? -1 : 1) * (alongX ? 0.2f : -0.2f);
                        float start = Rand(0, Size - 1);
                        var pos = alongX ? Cell(start, line + lane) : Cell(line + lane, start);
                        var sr = Put($"Autos/auto-{Pick(cars)}-{view}", pos, tw * 0.5f, !alongX, 0, "Auto");
                        if (sr == null) continue;
                        sr.gameObject.AddComponent<DemoMover>().Init(root, alongX ? Vector3.right : Vector3.forward, forward ? 1 : -1, Rand(1.2f, 2.2f), -0.5f * cs, (Size - 0.5f) * cs);
                    }
            }

            void BuildPeople()
            {
                for (int k = 0; k < 36; k++)
                {
                    int line = Pick(RoadLines);
                    bool alongX = rnd.Next(2) == 0;
                    float side = rnd.Next(2) == 0 ? -0.43f : 0.43f;
                    float along = Rand(0, Size - 1);
                    var pos = alongX ? Cell(along, line + side) : Cell(line + side, along);
                    var sprite = IsoView.Load("Gemini/Autos/persona-" + (rnd.Next(10) + 1));
                    if (sprite == null) continue;
                    float height = tw * 0.17f;
                    float width = height * sprite.rect.width / sprite.rect.height;
                    var sr = IsoView.Billboard("Persona", root, sprite, pos, width);
                    sr.flipX = rnd.Next(2) == 0;
                    if (rnd.Next(3) > 0)
                        sr.gameObject.AddComponent<DemoMover>().Init(root, alongX ? Vector3.right : Vector3.forward, rnd.Next(2) == 0 ? 1 : -1, Rand(0.25f, 0.45f), -0.5f * cs, (Size - 0.5f) * cs);
                }
            }
        }
    }

    /// <summary>Mueve un auto o una persona del barrio de muestra en línea recta, y vuelve a empezar al llegar al borde.</summary>
    public class DemoMover : MonoBehaviour
    {
        Transform root;
        Vector3 axis;
        int dir;
        float speed, min, max;

        public void Init(Transform root, Vector3 axis, int dir, float speed, float min, float max)
        {
            this.root = root;
            this.axis = axis;
            this.dir = dir;
            this.speed = speed;
            this.min = min;
            this.max = max;
        }

        void Update()
        {
            if (root == null) return;
            var p = transform.localPosition + axis * dir * speed * Time.deltaTime;
            float t = Vector3.Dot(p, axis);
            if (dir > 0 && t > max) p += axis * (min - t);
            if (dir < 0 && t < min) p += axis * (max - t);
            transform.localPosition = p;
        }
    }
}
