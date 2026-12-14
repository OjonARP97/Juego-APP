using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Vida en las calles: autos que circulan por su mano y gente que camina por las veredas,
    /// en todas las calles rectas que puso el jugador (se vuelve a armar cuando cambian las calles).
    /// No se guarda: es solo para que el pueblo se vea vivo.
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        CityGrid grid;
        Transform root;
        int builtVersion = -1;
        float wait;
        readonly System.Random rnd = new System.Random(21);
        static readonly string[] Cars = { "rojo", "azul", "amarillo", "blanco", "camioneta", "furgon" };
        const int MaxCars = 70, MaxPeople = 160;

        public void Init(CityGrid grid) => this.grid = grid;

        void Update()
        {
            if (grid == null || grid.StreetVersion == builtVersion) return;
            wait += Time.deltaTime;
            if (wait < 0.8f) return; // espera a que se termine de pintar la calle
            wait = 0;
            builtVersion = grid.StreetVersion;
            Rebuild();
        }

        /// <summary>Tramos rectos de calle: (inicio, largo, a lo largo de x o de y).</summary>
        List<(int x, int y, int len, bool alongX)> Runs()
        {
            var runs = new List<(int, int, int, bool)>();
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    if (grid.StreetAt(x, y) != StreetKind.Road) continue;
                    if (grid.StreetAt(x - 1, y) != StreetKind.Road)
                    {
                        int n = 0; while (grid.StreetAt(x + n, y) == StreetKind.Road) n++;
                        if (n >= 4) runs.Add((x, y, n, true));
                    }
                    if (grid.StreetAt(x, y - 1) != StreetKind.Road)
                    {
                        int n = 0; while (grid.StreetAt(x, y + n) == StreetKind.Road) n++;
                        if (n >= 4) runs.Add((x, y, n, false));
                    }
                }
            return runs;
        }

        void Rebuild()
        {
            if (root != null) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
            root = new GameObject("Transito").transform;
            root.SetParent(grid.transform, false);
            float cs = grid.CellSize, tw = IsoView.FootprintWidth(1, 1, cs);
            int cars = 0, people = 0;
            foreach (var r in Runs())
            {
                var axis = r.alongX ? Vector3.right : Vector3.forward;
                var side = r.alongX ? Vector3.forward : Vector3.right; // hacia +y / +x
                Vector3 Cell(float t, float off) => grid.Origin + (new Vector3(r.x + 0.5f, 0, r.y + 0.5f) + axis * t + side * off) * cs;
                float min = Vector3.Dot(Cell(-0.5f, 0), axis), max = Vector3.Dot(Cell(r.len - 0.5f, 0), axis);

                // Autos: uno cada 7 casillas, en las dos manos
                for (int k = 0; k < Mathf.Max(1, r.len / 5) && cars < MaxCars; k++, cars++)
                {
                    bool forward = rnd.Next(2) == 0; // hacia +x / +y (arriba en la pantalla)
                    // "frente" va hacia abajo a la izquierda (-x) y "atras" hacia arriba a la derecha (+x);
                    // espejados sirven para las calles a lo largo de y
                    var sprite = IsoView.Load($"Gemini/Autos/auto-{Cars[rnd.Next(Cars.Length)]}-{(forward ? "atras" : "frente")}");
                    if (sprite == null) continue;
                    float lane = (forward ? -1 : 1) * (r.alongX ? 0.2f : -0.2f);
                    var sr = IsoView.Billboard("Auto", root, sprite, Cell((float)rnd.NextDouble() * (r.len - 1), lane), tw * 0.5f);
                    sr.flipX = !r.alongX;
                    sr.gameObject.AddComponent<DemoMover>().Init(root, axis, forward ? 1 : -1, 1.2f + (float)rnd.NextDouble(), min, max);
                }
                // Gente por las veredas: una cada 4 casillas
                for (int k = 0; k < r.len / 2 && people < MaxPeople; k++, people++)
                {
                    var sprite = IsoView.Load("Gemini/Autos/persona-" + (rnd.Next(10) + 1));
                    if (sprite == null) continue;
                    float off = rnd.Next(2) == 0 ? -0.43f : 0.43f;
                    float h = tw * 0.17f;
                    var sr = IsoView.Billboard("Persona", root, sprite, Cell((float)rnd.NextDouble() * (r.len - 1), off), h * sprite.rect.width / sprite.rect.height);
                    sr.flipX = rnd.Next(2) == 0;
                    if (rnd.Next(3) > 0)
                        sr.gameObject.AddComponent<DemoMover>().Init(root, axis, rnd.Next(2) == 0 ? 1 : -1, 0.3f + (float)rnd.NextDouble() * 0.2f, min, max);
                }
            }
        }
    }
}
