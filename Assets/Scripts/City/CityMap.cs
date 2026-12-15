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
    /// - El Banco Central va en su zona aparte, dentro de la fortaleza (arriba a la izquierda).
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

        /// <summary>Zona aparte del Banco Central (10 x 10 casillas: todo el patio de la fortaleza pintada, con lugar para defensas).</summary>
        public static readonly RectInt BankZone = new RectInt(67, 102, 10, 10);

        /// <summary>Ruta de la demo de Valdoria (?demo=valdoria).</summary>
        public const int HighwayX = 92;

        // ---------------- Fondo pintado (imagen de Gemini de Toto) ----------------
        // El paisaje (montañas, bosque, río con puentes, tren y la fortaleza del banco) es UNA sola pintura.
        // Se construye solo sobre la planicie nevada del medio. La casilla (Center, Center) cae en el punto
        // (AnchorU, AnchorV) de la imagen y cada casilla mide CellU de ancho (en fracción del ancho de la imagen).
        public const string BackgroundPath = "Gemini/Fondo/mapa-valdoria";
        public const float ImageAspect = 2720f / 1530f;
        public const float AnchorU = 0.5f, AnchorV = 760f / 1125f; // (0,0) = arriba a la izquierda
        public const float CellU = 30f / 2000f;                       // ancho de una casilla en la imagen

        /// <summary>Borde de la planicie donde se puede construir (en fracción de la imagen, arriba a la izquierda = 0,0).</summary>
        static readonly Vector2[] Plain = Px(
            300, 470, 470, 430, 640, 360, 880, 300, 1000, 320, 1100, 400, 1250, 460, 1420, 550, 1600, 650,
            1800, 720, 1960, 800, 1960, 950, 1700, 1010, 1400, 1070, 800, 1060, 560, 1060, 200, 1040,
            180, 880, 200, 760, 180, 600, 220, 520);

        static Vector2[] Px(params float[] v)
        {
            var r = new Vector2[v.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector2(v[2 * i] / 2000f, v[2 * i + 1] / 1125f);
            return r;
        }

        /// <summary>Punto de la imagen (fracción, arriba a la izquierda = 0,0) de un punto de la grilla (con decimales).</summary>
        public static Vector2 ImagePoint(float gx, float gy)
        {
            float half = CellU * 0.5f;
            float u = AnchorU + half * ((gx - Center) - (gy - Center));
            float v = AnchorV - half * Mathf.Sin(IsoView.Pitch * Mathf.Deg2Rad) * ((gx - Center) + (gy - Center)) * ImageAspect;
            return new Vector2(u, v);
        }

        static bool InPolygon(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[i]; var b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) c = !c;
            }
            return c;
        }

        /// <summary>¿Hay paisaje fijo en esta casilla (río, bosque, montañas, fortaleza)? Ahí no se construye nunca.</summary>
        public static bool IsScenery(int x, int y) => !InPolygon(Plain, ImagePoint(x + 0.5f, y + 0.5f));

        /// <summary>Nivel del jugador que abre esta casilla. -1 = paisaje fijo (no se construye nunca).</summary>
        public static int UnlockLevelAt(int x, int y)
        {
            if (IsScenery(x, y)) return -1;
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

        /// <summary>El próximo nivel en el que se abre más terreno (0 si ya está todo abierto).</summary>
        public static int NextRingLevel(int playerLevel)
        {
            foreach (var l in RingLevels) if (l > playerLevel) return l;
            return 0;
        }
    }
}
