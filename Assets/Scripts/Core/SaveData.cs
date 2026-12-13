using System;
using System.Collections.Generic;

namespace JuegoApp
{
    /// <summary>
    /// Todo lo que se guarda de la partida. Se convierte a JSON con JsonUtility.
    /// Si agregás campos nuevos, poné valores por defecto para no romper partidas viejas.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long coins = 300;
        public long gems = 0;
        public int playerLevel = 1;
        public long playerXp = 0;
        public long lastSaveUtcTicks = 0;
        public List<BuildingSave> buildings = new List<BuildingSave>();

        // Etapas 5 y 6
        public string worldRegionId = "";        // Etapa 6: provincia o país donde estás ("" = el de origen)
        public WorldSave world = new WorldSave(); // Etapa 6: las otras ciudades, el micro y el avión
        public List<string> ownedSkins = new List<string>(); // Etapa 5: skins de cofres
        public CosmeticsSave cosmetics = new CosmeticsSave(); // Etapa 5: misiones, cofres y pintura de autos
    }

    [Serializable]
    public class BuildingSave
    {
        public string defId;
        public int x;
        public int y;
        public int level = 1;
        public double stored;          // Monedas acumuladas sin recolectar
        public string skinId = "";     // Etapa 5: pintura aplicada
        public string decorId = "";    // Etapa 5: adorno aplicado
        public string interiorJson = ""; // Etapas 2 y 3: estado del interior
    }
}
