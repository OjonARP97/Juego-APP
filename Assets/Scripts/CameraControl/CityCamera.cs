using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Cámara fija de la ciudad, en vista isométrica 2D (ortográfica): siempre mira desde el mismo ángulo,
    /// no gira. Se mueve arrastrando (mouse o dedo) y se acerca con la ruedita o pellizcando.
    /// </summary>
    public class CityCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }

        Vector3 target;        // Punto del suelo que mira la cámara
        float size = 30f;      // Mitad del alto de lo que se ve (en unidades del mundo): más chico = más cerca
        const float MinSize = 10f;  // más cerca la pintura de fondo se ve borrosa al lado de los edificios
        const float MaxSize = 75f;
        const float Distance = 400f; // Lejos, para que entren las montañas (la vista ortográfica no achica con la distancia)
        Vector2 limits;        // Hasta dónde se puede mover (mitad del terreno)

        public float ZoomSize => size;

        Rect screenBounds;     // La pintura de fondo, en coordenadas de pantalla (ver Landscape.ScreenBounds)
        bool hasScreenBounds;

        /// <summary>La cámara no se sale de la pintura de fondo (ni al moverse ni al alejarse).</summary>
        public void SetScreenBounds(Rect bounds)
        {
            screenBounds = bounds;
            hasScreenBounds = true;
            Apply();
        }

        public void Init(Camera cam, Vector2 halfSize)
        {
            Cam = cam;
            limits = halfSize;
            Cam.orthographic = true;
            Cam.orthographicSize = size;
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 1200f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.72f, 0.84f, 0.95f);
            Cam.transparencySortMode = TransparencySortMode.Orthographic;
            Apply();
        }

        /// <summary>Centra la cámara en un punto del suelo.</summary>
        public void LookAt(Vector3 point)
        {
            target = point;
            Apply();
        }

        /// <summary>Cambia el zoom (mitad del alto visible, en unidades del mundo).</summary>
        public void SetZoom(float newSize)
        {
            size = Mathf.Clamp(newSize, MinSize, MaxSize);
            Apply();
        }

        /// <summary>Punto del suelo (altura 0) debajo de una posición de pantalla.</summary>
        public bool ScreenToGround(Vector2 screenPos, out Vector3 world)
        {
            var ray = Cam.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float enter))
            {
                world = ray.GetPoint(enter);
                return true;
            }
            world = Vector3.zero;
            return false;
        }

        /// <summary>Mueve la cámara para que el suelo "siga" al dedo de prevScreen a currentScreen.</summary>
        public void DragPan(Vector2 prevScreen, Vector2 currentScreen)
        {
            if (ScreenToGround(prevScreen, out var a) && ScreenToGround(currentScreen, out var b))
            {
                target += a - b;
                Apply();
            }
        }

        /// <summary>Mueve la cámara con teclado (arriba en la pantalla = arriba).</summary>
        public void KeyPan(Vector2 dir, float dt)
        {
            if (dir == Vector2.zero) return;
            var right = IsoView.ScreenRight;
            var up = new Vector3(1, 0, 1).normalized;
            target += (right * dir.x + up * dir.y / Mathf.Sin(IsoView.Pitch * Mathf.Deg2Rad)) * size * 0.9f * dt;
            Apply();
        }

        /// <summary>amount positivo = acercar.</summary>
        public void Zoom(float amount)
        {
            size = Mathf.Clamp(size * Mathf.Pow(0.9f, amount), MinSize, MaxSize);
            Apply();
        }

        /// <summary>Zoom por pellizco: factor > 1 acerca.</summary>
        public void ZoomByFactor(float factor)
        {
            if (factor <= 0) return;
            size = Mathf.Clamp(size / factor, MinSize, MaxSize);
            Apply();
        }

        void Apply()
        {
            // Se puede ir un poco más allá del borde para ver el paisaje (río, montañas, tren)
            target.y = 0;
            if (hasScreenBounds && Cam != null)
            {
                // Zoom máximo: que la vista no sea más grande que la pintura
                float aspect = Mathf.Max(0.3f, Cam.aspect);
                size = Mathf.Min(size, screenBounds.height * 0.5f, screenBounds.width * 0.5f / aspect);
                // Posición en pantalla del punto que mira la cámara, encerrada dentro de la pintura
                Vector3 right = IsoView.ScreenRight;
                Vector3 up = IsoView.Rotation * Vector3.up;
                float u = Vector3.Dot(target, right), v = Vector3.Dot(target, up);
                float hw = size * aspect, hh = size;
                u = Mathf.Clamp(u, screenBounds.xMin + hw, screenBounds.xMax - hw);
                v = Mathf.Clamp(v, screenBounds.yMin + hh, screenBounds.yMax - hh);
                // Volver al suelo: (1,0,1)/√2 no se mueve en u y sube sin(pitch) en v
                Vector3 g = new Vector3(1, 0, 1).normalized / Mathf.Sin(IsoView.Pitch * Mathf.Deg2Rad);
                target = right * u + g * v;
            }
            else
            {
                target.x = Mathf.Clamp(target.x, -limits.x * 1.15f, limits.x * 1.15f);
                target.z = Mathf.Clamp(target.z, -limits.y * 1.15f, limits.y * 1.15f);
            }
            transform.rotation = IsoView.Rotation;
            transform.position = target - IsoView.Rotation * Vector3.forward * Distance;
            if (Cam != null) Cam.orthographicSize = size;
        }
    }
}
