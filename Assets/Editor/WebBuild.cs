using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuegoApp.EditorTools
{
    /// <summary>
    /// Arma la versión web (WebGL) del juego. La usa GitHub automáticamente
    /// (.github/workflows/web.yml) para publicar el juego y jugarlo desde el navegador.
    /// También se puede usar a mano desde el menú "Juego > Armar versión web".
    /// </summary>
    public static class WebBuild
    {
        const string ScenePath = "Assets/Scenes/Ciudad.unity";
        const string KeeperName = "MaterialBase (no borrar)";

        [MenuItem("Juego/Armar versión web")]
        static void BuildFromMenu() => Build("Builds/WebGL", exitWhenDone: false);

        /// <summary>Lo llama GitHub (GameCI) con -executeMethod.</summary>
        public static void BuildForCI()
        {
            var path = GetArg("-customBuildPath") ?? "Builds/WebGL";
            Build(path, exitWhenDone: true);
        }

        static void Build(string outputPath, bool exitWhenDone)
        {
            EnsureScene();

            PlayerSettings.productName = "Juego APP";
            // GitHub Pages no manda los archivos comprimidos con los encabezados que Unity espera,
            // así que el juego los descomprime solo en el navegador (decompressionFallback).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log("[Juego] Versión web: " + report.summary.result + " -> " + outputPath);

            if (exitWhenDone)
            {
                // GameCI busca este texto en la salida para saber que el armado salió bien.
                Console.WriteLine(ok ? "Build succeeded!" : "Build failed!");
                EditorApplication.Exit(ok ? 0 : 101);
            }
        }

        /// <summary>
        /// Crea la escena si no existe (en GitHub no está guardada) y le agrega formas apagadas
        /// para que Unity incluya el material estándar y los colisionadores: los edificios se crean
        /// por código y sin esto se verían rosados o darían error en la versión web.
        /// </summary>
        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var created = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(created, ScenePath);
                AssetDatabase.Refresh();
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == KeeperName) UnityEngine.Object.DestroyImmediate(root);

            // Un objeto apagado de cada forma básica: así Unity incluye su material y su colisionador.
            // Si no, la versión web los saca para ahorrar espacio y el juego da error al crearlos por código.
            var keeper = new GameObject(KeeperName);
            foreach (PrimitiveType type in Enum.GetValues(typeof(PrimitiveType)))
                GameObject.CreatePrimitive(type).transform.SetParent(keeper.transform, false);
            // Los dibujos de Valdoria son sprites: así Unity incluye el SpriteRenderer y su material
            new GameObject("Dibujo").AddComponent<SpriteRenderer>().transform.SetParent(keeper.transform, false);
            keeper.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
