using UnityEngine;
using UnityEngine.SceneManagement;

namespace JuegoApp
{
    /// <summary>
    /// Arranca el juego solo, en cualquier escena: no hace falta arrastrar nada en el editor.
    /// Unity llama a estos métodos automáticamente al iniciar. Además, cada vez que se carga
    /// una escena se crea el GameManager si no existe.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            ErrorOverlay.Install();
            WebBrowserSettings.Apply();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Respaldo: por si la primera escena ya estaba cargada antes de engancharnos.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AfterFirstScene() => EnsureGameManager();

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            EnsureGameManager();
        }

        static void EnsureGameManager()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            Debug.Log("[Juego] Creando GameManager");
            new GameObject("GameManager").AddComponent<GameManager>();
        }
    }
}
