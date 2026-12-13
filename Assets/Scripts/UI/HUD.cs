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

        // Menú construir
        GameObject buildMenu;
        readonly List<(BuildingDefinition def, Button btn, Text info)> buildCards = new List<(BuildingDefinition, Button, Text)>();

        // Panel de edificio
        GameObject infoPanel;
        Text infoTitle, infoBody;
        Button upgradeBtn, collectBtn, interiorBtn, styleBtn;

        // Barra de construcción
        GameObject placeBar;
        Text placeText;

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
            BuildToast(root);
            BuildTestButton(root);

            city.Wallet.Changed += (_, __, ___) => RefreshTop();
            city.Progress.Changed += () => { RefreshTop(); RefreshBuildCards(); };
            city.Progress.LeveledUp += OnLevelUp;
            GameEvents.Toast += ShowToast;
            GameEvents.SelectionChanged += OnSelectionChanged;
            GameEvents.PlacementChanged += OnPlacementChanged;
            GameEvents.CityChanged += () => { RefreshTop(); RefreshBuildCards(); RefreshInfo(); };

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
            rt.Place(new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(700, 80));
            UIFactory.Horizontal(rt.gameObject, 12, 0).childForceExpandWidth = true;
            UIFactory.Button("Construir", rt, "Construir", UIFactory.GreenColor, OpenBuildMenu, 24);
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
            prt.sizeDelta = new Vector2(0, 250);

            var title = UIFactory.Label("Titulo", panel.transform, "¿Qué querés construir?", 24, Color.white);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -8), new Vector2(500, 34));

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

            foreach (var def in BuildingCatalog.All)
            {
                var d = def;
                var btn = UIFactory.Button("Carta_" + d.Id, content, "", UIFactory.ButtonColor, () => OnBuildCard(d), 20);
                btn.Size(190);
                // El texto del botón muestra nombre, precio e ingreso
                var info = btn.GetComponentInChildren<Text>();
                info.alignment = TextAnchor.MiddleCenter;
                info.fontSize = 18;
                buildCards.Add((d, btn, info));
            }
            buildMenu = panel.gameObject;
        }

        void BuildInfoPanel(Transform root)
        {
            var panel = UIFactory.Panel("PanelEdificio", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(600, 300));

            infoTitle = UIFactory.Label("Titulo", panel.transform, "", 28, UIFactory.Gold);
            infoTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -10), new Vector2(500, 38));

            infoBody = UIFactory.Label("Datos", panel.transform, "", 20, Color.white, TextAnchor.UpperLeft);
            infoBody.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -52), new Vector2(560, 160));

            var close = UIFactory.Button("Cerrar", panel.transform, "X", UIFactory.RedColor, () => controller.Select(null), 24);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-10, -10), new Vector2(44, 40));

            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(570, 64));
            UIFactory.Horizontal(row.gameObject, 10, 0).childForceExpandWidth = true;
            upgradeBtn = UIFactory.Button("Mejorar", row, "Mejorar", UIFactory.GreenColor, OnUpgrade, 20);
            collectBtn = UIFactory.Button("Recolectar", row, "Recolectar", UIFactory.ButtonColor, OnCollect, 20);
            interiorBtn = UIFactory.Button("Interior", row, "Entrar", UIFactory.DisabledColor, OnInterior, 20);
            styleBtn = UIFactory.Button("Estilo", row, "Estilo", new Color(0.6f, 0.35f, 0.9f), OnStyle, 20); // Etapa 5: skins

            infoPanel = panel.gameObject;
        }

        void BuildPlaceBar(Transform root)
        {
            var panel = UIFactory.Panel("BarraConstruccion", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(620, 140));
            placeText = UIFactory.Label("Texto", panel.transform, "", 20, Color.white, TextAnchor.MiddleCenter);
            placeText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(600, 52));

            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(480, 60));
            UIFactory.Horizontal(row.gameObject, 16, 0).childForceExpandWidth = true;
            UIFactory.Button("Confirmar", row, "Confirmar", UIFactory.GreenColor, () => controller.ConfirmPlacement(), 24);
            UIFactory.Button("Cancelar", row, "Cancelar", UIFactory.RedColor, () => controller.CancelPlacement(), 24);
            placeBar = panel.gameObject;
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

        void ShowOnly(bool bottom = false, bool build = false, bool info = false, bool place = false)
        {
            bottomButtons.SetActive(bottom);
            buildMenu.SetActive(build);
            infoPanel.SetActive(info);
            placeBar.SetActive(place);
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
                placeText.text = $"Elegí dónde construir: {def.DisplayName} ({UIUtil.Money(def.BuildCost)} monedas)\n" +
                                 "Tocá el terreno y después Confirmar";
                ShowOnly(place: true);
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
            if (b.Interior != null) b.Interior.Open(b);
            else GameEvents.RaiseToast("Este edificio no tiene interior");
        }

        static readonly Color MissionsColor = new Color(0.6f, 0.35f, 0.9f);
        static readonly Color MapColor = new Color(0.15f, 0.6f, 0.6f);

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
                if (d.UnlockLevel == level && !d.ComingSoon) unlocked.Add(d.DisplayName);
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
            foreach (var (def, btn, info) in buildCards)
            {
                bool ok = city.CanStartBuilding(def, out var reason);
                string head = $"<b>{def.DisplayName}</b>\n";
                string price = $"Precio: {UIUtil.Money(def.BuildCost)}\n";
                string income = def.IncomePerCycle > 0
                    ? $"+{UIUtil.Money(def.IncomePerCycle)} cada {UIUtil.Duration(def.CycleSeconds)}\n"
                    : "\n";
                string size = def.Size > 1 ? $"Tamaño {def.Size}x{def.Size}\n" : "Tamaño 1x1\n";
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
            infoTitle.text = $"{d.DisplayName}  -  Nivel {b.Level}/{d.MaxLevel}";

            string body = d.Description + "\n";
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
        }
    }
}
