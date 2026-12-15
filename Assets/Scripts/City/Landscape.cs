using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// El paisaje de Valdoria: una sola pintura de Gemini (la que eligió Toto) con montañas, bosque,
    /// río con puentes de piedra, el tren y la fortaleza del Banco Central. Va de fondo, detrás de todo,
    /// mirando a la cámara y alineada con la grilla: la planicie nevada del medio es donde se construye
    /// (CityMap.IsScenery). Las calles, los edificios, los autos y la gente los pone el juego encima.
    /// </summary>
    public class Landscape : MonoBehaviour
    {
        /// <summary>Ancho y alto de la pintura en unidades del mundo (en el plano de la cámara).</summary>
        public static Vector2 ImageWorldSize(float cellSize)
        {
            float w = IsoView.FootprintWidth(1, 1, cellSize) / CityMap.CellU;
            return new Vector2(w, w / CityMap.ImageAspect);
        }

        /// <summary>
        /// Límites de la pintura en coordenadas de pantalla (x = a lo largo de ScreenRight, y = de SpriteUp),
        /// medidos desde la esquina de la casilla central. Sirve para que la cámara no se salga de la imagen.
        /// </summary>
        public static Rect ScreenBounds(float cellSize)
        {
            var size = ImageWorldSize(cellSize);
            float left = -CityMap.AnchorU * size.x;
            float bottom = -(1f - CityMap.AnchorV) * size.y;
            return new Rect(left, bottom, size.x, size.y);
        }

        string builtFolder;
        GameObject painting;

        /// <summary>Pone la pintura del país donde estás (o la de Valdoria si ese país todavía no tiene la suya).</summary>
        public void Build(CityGrid grid, int seed)
        {
            if (builtFolder == IsoView.ArtFolder) return;
            builtFolder = IsoView.ArtFolder;
            if (painting != null) Destroy(painting);
            var tex = IsoView.LoadTexture(CityMap.BackgroundPath);
            if (tex == null) { Debug.LogWarning("[Juego] Falta el fondo pintado " + CityMap.BackgroundPath); return; }
            tex.wrapMode = TextureWrapMode.Clamp;

            var b = ScreenBounds(grid.CellSize);
            // La esquina de la casilla central está en el mundo en (0,0,0) (CityGrid.Origin la deja en el medio)
            Vector3 center = grid.Origin + new Vector3(CityMap.Center * grid.CellSize, 0, CityMap.Center * grid.CellSize);
            Vector3 right = IsoView.Rotation * Vector3.right, up = IsoView.Rotation * Vector3.up, fwd = IsoView.Rotation * Vector3.forward;
            Vector3 mid = center + right * (b.x + b.width * 0.5f) + up * (b.y + b.height * 0.5f) + fwd * 300f; // bien atrás de todo

            var go = painting = new GameObject("FondoPintado");
            go.transform.SetParent(transform, false);
            go.transform.position = mid;
            go.transform.rotation = IsoView.Rotation;
            go.transform.localScale = new Vector3(b.width, b.height, 1);
            var mesh = new Mesh { name = "FondoQuad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = IsoView.UnlitMaterial(tex);
            mr.sortingOrder = -400;
        }

        /// <summary>El bosque ya viene pintado: no hay nada que talar.</summary>
        public void RefreshForest(int playerLevel) { }
    }

    /// <summary>Hace girar algo (las aspas de los molinos).</summary>
    public class Spinner : MonoBehaviour
    {
        public float speed = 40f;
        void Update() => transform.Rotate(0, 0, speed * Time.deltaTime, Space.Self);
    }
}
