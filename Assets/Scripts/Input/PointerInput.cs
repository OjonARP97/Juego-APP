using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JuegoApp
{
    /// <summary>
    /// Lee mouse (PC) y toque (celular) de la misma forma, para que el resto del juego
    /// no tenga que saber en qué dispositivo está. Funciona con el sistema de entrada
    /// nuevo (Input System) y con el viejo (Input Manager).
    /// </summary>
    public static class PointerInput
    {
        /// <summary>Cantidad de dedos en pantalla (0 si se usa mouse).</summary>
        public static int TouchCount
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var ts = Touchscreen.current;
                if (ts == null) return 0;
                int n = 0;
                foreach (var t in ts.touches) if (t.press.isPressed) n++;
                return n;
#else
                return Input.touchCount;
#endif
            }
        }

        /// <summary>Posición en pantalla del dedo número i (0 o 1).</summary>
        public static Vector2 TouchPosition(int index)
        {
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts == null) return Vector2.zero;
            int n = 0;
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                if (n == index) return t.position.ReadValue();
                n++;
            }
            return Vector2.zero;
#else
            return index < Input.touchCount ? Input.GetTouch(index).position : Vector2.zero;
#endif
        }

        /// <summary>¿Está apretado el botón izquierdo o el primer dedo?</summary>
        public static bool PrimaryHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) return true;
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
                return Input.touchCount > 0 || Input.GetMouseButton(0);
#endif
            }
        }

        /// <summary>Posición del mouse o del primer dedo.</summary>
        public static Vector2 PrimaryPosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                    return Touchscreen.current.primaryTouch.position.ReadValue();
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                if (Input.touchCount > 0) return Input.GetTouch(0).position;
                return Input.mousePosition;
#endif
            }
        }

        /// <summary>¿Hay mouse disponible? (para mostrar la vista previa al pasar por encima)</summary>
        public static bool HasMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null;
#else
                return Input.mousePresent;
#endif
            }
        }

        /// <summary>Ruedita del mouse: positivo = acercar.</summary>
        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current == null) return 0;
                float y = Mouse.current.scroll.ReadValue().y;
                return Mathf.Abs(y) < 0.01f ? 0 : Mathf.Sign(y);
#else
                float y = Input.mouseScrollDelta.y;
                return Mathf.Abs(y) < 0.01f ? 0 : Mathf.Sign(y);
#endif
            }
        }

        /// <summary>Botón derecho del mouse o tecla Escape (para cancelar).</summary>
        public static bool CancelPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
                bool right = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
                return esc || right;
#else
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1);
#endif
            }
        }

        /// <summary>Solo la tecla Escape (sin clic derecho). En el celular, el navegador a veces
        /// inventa un "clic derecho" al apretar con dos dedos, así que en la carrera se usa esto.</summary>
        public static bool EscapePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        /// <summary>Teclas WASD / flechas para mover la cámara en PC.</summary>
        public static Vector2 KeyboardMove
        {
            get
            {
                Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return v;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
#else
                v.x = Input.GetAxisRaw("Horizontal");
                v.y = Input.GetAxisRaw("Vertical");
#endif
                return v;
            }
        }
    }
}
