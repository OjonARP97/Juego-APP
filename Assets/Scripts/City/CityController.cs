using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Traduce lo que hace el jugador (tocar, arrastrar, pellizcar) en acciones:
    /// mover la cámara, seleccionar edificios y ubicar edificios nuevos.
    /// </summary>
    public class CityController : MonoBehaviour
    {
        CityManager city;
        CityCamera cityCamera;

        // Estado del gesto actual
        bool pointerWasDown;
        bool gestureOverUI;
        bool gestureIsDrag;
        Vector2 gestureStart;
        Vector2 lastPointer;
        float lastPinchDistance;
        const float DragThresholdPixels = 12f;

        // Selección
        public Building Selected { get; private set; }

        // Modo construcción
        public BuildingDefinition Placing { get; private set; }
        GameObject ghost;
        Vector2Int ghostCell;
        bool ghostValid;

        public void Init(CityManager city, CityCamera cam)
        {
            this.city = city;
            cityCamera = cam;
        }

        void Update()
        {
            if (city == null) return;

            cityCamera.KeyPan(PointerInput.KeyboardMove, Time.unscaledDeltaTime);

            float scroll = PointerInput.Scroll;
            if (scroll != 0 && !UIUtil.IsPointerOverUI(PointerInput.PrimaryPosition)) cityCamera.Zoom(scroll * 3f);

            if (PointerInput.CancelPressed)
            {
                if (Placing != null) CancelPlacement();
                else Select(null);
            }

            HandleGestures();

            // Con mouse, la vista previa sigue al cursor sin hacer clic
            if (Placing != null && PointerInput.HasMouse && PointerInput.TouchCount == 0 && !PointerInput.PrimaryHeld)
            {
                var p = PointerInput.PrimaryPosition;
                if (!UIUtil.IsPointerOverUI(p)) MoveGhostTo(p);
            }
        }

        void HandleGestures()
        {
            int touches = PointerInput.TouchCount;

            // Pellizco con dos dedos = zoom
            if (touches >= 2)
            {
                var a = PointerInput.TouchPosition(0);
                var b = PointerInput.TouchPosition(1);
                float d = Vector2.Distance(a, b);
                if (lastPinchDistance > 0 && d > 0) cityCamera.ZoomByFactor(d / lastPinchDistance);
                lastPinchDistance = d;
                gestureIsDrag = true; // al soltar no cuenta como toque
                lastPointer = PointerInput.PrimaryPosition;
                return;
            }
            lastPinchDistance = 0;

            bool down = PointerInput.PrimaryHeld;
            var pos = PointerInput.PrimaryPosition;

            if (down && !pointerWasDown)
            {
                // Empieza un gesto
                gestureStart = pos;
                lastPointer = pos;
                gestureIsDrag = false;
                gestureOverUI = UIUtil.IsPointerOverUI(pos);
            }
            else if (down && pointerWasDown)
            {
                if (!gestureOverUI)
                {
                    if (!gestureIsDrag && Vector2.Distance(pos, gestureStart) > DragThresholdPixels * UIUtil.DpiScale)
                        gestureIsDrag = true;
                    if (gestureIsDrag) cityCamera.DragPan(lastPointer, pos);
                }
                lastPointer = pos;
            }
            else if (!down && pointerWasDown)
            {
                // Termina el gesto: si no se arrastró, es un toque
                if (!gestureOverUI && !gestureIsDrag) OnTap(lastPointer);
            }

            pointerWasDown = down;
        }

        void OnTap(Vector2 screenPos)
        {
            if (Placing != null)
            {
                var before = ghostCell;
                MoveGhostTo(screenPos);
                // En PC el cursor ya estaba ahí: un clic construye.
                // En celular el primer toque mueve la vista previa y el segundo (o "Confirmar") construye.
                if (ghostCell == before || PointerInput.HasMouse) ConfirmPlacement();
                return;
            }

            // ¿Tocó un edificio?
            var ray = cityCamera.Cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 500f))
            {
                var b = hit.collider.GetComponentInParent<Building>();
                if (b != null)
                {
                    long got = city.Collect(b);
                    if (got > 0) GameEvents.RaiseToast($"+{got} monedas");
                    Select(b);
                    return;
                }
            }
            Select(null);
        }

        // ---------------- Selección ----------------

        public void Select(Building b)
        {
            if (Selected == b) return;
            if (Selected != null) Selected.SetSelected(false);
            Selected = b;
            if (Selected != null) Selected.SetSelected(true);
            GameEvents.RaiseSelectionChanged(Selected);
        }

        // ---------------- Construcción ----------------

        public void StartPlacement(BuildingDefinition def)
        {
            if (!city.CanStartBuilding(def, out var reason)) { GameEvents.RaiseToast(reason); return; }
            CancelPlacement();
            Select(null);
            Placing = def;

            ghost = new GameObject("VistaPrevia");
            float footprint = def.Size * city.Grid.CellSize;
            var body = BuildingVisuals.Create(def, ghost.transform);
            body.localScale = new Vector3(footprint, footprint, footprint);

            // Empieza en el centro de la pantalla
            ghostCell = new Vector2Int(int.MinValue, int.MinValue);
            MoveGhostTo(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            GameEvents.RaisePlacementChanged(def);
        }

        public void CancelPlacement()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            if (Placing != null)
            {
                Placing = null;
                GameEvents.RaisePlacementChanged(null);
            }
        }

        public void ConfirmPlacement()
        {
            if (Placing == null) return;
            if (!ghostValid) { GameEvents.RaiseToast("No se puede construir ahí"); return; }
            var def = Placing;
            var cell = ghostCell;
            if (city.TryBuild(def, cell.x, cell.y))
            {
                CancelPlacement();
                var built = city.BuildingAt(cell.x, cell.y);
                if (built != null) Select(built);
            }
        }

        void MoveGhostTo(Vector2 screenPos)
        {
            if (ghost == null || !cityCamera.ScreenToGround(screenPos, out var world)) return;
            int size = Placing.Size;
            var cell = city.Grid.WorldToCell(world);
            // Para edificios de 2x2, el cursor queda en el centro
            cell -= new Vector2Int((size - 1) / 2, (size - 1) / 2);
            cell.x = Mathf.Clamp(cell.x, 0, city.Grid.Width - size);
            cell.y = Mathf.Clamp(cell.y, 0, city.Grid.Height - size);
            if (cell == ghostCell) return;

            ghostCell = cell;
            ghost.transform.position = city.Grid.AreaCenter(cell.x, cell.y, size) + Vector3.up * 0.05f;
            ghostValid = city.Grid.IsAreaFree(cell.x, cell.y, size);
            BuildingVisuals.TintAll(ghost, ghostValid ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.35f, 0.35f));
        }
    }
}
