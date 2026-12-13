using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Un circuito armado en 3D con cubos (boceto). Convierte los puntos del circuito en una
    /// línea suave (la "línea del medio" de la pista) que usan los autos para saber dónde están.
    /// </summary>
    public class RaceTrack : MonoBehaviour
    {
        /// <summary>Puntos de la línea del medio, cada ~4 metros, en orden y cerrando la vuelta.</summary>
        public Vector3[] Path { get; private set; }
        public float Width { get; private set; }
        public int Count => Path.Length;
        public CircuitDefinition Circuit { get; private set; }

        const float Spacing = 4f;

        public static RaceTrack Build(CircuitDefinition circuit, Vector3 origin)
        {
            var go = new GameObject("Circuito " + circuit.DisplayName);
            go.transform.position = origin;
            var t = go.AddComponent<RaceTrack>();
            t.Circuit = circuit;
            t.Width = circuit.Width;
            t.Path = Smooth(circuit.Points, origin);
            t.BuildVisuals();
            return t;
        }

        /// <summary>Curva suave (Catmull-Rom) que pasa por todos los puntos y cierra la vuelta.</summary>
        static Vector3[] Smooth(Vector2[] pts, Vector3 origin)
        {
            var list = new List<Vector3>();
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[(i - 1 + n) % n], p1 = pts[i], p2 = pts[(i + 1) % n], p3 = pts[(i + 2) % n];
                int steps = Mathf.Max(3, Mathf.CeilToInt(Vector2.Distance(p1, p2) / Spacing));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    float t2 = t * t, t3 = t2 * t;
                    Vector2 p = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    list.Add(origin + new Vector3(p.x, 0, p.y));
                }
            }
            return list.ToArray();
        }

        public Vector3 Point(int i) => Path[Wrap(i)];
        public int Wrap(int i) => ((i % Count) + Count) % Count;
        public Vector3 Direction(int i) => (Point(i + 1) - Point(i)).normalized;

        /// <summary>El punto de la línea del medio más cercano, buscando cerca del anterior (hint).</summary>
        public int NearestIndex(Vector3 pos, int hint, int window = 12)
        {
            int best = Wrap(hint);
            float bestD = float.MaxValue;
            int from = window >= Count ? 0 : hint - window;
            int to = window >= Count ? Count - 1 : hint + window;
            for (int i = from; i <= to; i++)
            {
                int k = Wrap(i);
                float d = (Path[k] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        /// <summary>Qué tan lejos está pos de la línea del medio (en metros), mirando los tramos vecinos.</summary>
        public float DistanceFromCenter(Vector3 pos, int idx)
        {
            float a = DistToSegment(pos, Point(idx - 1), Point(idx));
            float b = DistToSegment(pos, Point(idx), Point(idx + 1));
            return Mathf.Min(a, b);
        }

        static float DistToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0;
            var ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
            return Vector3.Distance(p, a + ab * t);
        }

        // ================= Dibujo (boceto con cubos) =================

        void BuildVisuals()
        {
            var root = transform;
            var min = new Vector3(float.MaxValue, 0, float.MaxValue);
            var max = new Vector3(float.MinValue, 0, float.MinValue);
            foreach (var p in Path) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            var center = (min + max) * 0.5f;
            var size = max - min + new Vector3(160, 0, 160);

            // Pasto o tierra
            var ground = BuildingVisuals.Part(PrimitiveType.Cube, root, center - transform.position + new Vector3(0, -0.05f, 0),
                new Vector3(size.x, 0.1f, size.z), Circuit.GroundColor);
            ground.name = "Suelo";

            // Asfalto: un cubo por tramo, con cordones rojos y blancos a los costados
            var road = new Color(0.25f, 0.25f, 0.28f);
            for (int i = 0; i < Count; i++)
            {
                Vector3 a = Point(i), b = Point(i + 1);
                var dir = b - a;
                float len = dir.magnitude;
                if (len < 0.01f) continue;
                var rot = Quaternion.LookRotation(dir / len).eulerAngles;
                var mid = (a + b) * 0.5f - transform.position;
                BuildingVisuals.Part(PrimitiveType.Cube, root, mid + new Vector3(0, 0.02f, 0), new Vector3(Width, 0.04f, len + 1.2f), road, rot);

                var right = Vector3.Cross(Vector3.up, dir / len);
                var curb = i % 2 == 0 ? new Color(0.85f, 0.15f, 0.15f) : Color.white;
                BuildingVisuals.Part(PrimitiveType.Cube, root, mid + right * (Width * 0.5f + 0.4f) + new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, len + 0.2f), curb, rot);
                BuildingVisuals.Part(PrimitiveType.Cube, root, mid - right * (Width * 0.5f + 0.4f) + new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, len + 0.2f), curb, rot);
            }

            // Línea de largada (blanca) y un arco arriba
            var d0 = Direction(0);
            var startRot = Quaternion.LookRotation(d0).eulerAngles;
            var startPos = Point(0) - transform.position;
            BuildingVisuals.Part(PrimitiveType.Cube, root, startPos + new Vector3(0, 0.06f, 0), new Vector3(Width, 0.06f, 1.5f), Color.white, startRot);
            var r0 = Vector3.Cross(Vector3.up, d0);
            BuildingVisuals.Part(PrimitiveType.Cube, root, startPos + r0 * (Width * 0.5f + 1) + new Vector3(0, 3, 0), new Vector3(0.6f, 6, 0.6f), new Color(0.2f, 0.2f, 0.2f), startRot);
            BuildingVisuals.Part(PrimitiveType.Cube, root, startPos - r0 * (Width * 0.5f + 1) + new Vector3(0, 3, 0), new Vector3(0.6f, 6, 0.6f), new Color(0.2f, 0.2f, 0.2f), startRot);
            BuildingVisuals.Part(PrimitiveType.Cube, root, startPos + new Vector3(0, 6, 0), new Vector3(Width + 2.6f, 1.2f, 0.6f), new Color(0.95f, 0.75f, 0.1f), startRot);

            // Árboles alrededor (siempre en el mismo lugar para cada circuito)
            var rnd = new System.Random(Circuit.Id.GetHashCode());
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 70; tries++)
            {
                var p = new Vector3(min.x - 60 + (float)rnd.NextDouble() * (size.x - 40), 0, min.z - 60 + (float)rnd.NextDouble() * (size.z - 40));
                int near = NearestIndex(p, 0, Count);
                if (DistanceFromCenter(p, near) < Width + 4) continue;
                var local = p - transform.position;
                float h = 2.5f + (float)rnd.NextDouble() * 2.5f;
                BuildingVisuals.Part(PrimitiveType.Cylinder, root, local + new Vector3(0, h * 0.5f, 0), new Vector3(0.6f, h * 0.5f, 0.6f), new Color(0.45f, 0.3f, 0.18f));
                BuildingVisuals.Part(PrimitiveType.Sphere, root, local + new Vector3(0, h + 1.2f, 0), Vector3.one * (3f + (float)rnd.NextDouble() * 1.5f), new Color(0.2f, 0.5f, 0.2f));
                placed++;
            }
        }
    }
}
