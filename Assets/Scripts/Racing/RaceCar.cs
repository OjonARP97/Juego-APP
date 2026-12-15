using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Un auto en la carrera. Se mueve con una física simple (sin choques entre autos, a propósito
    /// para el boceto): acelera, frena, dobla, y fuera de la pista anda más lento.
    /// Los bots (y el piloto automático de la prueba) siguen la línea del medio de la pista.
    /// </summary>
    public class RaceCar : MonoBehaviour
    {
        public string DriverName { get; private set; }
        public CarStats Stats { get; private set; }
        public bool IsPlayer { get; private set; }

        public float Speed { get; private set; }   // metros por segundo (negativo = marcha atrás)
        public int Index { get; private set; }     // punto de la pista más cercano
        public int Lap { get; private set; } = -1; // -1 = todavía no cruzó la largada
        public bool Finished { get; private set; }
        public float FinishTime { get; private set; }
        public float BestLap { get; private set; }
        public bool OffTrack { get; private set; }

        RaceTrack track;
        float heading;      // grados, 0 = mirando a +Z
        float laneOffset;   // los bots van un poco corridos del medio para no ir todos en fila
        float lapStart = -1;

        /// <summary>Cuánto avanzó en la carrera (para ordenar los puestos).</summary>
        public float Progress => Lap * track.Count + Index;

        public void Init(RaceTrack track, CarStats stats, Color color, int startIndex, float lateral, string driverName, bool isPlayer)
        {
            this.track = track;
            Stats = stats;
            DriverName = driverName;
            IsPlayer = isPlayer;
            Index = track.Wrap(startIndex);
            laneOffset = lateral * 0.5f;

            var dir = track.Direction(Index);
            var right = Vector3.Cross(Vector3.up, dir);
            transform.position = track.Point(Index) + right * lateral;
            heading = Quaternion.LookRotation(dir).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0, heading, 0);
            name = isPlayer ? "Auto jugador" : "Auto " + driverName;

            BuildVisual(transform, color, isPlayer);
        }

        /// <summary>
        /// Dibuja un auto de rally (con cubos): guardabarros anchos, toma de aire, alerón, faros y llantas doradas.
        /// Se usa en la carrera y en el garage en 3D. stripes: franjas blancas y número en las puertas.
        /// </summary>
        public static void BuildVisual(Transform t, Color color, bool isPlayer, bool stripes = false)
        {
            var dark = new Color(0.12f, 0.12f, 0.14f);
            var steel = new Color(0.28f, 0.3f, 0.33f);
            var chrome = new Color(0.82f, 0.84f, 0.87f);
            var glass = new Color(0.55f, 0.72f, 0.85f);
            var gold = new Color(0.95f, 0.76f, 0.16f);
            var lamp = new Color(1f, 0.96f, 0.75f);

            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.62f, 0), new Vector3(2.0f, 0.54f, 4.3f), color);
            foreach (var x in new[] { -1.04f, 1.04f })
                foreach (var z in new[] { -1.35f, 1.35f })
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 0.7f, z), new Vector3(0.2f, 0.36f, 1.05f), color * 0.92f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.95f, 1.3f), new Vector3(1.9f, 0.14f, 1.45f), color);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.06f, 1.15f), new Vector3(0.66f, 0.1f, 0.55f), steel);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.14f, -0.2f), new Vector3(1.66f, 0.5f, 1.95f), glass);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.42f, -0.25f), new Vector3(1.56f, 0.1f, 1.5f), color);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.38f, 2.12f), new Vector3(2.1f, 0.14f, 0.3f), chrome);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.38f, -2.12f), new Vector3(2.1f, 0.14f, 0.3f), chrome);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.62f, 2.16f), new Vector3(1.1f, 0.24f, 0.04f), dark);
            // Alerón
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.24f, -2.0f), new Vector3(2.0f, 0.08f, 0.34f), steel);
            foreach (var x in new[] { -0.7f, 0.7f })
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 1.04f, -2.0f), new Vector3(0.06f, 0.34f, 0.2f), steel);
            // Faros, faros de niebla y luces de atrás
            foreach (var x in new[] { -0.68f, 0.68f })
            {
                BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.74f, 2.16f), new Vector3(0.3f, 0.03f, 0.3f), lamp, new Vector3(90, 0, 0));
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 0.72f, -2.16f), new Vector3(0.36f, 0.14f, 0.04f), new Color(0.85f, 0.1f, 0.1f));
            }
            foreach (var x in new[] { -0.32f, 0.32f })
                BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.5f, 2.28f), new Vector3(0.2f, 0.03f, 0.2f), new Color(1f, 0.85f, 0.4f), new Vector3(90, 0, 0));
            if (stripes)
            {
                foreach (var x in new[] { -0.2f, 0.2f })
                {
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 1.03f, 1.3f), new Vector3(0.2f, 0.02f, 1.46f), Color.white);
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 1.48f, -0.25f), new Vector3(0.2f, 0.02f, 1.5f), Color.white);
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 0.9f, -1.65f), new Vector3(0.2f, 0.02f, 1.0f), Color.white);
                }
                foreach (var x in new[] { -1.01f, 1.01f })
                    BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.64f, 0.05f), new Vector3(0.5f, 0.02f, 0.5f), Color.white, new Vector3(0, 0, 90));
            }
            // Ruedas con llantas doradas
            foreach (var x in new[] { -0.98f, 0.98f })
                foreach (var z in new[] { -1.35f, 1.35f })
                {
                    BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.43f, z), new Vector3(0.86f, 0.16f, 0.86f), dark, new Vector3(0, 0, 90));
                    BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x * 1.01f, 0.43f, z), new Vector3(0.52f, 0.17f, 0.52f), gold, new Vector3(0, 0, 90));
                }
            if (isPlayer) // Flecha arriba para encontrar tu auto
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 2.3f, 0), new Vector3(0.5f, 0.5f, 0.5f), UIFactory.Gold, new Vector3(45, 0, 45));
        }

        /// <summary>Mueve el auto. throttle: 1 acelerar, -1 frenar / marcha atrás. steer: -1 izquierda, 1 derecha.</summary>
        public void Drive(float throttle, float steer, float dt)
        {
            if (dt <= 0) return;
            OffTrack = track.DistanceFromCenter(transform.position, Index) > track.Width * 0.5f + 0.5f;
            float max = Stats.TopSpeed * (OffTrack ? Stats.OffroadGrip : 1f);

            if (throttle > 0.01f)
                Speed = Mathf.Min(Speed + Stats.Accel * throttle * dt, Mathf.Max(max, Speed));
            else if (throttle < -0.01f)
                Speed = Speed > 0 ? Mathf.Max(0, Speed + Stats.Accel * 2.5f * throttle * dt)
                                  : Mathf.Max(-Stats.TopSpeed * 0.3f, Speed + Stats.Accel * 0.6f * throttle * dt);
            else
                Speed = Mathf.MoveTowards(Speed, 0, 4f * dt);

            // Si va más rápido que lo que permite el terreno, pierde velocidad de a poco
            if (Speed > max) Speed = Mathf.MoveTowards(Speed, max, 20f * dt);

            // Dobla más cuando va despacio-medio y un poco menos a fondo
            float speed01 = Mathf.Clamp01(Mathf.Abs(Speed) / 8f);
            float fast = 1f - 0.35f * Mathf.Clamp01(Mathf.Abs(Speed) / Mathf.Max(1f, Stats.TopSpeed));
            heading += Mathf.Clamp(steer, -1f, 1f) * Stats.Handling * speed01 * fast * Mathf.Sign(Speed) * dt;

            transform.rotation = Quaternion.Euler(0, heading, 0);
            transform.position += transform.forward * Speed * dt;
        }

        /// <summary>
        /// Actualiza en qué parte de la pista está y cuenta las vueltas.
        /// Devuelve true si justo terminó la carrera.
        /// </summary>
        public bool UpdateProgress(float raceTime, int totalLaps)
        {
            int prev = Index;
            Index = track.NearestIndex(transform.position, Index);
            int delta = Index - prev;
            if (delta < -track.Count / 2) // pasó por la línea de largada hacia adelante
            {
                Lap++;
                if (Lap >= 1 && lapStart >= 0)
                {
                    float lapTime = raceTime - lapStart;
                    if (BestLap <= 0 || lapTime < BestLap) BestLap = lapTime;
                }
                lapStart = raceTime;
                if (!Finished && Lap >= totalLaps)
                {
                    Finished = true;
                    FinishTime = raceTime;
                    return true;
                }
            }
            else if (delta > track.Count / 2) // cruzó la línea para atrás
            {
                Lap--;
            }
            return false;
        }

        /// <summary>Manejo automático: mira un punto más adelante en la pista y va hacia él.</summary>
        public void AutoInput(out float throttle, out float steer)
        {
            int ahead = 2 + Mathf.RoundToInt(Mathf.Abs(Speed) / 7f);
            var dirHere = track.Direction(Index + ahead);
            var right = Vector3.Cross(Vector3.up, dirHere);
            var target = track.Point(Index + ahead) + right * laneOffset;
            var to = target - transform.position;
            to.y = 0;
            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            steer = Mathf.Clamp(angle / 20f, -1f, 1f);

            // ¿Viene una curva cerrada? Mira cuánto gira la pista un poco más adelante
            float bend = Vector3.Angle(track.Direction(Index), track.Direction(Index + ahead + 6));
            float safe = Stats.TopSpeed * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((bend - 20f) / 70f));
            throttle = Speed > safe + 2f ? -0.6f : (Mathf.Abs(angle) > 60f && Speed > 10f ? 0.2f : 1f);
        }

        /// <summary>Vuelve a poner el auto en el medio de la pista, mirando para adelante.</summary>
        public void ResetToTrack()
        {
            Index = track.NearestIndex(transform.position, Index, 30);
            var dir = track.Direction(Index);
            transform.position = track.Point(Index);
            heading = Quaternion.LookRotation(dir).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0, heading, 0);
            Speed = 0;
        }
    }
}
