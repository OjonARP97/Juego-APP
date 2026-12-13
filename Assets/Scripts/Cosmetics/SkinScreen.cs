using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla "Estilo" de un edificio (Etapa 5, boceto): elegir pintura y adorno entre las skins que tenés.
    /// </summary>
    public class SkinScreen : InteriorScreenBase
    {
        static SkinScreen instance;
        Building current;
        CosmeticsManager cm;

        Text headerText;
        readonly List<(SkinDefinition s, SkinKind kind, Text info, Button use)> rows = new List<(SkinDefinition, SkinKind, Text, Button)>();

        public static bool IsOpen => instance != null && instance.Visible;

        public static void Show(Building b, CosmeticsManager cm)
        {
            if (instance == null)
            {
                instance = new GameObject("PantallaEstilo").AddComponent<SkinScreen>();
                instance.cm = cm;
                instance.Build("Estilo del edificio");
            }
            if (instance.cm != null) instance.cm.Changed -= instance.Refresh;
            instance.cm = cm;
            instance.current = b;
            cm.Changed += instance.Refresh;
            instance.titleText.text = "Estilo: " + b.Definition.DisplayName;
            instance.ShowRoot();
        }

        public static void Hide()
        {
            if (instance == null) return;
            if (instance.cm != null) instance.cm.Changed -= instance.Refresh;
            instance.current = null;
            instance.HideRoot();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        protected override bool HasTarget => current != null;

        protected override void OnClose()
        {
            if (cm != null) cm.Changed -= Refresh;
            current = null;
        }

        protected override void BuildContent()
        {
            headerText = Paragraph("Las skins solo cambian cómo se ve el edificio. No cambian lo que gana. " +
                                   "Las conseguís en los cofres (botón <b>Misiones y cofres</b> de la ciudad).", 50, 18);
            Title("Pintura");
            AddRow(null, SkinKind.BuildingPaint, "Pintura de siempre");
            foreach (var s in CosmeticsCatalog.Skins) if (s.Kind == SkinKind.BuildingPaint) AddRow(s, s.Kind, null);
            Title("Adorno");
            AddRow(null, SkinKind.Decoration, "Sin adorno");
            foreach (var s in CosmeticsCatalog.Skins) if (s.Kind == SkinKind.Decoration) AddRow(s, s.Kind, null);
        }

        void AddRow(SkinDefinition s, SkinKind kind, string label)
        {
            var r = Row("Skin_" + (s != null ? s.Id : kind.ToString()), 50, () =>
            {
                if (current != null) cm.ApplyToBuilding(current, kind, s != null ? s.Id : "");
            });
            if (label != null) r.info.text = label;
            if (s != null)
            {
                // Muestra de color al lado del nombre
                var dot = UIFactory.Panel("Color", r.info.transform, s.Color);
                dot.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(28, 28));
            }
            rows.Add((s, kind, r.info, r.a));
        }

        protected override void Refresh()
        {
            if (current == null || cm == null) return;
            foreach (var (s, kind, info, use) in rows)
            {
                string active = kind == SkinKind.BuildingPaint ? current.SkinId : current.DecorId;
                if (s == null)
                {
                    bool on = string.IsNullOrEmpty(active);
                    SetButton(use, on ? "Puesta" : "Usar", !on, UIFactory.ButtonColor);
                    continue;
                }
                bool own = cm.Owns(s.Id);
                bool isOn = active == s.Id;
                info.text = $"{CosmeticsCatalog.RarityLabel(s.Rarity)}  {s.DisplayName}" + (own ? "" : "  <color=#999999>(sale en cofres)</color>");
                SetButton(use, isOn ? "Puesta" : own ? "Usar" : "No la tenés", own && !isOn, UIFactory.ButtonColor);
            }
        }
    }
}
