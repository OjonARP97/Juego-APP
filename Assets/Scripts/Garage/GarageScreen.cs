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
        CarDefinition viewing; // Auto que se está mirando (puede no ser tuyo todavía)
        float refreshTimer;

        public static bool IsOpen => instance != null && instance.root.activeSelf;

        public static void Show(GarageInterior interior)
        {
            if (instance == null)
            {
                var go = new GameObject("PantallaGarage");
                instance = go.AddComponent<GarageScreen>();
                instance.Build();
            }
            instance.Open(interior);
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

            var close = UIFactory.Button("Volver", bg.transform, "Volver a la ciudad", UIFactory.RedColor, Close, 20);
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
            summaryText.Size(height: 60);

            // ----- Autos -----
            var carsTitle = UIFactory.Label("AutosTitulo", content, "Tus autos (tocá uno para verlo)", 22, UIFactory.Gold);
            carsTitle.Size(height: 36);
            var carsRow = UIFactory.Rect("Autos", content);
            carsRow.Size(height: 110);
            UIFactory.Horizontal(carsRow.gameObject, 10, 0).childForceExpandWidth = true;
            foreach (var c in GarageCatalog.Cars)
            {
                var car = c;
                var b = UIFactory.Button("Auto_" + c.Id, carsRow, "", UIFactory.ButtonColor, () => OnCar(car), 17);
                b.GetComponentInChildren<Text>().supportRichText = true;
                carButtons.Add((car, b));
            }

            carStatsText = UIFactory.Label("DatosAuto", content, "", 19, Color.white, TextAnchor.UpperLeft);
            carStatsText.supportRichText = true;
            carStatsText.Size(height: 84);

            foreach (var p in GarageCatalog.Parts)
            {
                var part = p;
                var row = UIFactory.Panel("Pieza_" + p.Type, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 70);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 18, Color.white);
                info.supportRichText = true;
                info.Size(width: 300).flexibleWidth = 1;
                var btn = UIFactory.Button("Mejorar", row.transform, "", UIFactory.GreenColor, () => OnUpgradePart(part), 18);
                btn.Size(width: 190);
                partRows.Add((part, info, btn));
            }

            // ----- Carreras -----
            var raceTitle = UIFactory.Label("CarrerasTitulo", content, "Carreras (corrés con el auto elegido)", 22, UIFactory.Gold);
            raceTitle.Size(height: 40);
            foreach (var c in GarageCatalog.Circuits)
            {
                var circuit = c;
                var row = UIFactory.Panel("Circuito_" + c.Id, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 84);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 17, Color.white);
                info.supportRichText = true;
                info.Size(width: 260).flexibleWidth = 1;
                var race = UIFactory.Button("Carrera", row.transform, "", UIFactory.GreenColor, () => OnRace(circuit, RaceMode.Bots), 17);
                race.Size(width: 170);
                var trial = UIFactory.Button("Contrarreloj", row.transform, "", UIFactory.ButtonColor, () => OnRace(circuit, RaceMode.TimeTrial), 17);
                trial.Size(width: 170);
                circuitRows.Add((circuit, info, race, trial));
            }

            // ----- Micro y avión (Etapa 6) -----
            var travelTitle = UIFactory.Label("ViajesTitulo", content, "Vehículos para viajar (se usan desde el botón Mapa)", 22, UIFactory.Gold);
            travelTitle.Size(height: 40);
            foreach (var v in WorldCatalog.Vehicles)
            {
                var vehicle = v;
                var row = UIFactory.Panel("Vehiculo_" + v.Id, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 74);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 17, Color.white);
                info.supportRichText = true;
                info.Size(width: 260).flexibleWidth = 1;
                var btn = UIFactory.Button("Construir", row.transform, "", UIFactory.GreenColor,
                    () => GameManager.Instance.World.TryBuildVehicle(vehicle, current), 17);
                btn.Size(width: 190);
                vehicleRows.Add((vehicle, info, btn));
            }

            var note = UIFactory.Label("Nota", content,
                "Controles: flechas o W A S D en la compu; botones en pantalla en el celular.\n" +
                "Comparar tus tiempos de contrarreloj con amigos llega con el modo online.", 16,
                new Color(0.8f, 0.8f, 0.85f), TextAnchor.UpperLeft);
            note.Size(height: 50);

            root.SetActive(false);
        }

        // ================= Comportamiento =================

        void Open(GarageInterior interior)
        {
            if (current != null) current.Changed -= Refresh;
            current = interior;
            current.Changed += Refresh;
            viewing = current.SelectedCar;
            root.SetActive(true);
            Refresh();
        }

        void Close()
        {
            if (current != null) current.Changed -= Refresh;
            current = null;
            root.SetActive(false);
            GameEvents.RaiseCityChanged();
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
                (owned ? "Mejorá sus piezas acá abajo:" : "<color=#FFC857>Todavía no lo tenés. Tocá un botón de abajo para comprarlo.</color>");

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
