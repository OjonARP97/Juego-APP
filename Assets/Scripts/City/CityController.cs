using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>Herramienta de calles: poner calle, poner cerco, borrar, o solo mover el mapa.</summary>
    public enum StreetTool { None, Road, Fence, Erase, Move }

    /// <summary>
    /// Traduce lo que hace el jugador (tocar, arrastrar, pellizcar) en acciones:
    /// mover la cámara, seleccionar edificios, ubicar edificios nuevos y dibujar calles y cercos.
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
        Vector2 lastPinchMid;
        const float DragThresholdPixels = 12f;

        // Selección
        public Building Selected { get; private set; }

        // Modo construcción
        public BuildingDefinition Placing { get; private set; }
        public string PlacingModel { get; private set; } = "";
        /// <summary>Edificio que se está cambiando de lugar (null si se está construyendo uno nuevo).</summary>
        public Building Moving { get; private set; }
        GameObject ghost;
        Vector2Int ghostCell;
        bool ghostValid;
        string ghostReason;

        // Modo calles
        public StreetTool Tool { get; private set; } = StreetTool.None;
        public event Action<StreetTool> ToolChanged;
        Vector2Int lastPaintCell;
        bool painting;
        int paintedThisGesture;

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
            if (scroll != 0 && !UIUtil.IsPointerOverUI(PointerInput.PrimaryPosition)) cityCamera.Zoom(scroll);

            if (PointerInput.CancelPressed)
            {
                if (Placing != null) CancelPlacement();
                else if (Tool != StreetTool.None) SetTool(StreetTool.None);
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

        bool PaintMode => Tool == StreetTool.Road || Tool == StreetTool.Fence || Tool == StreetTool.Erase;

        void HandleGestures()
        {
            int touches = PointerInput.TouchCount;

            // Dos dedos: pellizco = zoom, y moverlos juntos = mover el mapa
            if (touches >= 2)
            {
                var a = PointerInput.TouchPosition(0);
                var b = PointerInput.TouchPosition(1);
                float d = Vector2.Distance(a, b);
                var mid = (a + b) * 0.5f;
                if (lastPinchDistance > 0 && d > 0)
                {
                    cityCamera.ZoomByFactor(d / lastPinchDistance);
                    cityCamera.DragPan(lastPinchMid, mid);
                }
                lastPinchDistance = d;
                lastPinchMid = mid;
                gestureIsDrag = true; // al soltar no cuenta como toque
                painting = false;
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
                painting = false;
                paintedThisGesture = 0;
                if (!gestureOverUI && PaintMode) StartPaint(pos);
            }
            else if (down && pointerWasDown)
            {
                if (!gestureOverUI)
                {
                    if (!gestureIsDrag && Vector2.Distance(pos, gestureStart) > DragThresholdPixels * UIUtil.DpiScale)
                        gestureIsDrag = true;
                    if (painting) ContinuePaint(pos);
                    else if (gestureIsDrag) cityCamera.DragPan(lastPointer, pos);
                }
                lastPointer = pos;
            }
            else if (!down && pointerWasDown)
            {
                // Termina el gesto: si no se arrastró, es un toque
                if (painting) EndPaint();
                else if (!gestureOverUI && !gestureIsDrag) OnTap(lastPointer);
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
            if (Tool != StreetTool.None) return;

            // ¿Tocó un edificio?
            var ray = cityCamera.Cam.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 2000f);
            Building best = null;
            float bestDist = float.MaxValue;
            foreach (var hit in hits)
            {
                var b = hit.collider.GetComponentInParent<Building>();
                if (b != null && hit.distance < bestDist) { best = b; bestDist = hit.distance; }
            }
            if (best != null)
            {
                long got = city.Collect(best);
                if (got > 0) GameEvents.RaiseToast($"+{got} monedas");
                Select(best);
                return;
            }

            // Tocó el piso: si es terreno cerrado, avisar cuándo se abre
            if (cityCamera.ScreenToGround(screenPos, out var world))
            {
                var c = city.Grid.WorldToCell(world);
                if (city.Grid.InBounds(c.x, c.y) && !CityMap.IsBankZone(c.x, c.y))
                {
                    int lvl = CityMap.UnlockLevelAt(c.x, c.y);
                    if (lvl > city.Progress.Level) GameEvents.RaiseToast($"Este terreno se abre en nivel {lvl}");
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

        // ---------------- Calles y cercos ----------------

        public void SetTool(StreetTool tool)
        {
            if (tool != StreetTool.None) { CancelPlacement(); Select(null); }
            if (Tool == tool) return;
            Tool = tool;
            painting = false;
            ToolChanged?.Invoke(tool);
        }

        StreetKind PaintKind => Tool == StreetTool.Road ? StreetKind.Road : Tool == StreetTool.Fence ? StreetKind.Fence : StreetKind.None;

        void StartPaint(Vector2 screenPos)
        {
            if (!cityCamera.ScreenToGround(screenPos, out var world)) return;
            painting = true;
            lastPaintCell = city.Grid.WorldToCell(world);
            PaintCell(lastPaintCell);
        }

        void ContinuePaint(Vector2 screenPos)
        {
            if (!cityCamera.ScreenToGround(screenPos, out var world)) return;
            var cell = city.Grid.WorldToCell(world);
            if (cell == lastPaintCell) return;
            // Pinta todas las casillas entre la anterior y esta (calles derechas aunque el dedo vaya rápido),
            // primero en x y después en y, para que queden unidas por los lados
            var c = lastPaintCell;
            while (c.x != cell.x) { c.x += Math.Sign(cell.x - c.x); PaintCell(c); }
            while (c.y != cell.y) { c.y += Math.Sign(cell.y - c.y); PaintCell(c); }
            lastPaintCell = cell;
        }

        void PaintCell(Vector2Int c)
        {
            var kind = PaintKind;
            if (Tool == StreetTool.Erase)
            {
                if (city.Grid.StreetAt(c.x, c.y) != StreetKind.None && city.SetStreet(c.x, c.y, StreetKind.None)) paintedThisGesture++;
                return;
            }
            if (city.SetStreet(c.x, c.y, kind)) paintedThisGesture++;
        }

        void EndPaint()
        {
            painting = false;
            if (paintedThisGesture == 0 && Tool != StreetTool.Erase && cityCamera.ScreenToGround(lastPointer, out var world))
            {
                var c = city.Grid.WorldToCell(world);
                if (city.Grid.InBounds(c.x, c.y) && !CityMap.IsOpen(c.x, c.y, city.Progress.Level))
                {
                    int lvl = CityMap.UnlockLevelAt(c.x, c.y);
                    GameEvents.RaiseToast(lvl > 0 ? $"Este terreno se abre en nivel {lvl}" : "Ahí no se puede: es paisaje");
                }
                else if (city.Grid.BuildingAtCell(c.x, c.y) != null) GameEvents.RaiseToast("Ahí hay un edificio");
            }
            if (paintedThisGesture > 0) GameEvents.RaiseCityChanged();
        }

        // ---------------- Construcción ----------------

        public void StartPlacement(BuildingDefinition def, string model = null)
        {
            if (string.IsNullOrEmpty(model)) model = BestModel(def);
            if (!city.CanStartBuilding(def, model, out var reason)) { GameEvents.RaiseToast(reason); return; }
            SetTool(StreetTool.None);
            CancelPlacement();
            Select(null);
            Placing = def;
            PlacingModel = model;
            BuildGhost();

            // Empieza en el centro de la pantalla
            ghostCell = new Vector2Int(int.MinValue, int.MinValue);
            MoveGhostTo(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            GameEvents.RaisePlacementChanged(def);
        }

        /// <summary>
        /// Cambiar de lugar un edificio ya construido: se elige el lugar nuevo igual que al construir.
        /// Mientras tanto su terreno queda libre (por si se lo quiere correr un poquito).
        /// </summary>
        public void StartMove(Building b)
        {
            if (b == null) return;
            SetTool(StreetTool.None);
            CancelPlacement();
            Select(null);
            Moving = b;
            city.Grid.Free(b.GridX, b.GridY, b.Definition.SizeX, b.Definition.SizeZ);
            b.gameObject.SetActive(false);
            Placing = b.Definition;
            PlacingModel = b.Model;
            BuildGhost();
            ghostCell = new Vector2Int(int.MinValue, int.MinValue);
            MoveGhostTo(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            GameEvents.RaisePlacementChanged(Placing);
        }

        /// <summary>El mejor modelo que ya tenés desbloqueado (en la decoración, el más nuevo).</summary>
        public string BestModel(BuildingDefinition def)
        {
            if (!def.HasModels) return "";
            if (!def.IsDecoration) return def.DefaultModel;
            string best = def.DefaultModel;
            foreach (var m in def.Models) if (city.Progress.Level >= m.UnlockLevel) best = m.Id;
            return best;
        }

        /// <summary>Cambia el modelo mientras elegís dónde construir (dir = +1 siguiente, -1 anterior).</summary>
        public void CycleModel(int dir)
        {
            if (Placing == null || !Placing.HasModels) return;
            var models = Placing.Models;
            int i = Placing.ModelIndex(PlacingModel);
            for (int k = 0; k < models.Length; k++)
            {
                i = (i + dir + models.Length) % models.Length;
                if (city.Progress.Level >= models[i].UnlockLevel) break;
            }
            PlacingModel = models[i].Id;
            var cell = ghostCell;
            BuildGhost();
            ghostCell = new Vector2Int(int.MinValue, int.MinValue);
            PlaceGhostAt(cell);
            GameEvents.RaisePlacementChanged(Placing);
        }

        void BuildGhost()
        {
            if (ghost != null) Destroy(ghost);
            ghost = new GameObject("VistaPrevia");
            var cs = city.Grid.CellSize;
            BuildingVisuals.CreateDrawing(Placing, PlacingModel, Moving != null ? Moving.Level : 1, ghost.transform, cs, out var ghostDrawing);
            if (ghostDrawing != null && Moving != null) ghostDrawing.flipX = Moving.Flipped;
            // Rombo de color en el piso que muestra el terreno que ocupa
            var marker = IsoView.FlatRect("Terreno", ghost.transform,
                -Placing.SizeX * cs * 0.5f, -Placing.SizeZ * cs * 0.5f, Placing.SizeX * cs * 0.5f, Placing.SizeZ * cs * 0.5f, 0.06f,
                IsoView.NewMaterial(Color.green));
            marker.name = "Marca";
        }

        public void CancelPlacement()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            if (Moving != null)
            {
                // Se canceló la mudanza: vuelve a su lugar
                if (Moving != null && Moving.gameObject != null)
                {
                    city.Grid.Occupy(Moving, Moving.GridX, Moving.GridY, Moving.Definition.SizeX, Moving.Definition.SizeZ);
                    Moving.gameObject.SetActive(true);
                }
                Moving = null;
            }
            if (Placing != null)
            {
                Placing = null;
                GameEvents.RaisePlacementChanged(null);
            }
        }

        public void ConfirmPlacement()
        {
            if (Placing == null) return;
            if (!ghostValid) { GameEvents.RaiseToast(ghostReason ?? "No se puede construir ahí"); return; }
            var def = Placing;
            var cell = ghostCell;
            if (Moving != null)
            {
                var b = Moving;
                Moving = null;
                city.MoveTo(b, cell.x, cell.y);
                b.gameObject.SetActive(true);
                CancelPlacement();
                Select(b);
                return;
            }
            if (city.TryBuild(def, cell.x, cell.y, PlacingModel))
            {
                CancelPlacement();
                var built = city.BuildingAt(cell.x, cell.y);
                if (built != null) Select(built);
            }
        }

        /// <summary>Texto de ayuda mientras se ubica algo (por ejemplo a cuántos edificios llega la decoración).</summary>
        public string PlacementHint
        {
            get
            {
                if (Placing == null || ghost == null) return "";
                if (Moving != null) return "Elegí el lugar nuevo y confirmá (gratis)";
                if (!ghostValid) return ghostReason ?? "";
                if (Placing.IsDecoration)
                {
                    int n = city.BuildingsInRadius(Placing, ghostCell.x, ghostCell.y);
                    return $"Suma +{Placing.HappinessFor(PlacingModel)}% de monedas a {n} edificio{(n == 1 ? "" : "s")} cerca";
                }
                return "";
            }
        }

        void MoveGhostTo(Vector2 screenPos)
        {
            if (ghost == null || !cityCamera.ScreenToGround(screenPos, out var world)) return;
            int w = Placing.SizeX, d = Placing.SizeZ;
            var cell = city.Grid.WorldToCell(world);
            // Para terrenos grandes, el cursor queda en el centro
            cell -= new Vector2Int((w - 1) / 2, (d - 1) / 2);
            PlaceGhostAt(cell);
        }

        void PlaceGhostAt(Vector2Int cell)
        {
            if (ghost == null || Placing == null) return;
            int w = Placing.SizeX, d = Placing.SizeZ;
            cell.x = Mathf.Clamp(cell.x, 0, city.Grid.Width - w);
            cell.y = Mathf.Clamp(cell.y, 0, city.Grid.Height - d);
            if (cell == ghostCell) return;

            ghostCell = cell;
            ghost.transform.position = city.Grid.AreaCenter(cell.x, cell.y, w, d);
            ghostValid = city.CanPlace(Placing, cell.x, cell.y, out ghostReason);
            var tint = ghostValid ? new Color(0.75f, 1f, 0.75f, 0.85f) : new Color(1f, 0.55f, 0.55f, 0.75f);
            BuildingVisuals.TintAll(ghost, tint);
            var marker = ghost.transform.Find("Marca");
            if (marker != null) marker.GetComponent<Renderer>().material.color = ghostValid ? new Color(0.35f, 0.9f, 0.4f) : new Color(0.95f, 0.3f, 0.3f);
            GameEvents.RaisePlacementChanged(Placing);
        }
    }
}
