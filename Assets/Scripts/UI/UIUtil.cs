using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JuegoApp
{
    public static class UIUtil
    {
        static readonly List<RaycastResult> hits = new List<RaycastResult>();
        static PointerEventData eventData;
        static EventSystem eventDataOwner;

        /// <summary>¿Hay un botón o panel de la interfaz en esa posición de pantalla?</summary>
        public static bool IsPointerOverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (eventData == null || eventDataOwner != es)
            {
                eventData = new PointerEventData(es);
                eventDataOwner = es;
            }
            eventData.position = screenPos;
            hits.Clear();
            es.RaycastAll(eventData, hits);
            return hits.Count > 0;
        }

        /// <summary>Escala para que las distancias en píxeles sean parecidas en PC y celular.</summary>
        public static float DpiScale => Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;

        /// <summary>1234567 -> "1.234.567" (formato argentino).</summary>
        public static string Money(long value)
        {
            return value.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".");
        }

        /// <summary>Segundos -> "45s", "2m 30s", "1h 5m".</summary>
        public static string Duration(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            if (s < 60) return s + "s";
            if (s < 3600) return (s / 60) + "m" + (s % 60 > 0 ? " " + (s % 60) + "s" : "");
            return (s / 3600) + "h " + ((s % 3600) / 60) + "m";
        }

        /// <summary>Segundos -> "1:02.35" (tiempo de carrera). 0 o menos = "--".</summary>
        public static string RaceTime(float seconds)
        {
            if (seconds <= 0) return "--";
            int cents = Mathf.RoundToInt(seconds * 100f);
            return $"{cents / 6000}:{(cents / 100) % 60:00}.{cents % 100:00}";
        }
    }
}
