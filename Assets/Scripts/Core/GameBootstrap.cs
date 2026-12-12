using UnityEngine;
using UnityEngine.SceneManagement;

namespace JuegoApp
{
    /// <summary>
    /// Arranca el juego solo, en cualquier escena: no hace falta arrastrar nada en el editor.
    /// Unity llama a Register() automáticamente al iniciar, y cada vez que se carga una
    /// escena se crea el GameManager si no existe.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            new GameObject("GameManager").AddComponent<GameManager>();
        }
    }
}
