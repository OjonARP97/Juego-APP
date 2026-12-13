using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla del interior del restaurante. Es un boceto funcional hecho con la interfaz:
    /// hornallas para cocinar platos, y la lista de mejoras internas.
    /// Más adelante se reemplaza por una vista 3D del local por dentro.
    /// </summary>
    public class RestaurantScreen : MonoBehaviour
    {
        static RestaurantScreen instance;

        const int MaxStoves = 5;

        RestaurantInterior current;
        CanvasScaler scaler;
        GameObject root;
        Text titleText, summaryText;
        Button serveAllBtn;
        readonly List<Button> stoveButtons = new List<Button>();
        GameObject dishPicker;
        Text dishPickerTitle;
        readonly List<(DishDefinition dish, Button btn)> dishButtons = new List<(DishDefinition, Button)>();
        readonly List<(RestaurantUpgradeDefinition def, Text info, Button btn)> upgradeRows =
            new List<(RestaurantUpgradeDefinition, Text, Button)>();
        int pickingStove = -1;
        float refreshTimer;

        public static bool IsOpen => instance != null && instance.root.activeSelf;

        public static void Show(RestaurantInterior interior)
        {
            if (instance == null)
            {
                var go = new GameObject("PantallaRestaurante");
                instance = go.AddComponent<RestaurantScreen>();
                instance.Build();
            }
            instance.Open(interior);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ================= Armado de la interfaz =================

        void Build()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazRestaurante");
            canvas.sortingOrder = 20; // por encima de la interfaz de la ciudad
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();

            var bg = UIFactory.Panel("Fondo", canvas.transform, new Color(0.16f, 0.11f, 0.08f, 0.97f));
            bg.rectTransform.Stretch();
            root = bg.gameObject;

            // Encabezado
            titleText = UIFactory.Label("Titulo", bg.transform, "Restaurante", 30, UIFactory.Gold);
            titleText.rectTransform.anchorMin = new Vector2(0, 1);
            titleText.rectTransform.anchorMax = new Vector2(1, 1);
            titleText.rectTransform.pivot = new Vector2(0, 1);
            titleText.rectTransform.offsetMin = new Vector2(20, -70);
            titleText.rectTransform.offsetMax = new Vector2(-230, -10);

            var close = UIFactory.Button("Volver", bg.transform, "Volver a la ciudad", UIFactory.RedColor, Close, 20);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(210, 56));

            // Zona que se desliza hacia arriba y abajo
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

            // Resumen
            summaryText = UIFactory.Label("Resumen", content, "", 20, Color.white, TextAnchor.UpperLeft);
            summaryText.supportRichText = true;
            summaryText.Size(height: 84);

            // Cocina
            var kitchenHead = UIFactory.Rect("CocinaTitulo", content);
            kitchenHead.Size(height: 50);
            UIFactory.Horizontal(kitchenHead.gameObject, 10, 0).childForceExpandWidth = false;
            var kt = UIFactory.Label("Texto", kitchenHead, "Cocina: tocá una hornalla para cocinar", 22, UIFactory.Gold);
            kt.Size(width: 480).flexibleWidth = 1;
            serveAllBtn = UIFactory.Button("ServirTodo", kitchenHead, "Servir todo", UIFactory.GreenColor, () => current?.ServeAll(), 20);
            serveAllBtn.Size(width: 200);

            var stoves = UIFactory.Rect("Hornallas", content);
            stoves.Size(height: 120);
            UIFactory.Horizontal(stoves.gameObject, 10, 0).childForceExpandWidth = true;
            for (int i = 0; i < MaxStoves; i++)
            {
                int idx = i;
                var b = UIFactory.Button("Hornalla" + i, stoves, "", UIFactory.ButtonColor, () => OnStove(idx), 18);
                b.GetComponentInChildren<Text>().supportRichText = true;
                stoveButtons.Add(b);
            }

            // Selector de platos (aparece al tocar una hornalla libre)
            var picker = UIFactory.Panel("ElegirPlato", content, new Color(0, 0, 0, 0.35f));
            UIFactory.Vertical(picker.gameObject, 8, 8);
            dishPickerTitle = UIFactory.Label("Titulo", picker.transform, "", 20, Color.white);
            dishPickerTitle.Size(height: 30);
            var dishRow = UIFactory.Rect("Platos", picker.transform);
            dishRow.Size(height: 110);
            UIFactory.Horizontal(dishRow.gameObject, 8, 0).childForceExpandWidth = true;
            foreach (var d in RestaurantCatalog.Dishes)
            {
                var dish = d;
                var b = UIFactory.Button("Plato_" + d.Id, dishRow, "", UIFactory.ButtonColor, () => OnPickDish(dish), 16);
                b.GetComponentInChildren<Text>().supportRichText = true;
                dishButtons.Add((dish, b));
            }
            var cancel = UIFactory.Button("Cancelar", picker.transform, "Cancelar", UIFactory.RedColor, () => SetPicking(-1), 18);
            cancel.Size(height: 44);
            dishPicker = picker.gameObject;

            // Mejoras
            var upTitle = UIFactory.Label("MejorasTitulo", content, "Mejoras del local", 22, UIFactory.Gold);
            upTitle.Size(height: 40);
            foreach (var def in RestaurantCatalog.Upgrades)
            {
                var d = def;
                var row = UIFactory.Panel("Mejora_" + d.Type, content, new Color(1, 1, 1, 0.06f));
                row.Size(height: 74);
                var h = UIFactory.Horizontal(row.gameObject, 10, 6);
                h.childForceExpandWidth = false;
                var info = UIFactory.Label("Info", row.transform, "", 18, Color.white);
                info.supportRichText = true;
                info.Size(width: 300).flexibleWidth = 1;
                var btn = UIFactory.Button("Mejorar", row.transform, "", UIFactory.GreenColor, () => current?.TryUpgrade(d), 18);
                btn.Size(width: 190);
                upgradeRows.Add((d, info, btn));
            }

            root.SetActive(false);
        }

        // ================= Comportamiento =================

        void Open(RestaurantInterior interior)
        {
            if (current != null) current.Changed -= Refresh;
            current = interior;
            current.Changed += Refresh;
            SetPicking(-1);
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

        void OnStove(int i)
        {
            if (current == null) return;
            float remaining = current.RemainingSeconds(i);
            if (remaining < 0) SetPicking(i);
            else if (remaining == 0)
            {
                long got = current.Serve(i);
                GameEvents.RaiseToast($"¡Plato servido! +{UIUtil.Money(got)} monedas");
            }
            else GameEvents.RaiseToast($"Falta {UIUtil.Duration(remaining)}");
        }

        void OnPickDish(DishDefinition dish)
        {
            if (current == null || pickingStove < 0) return;
            if (current.StartCooking(pickingStove, dish)) SetPicking(-1);
        }

        void SetPicking(int stove)
        {
            pickingStove = stove;
            dishPicker.SetActive(stove >= 0);
            if (stove >= 0) dishPickerTitle.text = $"¿Qué cocinamos en la hornalla {stove + 1}?";
            Refresh();
        }

        void Refresh()
        {
            if (current == null) return;
            var b = current.Building;
            var wallet = GameManager.Instance.Wallet;

            titleText.text = $"{b.Definition.DisplayName} - Nivel {b.Level} (por dentro)";
            summaryText.text =
                $"Tus monedas: <b>{UIUtil.Money(wallet.Coins)}</b>     Platos servidos: {current.DishesServed}\n" +
                $"Ingreso del local: +{UIUtil.Money(b.IncomePerCycle)} cada {UIUtil.Duration(b.Definition.CycleSeconds)} " +
                $"(x{current.IncomeMultiplier:0.00} por mejoras)\n" +
                $"Platos: x{current.DishCoinFactor:0.00} monedas, cocción x{current.CookTimeFactor:0.00} del tiempo";

            int ready = current.ReadyCount;
            serveAllBtn.interactable = ready > 0;
            UIFactory.SetButtonText(serveAllBtn, ready > 0 ? $"Servir todo ({ready})" : "Servir todo");

            for (int i = 0; i < stoveButtons.Count; i++)
            {
                var btn = stoveButtons[i];
                bool exists = i < current.StoveCount;
                btn.gameObject.SetActive(exists);
                if (!exists) continue;
                float rem = current.RemainingSeconds(i);
                if (rem < 0)
                {
                    UIFactory.SetButtonText(btn, $"Hornalla {i + 1}\n<b>Libre</b>\nTocá para cocinar");
                    UIFactory.SetButtonColor(btn, i == pickingStove ? UIFactory.Gold : UIFactory.DisabledColor);
                }
                else
                {
                    var dish = RestaurantInterior.GetDish(current.Stove(i).dishId);
                    if (rem == 0)
                    {
                        UIFactory.SetButtonText(btn, $"{dish.DisplayName}\n<b>¡LISTO!</b>\nServir +{UIUtil.Money(current.DishCoins(dish))}");
                        UIFactory.SetButtonColor(btn, UIFactory.GreenColor);
                    }
                    else
                    {
                        UIFactory.SetButtonText(btn, $"{dish.DisplayName}\nCocinando...\n{UIUtil.Duration(rem)}");
                        UIFactory.SetButtonColor(btn, new Color(0.85f, 0.5f, 0.2f));
                    }
                }
            }

            if (pickingStove >= 0)
            {
                foreach (var (dish, btn) in dishButtons)
                {
                    bool ok = current.IsDishUnlocked(dish);
                    string head = $"<b>{dish.DisplayName}</b>\n";
                    UIFactory.SetButtonText(btn, ok
                        ? head + $"{UIUtil.Duration(current.CookSeconds(dish))}\n+{UIUtil.Money(current.DishCoins(dish))} monedas"
                        : head + $"<color=#FFC857>Menú nivel {dish.MenuLevel}</color>");
                    UIFactory.SetButtonColor(btn, ok ? UIFactory.ButtonColor : UIFactory.DisabledColor);
                }
            }

            foreach (var (def, info, btn) in upgradeRows)
            {
                int lvl = current.Level(def.Type);
                info.text = $"<b>{def.DisplayName}</b>  nivel {lvl}/{def.MaxLevel}\n{def.Description}";
                if (!current.CanUpgrade(def, out var reason))
                {
                    UIFactory.SetButtonText(btn, reason);
                    btn.interactable = false;
                    UIFactory.SetButtonColor(btn, UIFactory.DisabledColor);
                }
                else
                {
                    long cost = def.CostAt(lvl);
                    UIFactory.SetButtonText(btn, $"Mejorar\n{UIUtil.Money(cost)}");
                    btn.interactable = true;
                    UIFactory.SetButtonColor(btn, wallet.CanAfford(CurrencyType.Coins, cost) ? UIFactory.GreenColor : UIFactory.DisabledColor);
                }
            }
        }

        void Update()
        {
            if (current == null || !root.activeSelf) return;

            // Celular vertical u horizontal: ajustar la escala de la interfaz (igual que la ciudad)
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            if (PointerInput.CancelPressed) { if (pickingStove >= 0) SetPicking(-1); else Close(); return; }
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0)
            {
                refreshTimer = 0.25f;
                Refresh();
            }
        }
    }
}
