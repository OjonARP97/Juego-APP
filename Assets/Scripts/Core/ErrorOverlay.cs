using System.Collections.Generic;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Si el juego tiene un error, lo muestra arriba de la pantalla en rojo.
    /// Así, en la versión web o en el celular, se puede sacar una captura y saber qué pasó.
    /// Se toca el cartel para ocultarlo.
    /// </summary>
    public class ErrorOverlay : MonoBehaviour
    {
        static ErrorOverlay instance;
        readonly List<string> errors = new List<string>();
        bool hidden;
        GUIStyle style;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("ErrorOverlay");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ErrorOverlay>();
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            var firstLines = stackTrace;
            if (!string.IsNullOrEmpty(firstLines))
            {
                var parts = firstLines.Split('\n');
                firstLines = string.Join("\n", parts, 0, Mathf.Min(4, parts.Length));
            }
            errors.Add(message + "\n" + firstLines);
            if (errors.Count > 5) errors.RemoveAt(0);
            hidden = false;
        }

        void OnGUI()
        {
            if (hidden || errors.Count == 0) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    fontSize = Mathf.Max(12, Screen.height / 50),
                };
                style.normal.textColor = Color.white;
                var bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, new Color(0.6f, 0f, 0f, 0.9f));
                bg.Apply();
                style.normal.background = bg;
            }
            var text = "Error del juego (sacale una captura y tocá para cerrar):\n\n" + string.Join("\n\n", errors);
            if (GUI.Button(new Rect(10, 10, Screen.width - 20, Screen.height * 0.5f), text, style)) hidden = true;
        }
    }
}
