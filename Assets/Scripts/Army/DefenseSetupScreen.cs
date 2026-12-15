using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Adentro del banco: elegís el escenario donde te van a atacar y ponés las defensas
    /// (torres, murallas, ballestas...). Los bandidos no entran a tu pueblo: pelean en este escenario.
    /// La grilla se ve desde arriba: los bandidos llegan por la izquierda y el banco está a la derecha.
    /// </summary>
    public class DefenseSetupScreen : MonoBehaviour
    {
        static DefenseSetupScreen instance;
        public static bool IsOpen => instance != null;
        public static DefenseSetupScreen Current => instance;

        const float Cell = 62f;

        CentralBankInterior bank;
        DefenseType selected;
        bool removing;

        CanvasScaler scaler;
        Text infoText;
        Image fieldBg;
        readonly List<Button> scenarioBtns = new List<Button>();
        readonly List<(Button btn, Image img, Image bg)> slots = new List<(Button, Image, Image)>();
        readonly List<(DefenseType t, Button btn)> palette = new List<(DefenseType, Button)>();
        Button removeBtn;

        public static void Show(CentralBankInterior bank)
        {
            if (instance != null) instance.Close(false);
            var go = new GameObject("EscenarioDefensa");
            instance = go.AddComponent<DefenseSetupScreen>();
            instance.bank = bank;
            instance.selected = DefenseCatalog.Types[0];
            instance.Build();
            bank.Changed += instance.Refresh;
            instance.Refresh();
            Debug.Log("[Juego] Escenario de defensa abierto");
        }

        void Build()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazDefensa");
            canvas.sortingOrder = 30;
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            var bg = UIFactory.Panel("Fondo", root, new Color(0.08f, 0.1f, 0.15f, 0.97f));
            bg.rectTransform.Stretch();

            var title = UIFactory.Label("Titulo", root, "Escenario de defensa del banco", 26, UIFactory.Gold, TextAnchor.MiddleCenter);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(700, 40));

            // Escenarios
            for (int i = 0; i < DefenseCatalog.Scenarios.Length; i++)
            {
                var sc = DefenseCatalog.Scenarios[i];
                var b = UIFactory.Button("Escenario" + i, root, sc.Name, UIFactory.ButtonColor, () => { bank.SetScenario(sc.Id); Refresh(); }, 18);
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 215, -78), new Vector2(205, 46));
                scenarioBtns.Add(b);
            }

            // Campo (grilla vista desde arriba)
            float w = DefenseCatalog.Cols * Cell, h = DefenseCatalog.Rows * Cell;
            fieldBg = UIFactory.Panel("Campo", root, Color.white);
            fieldBg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -112 - h * 0.5f - 6), new Vector2(w + 190, h + 12));
            fieldBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var enemy = UIFactory.Label("Bandidos", fieldBg.transform, "Bandidos\n→", 17, new Color(0.75f, 0.15f, 0.1f), TextAnchor.MiddleCenter);
            enemy.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(80, 80));
            var bankIcon = new GameObject("Banco", typeof(RectTransform)).AddComponent<Image>();
            bankIcon.transform.SetParent(fieldBg.transform, false);
            bankIcon.sprite = IsoView.Load("Valdoria/Edificios/banco-n1");
            bankIcon.preserveAspect = true;
            bankIcon.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(86, 96));

            for (int r = DefenseCatalog.Rows - 1; r >= 0; r--)
                for (int c = 0; c < DefenseCatalog.Cols; c++)
                {
                    int slot = r * DefenseCatalog.Cols + c;
                    var cellBg = UIFactory.Panel("Lugar" + slot, fieldBg.transform, new Color(1, 1, 1, 0.35f));
                    // fila 0 abajo; x crece hacia el banco
                    cellBg.rectTransform.Place(new Vector2(0.5f, 0.5f),
                        new Vector2(-w * 0.5f + (c + 0.5f) * Cell - 0f, -h * 0.5f + (r + 0.5f) * Cell),
                        new Vector2(Cell - 4, Cell - 4));
                    cellBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    var btn = cellBg.gameObject.AddComponent<Button>();
                    btn.targetGraphic = cellBg;
                    btn.onClick.AddListener(() => OnSlot(slot));
                    var img = new GameObject("Dibujo", typeof(RectTransform)).AddComponent<Image>();
                    img.transform.SetParent(cellBg.transform, false);
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    img.rectTransform.Stretch(2);
                    slots.Add((btn, img, cellBg));
                }
            // slots se agregó de la fila de arriba a la de abajo: ordenar por número de lugar
            var ordered = new (Button, Image, Image)[slots.Count];
            int k = 0;
            for (int r = DefenseCatalog.Rows - 1; r >= 0; r--)
                for (int c = 0; c < DefenseCatalog.Cols; c++) ordered[r * DefenseCatalog.Cols + c] = slots[k++];
            slots.Clear();
            slots.AddRange(ordered);

            // Defensas para elegir
            float py = -112 - h - 30;
            for (int i = 0; i < DefenseCatalog.Types.Length; i++)
            {
                var t = DefenseCatalog.Types[i];
                var b = UIFactory.Button("Defensa" + i, root, "", UIFactory.DisabledColor, () => { selected = t; removing = false; Refresh(); }, 13);
                var rt = (RectTransform)b.transform;
                rt.Place(new Vector2(0.5f, 1), new Vector2((i - 3.5f) * 86, py - 48), new Vector2(82, 96));
                var label = b.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.LowerCenter;
                label.text = $"{t.Name}\n{UIUtil.Money(t.Cost)}";
                label.fontSize = 12;
                var icon = new GameObject("Icono", typeof(RectTransform)).AddComponent<Image>();
                icon.transform.SetParent(b.transform, false);
                icon.sprite = IsoView.Load(t.SpritePath);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(64, 56));
                palette.Add((t, b));
            }

            infoText = UIFactory.Label("Info", root, "", 17, Color.white, TextAnchor.MiddleCenter);
            infoText.supportRichText = true;
            infoText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 84), new Vector2(900, 50));

            removeBtn = UIFactory.Button("Sacar", root, "Sacar defensas", UIFactory.RedColor, () => { removing = !removing; Refresh(); }, 18);
            ((RectTransform)removeBtn.transform).Place(new Vector2(0.5f, 0), new Vector2(-240, 18), new Vector2(210, 54));
            var test = UIFactory.Button("Probar", root, "Probar defensa", UIFactory.GreenColor, OnTest, 18);
            ((RectTransform)test.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(210, 54));
            var back = UIFactory.Button("Volver", root, "Volver al banco", UIFactory.ButtonColor, () => Close(true), 18);
            ((RectTransform)back.transform).Place(new Vector2(0.5f, 0), new Vector2(240, 18), new Vector2(210, 54));
        }

        void OnSlot(int slot)
        {
            if (bank == null) return;
            if (bank.DefenseAt(slot) != null)
            {
                if (removing) bank.RemoveDefense(slot);
                else GameEvents.RaiseToast("Ese lugar ya tiene una defensa (tocá \"Sacar defensas\" para cambiarla)");
                return;
            }
            if (removing) return;
            if (!bank.TryPlaceDefense(slot, selected, out var reason)) GameEvents.RaiseToast(reason);
        }

        void OnTest()
        {
            var b = bank;
            Close(false);
            b.WatchDrill();
        }

        public void Refresh()
        {
            if (bank == null) return;
            var sc = bank.Scenario;
            fieldBg.color = sc.Ground;
            for (int i = 0; i < scenarioBtns.Count; i++)
                UIFactory.SetButtonColor(scenarioBtns[i], DefenseCatalog.Scenarios[i] == sc ? new Color(0.95f, 0.6f, 0.15f) : UIFactory.ButtonColor);
            for (int i = 0; i < slots.Count; i++)
            {
                var (btn, img, cellBg) = slots[i];
                bool usable = sc.HasSlot(i);
                cellBg.gameObject.SetActive(usable);
                var t = bank.DefenseAt(i);
                img.enabled = t != null;
                if (t != null) img.sprite = IsoView.Load(t.SpritePath);
                cellBg.color = t != null ? new Color(1, 1, 1, 0.15f) : new Color(1, 1, 1, 0.45f);
            }
            foreach (var (t, btn) in palette)
                UIFactory.SetButtonColor(btn, !removing && t == selected ? new Color(0.95f, 0.6f, 0.15f) : new Color(0.2f, 0.24f, 0.32f));
            UIFactory.SetButtonText(removeBtn, removing ? "Listo (dejar de sacar)" : "Sacar defensas");
            var sel = removing ? "<color=#FF8070>Tocá una defensa para sacarla (te devuelve lo que costó)</color>"
                               : $"Elegida: <b>{selected.Name}</b> ({selected.Info}). Tocá un lugar para ponerla.";
            infoText.text = $"{sc.Description}\n{sel}   Monedas: {UIUtil.Money(GameManager.Instance.Wallet.Coins)}   " +
                            $"Defensas: +{bank.DefensesPower} de poder";
        }

        void Update()
        {
            var reference = Screen.height > Screen.width ? new Vector2(760, 1280) : new Vector2(1280, 760);
            if (scaler != null && scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            if (PointerInput.CancelPressed) Close(true);
        }

        public void Close(bool backToBank)
        {
            if (bank != null) bank.Changed -= Refresh;
            var b = bank;
            bank = null;
            if (instance == this) instance = null;
            Destroy(gameObject);
            if (backToBank && b != null) CentralBankScreen.Show(b);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
