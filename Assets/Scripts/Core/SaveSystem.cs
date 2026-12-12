using System;
using System.IO;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Guarda y carga la partida en un archivo local (funciona en PC y celular).
    /// En la etapa online esto se va a sincronizar con un servidor.
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "partida.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        // En la versión web (navegador) se guarda con PlayerPrefs, que queda en el navegador
        // de forma segura. Los archivos sueltos ahí se pueden perder al cerrar la pestaña.
        const string WebKey = "partida";

        public static SaveData Load()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                var webJson = PlayerPrefs.GetString(WebKey, "");
                if (!string.IsNullOrEmpty(webJson))
                {
                    var webData = JsonUtility.FromJson<SaveData>(webJson);
                    if (webData != null) return webData;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo leer la partida, se empieza una nueva. " + e.Message);
            }
            return new SaveData();
#endif
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null) return data;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo leer la partida, se empieza una nueva. " + e.Message);
            }
            return new SaveData();
        }

        public static void Save(SaveData data)
        {
            try
            {
                data.lastSaveUtcTicks = DateTime.UtcNow.Ticks;
                var json = JsonUtility.ToJson(data, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebKey, json);
                PlayerPrefs.Save();
                return;
#endif
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo guardar la partida. " + e.Message);
            }
        }

        public static void Delete()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.DeleteKey(WebKey);
            PlayerPrefs.Save();
            return;
#endif
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
