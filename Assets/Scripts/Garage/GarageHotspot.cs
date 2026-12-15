using UnityEngine;

namespace JuegoApp
{
    /// <summary>Las partes del taller en 3D: cada una tiene su lugar para la cámara y su panel.</summary>
    public enum GarageStation { Overview, Car, Tools, Workbench, Races, Vehicles }

    /// <summary>Marca un objeto del garage en 3D que se puede tocar, y a qué parte del taller lleva.</summary>
    public class GarageHotspot : MonoBehaviour
    {
        public GarageStation Station;
    }
}
