using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Botón que sirve mientras lo mantenés apretado (acelerar, frenar, doblar).
    /// Mira directamente todos los dedos que están tocando la pantalla, así se pueden
    /// apretar varios botones a la vez en el celular (por ejemplo, acelerar y doblar).
    /// </summary>
    public class HoldButton : MonoBehaviour
    {
        RectTransform rect;

        public bool Held { get; private set; }

        void Awake() => rect = (RectTransform)transform;

        void Update()
        {
            Held = false;
            int touches = PointerInput.TouchCount;
            if (touches > 0)
            {
                for (int i = 0; i < touches && !Held; i++)
                    Held = Contains(PointerInput.TouchPosition(i));
            }
            else if (PointerInput.PrimaryHeld)
            {
                Held = Contains(PointerInput.PrimaryPosition);
            }
        }

        // La interfaz de la carrera es "Screen Space Overlay", por eso la cámara va en null
        bool Contains(Vector2 screenPos) => RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, null);

        void OnDisable() => Held = false;
    }
}
