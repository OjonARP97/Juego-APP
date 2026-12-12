using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Cámara inclinada estilo "ciudad vista desde arriba".
    /// Se mueve arrastrando (mouse o dedo) y se acerca con la ruedita o pellizcando.
    /// </summary>
    public class CityCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }

        Vector3 target;        // Punto del suelo que mira la cámara
        float distance = 28f;  // Distancia al punto
        float minDistance = 10f;
        float maxDistance = 55f;
        Vector2 limits;        // Hasta dónde se puede mover (mitad del terreno)

        const float Pitch = 50f; // Inclinación hacia abajo
        const float Yaw = 45f;   // Giro para ver la ciudad en diagonal

        public void Init(Camera cam, Vector2 halfSize)
        {
            Cam = cam;
            limits = halfSize;
            Cam.fieldOfView = 40f;
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 500f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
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

        /// <summary>Mueve la cámara con teclado (dirección relativa a la vista).</summary>
        public void KeyPan(Vector2 dir, float dt)
        {
            if (dir == Vector2.zero) return;
            var rot = Quaternion.Euler(0, Yaw, 0);
            var move = rot * new Vector3(dir.x, 0, dir.y);
            target += move * distance * 0.8f * dt;
            Apply();
        }

        /// <summary>amount positivo = acercar.</summary>
        public void Zoom(float amount)
        {
            distance = Mathf.Clamp(distance - amount, minDistance, maxDistance);
            Apply();
        }

        /// <summary>Zoom por pellizco: factor > 1 acerca.</summary>
        public void ZoomByFactor(float factor)
        {
            if (factor <= 0) return;
            distance = Mathf.Clamp(distance / factor, minDistance, maxDistance);
            Apply();
        }

        void Apply()
        {
            target.x = Mathf.Clamp(target.x, -limits.x, limits.x);
            target.z = Mathf.Clamp(target.z, -limits.y, limits.y);
            target.y = 0;
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            transform.rotation = rot;
            transform.position = target - rot * Vector3.forward * distance;
        }
    }
}
