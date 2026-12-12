using System;

namespace JuegoApp
{
    /// <summary>
    /// Eventos globales simples para que las partes del juego se avisen cosas
    /// sin depender directamente unas de otras (la UI escucha, la lógica avisa).
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Mostrar un mensaje corto en pantalla.</summary>
        public static event Action<string> Toast;
        /// <summary>Cambió el edificio seleccionado (puede ser null).</summary>
        public static event Action<Building> SelectionChanged;
        /// <summary>Empezó o terminó el modo construcción (null = terminó).</summary>
        public static event Action<BuildingDefinition> PlacementChanged;
        /// <summary>Se construyó, mejoró o quitó un edificio.</summary>
        public static event Action CityChanged;

        public static void RaiseToast(string msg) => Toast?.Invoke(msg);
        public static void RaiseSelectionChanged(Building b) => SelectionChanged?.Invoke(b);
        public static void RaisePlacementChanged(BuildingDefinition d) => PlacementChanged?.Invoke(d);
        public static void RaiseCityChanged() => CityChanged?.Invoke();

        /// <summary>Limpia suscriptores (al reiniciar la partida).</summary>
        public static void Clear()
        {
            Toast = null;
            SelectionChanged = null;
            PlacementChanged = null;
            CityChanged = null;
        }
    }
}
