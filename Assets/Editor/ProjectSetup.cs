using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuegoApp.EditorTools
{
    /// <summary>
    /// Se ejecuta solo al abrir el proyecto en Unity:
    /// crea la escena "Ciudad" (si no existe), la abre y la agrega a la lista de escenas del juego.
    /// También agrega el menú "Juego" arriba con trucos para probar.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Ciudad.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureScene;
        }

        static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
                Debug.Log("[Juego] Se creó la escena " + ScenePath + ". Apretá Play para jugar.");
            }

            // Agregar la escena a File > Build Profiles / Build Settings
            var scenes = EditorBuildSettings.scenes;
            bool present = false;
            foreach (var s in scenes) if (s.path == ScenePath) present = true;
            if (!present)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
                list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }

            // Si la escena abierta está vacía y sin guardar, abrir la de la ciudad
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path))
                EditorSceneManager.OpenScene(ScenePath);

            PlayerSettings.productName = "Juego APP";
        }

        [MenuItem("Juego/Abrir escena Ciudad")]
        static void OpenCity()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Juego/Borrar partida guardada")]
        static void DeleteSave()
        {
            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.ResetGame();
                return;
            }
            SaveSystem.Delete();
            Debug.Log("[Juego] Partida borrada: " + SaveSystem.FilePath);
        }

        [MenuItem("Juego/Trucos/+1000 monedas (en Play)")]
        static void AddCoins()
        {
            if (Application.isPlaying && GameManager.Instance != null) GameManager.Instance.DebugAddCoins(1000);
            else Debug.Log("[Juego] Primero apretá Play.");
        }

        [MenuItem("Juego/Trucos/Subir de nivel (en Play)")]
        static void LevelUp()
        {
            if (Application.isPlaying && GameManager.Instance != null)
                GameManager.Instance.DebugAddXp(PlayerProgress.XpToNextLevel(GameManager.Instance.Progress.Level));
            else Debug.Log("[Juego] Primero apretá Play.");
        }
    }
}
