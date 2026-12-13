using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// En la versión web, le pide al navegador que no seleccione la pantalla ni muestre menús
    /// al mantener apretado (ver Assets/Plugins/WebGL/Navegador.jslib). En el editor no hace nada.
    /// </summary>
    public static class WebBrowserSettings
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void JuegoAjustarNavegador();
#endif

        public static void Apply()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { JuegoAjustarNavegador(); Debug.Log("[Juego] Navegador ajustado para pantallas táctiles"); }
            catch (System.Exception e) { Debug.LogWarning("No se pudo ajustar el navegador: " + e.Message); }
#endif
        }
    }
}
