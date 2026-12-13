namespace JuegoApp
{
    /// <summary>
    /// Punto de enganche para la Etapa 2 y 3: algunos edificios (restaurante, garage)
    /// tienen un "interior" con sus propias mejoras.
    ///
    /// Cómo se va a usar: un componente que implemente esta interfaz se agrega al
    /// GameObject del edificio. Cuando el jugador toca "Entrar", el panel del edificio
    /// llama a Open(). El multiplicador de ingreso se aplica en Building.IncomePerCycle.
    /// </summary>
    public interface IBuildingInterior
    {
        /// <summary>Texto del botón, por ejemplo "Entrar a la cocina" o "Abrir garage".</summary>
        string EnterButtonText { get; }

        /// <summary>Multiplicador extra de ingreso que dan las mejoras internas (1 = nada).</summary>
        float IncomeMultiplier { get; }

        /// <summary>Resumen corto para el panel del edificio en la ciudad (puede tener colores).</summary>
        string Summary { get; }

        /// <summary>Abre la pantalla del interior.</summary>
        void Open(Building building);

        /// <summary>Guarda el estado del interior como texto (JSON).</summary>
        string SaveState();

        /// <summary>Carga el estado del interior desde texto (JSON).</summary>
        void LoadState(string json);
    }
}
