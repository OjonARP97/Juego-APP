using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Base para las pantallas de "por dentro" (armería, banco): fondo, título, botón Volver
    /// y una lista que se desliza para arriba y abajo. Cada pantalla agrega sus filas en BuildContent.
    /// </summary>
    public abstract class InteriorScreenBase : MonoBehaviour
    {
        protected CanvasScaler scaler;
        protected GameObject root;
        protected Text titleText;
        protected RectTransform content;
        float refreshTimer;

        protected abstract bool HasTarget { get; }
        protected abstract void BuildContent();
        protected abstract void Refresh();
        protected abstract void OnClose();

        public bool Visible => root != null && root.activeSelf;

        protected void Build(string name)
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("Interfaz" + name);
            canvas.sortingOrder = 20;
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();

            var bg = UIFactory.Panel("Fondo", canvas.transform, new Color(0.1f, 0.11f, 0.14f, 0.97f));
            bg.rectTransform.Stretch();
            root = bg.gameObject;

            titleText = UIFactory.Label("Titulo", bg.transform, name, 30, UIFactory.Gold);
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

            content = UIFactory.Rect("Contenido", viewport);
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

            BuildContent();
            root.SetActive(false);
        }

        // ----- Ayudas para armar filas -----

        protected Text Title(string text)
        {
            var t = UIFactory.Label("Subtitulo", content, text, 22, UIFactory.Gold);
            t.Size(height: 38);
            return t;
        }

        protected Text Paragraph(string text, float height, int size = 19)
        {
            var t = UIFactory.Label("Texto", content, text, size, Color.white, TextAnchor.UpperLeft);
            t.supportRichText = true;
            t.Size(height: height);
            return t;
        }

        /// <summary>Una fila con texto a la izquierda y uno o dos botones a la derecha.</summary>
        protected (Text info, Button a, Button b) Row(string name, float height, UnityEngine.Events.UnityAction onA,
                                                    UnityEngine.Events.UnityAction onB = null)
        {
            var row = UIFactory.Panel(name, content, new Color(1, 1, 1, 0.06f));
            row.Size(height: height);
            UIFactory.Horizontal(row.gameObject, 10, 6).childForceExpandWidth = false;
            var info = UIFactory.Label("Info", row.transform, "", 18, Color.white);
            info.supportRichText = true;
            info.Size(width: 260).flexibleWidth = 1;
            var a = UIFactory.Button("BotonA", row.transform, "", UIFactory.GreenColor, onA, 17);
            a.Size(width: 180);
            Button b = null;
            if (onB != null)
            {
                b = UIFactory.Button("BotonB", row.transform, "", UIFactory.ButtonColor, onB, 17);
                b.Size(width: 170);
            }
            return (info, a, b);
        }

        protected static void SetButton(Button btn, string text, bool enabled, Color color)
        {
            UIFactory.SetButtonText(btn, text);
            btn.interactable = enabled;
            UIFactory.SetButtonColor(btn, enabled ? color : UIFactory.DisabledColor);
        }

        // ----- Abrir y cerrar -----

        protected void ShowRoot()
        {
            root.SetActive(true);
            Refresh();
        }

        public void HideRoot() => root.SetActive(false);

        void Close()
        {
            root.SetActive(false);
            OnClose();
            GameEvents.RaiseCityChanged();
        }

        protected virtual void Update()
        {
            if (!HasTarget || root == null || !root.activeSelf) return;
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
