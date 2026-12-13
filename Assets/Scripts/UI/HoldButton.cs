using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JuegoApp
{
    /// <summary>
    /// Botón que sirve mientras lo mantenés apretado (acelerar, frenar, doblar).
    /// Funciona con mouse y con varios dedos a la vez en el celular.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        readonly HashSet<int> pressing = new HashSet<int>();

        public bool Held => pressing.Count > 0;

        public void OnPointerDown(PointerEventData e) => pressing.Add(e.pointerId);
        public void OnPointerUp(PointerEventData e) => pressing.Remove(e.pointerId);
        // Si el dedo se va del botón sin levantarse, deja de contar
        public void OnPointerExit(PointerEventData e) => pressing.Remove(e.pointerId);

        void OnDisable() => pressing.Clear();
    }
}
