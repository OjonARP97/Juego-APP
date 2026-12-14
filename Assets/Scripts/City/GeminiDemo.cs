using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Barrio de muestra con los dibujos nuevos (estilo Gemini, más realista), para ver cómo quedan dentro del juego.
    /// Se abre con "?demo=gemini" en la dirección del juego. No toca la partida: esconde la ciudad
    /// y arma el barrio aparte, con la cámara en isométrico verdadero (el ángulo de los dibujos nuevos).
    /// Piso: Assets/Resources/Gemini/Piso, casas: Gemini/Casas, árboles y cosas de la calle: Gemini/Props,
    /// autos y gente: Gemini/Autos.
    /// </summary>
    public static class GeminiDemo
    {
        const int Size = 15;              // casillas del barrio (15 x 15)
        const int Border = 7;             // casillas de nieve con árboles alrededor
        static readonly int[] RoadLines = { 2, 7, 12 };
        static readonly Color Snow = new Color(0.9f, 0.92f, 0.95f);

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
            var builder = new Builder(root, cs, new System.Random(7));
            builder.Build();

            var cam = Object.FindFirstObjectByType<CityCamera>();
            if (cam != null)
            {
                cam.Cam.backgroundColor = Snow;
                cam.LookAt(root.position + new Vector3((Size - 1) * 0.5f * cs, 0, (Size - 1) * 0.5f * cs));
                cam.SetZoom(13f);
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
            bool IsRoad(int i, int j) => roads.Contains(i) || roads.Contains(j);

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

            public void Build()
            {
                BuildGround();
                BuildBlocks();
                BuildBorderTrees();
                BuildTraffic();
                BuildPeople();
            }

            void BuildGround()
            {
                string[] snow = { "nieve", "nieve", "nieve", "nieve-huellas", "nieve-rocas" };
                var anchor = IsoView.AnchorOffset(1, 1, cs);
                for (int i = -Border; i < Size + Border; i++)
                    for (int j = -Border; j < Size + Border; j++)
                    {
                        bool inside = i >= 0 && j >= 0 && i < Size && j < Size;
                        string tile;
                        bool flip = false;
                        if (inside && roads.Contains(i) && roads.Contains(j)) tile = "cruce";
                        else if (inside && roads.Contains(i)) tile = "calle-veredas";               // calle a lo largo de z
                        else if (inside && roads.Contains(j)) { tile = "calle-veredas"; flip = true; } // calle a lo largo de x
                        else tile = Pick(snow);
                        // Un poquito más grande para que no se vean rayitas entre baldosas
                        Put("Piso/" + tile, Cell(i, j) + anchor, tw * 1.012f, flip, -100, "Piso");
                    }
            }

            void BuildBlocks()
            {
                // Manzanas entre calles: casas de 2 x 2 y algún parque.
                // Lotes de 2 x 2 dentro de las manzanas (las manzanas tienen 2 o 4 casillas de lado)
                var lots = new List<int>();
                for (int i = 0; i < Size - 1; i++)
                {
                    if (roads.Contains(i) || roads.Contains(i + 1)) continue;
                    if (lots.Count > 0 && lots[lots.Count - 1] == i - 1) continue;
                    lots.Add(i);
                }

                string[] houses = { "casa-n1", "casa-n4", "casa-n7", "casa-n10", "casa-n1", "casa-n4", "depto-n4", "depto-n7", "depto-n10", "depto-n1" };
                var houseAnchor = IsoView.AnchorOffset(2, 2, cs);
                int n = 0;
                foreach (int i in lots)
                    foreach (int j in lots)
                    {
                        var center = Cell(i + 0.5f, j + 0.5f);
                        n++;
                        if (n % 5 == 3) { Park(i, j); continue; }
                        Put("Casas/" + Pick(houses), center + houseAnchor, IsoView.FootprintWidth(2, 2, cs), rnd.Next(4) == 0);
                    }

                // Faroles en las esquinas de las calles
                foreach (int a in RoadLines)
                    foreach (int b in RoadLines)
                    {
                        Prop("farol", Cell(a - 0.42f, b - 0.42f));
                        Prop("farol", Cell(a + 0.42f, b + 0.42f));
                    }
                // Tachos y bancos sueltos en la vereda
                for (int k = 0; k < 10; k++)
                {
                    int line = Pick(RoadLines);
                    float along = rnd.Next(Size) + Rand(-0.2f, 0.2f);
                    if (roads.Contains(Mathf.RoundToInt(along))) continue;
                    float side = rnd.Next(2) == 0 ? -0.44f : 0.44f;
                    string prop = Pick(new[] { "tacho", "banco", "banco-2" });
                    if (rnd.Next(2) == 0) Prop(prop, Cell(line + side, along), 0.9f);
                    else Prop(prop, Cell(along, line + side), 0.9f, true);
                }
            }

            void Park(int i, int j)
            {
                string[] trees = { "pino-grande", "pino-medio", "pino-chico", "arbol-naranja", "arbol-pelado" };
                for (int k = 0; k < 4; k++)
                    Prop(Pick(trees), Cell(i + Rand(-0.3f, 1.3f), j + Rand(-0.3f, 1.3f)), Rand(0.85f, 1.1f), rnd.Next(2) == 0);
                Prop("banco", Cell(i + 0.5f, j - 0.25f), 0.9f);
                Prop("farol", Cell(i + 1.3f, j - 0.3f));
                // Cerco de un lado
                Prop(rnd.Next(2) == 0 ? "cerco-tablas" : "cerco-troncos", Cell(i - 0.45f, j + 0.5f), 1.4f);
            }

            void BuildBorderTrees()
            {
                string[] trees = { "pino-grande", "pino-grande", "pino-medio", "pino-medio", "pino-chico", "arbol-pelado" };
                for (int i = -Border; i < Size + Border; i++)
                    for (int j = -Border; j < Size + Border; j++)
                    {
                        bool inside = i >= -1 && j >= -1 && i <= Size && j <= Size;
                        if (inside || rnd.NextDouble() > 0.45) continue;
                        Prop(Pick(trees), Cell(i + Rand(-0.35f, 0.35f), j + Rand(-0.35f, 0.35f)), Rand(0.8f, 1.15f), rnd.Next(2) == 0);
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
                        var mover = sr.gameObject.AddComponent<DemoMover>();
                        mover.Init(root, alongX ? Vector3.right : Vector3.forward, forward ? 1 : -1, Rand(1.2f, 2.2f), -0.5f * cs, (Size - 0.5f) * cs);
                    }
            }

            void BuildPeople()
            {
                for (int k = 0; k < 28; k++)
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
