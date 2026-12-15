using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// El garage por dentro, en 3D (boceto con cubos). Al abrir el garage se ve el taller con tu auto
    /// en el medio y tocás lo que querés usar:
    /// - Tu auto o los autos de la izquierda: elegir y comprar autos.
    /// - El panel de herramientas: mejorar las piezas del auto.
    /// - La cartelera de carreras: correr.
    /// - El micro y el avión: construir los vehículos para viajar.
    /// Cada cosa abre su menú (GarageScreen, solo con esa parte). Arrastrando se gira un poco la vista.
    ///
    /// El garage se arma lejos de la ciudad (en la misma escena), igual que las carreras.
    /// </summary>
    public class GarageView3D : MonoBehaviour
    {
        static GarageView3D instance;
        public static bool IsOpen => instance != null && instance.visible;

        static readonly Vector3 Origin = new Vector3(-5000, 0, 5000);
        const float RoomW = 16f, RoomD = 12f, WallH = 4f;

        GarageInterior garage;
        bool visible;

        Transform room, carSpot, dealerSpot;
        Camera cam;
        Camera cityCam;
        float yaw;            // giro de la vista al arrastrar
        float yawTarget;

        // Interfaz
        CanvasScaler scaler;
        GameObject canvasGo;
        RectTransform canvasRect;
        Text titleText, coinsText;
        readonly List<(Vector3 anchor, RectTransform label)> labels = new List<(Vector3, RectTransform)>();

        // Toques
        bool pointerWasDown, gestureOverUI, gestureDrag;
        Vector2 gestureStart, lastPointer;

        // ================= Abrir y cerrar =================

        public static void Show(GarageInterior garage)
        {
            if (instance == null)
            {
                instance = new GameObject("GarageEn3D").AddComponent<GarageView3D>();
                instance.Build();
            }
            instance.Open(garage);
        }

        /// <summary>Oculta el garage sin volver a la ciudad (al empezar una carrera).</summary>
        public static void Suspend()
        {
            if (instance == null) return;
            instance.SetVisible(false);
        }

        /// <summary>Cierra el garage y vuelve a la ciudad (también lo usa la prueba automática).</summary>
        public static void CloseIfOpen()
        {
            if (instance != null) instance.Close();
        }

        void Open(GarageInterior g)
        {
            if (garage != null) garage.Changed -= RebuildCars;
            garage = g;
            garage.Changed += RebuildCars;

            // Se apaga la ciudad mientras estás adentro (cámara, controles y botones de la ciudad)
            var gm = GameManager.Instance;
            var main = Camera.main;
            if (main != null && main != cam) { cityCam = main; cityCam.enabled = false; }
            if (gm != null && gm.Controller != null) gm.Controller.enabled = false;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(false);

            RebuildCars();
            SetVisible(true);
            Debug.Log("[Juego] Garage en 3D abierto");
        }

        void Close()
        {
            GarageScreen.Hide();
            if (garage != null) garage.Changed -= RebuildCars;
            var gm = GameManager.Instance;
            if (cityCam != null) cityCam.enabled = true;
            if (gm != null && gm.Controller != null) gm.Controller.enabled = true;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(true);
            if (instance == this) instance = null;
            Destroy(gameObject);
            GameEvents.RaiseCityChanged();
        }

        void SetVisible(bool v)
        {
            visible = v;
            room.gameObject.SetActive(v);
            cam.enabled = v;
            canvasGo.SetActive(v);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (room != null) Destroy(room.gameObject);
        }

        // ================= Armado del garage =================

        void Build()
        {
            room = new GameObject("Garage por dentro").transform;
            room.position = Origin;
            var r = room;

            var floor = new Color(0.5f, 0.52f, 0.55f);
            var wall = new Color(0.78f, 0.74f, 0.66f);
            var wallSide = new Color(0.7f, 0.66f, 0.58f);
            var yellow = new Color(0.95f, 0.8f, 0.15f);

            // Piso, paredes y una franja oscura abajo de las paredes
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(0, -0.05f, 0), new Vector3(RoomW, 0.1f, RoomD), floor);
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(0, WallH / 2, RoomD / 2), new Vector3(RoomW, WallH, 0.3f), wall);
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(-RoomW / 2, WallH / 2, 0), new Vector3(0.3f, WallH, RoomD), wallSide);
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(RoomW / 2, WallH / 2, 0), new Vector3(0.3f, WallH, RoomD), wallSide);
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(0, 0.3f, RoomD / 2 - 0.2f), new Vector3(RoomW, 0.6f, 0.1f), new Color(0.35f, 0.33f, 0.3f));

            // Lugar del auto: líneas amarillas en el piso
            foreach (var x in new[] { -1.8f, 1.8f })
                BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(x, 0.01f, 0.5f), new Vector3(0.15f, 0.02f, 5.5f), yellow);
            BuildingVisuals.Part(PrimitiveType.Cube, r, new Vector3(0, 0.01f, 3.25f), new Vector3(3.75f, 0.02f, 0.15f), yellow);

            carSpot = new GameObject("TuAuto").transform;
            carSpot.SetParent(r, false);
            carSpot.localPosition = new Vector3(0, 0, 0.5f);
            carSpot.localRotation = Quaternion.Euler(0, -25, 0);
            AddGarageHotspot(carSpot.gameObject, GarageSection.Cars, new Vector3(0, 0.9f, 0), new Vector3(2.4f, 1.8f, 4.6f));

            dealerSpot = new GameObject("Autos").transform;
            dealerSpot.SetParent(r, false);

            BuildTools(r);
            BuildRaceBoard(r);
            BuildVehicles(r);

            // Cámara: mira el garage desde adelante y arriba, como una maqueta
            var camGo = new GameObject("CamaraGarage");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f);
            PlaceCamera(true);

            BuildUI();
            AddLabel("Tu auto", new Vector3(0, 2.6f, 0.5f), GarageSection.Cars);
            AddLabel("Herramientas\n(mejorar piezas)", new Vector3(-4.5f, 3.9f, 5.4f), GarageSection.Parts);
            AddLabel("Carreras", new Vector3(4.5f, 3.9f, 5.4f), GarageSection.Races);
            AddLabel("Autos", new Vector3(-6f, 2.2f, -1.4f), GarageSection.Cars);
            AddLabel("Micro y avión", new Vector3(5.6f, 3.4f, -1f), GarageSection.Vehicles);
        }

        void AddGarageHotspot(GameObject go, GarageSection section, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            go.AddComponent<GarageHotspot>().Section = section;
        }

        /// <summary>Banco de trabajo con un panel de herramientas colgadas atrás.</summary>
        void BuildTools(Transform r)
        {
            var t = new GameObject("Herramientas").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(-4.5f, 0, RoomD / 2 - 0.2f);
            var wood = new Color(0.55f, 0.38f, 0.22f);
            var metal = new Color(0.62f, 0.64f, 0.68f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.95f, -0.6f), new Vector3(3.6f, 0.15f, 1.1f), wood);
            foreach (var x in new[] { -1.6f, 1.6f })
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 0.45f, -0.6f), new Vector3(0.15f, 0.9f, 1f), wood * 0.8f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 2.4f, 0), new Vector3(3.8f, 2f, 0.08f), new Color(0.82f, 0.68f, 0.45f));
            // Herramientas colgadas: llaves, martillo, destornilladores
            for (int i = 0; i < 4; i++)
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(-1.4f + i * 0.35f, 2.6f, -0.08f), new Vector3(0.1f, 0.6f + i * 0.12f, 0.05f), metal);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0.2f, 2.5f, -0.08f), new Vector3(0.1f, 0.9f, 0.06f), wood * 0.7f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0.2f, 2.95f, -0.1f), new Vector3(0.45f, 0.2f, 0.12f), metal * 0.8f);
            for (int i = 0; i < 3; i++)
                BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(0.9f + i * 0.3f, 2.4f, -0.08f), new Vector3(0.1f, 0.3f, 0.1f), i == 1 ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.95f, 0.8f, 0.2f));
            // Caja de herramientas roja y un gato hidráulico en el piso
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(-0.9f, 1.25f, -0.6f), new Vector3(0.9f, 0.45f, 0.5f), new Color(0.85f, 0.15f, 0.15f));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(1.2f, 1.2f, -0.6f), new Vector3(0.5f, 0.35f, 0.4f), new Color(0.2f, 0.35f, 0.75f));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(2.6f, 0.15f, -1.2f), new Vector3(0.5f, 0.3f, 1.2f), new Color(0.9f, 0.3f, 0.1f));
            AddGarageHotspot(t.gameObject, GarageSection.Parts, new Vector3(0, 1.7f, -0.5f), new Vector3(4.2f, 3.4f, 1.8f));
        }

        /// <summary>Cartelera con el mapa de un circuito, banderas a cuadros y un trofeo.</summary>
        void BuildRaceBoard(Transform r)
        {
            var t = new GameObject("Carreras").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(4.5f, 0, RoomD / 2 - 0.2f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 2.3f, 0), new Vector3(3.6f, 2.2f, 0.08f), new Color(0.15f, 0.4f, 0.25f));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 2.3f, 0.02f), new Vector3(3.8f, 2.4f, 0.04f), new Color(0.35f, 0.25f, 0.15f));
            // Circuito dibujado en la cartelera (un óvalo de piezas grises)
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var p = new Vector3(Mathf.Cos(a) * 1.25f, 2.3f + Mathf.Sin(a) * 0.65f, -0.07f);
                float ang = Mathf.Atan2(Mathf.Cos(a) * 0.65f, -Mathf.Sin(a) * 1.25f) * Mathf.Rad2Deg;
                BuildingVisuals.Part(PrimitiveType.Cube, t, p, new Vector3(0.42f, 0.1f, 0.04f), new Color(0.85f, 0.85f, 0.85f), new Vector3(0, 0, ang));
            }
            // Bandera a cuadros
            BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(-2.3f, 1.2f, -0.4f), new Vector3(0.08f, 1.2f, 0.08f), new Color(0.3f, 0.3f, 0.3f));
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 2; y++)
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(-2.05f + x * 0.22f, 2.2f - y * 0.22f, -0.4f), new Vector3(0.22f, 0.22f, 0.03f),
                        (x + y) % 2 == 0 ? Color.white : new Color(0.1f, 0.1f, 0.1f));
            // Trofeo sobre una mesita
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(1.9f, 0.5f, -0.6f), new Vector3(0.8f, 1f, 0.8f), new Color(0.3f, 0.3f, 0.35f));
            BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(1.9f, 1.15f, -0.6f), new Vector3(0.25f, 0.15f, 0.25f), UIFactory.Gold);
            BuildingVisuals.Part(PrimitiveType.Sphere, t, new Vector3(1.9f, 1.5f, -0.6f), new Vector3(0.45f, 0.45f, 0.45f), UIFactory.Gold);
            AddGarageHotspot(t.gameObject, GarageSection.Races, new Vector3(0, 1.8f, -0.4f), new Vector3(5f, 3.6f, 1.6f));
        }

        /// <summary>Portón grande a la derecha, un micro y un avión de juguete arriba de un cajón.</summary>
        void BuildVehicles(Transform r)
        {
            var t = new GameObject("MicroYAvion").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(5.6f, 0, -1f);
            // Portón con franjas
            for (int i = 0; i < 6; i++)
                BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(RoomW / 2 - 5.6f - 0.2f, 0.3f + i * 0.55f, 0), new Vector3(0.08f, 0.5f, 4.2f),
                    i % 2 == 0 ? new Color(0.55f, 0.57f, 0.6f) : new Color(0.45f, 0.47f, 0.5f));
            // Micro
            var bus = new Color(0.95f, 0.75f, 0.15f);
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.05f, -0.6f), new Vector3(1.6f, 1.5f, 3.6f), bus);
            for (int i = 0; i < 4; i++)
                foreach (var x in new[] { -0.81f, 0.81f })
                    BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(x, 1.4f, -1.8f + i * 0.8f), new Vector3(0.02f, 0.45f, 0.6f), new Color(0.6f, 0.8f, 0.95f));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.3f, -2.41f), new Vector3(1.4f, 0.6f, 0.02f), new Color(0.6f, 0.8f, 0.95f));
            foreach (var x in new[] { -0.8f, 0.8f })
                foreach (var z in new[] { -1.8f, 0.6f })
                    BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.32f, z), new Vector3(0.65f, 0.12f, 0.65f), new Color(0.12f, 0.12f, 0.14f), new Vector3(0, 0, 90));
            // Avión de juguete arriba de un cajón
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 0.45f, 2.6f), new Vector3(1.4f, 0.9f, 1.4f), new Color(0.55f, 0.4f, 0.25f));
            BuildingVisuals.Part(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f, 2.6f), new Vector3(0.35f, 0.7f, 0.35f), Color.white, new Vector3(90, 0, 0));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.3f, 2.7f), new Vector3(1.8f, 0.06f, 0.4f), new Color(0.2f, 0.45f, 0.85f));
            BuildingVisuals.Part(PrimitiveType.Cube, t, new Vector3(0, 1.55f, 2.05f), new Vector3(0.06f, 0.45f, 0.3f), new Color(0.2f, 0.45f, 0.85f));
            AddGarageHotspot(t.gameObject, GarageSection.Vehicles, new Vector3(0, 1.1f, 0.4f), new Vector3(2.2f, 2.4f, 6.4f));
        }

        /// <summary>Vuelve a dibujar tu auto (el elegido) y los otros autos a la izquierda.</summary>
        void RebuildCars()
        {
            if (garage == null || carSpot == null) return;
            foreach (Transform c in carSpot) Destroy(c.gameObject);
            foreach (Transform c in dealerSpot) Destroy(c.gameObject);

            var selected = garage.SelectedCar;
            if (selected != null) RaceCar.BuildVisual(carSpot, selected.Color, false);

            // Los demás autos, estacionados contra la pared izquierda. Los que no son tuyos se ven grises.
            int i = 0;
            foreach (var car in GarageCatalog.Cars)
            {
                if (car == selected) continue;
                var spot = new GameObject("Auto_" + car.Id).transform;
                spot.SetParent(dealerSpot, false);
                spot.localPosition = new Vector3(-5.9f, 0, -4f + i * 2.6f);
                spot.localRotation = Quaternion.Euler(0, 90, 0);
                spot.localScale = Vector3.one * 0.85f;
                var color = garage.Owns(car) ? car.Color : Color.Lerp(car.Color, new Color(0.5f, 0.5f, 0.5f), 0.6f);
                RaceCar.BuildVisual(spot, color, false);
                AddGarageHotspot(spot.gameObject, GarageSection.Cars, new Vector3(0, 0.8f, 0), new Vector3(2.2f, 1.6f, 4.4f));
                i++;
            }
        }

        // ================= Interfaz =================

        void BuildUI()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazGarage3D");
            canvas.sortingOrder = 15; // debajo de los menús del garage (20)
            canvas.transform.SetParent(transform, false);
            canvasGo = canvas.gameObject;
            canvasRect = (RectTransform)canvas.transform;
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            var top = UIFactory.Panel("Arriba", root, UIFactory.PanelColor);
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.offsetMin = new Vector2(0, -80);
            top.rectTransform.offsetMax = Vector2.zero;
            titleText = UIFactory.Label("Titulo", top.transform, "Garage", 28, UIFactory.Gold);
            titleText.rectTransform.anchorMin = new Vector2(0, 0);
            titleText.rectTransform.anchorMax = new Vector2(1, 1);
            titleText.rectTransform.offsetMin = new Vector2(16, 30);
            titleText.rectTransform.offsetMax = new Vector2(-230, -6);
            titleText.resizeTextForBestFit = true; titleText.resizeTextMinSize = 16; titleText.resizeTextMaxSize = 28;
            coinsText = UIFactory.Label("Monedas", top.transform, "", 20, Color.white);
            coinsText.supportRichText = true;
            coinsText.rectTransform.anchorMin = new Vector2(0, 0);
            coinsText.rectTransform.anchorMax = new Vector2(1, 0);
            coinsText.rectTransform.pivot = new Vector2(0, 0);
            coinsText.rectTransform.offsetMin = new Vector2(16, 4);
            coinsText.rectTransform.offsetMax = new Vector2(-230, 32);

            var close = UIFactory.Button("Volver", root, "Volver a la ciudad", UIFactory.RedColor, Close, 20);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(210, 56));

            var hint = UIFactory.Label("Ayuda", root, "Tocá algo del garage para usarlo. Arrastrá para mirar.", 20, Color.white, TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0, 0);
            hint.rectTransform.anchorMax = new Vector2(1, 0);
            hint.rectTransform.pivot = new Vector2(0.5f, 0);
            hint.rectTransform.offsetMin = new Vector2(10, 16);
            hint.rectTransform.offsetMax = new Vector2(-10, 60);
            var outline = hint.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(2, -2);
        }

        /// <summary>Cartel que flota arriba de cada cosa del garage. También se puede tocar.</summary>
        void AddLabel(string text, Vector3 localAnchor, GarageSection section)
        {
            var btn = UIFactory.Button("Cartel_" + section, canvasRect, text, new Color(0.1f, 0.12f, 0.18f, 0.85f), () => OpenSection(section), 20);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(text.Contains("\n") ? 190 : 170, text.Contains("\n") ? 62 : 44);
            var t = btn.GetComponentInChildren<Text>();
            t.color = UIFactory.Gold;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = 20;
            labels.Add((localAnchor, rt));
        }

        void OpenSection(GarageSection section)
        {
            if (garage == null) return;
            Debug.Log("[Juego] Garage: abrir " + section);
            GarageScreen.Show(garage, section);
        }

        // ================= Cada cuadro =================

        void PlaceCamera(bool instant)
        {
            if (cam == null) return;
            bool portrait = Screen.height > Screen.width;
            float aspect = cam.aspect > 0 ? cam.aspect : 16f / 9f;
            float wantH = 70f * Mathf.Deg2Rad;
            cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(wantH / 2f) / aspect) * Mathf.Rad2Deg, 40f, 80f);

            yaw = instant ? yawTarget : Mathf.Lerp(yaw, yawTarget, 0.2f);
            // En el celular parado la cámara va más lejos y más alta para que entre todo el garage
            var offset = portrait ? new Vector3(0, 14f, -16f) : new Vector3(0, 8.5f, -12.5f);
            var look = Origin + new Vector3(0, 0.8f, 1.2f);
            cam.transform.position = look + Quaternion.Euler(0, yaw, 0) * offset;
            cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position);
        }

        void Update()
        {
            if (!visible) return;
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;

            PlaceCamera(false);
            UpdateLabels();
            var b = garage != null ? garage.Building : null;
            titleText.text = b != null ? $"{b.Definition.DisplayName} - Nivel {b.Level}" : "Garage";
            coinsText.text = $"Monedas: <b>{UIUtil.Money(GameManager.Instance.Wallet.Coins)}</b>";

            if (GarageScreen.IsOpen) { pointerWasDown = false; return; }
            if (PointerInput.EscapePressed) { Close(); return; }
            HandlePointer();
        }

        void UpdateLabels()
        {
            foreach (var (anchor, rt) in labels)
            {
                var sp = cam.WorldToScreenPoint(Origin + anchor);
                bool show = sp.z > 0;
                if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
                if (!show) continue;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local))
                    rt.anchoredPosition = local;
            }
        }

        /// <summary>Tocar un objeto abre su menú; arrastrar gira un poco la vista.</summary>
        void HandlePointer()
        {
            bool down = PointerInput.PrimaryHeld;
            var pos = PointerInput.PrimaryPosition;
            if (down && !pointerWasDown)
            {
                gestureStart = lastPointer = pos;
                gestureOverUI = UIUtil.IsPointerOverUI(pos);
                gestureDrag = false;
            }
            else if (down && pointerWasDown && !gestureOverUI)
            {
                if ((pos - gestureStart).magnitude > 15f * UIUtil.DpiScale) gestureDrag = true;
                if (gestureDrag)
                {
                    yawTarget = Mathf.Clamp(yawTarget + (pos.x - lastPointer.x) * 0.15f, -35f, 35f);
                }
                lastPointer = pos;
            }
            else if (!down && pointerWasDown && !gestureOverUI && !gestureDrag)
            {
                var ray = cam.ScreenPointToRay(lastPointer);
                if (Physics.Raycast(ray, out var hit, 300f))
                {
                    var spot = hit.collider.GetComponent<GarageHotspot>();
                    if (spot != null) OpenSection(spot.Section);
                }
            }
            pointerWasDown = down;
        }

        // ================= Para la prueba automática =================

        /// <summary>Simula tocar en pantalla el objeto del garage de esa parte (para la prueba).</summary>
        public static bool DebugTap(GarageSection section)
        {
            if (instance == null) return false;
            foreach (var spot in instance.room.GetComponentsInChildren<GarageHotspot>())
            {
                if (spot.Section != section) continue;
                var col = spot.GetComponent<Collider>();
                var sp = instance.cam.WorldToScreenPoint(col.bounds.center);
                var ray = instance.cam.ScreenPointToRay(sp);
                if (Physics.Raycast(ray, out var hit, 300f) && hit.collider.GetComponent<GarageHotspot>() != null)
                {
                    instance.OpenSection(hit.collider.GetComponent<GarageHotspot>().Section);
                    return true;
                }
            }
            return false;
        }
    }
}
