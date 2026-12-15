using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Toda la interfaz de la ciudad: barra superior (monedas, nivel, gemas),
    /// menú de construcción, panel del edificio seleccionado y mensajes.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        CityManager city;
        CityController controller;
        CanvasScaler scaler;

        // Barra superior
        Text coinsText, gemsText, levelText, incomeText;
        Image xpFill;

        // Botones de abajo
        GameObject bottomButtons;
        Button missionsBtn;

        // Menú construir (pestañas: edificios y decoración)
        GameObject buildMenu;
        readonly List<(BuildingDefinition def, Button btn, Text info)> buildCards = new List<(BuildingDefinition, Button, Text)>();
        bool showDecoration;
        Button tabBuildings, tabDecoration;
        ScrollRect buildScroll;

        // Panel de edificio
        GameObject infoPanel;
        Text infoTitle, infoBody;
        Button upgradeBtn, collectBtn, interiorBtn, styleBtn, rotateBtn, moveBtn, demolishBtn;
        Building demolishArmed; // primer toque en Demoler: pide confirmar

        // Barra de construcción
        GameObject placeBar;
        Text placeText;
        GameObject modelRow;
        Text modelText;

        // Barra de calles y cercos
        GameObject streetBar;
        Text streetText;
        readonly List<(StreetTool tool, Button btn)> toolButtons = new List<(StreetTool, Button)>();

        // Mensajes
        Text toastText;
        float toastTimer;

        float refreshTimer;

        public void Init(CityManager city, CityController controller)
        {
            this.city = city;
            this.controller = controller;

            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("Interfaz");
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            BuildTopBar(root);
            BuildBottomButtons(root);
            BuildBuildMenu(root);
            BuildInfoPanel(root);
            BuildPlaceBar(root);
            BuildStreetBar(root);
            BuildToast(root);
            BuildTestButton(root);

            city.Wallet.Changed += (_, __, ___) => RefreshTop();
            city.Progress.Changed += () => { RefreshTop(); RefreshBuildCards(); };
            city.Progress.LeveledUp += OnLevelUp;
            GameEvents.Toast += ShowToast;
            GameEvents.SelectionChanged += OnSelectionChanged;
            GameEvents.PlacementChanged += OnPlacementChanged;
            GameEvents.CityChanged += () => { RefreshTop(); RefreshBuildCards(); RefreshInfo(); };
            controller.ToolChanged += OnToolChanged;

            RefreshTop();
            RefreshBuildCards();
            ShowOnly(bottom: true);
        }

        // ================= Construcción de la interfaz =================

        void BuildTopBar(Transform root)
        {
            // Monedas (arriba a la izquierda)
            var coins = UIFactory.Panel("Monedas", root, UIFactory.PanelColor);
            coins.rectTransform.Place(new Vector2(0, 1), new Vector2(12, -12), new Vector2(230, 64));
            var coinDot = UIFactory.Panel("Icono", coins.transform, UIFactory.Gold);
            coinDot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(34, 34));
            coinsText = UIFactory.Label("Valor", coins.transform, "0", 28, Color.white);
            coinsText.rectTransform.Stretch();
            coinsText.rectTransform.offsetMin = new Vector2(56, 0);
            incomeText = UIFactory.Label("PorMinuto", root, "", 18, Color.white);
            incomeText.rectTransform.Place(new Vector2(0, 1), new Vector2(16, -80), new Vector2(300, 48));
            incomeText.alignment = TextAnchor.UpperLeft;

            // Nivel y barra de experiencia (arriba al centro)
            var level = UIFactory.Panel("Nivel", root, UIFactory.PanelColor);
            level.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(220, 64));
            levelText = UIFactory.Label("Texto", level.transform, "Nivel 1", 24, Color.white, TextAnchor.UpperCenter);
            levelText.rectTransform.Stretch(4);
            var barBg = UIFactory.Panel("BarraFondo", level.transform, new Color(0, 0, 0, 0.5f));
            barBg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(190, 14));
            xpFill = UIFactory.Panel("BarraXP", barBg.transform, new Color(0.4f, 0.85f, 1f));
            xpFill.rectTransform.anchorMin = Vector2.zero;
            xpFill.rectTransform.anchorMax = new Vector2(0, 1);
            xpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            xpFill.rectTransform.offsetMin = Vector2.zero;
            xpFill.rectTransform.offsetMax = Vector2.zero;

            // Gemas (arriba a la derecha) - moneda premium para etapas futuras
            var gems = UIFactory.Panel("Gemas", root, UIFactory.PanelColor);
            gems.rectTransform.Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(170, 64));
            var gemDot = UIFactory.Panel("Icono", gems.transform, new Color(0.7f, 0.4f, 1f));
            gemDot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(30, 30));
            gemDot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            gemsText = UIFactory.Label("Valor", gems.transform, "0", 28, Color.white);
            gemsText.rectTransform.Stretch();
            gemsText.rectTransform.offsetMin = new Vector2(56, 0);
        }

        void BuildBottomButtons(Transform root)
        {
            var rt = UIFactory.Rect("BotonesAbajo", root);
            rt.Place(new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(880, 80));
            UIFactory.Horizontal(rt.gameObject, 12, 0).childForceExpandWidth = true;
            UIFactory.Button("Construir", rt, "Construir", UIFactory.GreenColor, OpenBuildMenu, 24);
            // Calles y cercos: gratis, los dibuja el jugador
            UIFactory.Button("Calles", rt, "Calles y\ncercos", StreetColor, () => controller.SetTool(StreetTool.Road), 22);
            UIFactory.Button("RecolectarTodo", rt, "Recolectar todo", UIFactory.ButtonColor, () => city.CollectAll(), 24);
            // Etapa 5: misiones, cofres y skins
            missionsBtn = UIFactory.Button("Misiones", rt, "Misiones y cofres", MissionsColor, OpenMissions, 22);
            // Etapa 6: provincias y países
            UIFactory.Button("Mapa", rt, "Mapa\n(viajar)", MapColor, OpenMap, 22);
            bottomButtons = rt.gameObject;
        }

        void BuildBuildMenu(Transform root)
        {
            var panel = UIFactory.Panel("MenuConstruir", root, UIFactory.PanelColor);
            var prt = panel.rectTransform;
            prt.anchorMin = new Vector2(0, 0);
            prt.anchorMax = new Vector2(1, 0);
            prt.pivot = new Vector2(0.5f, 0);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(0, 310);

            var title = UIFactory.Label("Titulo", panel.transform, "¿Qué querés construir?", 24, Color.white);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -8), new Vector2(330, 34));

            // Pestañas: edificios y decoración
            tabBuildings = UIFactory.Button("PestanaEdificios", panel.transform, "Edificios", UIFactory.ButtonColor, () => SetBuildTab(false), 20);
            ((RectTransform)tabBuildings.transform).Place(new Vector2(0, 1), new Vector2(360, -6), new Vector2(160, 40));
            tabDecoration = UIFactory.Button("PestanaDecoracion", panel.transform, "Decoración", UIFactory.ButtonColor, () => SetBuildTab(true), 20);
            ((RectTransform)tabDecoration.transform).Place(new Vector2(0, 1), new Vector2(530, -6), new Vector2(160, 40));

            var close = UIFactory.Button("Cerrar", panel.transform, "X", UIFactory.RedColor, () => ShowOnly(bottom: true), 24);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-10, -8), new Vector2(44, 40));

            // Lista que se desliza para los costados
            var viewport = UIFactory.Rect("Vista", panel.transform);
            viewport.Stretch();
            viewport.offsetMin = new Vector2(10, 10);
            viewport.offsetMax = new Vector2(-10, -54);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f); // para recibir el arrastre

            var content = UIFactory.Rect("Contenido", viewport);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var h = UIFactory.Horizontal(content.gameObject, 12, 4);
            h.childForceExpandHeight = true;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            buildScroll = scroll;

            foreach (var def in BuildingCatalog.All)
            {
                var d = def;
                var btn = UIFactory.Button("Carta_" + d.Id, content, "", UIFactory.ButtonColor, () => OnBuildCard(d), 20);
                btn.Size(200);
                // Dibujo del edificio arriba (el de nivel 1)
                var sprite = IsoView.Load(d.SpritePath(d.DefaultModel, 1));
                if (sprite != null)
                {
                    var pic = UIFactory.Panel("Dibujo", btn.transform, Color.white);
                    pic.sprite = sprite;
                    pic.preserveAspect = true;
                    pic.raycastTarget = false;
                    pic.rectTransform.anchorMin = new Vector2(0, 1);
                    pic.rectTransform.anchorMax = new Vector2(1, 1);
                    pic.rectTransform.pivot = new Vector2(0.5f, 1);
                    pic.rectTransform.offsetMin = new Vector2(8, -104);
                    pic.rectTransform.offsetMax = new Vector2(-8, -6);
                }
                // El texto del botón muestra nombre, precio e ingreso
                var info = btn.GetComponentInChildren<Text>();
                info.alignment = TextAnchor.LowerCenter;
                info.fontSize = 17;
                info.rectTransform.offsetMax = new Vector2(-4, -106);
                buildCards.Add((d, btn, info));
            }
            buildMenu = panel.gameObject;
        }

        void BuildInfoPanel(Transform root)
        {
            var panel = UIFactory.Panel("PanelEdificio", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(860, 300));

            infoTitle = UIFactory.Label("Titulo", panel.transform, "", 28, UIFactory.Gold);
            infoTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -10), new Vector2(500, 38));

            infoBody = UIFactory.Label("Datos", panel.transform, "", 20, Color.white, TextAnchor.UpperLeft);
            infoBody.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -52), new Vector2(560, 160));

            var close = UIFactory.Button("Cerrar", panel.transform, "X", UIFactory.RedColor, () => controller.Select(null), 24);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-10, -10), new Vector2(44, 40));

            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(830, 64));
            infoGrid = row.gameObject.AddComponent<GridLayoutGroup>();
            infoGrid.spacing = new Vector2(8, 8);
            infoGrid.childAlignment = TextAnchor.MiddleCenter;
            infoGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            infoRow = row;
            upgradeBtn = UIFactory.Button("Mejorar", row, "Mejorar", UIFactory.GreenColor, OnUpgrade, 20);
            collectBtn = UIFactory.Button("Recolectar", row, "Recolectar", UIFactory.ButtonColor, OnCollect, 20);
            interiorBtn = UIFactory.Button("Interior", row, "Entrar", UIFactory.DisabledColor, OnInterior, 20);
            styleBtn = UIFactory.Button("Estilo", row, "Estilo", new Color(0.6f, 0.35f, 0.9f), OnStyle, 20); // Etapa 5: skins
            rotateBtn = UIFactory.Button("Girar", row, "Girar", new Color(0.2f, 0.6f, 0.65f), OnRotate, 20);
            moveBtn = UIFactory.Button("Mover", row, "Mover", new Color(0.25f, 0.5f, 0.8f), () => controller.StartMove(controller.Selected), 20);
            demolishBtn = UIFactory.Button("Demoler", row, "Demoler", UIFactory.RedColor, OnDemolish, 20);

            infoPanel = panel.gameObject;
            infoRect = panel.rectTransform;
            LayoutInfoPanel();
        }

        GridLayoutGroup infoGrid;
        RectTransform infoRow, infoRect;
        float infoLayoutWidth = -1;

        /// <summary>
        /// Acomoda el panel del edificio al ancho de la pantalla: en la compu los botones van en una fila;
        /// en el celular parado, el panel se angosta y los botones van en dos filas para que entren todos.
        /// </summary>
        void LayoutInfoPanel()
        {
            if (infoRect == null) return;
            var canvasRect = (RectTransform)infoRect.parent;
            float avail = canvasRect != null && canvasRect.rect.width > 0 ? canvasRect.rect.width : 1280f;
            if (Mathf.Abs(avail - infoLayoutWidth) < 1f) return;
            infoLayoutWidth = avail;
            float w = Mathf.Min(860f, avail - 16f);
            bool narrow = w < 820f;
            int cols = narrow ? 4 : 7;
            int rows = narrow ? 2 : 1;
            float rowW = w - 24f;
            float btnH = narrow ? 56f : 64f;
            infoGrid.constraintCount = cols;
            infoGrid.cellSize = new Vector2((rowW - infoGrid.spacing.x * (cols - 1)) / cols, btnH);
            float rowH = rows * btnH + (rows - 1) * infoGrid.spacing.y;
            infoRow.sizeDelta = new Vector2(rowW, rowH);
            infoRect.sizeDelta = new Vector2(w, 236f + rowH);
            infoTitle.rectTransform.sizeDelta = new Vector2(w - 80f, 38);
            infoBody.rectTransform.sizeDelta = new Vector2(w - 40f, 160);
            infoTitle.resizeTextForBestFit = true; infoTitle.resizeTextMinSize = 16; infoTitle.resizeTextMaxSize = 28;
            infoBody.resizeTextForBestFit = true; infoBody.resizeTextMinSize = 12; infoBody.resizeTextMaxSize = 20;
            foreach (var t in infoRow.GetComponentsInChildren<Text>(true))
            {
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = 20;
            }
        }

        void BuildPlaceBar(Transform root)
        {
            var panel = UIFactory.Panel("BarraConstruccion", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(660, 200));
            placeText = UIFactory.Label("Texto", panel.transform, "", 20, Color.white, TextAnchor.MiddleCenter);
            placeText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(640, 76));
            placeText.supportRichText = true;

            // Elegir modelo (cabaña, iglú, piedra... o el modelo de la decoración)
            var models = UIFactory.Rect("Modelos", panel.transform);
            models.Place(new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(480, 44));
            UIFactory.Horizontal(models.gameObject, 8, 0);
            UIFactory.Button("Anterior", models, "<", UIFactory.ButtonColor, () => controller.CycleModel(-1), 24).Size(60);
            var mt = UIFactory.Label("Modelo", models, "", 20, UIFactory.Gold, TextAnchor.MiddleCenter);
            mt.Size(340);
            modelText = mt;
            UIFactory.Button("Siguiente", models, ">", UIFactory.ButtonColor, () => controller.CycleModel(1), 24).Size(60);
            modelRow = models.gameObject;

            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(480, 60));
            UIFactory.Horizontal(row.gameObject, 16, 0).childForceExpandWidth = true;
            UIFactory.Button("Confirmar", row, "Confirmar", UIFactory.GreenColor, () => controller.ConfirmPlacement(), 24);
            UIFactory.Button("Cancelar", row, "Cancelar", UIFactory.RedColor, () => controller.CancelPlacement(), 24);
            placeBar = panel.gameObject;
        }

        void BuildStreetBar(Transform root)
        {
            var panel = UIFactory.Panel("BarraCalles", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(760, 150));
            streetText = UIFactory.Label("Texto", panel.transform, "", 19, Color.white, TextAnchor.MiddleCenter);
            streetText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(740, 62));

            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(730, 62));
            UIFactory.Horizontal(row.gameObject, 10, 0).childForceExpandWidth = true;
            void Tool(StreetTool t, string label) =>
                toolButtons.Add((t, UIFactory.Button("Herramienta_" + t, row, label, UIFactory.ButtonColor, () => controller.SetTool(t), 21)));
            Tool(StreetTool.Road, "Calle");
            Tool(StreetTool.Fence, "Cerco");
            Tool(StreetTool.Erase, "Borrar");
            Tool(StreetTool.Move, "Mover mapa");
            UIFactory.Button("Listo", row, "Listo", UIFactory.GreenColor, () => controller.SetTool(StreetTool.None), 22);
            streetBar = panel.gameObject;
        }

        void OnToolChanged(StreetTool tool)
        {
            if (tool == StreetTool.None) { ShowOnly(bottom: true); return; }
            foreach (var (t, btn) in toolButtons)
                UIFactory.SetButtonColor(btn, t == tool ? new Color(0.95f, 0.6f, 0.15f) : UIFactory.ButtonColor);
            switch (tool)
            {
                case StreetTool.Road: streetText.text = "Arrastrá sobre el terreno para dibujar calles (gratis).\nDonde se cruzan, aparece un semáforo solo."; break;
                case StreetTool.Fence: streetText.text = "Arrastrá para poner cercos de madera (gratis)."; break;
                case StreetTool.Erase: streetText.text = "Arrastrá sobre calles o cercos para sacarlos."; break;
                case StreetTool.Move: streetText.text = "Arrastrá para mover el mapa. Elegí Calle o Cerco para seguir dibujando."; break;
            }
            ShowOnly(street: true);
        }

        void SetBuildTab(bool decoration)
        {
            showDecoration = decoration;
            RefreshBuildCards();
            if (buildScroll != null) buildScroll.horizontalNormalizedPosition = 0;
        }

        void BuildToast(Transform root)
        {
            toastText = UIFactory.Label("Mensaje", root, "", 26, Color.white, TextAnchor.MiddleCenter);
            toastText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(700, 40));
            var outline = toastText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(2, -2);
            toastText.gameObject.SetActive(false);
        }

        /// <summary>
        /// Botón de prueba para avanzar rápido (monedas y nivel). Es solo para probar mientras
        /// desarrollamos: se saca antes de lanzar el juego.
        /// </summary>
        void BuildTestButton(Transform root)
        {
            var btn = UIFactory.Button("Trucos", root, "Prueba: +5000 y +1 nivel", new Color(0.5f, 0.2f, 0.6f, 0.9f), () =>
            {
                var gm = GameManager.Instance;
                gm.DebugAddCoins(5000);
                gm.DebugAddXp(PlayerProgress.XpToNextLevel(gm.Progress.Level) - gm.Progress.Xp);
            }, 16);
            ((RectTransform)btn.transform).Place(new Vector2(1, 1), new Vector2(-12, -84), new Vector2(170, 52));
        }

        // ================= Comportamiento =================

        void ShowOnly(bool bottom = false, bool build = false, bool info = false, bool place = false, bool street = false)
        {
            bottomButtons.SetActive(bottom);
            buildMenu.SetActive(build);
            infoPanel.SetActive(info);
            placeBar.SetActive(place);
            streetBar.SetActive(street);
        }

        void OpenBuildMenu()
        {
            controller.Select(null);
            RefreshBuildCards();
            ShowOnly(build: true);
        }

        void OnBuildCard(BuildingDefinition def)
        {
            controller.StartPlacement(def);
        }

        void OnPlacementChanged(BuildingDefinition def)
        {
            if (def != null)
            {
                string model = controller.PlacingModel;
                string hint = controller.PlacementHint;
                placeText.text = $"Elegí dónde construir: <b>{def.DisplayName}</b> ({UIUtil.Money(def.CostFor(model))} monedas)\n" +
                                 "Tocá el terreno y después Confirmar" +
                                 (string.IsNullOrEmpty(hint) ? "" : $"\n<color=#FFC857>{hint}</color>");
                modelRow.SetActive(def.HasModels && def.Models.Length > 1);
                if (def.HasModels) modelText.text = def.GetModel(model).Name;
                if (!placeBar.activeSelf) ShowOnly(place: true);
            }
            else if (controller.Selected == null)
            {
                ShowOnly(bottom: true);
            }
        }

        void OnSelectionChanged(Building b)
        {
            if (controller.Placing != null) return;
            if (b != null) { RefreshInfo(); ShowOnly(info: true); }
            else ShowOnly(bottom: true);
        }

        void OnUpgrade()
        {
            if (controller.Selected != null) city.TryUpgrade(controller.Selected);
        }

        void OnCollect()
        {
            var b = controller.Selected;
            if (b == null) return;
            long got = city.Collect(b);
            GameEvents.RaiseToast(got > 0 ? $"+{got} monedas" : "Todavía no hay monedas");
            RefreshInfo();
        }

        void OnInterior()
        {
            var b = controller.Selected;
            if (b == null) return;
            if (b.Definition.IsDecoration)
            {
                controller.Select(null);
                city.TryRemoveDecoration(b);
                return;
            }
            if (b.Interior != null) b.Interior.Open(b);
            else GameEvents.RaiseToast("Este edificio no tiene interior");
        }

        void OnRotate()
        {
            var b = controller.Selected;
            if (b == null) return;
            if (!b.CanRotate) { GameEvents.RaiseToast("Este no se puede girar"); return; }
            b.Rotate();
        }

        void OnDemolish()
        {
            var b = controller.Selected;
            if (b == null) return;
            if (demolishArmed != b)
            {
                demolishArmed = b;
                UIFactory.SetButtonText(demolishBtn, "¿Seguro?\nTocá otra vez");
                return;
            }
            demolishArmed = null;
            controller.Select(null);
            city.TryDemolish(b);
        }

        static readonly Color MissionsColor = new Color(0.6f, 0.35f, 0.9f);
        static readonly Color MapColor = new Color(0.15f, 0.6f, 0.6f);
        static readonly Color StreetColor = new Color(0.45f, 0.47f, 0.55f);

        void OpenMap()
        {
            controller.Select(null);
            WorldScreen.Show(GameManager.Instance.World);
        }

        void OpenMissions()
        {
            var cm = GameManager.Instance.Cosmetics;
            if (!cm.Unlocked) { ShowToast($"Misiones y cofres se desbloquean en nivel {CosmeticsCatalog.UnlockLevel}"); return; }
            CosmeticsScreen.Show(cm);
        }

        void OnStyle()
        {
            var b = controller.Selected;
            if (b == null) return;
            var cm = GameManager.Instance.Cosmetics;
            if (!cm.Unlocked) { ShowToast($"Las skins se desbloquean en nivel {CosmeticsCatalog.UnlockLevel}"); return; }
            SkinScreen.Show(b, cm);
        }

        void RefreshMissionsButton()
        {
            var cm = GameManager.Instance != null ? GameManager.Instance.Cosmetics : null;
            if (cm == null || missionsBtn == null) return;
            bool reward = cm.AnyReward;
            UIFactory.SetButtonText(missionsBtn, reward ? "Misiones\n¡premio!" : "Misiones y cofres");
            UIFactory.SetButtonColor(missionsBtn, reward ? new Color(0.9f, 0.6f, 0.1f) : MissionsColor);
        }

        void OnLevelUp(int level)
        {
            var unlocked = new List<string>();
            foreach (var d in BuildingCatalog.All)
            {
                if (d.ComingSoon) continue;
                if (d.UnlockLevel == level) unlocked.Add(d.DisplayName);
                else if (d.IsDecoration && d.HasModels && System.Array.Exists(d.Models, m => m.UnlockLevel == level))
                    unlocked.Add($"{d.DisplayName} (modelo nuevo)");
            }
            if (System.Array.IndexOf(CityMap.RingLevels, level) > 0) unlocked.Add("más terreno");
            string extra = unlocked.Count > 0 ? " Nuevo: " + string.Join(", ", unlocked) : "";
            ShowToast($"¡Subiste a nivel {level}!{extra}", 4f);
            RefreshBuildCards();
        }

        void ShowToast(string msg) => ShowToast(msg, 2.2f);

        void ShowToast(string msg, float seconds)
        {
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            toastTimer = seconds;
        }

        void RefreshTop()
        {
            coinsText.text = UIUtil.Money(city.Wallet.Coins);
            gemsText.text = UIUtil.Money(city.Wallet.Gems);
            var p = city.Progress;
            levelText.text = $"Nivel {p.Level}";
            xpFill.rectTransform.anchorMax = new Vector2(p.Progress01, 1);
            var world = GameManager.Instance != null ? GameManager.Instance.World : null;
            incomeText.text = $"+{UIUtil.Money(city.TotalIncomePerMinute())} por minuto" +
                              (world != null ? $"\n{world.Current.DisplayName} ({world.Current.CountryName})" : "");
        }

        void RefreshBuildCards()
        {
            if (tabBuildings != null)
            {
                UIFactory.SetButtonColor(tabBuildings, showDecoration ? UIFactory.DisabledColor : new Color(0.95f, 0.6f, 0.15f));
                UIFactory.SetButtonColor(tabDecoration, showDecoration ? new Color(0.95f, 0.6f, 0.15f) : UIFactory.DisabledColor);
            }
            foreach (var (def, btn, info) in buildCards)
            {
                btn.gameObject.SetActive(def.IsDecoration == showDecoration);
                if (def.IsDecoration != showDecoration) continue;
                string bestModel = controller.BestModel(def);
                bool ok = city.CanStartBuilding(def, bestModel, out var reason);
                string head = $"<b>{def.DisplayName}</b>\n";
                string price = $"Precio: {UIUtil.Money(def.CostFor(bestModel))}\n";
                string income = def.IsDecoration
                    ? $"+{def.HappinessFor(bestModel)}% monedas cerca\n"
                    : def.IncomePerCycle > 0
                        ? $"+{UIUtil.Money(def.IncomePerCycle)} cada {UIUtil.Duration(def.CycleSeconds)}\n"
                        : "\n";
                string size = $"Tamaño {def.SizeX}x{def.SizeZ}" + (def.HasModels && !def.IsDecoration ? $" · {def.Models.Length} modelos" : "") + "\n";
                string state = ok ? "" : $"<color=#FFC857>{reason}</color>";
                info.supportRichText = true;
                info.text = head + price + income + size + state;
                btn.interactable = true; // se puede tocar para ver el motivo si está bloqueado
                UIFactory.SetButtonColor(btn, ok ? UIFactory.ButtonColor : UIFactory.DisabledColor);
            }
        }

        void RefreshInfo()
        {
            var b = controller != null ? controller.Selected : null;
            if (b == null) return;
            var d = b.Definition;
            styleBtn.gameObject.SetActive(!d.IsDecoration);
            demolishBtn.gameObject.SetActive(!d.IsDecoration);
            rotateBtn.interactable = b.CanRotate;
            if (demolishArmed != b) { demolishArmed = null; UIFactory.SetButtonText(demolishBtn, "Demoler"); }
            if (d.IsDecoration)
            {
                infoTitle.text = d.DisplayName;
                infoBody.supportRichText = true;
                infoBody.text = $"{d.GetModel(b.Model)?.Name}\nLa decoración no sube de nivel: suma felicidad al barrio.\n" +
                                $"<color=#7CE38B>+{d.HappinessFor(b.Model)}% de monedas</color> a los edificios que estén a " +
                                $"{d.HappinessRadius} casillas o menos (tope +{BuildingCatalog.MaxHappiness}%).\n" +
                                $"Llega a {city.BuildingsInRadius(d, b.GridX, b.GridY)} edificios.";
                UIFactory.SetButtonText(upgradeBtn, "Sin niveles");
                upgradeBtn.interactable = false;
                collectBtn.interactable = false;
                UIFactory.SetButtonText(collectBtn, "Recolectar");
                UIFactory.SetButtonText(interiorBtn, "Guardar\n(sacar)");
                UIFactory.SetButtonColor(interiorBtn, UIFactory.RedColor);
                return;
            }
            infoTitle.text = $"{d.DisplayName}  -  Nivel {b.Level}/{d.MaxLevel}";

            string body = d.Description + (d.HasModels ? $" ({d.GetModel(b.Model).Name})" : "") + "\n";
            if (b.IncomePerCycle > 0)
            {
                body += $"Ingreso: +{UIUtil.Money(b.IncomePerCycle)} cada {UIUtil.Duration(d.CycleSeconds)} " +
                        $"({UIUtil.Money((long)b.IncomePerMinute)}/min)\n";
                body += $"Acumulado: {UIUtil.Money(b.CollectableAmount)} / {UIUtil.Money(b.Storage)}" +
                        (b.IsFull ? "  <color=#FFA040>¡LLENO!</color>" : "") + "\n";
                if (!b.IsMaxLevel)
                {
                    long next = b.IncomeAtLevel(b.Level + 1);
                    body += $"Al mejorar: +{UIUtil.Money(next)} cada {UIUtil.Duration(d.CycleSeconds)}";
                }
            }
            if (b.RegionMultiplier > 1f && b.IncomePerCycle > 0)
                body += $"\n<color=#7CE38B>Bonus de {GameManager.Instance.World.Current.DisplayName}: +{Mathf.RoundToInt((b.RegionMultiplier - 1f) * 100)}%</color>";
            if (b.IncomePerCycle > 0)
                body += b.HappinessPercent > 0
                    ? $"\n<color=#7CE38B>Felicidad del barrio: +{b.HappinessPercent}%</color>"
                    : "\n<color=#AAB4C8>Poné decoración cerca para que gane más</color>";
            if (b.Interior != null) body += "\n" + b.Interior.Summary;
            infoBody.supportRichText = true;
            infoBody.text = body;

            if (b.IsMaxLevel)
            {
                UIFactory.SetButtonText(upgradeBtn, "Nivel máximo");
                upgradeBtn.interactable = false;
            }
            else
            {
                long cost = b.NextUpgradeCost;
                UIFactory.SetButtonText(upgradeBtn, $"Mejorar\n{UIUtil.Money(cost)}");
                upgradeBtn.interactable = true;
                UIFactory.SetButtonColor(upgradeBtn, city.Wallet.CanAfford(CurrencyType.Coins, cost) ? UIFactory.GreenColor : UIFactory.DisabledColor);
            }

            collectBtn.interactable = b.CollectableAmount > 0;
            UIFactory.SetButtonText(collectBtn, $"Recolectar\n{UIUtil.Money(b.CollectableAmount)}");
            UIFactory.SetButtonText(interiorBtn, b.Interior != null ? b.Interior.EnterButtonText : "Entrar\n(próximamente)");
            UIFactory.SetButtonColor(interiorBtn, b.Interior != null ? new Color(0.9f, 0.55f, 0.15f) : UIFactory.DisabledColor);
        }

        void Update()
        {
            if (city == null) return;

            // Mensaje que desaparece solo
            if (toastTimer > 0)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0) toastText.gameObject.SetActive(false);
            }

            // Actualizar números del panel varias veces por segundo
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0)
            {
                refreshTimer = 0.25f;
                if (infoPanel.activeSelf) RefreshInfo();
                if (bottomButtons.activeSelf) RefreshMissionsButton();
            }

            // Celular vertical u horizontal: ajustar la escala de la interfaz
            bool portrait = Screen.height > Screen.width;
            var reference = portrait ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            LayoutInfoPanel();
        }
    }
}
