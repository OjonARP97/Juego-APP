using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// El plano de la ciudad de Valdoria (128 x 128 casillas), según el boceto aprobado
    /// (estilo-visual/valdoria/mapa/plano-mapa-valdoria.png):
    /// - El centro arranca vacío y se va abriendo por anillos en los niveles 1, 5, 10 y 15 del jugador.
    /// - Alrededor hay un borde de paisaje fijo donde no se construye: río congelado con puentes (arriba a la izquierda),
    ///   montañas nevadas con cascada (arriba a la derecha), vía de tren con estación (abajo a la izquierda),
    ///   ruta principal y molinos (abajo a la derecha).
    /// - El Banco Central va en su zona aparte, en la punta de abajo.
    /// La casilla (0,0) es la punta de abajo (la más cercana a la cámara). En pantalla, x crece hacia
    /// arriba a la derecha e y crece hacia arriba a la izquierda.
    /// </summary>
    public static class CityMap
    {
        public const int Size = 128;
        public const int Center = Size / 2;

        /// <summary>Anillos de terreno: nivel del jugador que los abre y medio ancho (en casillas) desde el centro.</summary>
        public static readonly int[] RingLevels = { 1, 5, 10, 15 };
        public static readonly int[] RingHalf = { 16, 28, 40, 52 };

        /// <summary>Hasta dónde llega el terreno construible (el resto es paisaje fijo).</summary>
        public static int BuildMin => Center - RingHalf[RingHalf.Length - 1];
        public static int BuildMax => Center + RingHalf[RingHalf.Length - 1]; // exclusivo

        /// <summary>Zona aparte del Banco Central (8 x 8 casillas en la punta de abajo).</summary>
        public static readonly RectInt BankZone = new RectInt(3, 3, 8, 8);

        // Paisaje fijo (en casillas)
        public const int RiverMinY = 118, RiverMaxY = 126;           // Río congelado a lo largo del borde de arriba a la izquierda
        public static readonly int[] BridgeX = { 40, 86 };           // Puentes sobre el río (3 casillas de ancho)
        public const int MountainMinX = 118;                         // Montañas en el borde de arriba a la derecha
        public const float RailX = 1.5f;                             // Vía del tren, borde de abajo a la izquierda
        public static readonly RectInt Station = new RectInt(4, 34, 5, 8);
        public const int HighwayX = 92, HighwayWidth = 3;            // Ruta principal que entra por abajo a la derecha

        /// <summary>Nivel del jugador que abre esta casilla. -1 = paisaje fijo (no se construye nunca).</summary>
        public static int UnlockLevelAt(int x, int y)
        {
            for (int i = 0; i < RingHalf.Length; i++)
            {
                int h = RingHalf[i];
                if (x >= Center - h && x < Center + h && y >= Center - h && y < Center + h) return RingLevels[i];
            }
            return -1;
        }

        public static bool IsBankZone(int x, int y) => BankZone.Contains(new Vector2Int(x, y));

        /// <summary>¿El jugador puede usar esta casilla (construir o poner calles)?</summary>
        public static bool IsOpen(int x, int y, int playerLevel)
        {
            if (IsBankZone(x, y)) return true;
            int lvl = UnlockLevelAt(x, y);
            return lvl > 0 && playerLevel >= lvl;
        }

        /// <summary>¿Esta casilla del borde tiene algo del paisaje encima (río, vía, ruta, estación)?</summary>
        public static bool IsLandscapeFeature(int x, int y)
        {
            if (y >= RiverMinY - 1 && y <= RiverMaxY + 1) return true;
            if (x <= 3) return true;
            if (Station.Contains(new Vector2Int(x, y))) return true;
            if (y < BuildMin && x >= HighwayX - 1 && x <= HighwayX + HighwayWidth) return true;
            if (BankZone.Contains(new Vector2Int(x, y))) return true;
            return false;
        }

        /// <summary>El próximo nivel en el que se abre más terreno (0 si ya está todo abierto).</summary>
        public static int NextRingLevel(int playerLevel)
        {
            foreach (var l in RingLevels) if (l > playerLevel) return l;
            return 0;
        }
    }
}
