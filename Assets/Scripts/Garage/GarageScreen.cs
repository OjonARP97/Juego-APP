using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla del interior del garage. Boceto funcional hecho con la interfaz:
    /// autos para comprar y elegir, piezas para mejorar, y los circuitos para correr.
    /// Más adelante se reemplaza por una vista 3D del garage con el auto en el medio.
    /// </summary>
    /// <summary>Qué parte del garage se muestra (al tocar algo en el garage en 3D se ve solo esa parte).</summary>
    public enum GarageSection { All, Cars, Parts, Races, Vehicles }

    public class GarageScreen : MonoBehaviour
    {
        static GarageScreen instance;

        GarageInterior current;
        CanvasScaler scaler;
        GameObject root;
        Text titleText, summaryText, carStatsText;
        readonly List<(CarDefinition car, Button btn)> carButtons = new List<(CarDefinition, Button)>();
        readonly List<(CarPartDefinition part, Text info, Button btn)> partRows = new List<(CarPartDefinition, Text, Button)>();
        readonly List<(CircuitDefinition circuit, Text info, Button race, Button trial)> circuitRows =
            new List<(CircuitDefinition, Text, Button, Button)>();
        readonly List<(TravelVehicleDefinition v, Text info, Button btn)> vehicleRows =
            new List<(TravelVehicleDefinition, Text, Button)>();
        RectTransform carsRow;
        GridLayoutGroup carsGrid;
        LayoutElement carsRowSize, carStatsSize;
        float layoutWidth = -1;
        GarageSection section = GarageSection.All;
        readonly List<(GameObject go, GarageSection[] where)> tagged = new List<(GameObject, GarageSection[])>();
        Text closeText;
        GameObject buyRow;
        Text buyInfo;
        Button buyBtn;
        CarDefinition viewing; // Auto que se está mirando (puede no ser tuyo todavía)
        float refreshTimer;

        public static bool IsOpen => instance != null && instance.root.activeSelf;

        public static void Show(GarageInterior interior) => Show(interior, GarageSection.All);

        public static void Show(GarageInterior interior, GarageSection section)
        {
            if (instance == null)
            {
                var go = new GameObject("PantallaGarage");
                instance = go.AddComponent<GarageScreen>();
                instance.Build();
            }
            instance.Open(interior, section);
        }

        /// <summary>Oculta la pantalla sin volver a la ciudad (se usa al empezar una carrera).</summary>
        public static void Hide()
        {
            if (instance == null) return;
            if (instance.current != null) instance.current.Changed -= instance.Refresh;
            instance.root.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ================= Armado de la interfaz =================

        void Build()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazGarage");
            canvas.sortingOrder = 20;
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();

            var bg = UIFactory.Panel("Fondo", canvas.transform, new Color(0.1f, 0.11f, 0.14f, 0.97f));
            bg.rectTransform.Stretch();
            root = bg.gameObject;

            titleText = UIFactory.Label("Titulo", bg.transform, "Garage", 30, UIFactory.Gold);
            titleText.rectTransform.anchorMin = new Vector2(0, 1);
            titleText.rectTransform.anchorMax = new Vector2(1, 1);
            titleText.rectTransform.pivot = new Vector2(0, 1);
            titleText.rectTransform.offsetMin = new Vector2(20, -70);
            titleText.rectTransform.offsetMax = new Vector2(-230, -10);
            titleText.resizeTextForBestFit = true; titleText.resizeTextMinSize = 18; titleText.resizeTextMaxSize = 30;

            var close = UIFactory.Button("Volver", bg.transform, "Volver a la ciudad", UIFactory.RedColor, Close, 20);
            closeText = close.GetComponentInChildren<Text>();
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(210, 56));

            var viewport = UIFactory.Rect("Vista", bg.transform);
            viewport.Stretch();
            viewport.offsetMin = new Vector2(12, 12);
            viewport.offsetMax = new Vector2(-12, -80);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);

            var content = UIFactory.Rect("Contenido", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            UIFactory.Vertical(content.gameObject, 10, 6);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = bg.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            summaryText = UIFactory.Label("Resumen", content, "", 20, Color.white, TextAnchor.UpperLeft);
            summaryText.supportRichText = true;
            summaryText.Size(height: 80);

            // ----- Autos -----
            var carsTitle = UIFactory.Label("AutosTitulo", content, "Tus autos (tocá uno para verlo)", 22, UIFactory.Gold);
            carsTitle.Size(height: 36);
            Tag(carsTitle, GarageSection.Cars);
            carsRow = UIFactory.Rect("Autos", content);
            carsRowSize = carsRow.Size(height: 110);
            Tag(carsRow, GarageSection.Cars);
            carsGrid = carsRow.gameObject.AddComponent<GridLayoutGroup>();
            carsGrid.spacing = new Vector2(10, 10);
            carsGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            carsGrid.constraintCount = 4;
            carsGrid.cellSize = new Vector2(160, 110);
            foreach (var c in GarageCatalog.Cars)
            {
                var car = c;
                var b = UIFactory.Button("Auto_" + c.Id, carsRow, "", UIFactory.ButtonColor, () => OnCar(car), 20);
                b.GetComponentInChildren<Text>().supportRichText = true;
                carButtons.Add((car, b));
            }

            carStatsText = UIFactory.Label("DatosAuto", content, "", 20, Color.white, TextAnchor.UpperLeft);
            carStatsText.supportRichText = true;
            carStatsSize = carStatsText.Size(height: 90);
            Tag(carStatsText, GarageSection.Cars, GarageSection.Parts);

            // Comprar el auto que estás mirando (se ve en "Autos" cuando no es tuyo)
            var br = UIFactory.Panel("Comprar", content, new Color(1, 1, 1, 0.06f));
            br.Size(height: 84);
            var bh = UIFactory.Horizontal(br.gameObject, 10, 6);
            bh.childForceExpandWidth = false;
            buyInfo = UIFactory.Label("Info", br.transform, "", 20, Color.white);
            buyInfo.supportRichText = true;
            buyInfo.Size(width: 240).flexibleWidth = 1;
            buyBtn = UIFactory.Button("Comprar", br.transform, "", UIFactory.GreenColor, () => { if (current != null && viewing != null) current.TryBuyCar(viewing); }, 20);
            buyBtn.Size(width: 190);
            buyRow = br.gameObject;

            foreach (var p in GarageCatalog.Parts)
            {
                var part = p;
                var row = UIFactory.Panel("Pieza_" + p.Type, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 84);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 20, Color.white);
                info.supportRichText = true;
                info.Size(width: 240).flexibleWidth = 1;
                FitText(info, 14, 20);
                var btn = UIFactory.Button("Mejorar", row.transform, "", UIFactory.GreenColor, () => OnUpgradePart(part), 20);
                btn.Size(width: 190);
                partRows.Add((part, info, btn));
                Tag(row, GarageSection.Parts);
            }

            // ----- Carreras -----
            var raceTitle = UIFactory.Label("CarrerasTitulo", content, "Carreras (corrés con el auto elegido)", 22, UIFactory.Gold);
            raceTitle.Size(height: 40);
            Tag(raceTitle, GarageSection.Races);
            foreach (var c in GarageCatalog.Circuits)
            {
                var circuit = c;
                // Texto arriba y los dos botones abajo, a todo lo ancho: así entra igual en el celular parado
                var row = UIFactory.Panel("Circuito_" + c.Id, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 160);
                UIFactory.Vertical(row.gameObject, 8, 8);
                var info = UIFactory.Label("Info", row.transform, "", 20, Color.white, TextAnchor.UpperLeft);
                info.supportRichText = true;
                info.Size(height: 72);
                FitText(info, 14, 20);
                var buttons = UIFactory.Rect("Botones", row.transform);
                buttons.Size(height: 64);
                UIFactory.Horizontal(buttons.gameObject, 10, 0).childForceExpandWidth = true;
                var race = UIFactory.Button("Carrera", buttons, "", UIFactory.GreenColor, () => OnRace(circuit, RaceMode.Bots), 20);
                var trial = UIFactory.Button("Contrarreloj", buttons, "", UIFactory.ButtonColor, () => OnRace(circuit, RaceMode.TimeTrial), 20);
                circuitRows.Add((circuit, info, race, trial));
                Tag(row, GarageSection.Races);
            }

            // ----- Micro y avión (Etapa 6) -----
            var travelTitle = UIFactory.Label("ViajesTitulo", content, "Vehículos para viajar (se usan desde el botón Mapa)", 22, UIFactory.Gold);
            travelTitle.Size(height: 40);
            Tag(travelTitle, GarageSection.Vehicles);
            foreach (var v in WorldCatalog.Vehicles)
            {
                var vehicle = v;
                var row = UIFactory.Panel("Vehiculo_" + v.Id, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 90);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 20, Color.white);
                info.supportRichText = true;
                info.Size(width: 240).flexibleWidth = 1;
                FitText(info, 14, 20);
                var btn = UIFactory.Button("Construir", row.transform, "", UIFactory.GreenColor,
                    () => GameManager.Instance.World.TryBuildVehicle(vehicle, current), 20);
                btn.Size(width: 190);
                vehicleRows.Add((vehicle, info, btn));
                Tag(row, GarageSection.Vehicles);
            }

            var note = UIFactory.Label("Nota", content,
                "Controles: flechas o W A S D en la compu; botones en pantalla en el celular.\n" +
                "Comparar tus tiempos de contrarreloj con amigos llega con el modo online.", 18,
                new Color(0.8f, 0.8f, 0.85f), TextAnchor.UpperLeft);
            note.Size(height: 80);
            Tag(note, GarageSection.Races);

            // Que el texto de todos los botones se achique solo si no entra
            foreach (var t in content.GetComponentsInChildren<Text>(true))
                if (t.GetComponentInParent<Button>() != null) FitText(t, 13, t.fontSize);

            root.SetActive(false);
        }

        void Tag(Component c, params GarageSection[] where) => tagged.Add((c.gameObject, where));

        /// <summary>Muestra solo lo de la parte elegida (o todo).</summary>
        void ApplySection()
        {
            foreach (var (go, where) in tagged)
            {
                bool show = section == GarageSection.All;
                foreach (var w in where) if (w == section) show = true;
                go.SetActive(show);
            }
            closeText.text = GarageView3D.IsOpen ? "Volver al garage" : "Volver a la ciudad";
        }

        static void FitText(Text t, int min, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
        }

        /// <summary>
        /// Acomoda la pantalla al ancho disponible: en la compu los 4 autos van en una fila;
        /// en el celular parado van de a 2, más grandes, para que se puedan tocar y leer bien.
        /// </summary>
        void LayoutForWidth()
        {
            if (carsRow == null) return;
            float w = ((RectTransform)carsRow.parent).rect.width - 12f; // menos el margen de la lista
            if (w <= 0 || Mathf.Abs(w - layoutWidth) < 1f) return;
            layoutWidth = w;
            int cols = w < 900f ? 2 : 4;
            int rows = Mathf.CeilToInt(GarageCatalog.Cars.Count / (float)cols);
            float cellH = cols == 2 ? 96f : 110f;
            carsGrid.constraintCount = cols;
            carsGrid.cellSize = new Vector2((w - carsGrid.spacing.x * (cols - 1)) / cols, cellH);
            float h = rows * cellH + (rows - 1) * carsGrid.spacing.y;
            carsRowSize.preferredHeight = carsRowSize.minHeight = h;
            float statsH = w < 900f ? 130f : 90f; // en el celular los datos del auto ocupan más renglones
            carStatsSize.preferredHeight = carStatsSize.minHeight = statsH;
        }

        // ================= Comportamiento =================

        void Open(GarageInterior interior, GarageSection s)
        {
            if (current != null) current.Changed -= Refresh;
            current = interior;
            current.Changed += Refresh;
            viewing = current.SelectedCar;
            section = s;
            root.SetActive(true);
            ApplySection();
            Refresh();
        }

        void Close()
        {
            if (current != null) current.Changed -= Refresh;
            current = null;
            root.SetActive(false);
            // Si se entró desde el garage en 3D, se vuelve ahí; si no, a la ciudad
            if (!GarageView3D.IsOpen) GameEvents.RaiseCityChanged();
        }

        void OnCar(CarDefinition car)
        {
            if (current == null) return;
            viewing = car;
            if (current.Owns(car)) current.SelectCar(car);
            Refresh();
        }

        void OnUpgradePart(CarPartDefinition part)
        {
            if (current == null || viewing == null) return;
            if (!current.Owns(viewing)) current.TryBuyCar(viewing);
            else current.TryUpgradePart(viewing, part);
        }

        void OnRace(CircuitDefinition circuit, RaceMode mode)
        {
            if (current == null) return;
            if (!current.IsCircuitUnlocked(circuit))
            {
                GameEvents.RaiseToast($"Mejorá el garage a nivel {circuit.UnlockGarageLevel}");
                return;
            }
            RaceManager.StartRace(current, circuit, mode, autopilot: false);
        }

        void Refresh()
        {
            if (current == null) return;
            var b = current.Building;
            var wallet = GameManager.Instance.Wallet;
            if (viewing == null) viewing = current.SelectedCar;

            titleText.text = b != null ? $"{b.Definition.DisplayName} - Nivel {b.Level} (por dentro)" : "Garage";
            summaryText.text = $"Tus monedas: <b>{UIUtil.Money(wallet.Coins)}</b>\n" + current.Summary;

            foreach (var (car, btn) in carButtons)
            {
                string head = $"<b>{car.DisplayName}</b>\n";
                if (current.Owns(car))
                {
                    bool sel = current.IsSelected(car);
                    UIFactory.SetButtonText(btn, head + $"Potencia {current.StatsOf(car).Rating}\n" + (sel ? "<b>ELEGIDO</b>" : "Tocá para elegir"));
                    UIFactory.SetButtonColor(btn, sel ? UIFactory.GreenColor : UIFactory.ButtonColor);
                }
                else
                {
                    UIFactory.SetButtonText(btn, head + $"Potencia {car.BaseStats.Rating}\n<color=#FFC857>{UIUtil.Money(car.Price)} monedas</color>");
                    UIFactory.SetButtonColor(btn, UIFactory.DisabledColor);
                }
                if (car == viewing) UIFactory.SetButtonColor(btn, current.Owns(car) ? UIFactory.GreenColor : new Color(0.6f, 0.5f, 0.2f));
            }

            bool owned = current.Owns(viewing);
            var s = current.StatsOf(viewing);
            carStatsText.text =
                $"<b>{viewing.DisplayName}</b>: {viewing.Description}\n" +
                $"Velocidad {s.TopSpeed * 3.6f:0} km/h   Aceleración {s.Accel:0.0}   Giro {s.Handling:0}   Fuera de pista {s.OffroadGrip * 100:0}%\n" +
                (owned ? (section == GarageSection.Cars ? "Para mejorar sus piezas, tocá el panel de herramientas del garage." : "Mejorá sus piezas acá abajo:")
                       : "<color=#FFC857>Todavía no lo tenés. Tocá el botón de abajo para comprarlo.</color>");

            // Fila para comprar: solo en "Autos" y si el auto que mirás no es tuyo
            buyRow.SetActive(!owned && (section == GarageSection.Cars || section == GarageSection.All));
            if (!owned)
            {
                bool canBuy = current.CanBuyCar(viewing, out var whyNot);
                buyInfo.text = $"<b>{viewing.DisplayName}</b>\n{UIUtil.Money(viewing.Price)} monedas";
                UIFactory.SetButtonText(buyBtn, canBuy ? $"Comprar\n{UIUtil.Money(viewing.Price)}" : whyNot);
                buyBtn.interactable = canBuy;
                UIFactory.SetButtonColor(buyBtn, canBuy && wallet.CanAfford(CurrencyType.Coins, viewing.Price) ? UIFactory.GreenColor : UIFactory.DisabledColor);
            }

            foreach (var (part, info, btn) in partRows)
            {
                if (!owned)
                {
                    info.text = $"<b>{part.DisplayName}</b>\n{part.Description}";
                    bool can = current.CanBuyCar(viewing, out var why);
                    UIFactory.SetButtonText(btn, can ? $"Comprar auto\n{UIUtil.Money(viewing.Price)}" : why);
                    btn.interactable = can;
                    UIFactory.SetButtonColor(btn, can && wallet.CanAfford(CurrencyType.Coins, viewing.Price) ? UIFactory.GreenColor : UIFactory.DisabledColor);
                    continue;
                }
                int lvl = current.PartLevel(viewing, part.Type);
                info.text = $"<b>{part.DisplayName}</b>  nivel {lvl}/{part.MaxLevel}\n{part.Description}";
                if (!current.CanUpgradePart(viewing, part, out var reason))
                {
                    UIFactory.SetButtonText(btn, reason);
                    btn.interactable = false;
                    UIFactory.SetButtonColor(btn, UIFactory.DisabledColor);
                }
                else
                {
                    long cost = GarageCatalog.PartCost(viewing, part, lvl);
                    UIFactory.SetButtonText(btn, $"Mejorar\n{UIUtil.Money(cost)}");
                    btn.interactable = true;
                    UIFactory.SetButtonColor(btn, wallet.CanAfford(CurrencyType.Coins, cost) ? UIFactory.GreenColor : UIFactory.DisabledColor);
                }
            }

            foreach (var (circuit, info, race, trial) in circuitRows)
            {
                bool open = current.IsCircuitUnlocked(circuit);
                var rec = current.Record(circuit);
                info.text = $"<b>{circuit.DisplayName}</b> ({circuit.Laps} vueltas)\n{circuit.Description}\n" +
                            (open ? $"Récord: vuelta {UIUtil.RaceTime(rec != null ? rec.bestLap : 0)}"
                                  : $"<color=#FFC857>Garage nivel {circuit.UnlockGarageLevel}</color>");
                UIFactory.SetButtonText(race, $"Carrera vs 3\nPremio {UIUtil.Money(current.RewardFor(circuit, 1))}");
                UIFactory.SetButtonText(trial, "Contrarreloj");
                UIFactory.SetButtonColor(race, open ? UIFactory.GreenColor : UIFactory.DisabledColor);
                UIFactory.SetButtonColor(trial, open ? UIFactory.ButtonColor : UIFactory.DisabledColor);
            }

            var world = GameManager.Instance.World;
            foreach (var (v, info, btn) in vehicleRows)
            {
                var status = world.StatusOf(v);
                info.text = $"<b>{v.DisplayName}</b>: {v.Description}\n" +
                    (status == VehicleStatus.Ready ? "<color=#7CE38B>¡Listo! Tocá Mapa en la ciudad para viajar</color>"
                     : status == VehicleStatus.Building ? $"<color=#FFC857>Construyéndose: faltan {UIUtil.Duration(world.SecondsLeft(v))}</color>"
                     : $"Tarda {UIUtil.Duration(v.BuildSeconds)}. Se desbloquea con nivel {v.UnlockLevel} y garage nivel {v.UnlockGarageLevel}");
                bool can = world.CanBuildVehicle(v, current, out var why);
                UIFactory.SetButtonText(btn, can ? $"Construir\n{UIUtil.Money(v.Price)}" : why);
                btn.interactable = can;
                UIFactory.SetButtonColor(btn, can && wallet.CanAfford(CurrencyType.Coins, v.Price) ? UIFactory.GreenColor : UIFactory.DisabledColor);
            }
        }

        void Update()
        {
            if (current == null || !root.activeSelf) return;
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            LayoutForWidth();
            if (PointerInput.CancelPressed) { Close(); return; }
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0)
            {
                refreshTimer = 0.5f;
                Refresh();
            }
        }
    }
}
