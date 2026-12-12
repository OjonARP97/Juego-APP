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

        public static SaveData Load()
        {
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
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
