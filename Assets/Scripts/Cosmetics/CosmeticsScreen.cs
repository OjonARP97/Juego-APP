using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla de la Etapa 5 (boceto): misiones, cofres (con las probabilidades SIEMPRE a la vista),
    /// tienda de gemas, pintura de los autos y tu colección de skins.
    /// </summary>
    public class CosmeticsScreen : InteriorScreenBase
    {
        static CosmeticsScreen instance;
        CosmeticsManager cm;

        Text headerText, missionsTimeText, lastChestText, collectionText;
        readonly List<(Text info, Button claim)> missionRows = new List<(Text, Button)>();
        Button bonusBtn;
        readonly List<(ChestDefinition c, Text info, Button open, Button buy, Text detail, Button toggle)> chestRows =
            new List<(ChestDefinition, Text, Button, Button, Text, Button)>();
        readonly List<(SkinDefinition s, Text info, Button use)> carRows = new List<(SkinDefinition, Text, Button)>();
        Button carFactoryBtn;

        public static bool IsOpen => instance != null && instance.Visible;

        public static void Show(CosmeticsManager cm)
        {
            if (instance == null)
            {
                instance = new GameObject("PantallaMisiones").AddComponent<CosmeticsScreen>();
                instance.cm = cm;
                instance.Build("Misiones y cofres");
            }
            if (instance.cm != null) instance.cm.Changed -= instance.Refresh;
            instance.cm = cm;
            cm.Changed += instance.Refresh;
            instance.ShowRoot();
        }

        public static void Hide()
        {
            if (instance == null) return;
            if (instance.cm != null) instance.cm.Changed -= instance.Refresh;
            instance.HideRoot();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        protected override bool HasTarget => cm != null;

        protected override void OnClose()
        {
            if (cm != null) cm.Changed -= Refresh;
        }

        protected override void BuildContent()
        {
            headerText = Paragraph("", 60, 18);

            // ----- Misiones -----
            Title("Misiones");
            missionsTimeText = Paragraph("", 30, 17);
            for (int i = 0; i < CosmeticsCatalog.MissionsAtOnce; i++)
            {
                int idx = i;
                var r = Row("Mision" + i, 70, () => OnClaim(idx));
                missionRows.Add((r.info, r.a));
            }
            var bonus = Row("PremioTodas", 60, OnBonus, OnNewMissionsTest);
            bonus.info.text = $"Completá las {CosmeticsCatalog.MissionsAtOnce} y ganás un " +
                              CosmeticsCatalog.GetChest(CosmeticsCatalog.AllMissionsChestId).DisplayName;
            bonusBtn = bonus.a;
            SetButton(bonus.b, "Misiones nuevas ya\n(prueba)", true, new Color(0.5f, 0.2f, 0.6f));

            // ----- Cofres -----
            Title("Cofres (solo traen skins: cambian cómo se ve, nunca dan ventajas)");
            lastChestText = Paragraph("", 70, 18);
            foreach (var c in CosmeticsCatalog.Chests)
            {
                var chest = c;
                var r = Row("Cofre_" + c.Id, 110, () => OnOpen(chest), () => OnBuy(chest));
                var toggle = UIFactory.Button("VerChances_" + c.Id, content, "Ver la chance de cada premio", new Color(1, 1, 1, 0.12f), null, 16);
                toggle.Size(height: 40);
                var detail = Paragraph(ChestDetail(c), 22 * (CosmeticsCatalog.Skins.Count + 4), 16);
                detail.gameObject.SetActive(false);
                toggle.onClick.AddListener(() =>
                {
                    detail.gameObject.SetActive(!detail.gameObject.activeSelf);
                    UIFactory.SetButtonText(toggle, detail.gameObject.activeSelf ? "Ocultar la chance de cada premio" : "Ver la chance de cada premio");
                });
                chestRows.Add((c, r.info, r.a, r.b, detail, toggle));
            }
            Paragraph("Si te sale una skin que ya tenés, te devuelven gemas: " +
                      $"común {CosmeticsCatalog.DuplicateGems[0]}, raro {CosmeticsCatalog.DuplicateGems[1]}, " +
                      $"épico {CosmeticsCatalog.DuplicateGems[2]}, legendario {CosmeticsCatalog.DuplicateGems[3]}.", 50, 17);

            // ----- Gemas -----
            Title("Gemas (con dinero real)");
            Paragraph("<color=#FFC857>Boceto: todavía no se cobra nada.</color> Tocar Comprar te da las gemas gratis para probar. " +
                      "Para cobrar de verdad hay que conectar la tienda de Google Play / App Store.", 50, 17);
            foreach (var p in CosmeticsCatalog.GemPacks)
            {
                var pack = p;
                var r = Row("Gemas_" + p.Id, 56, () => cm.BuyGemPackTest(pack));
                r.info.text = $"<b>{p.Gems} gemas</b>   precio final: {p.PriceText}";
                SetButton(r.a, "Comprar\n(prueba: gratis)", true, new Color(0.6f, 0.35f, 0.9f));
            }

            // ----- Pintura de autos -----
            Title("Pintura de tus autos (en las carreras)");
            var fac = Row("AutoFabrica", 50, () => cm.SetCarSkin(""));
            fac.info.text = "Color de fábrica (cada auto con el suyo)";
            carFactoryBtn = fac.a;
            foreach (var s in CosmeticsCatalog.Skins)
            {
                if (s.Kind != SkinKind.CarPaint) continue;
                var skin = s;
                var r = Row("Auto_" + s.Id, 50, () => cm.SetCarSkin(skin.Id));
                carRows.Add((s, r.info, r.a));
            }

            // ----- Colección -----
            Title("Tu colección");
            Paragraph("Para pintar un edificio o ponerle un adorno: tocalo en la ciudad y elegí <b>Estilo</b>.", 30, 17);
            collectionText = Paragraph("", 22 * (CosmeticsCatalog.Skins.Count + 2), 17);
        }

        static string ChestDetail(ChestDefinition c)
        {
            var sb = new StringBuilder();
            sb.Append($"<b>{c.DisplayName}</b>: trae {c.Items} premio{(c.Items > 1 ? "s" : "")}. Chance de cada premio:\n");
            foreach (var s in CosmeticsCatalog.Skins)
            {
                float p = CosmeticsCatalog.ItemOdds(c, s);
                sb.Append($"  {CosmeticsCatalog.RarityLabel(s.Rarity)}  {s.DisplayName} ({CosmeticsCatalog.KindName(s.Kind)}): " +
                          (p > 0 ? CosmeticsCatalog.Percent(p) : "no sale en este cofre") + "\n");
            }
            return sb.ToString();
        }

        static string OddsLine(ChestDefinition c)
        {
            var parts = new List<string>();
            for (int i = 0; i < c.Odds.Length; i++)
                parts.Add($"{CosmeticsCatalog.RarityLabel((Rarity)i)} {CosmeticsCatalog.Percent(c.Odds[i])}");
            return string.Join("  ", parts);
        }

        protected override void Refresh()
        {
            if (cm == null) return;
            var gm = GameManager.Instance;
            headerText.text = $"Tenés <color=#C07CFF>{UIUtil.Money(gm.Wallet.Gems)} gemas</color>. " +
                              $"Cofres abiertos: {cm.State.chestsOpened}." +
                              (cm.Unlocked ? "" : $"\n<color=#FFC857>Se desbloquea en nivel {CosmeticsCatalog.UnlockLevel}</color>");

            // Misiones
            missionsTimeText.text = $"Misiones nuevas en {UIUtil.Duration((float)cm.SecondsToNewMissions)} (prueba: cada 10 min; final: cada día)";
            for (int i = 0; i < missionRows.Count; i++)
            {
                var (info, claim) = missionRows[i];
                if (i >= cm.Missions.Count) { info.text = ""; claim.gameObject.SetActive(false); continue; }
                claim.gameObject.SetActive(true);
                var m = cm.Missions[i];
                var def = CosmeticsCatalog.GetMission(m.missionId);
                var chest = CosmeticsCatalog.GetChest(def.ChestId);
                info.text = $"<b>{CosmeticsManager.MissionText(def)}</b>\n{UIUtil.Money(m.progress)} / {UIUtil.Money(def.Target)}   Premio: {chest.DisplayName}";
                if (m.claimed) SetButton(claim, "Cobrada", false, UIFactory.GreenColor);
                else if (cm.IsDone(m)) SetButton(claim, "¡Cobrar cofre!", true, new Color(0.85f, 0.6f, 0.1f));
                else SetButton(claim, "En curso", false, UIFactory.GreenColor);
            }
            if (cm.State.allClaimed) SetButton(bonusBtn, "Cobrado", false, UIFactory.GreenColor);
            else SetButton(bonusBtn, cm.AllDone ? "¡Cobrar cofre de oro!" : "Faltan misiones", cm.AllDone, new Color(0.85f, 0.6f, 0.1f));

            // Cofres
            foreach (var (c, info, open, buy, detail, toggle) in chestRows)
            {
                int have = cm.ChestCount(c);
                info.text = $"<b>{c.DisplayName}</b> (tenés {have}) - trae {c.Items} premio{(c.Items > 1 ? "s" : "")}\n" +
                            $"Chances: {OddsLine(c)}";
                SetButton(open, have > 0 ? $"Abrir\n({have})" : "Abrir\n(no tenés)", have > 0, UIFactory.GreenColor);
                SetButton(buy, $"Comprar\n{c.GemPrice} gemas", gm.Wallet.CanAfford(CurrencyType.Gems, c.GemPrice) && cm.Unlocked,
                    new Color(0.6f, 0.35f, 0.9f));
            }

            // Autos
            bool factory = string.IsNullOrEmpty(cm.State.carSkinId);
            SetButton(carFactoryBtn, factory ? "Puesta" : "Usar", !factory, UIFactory.ButtonColor);
            foreach (var (s, info, use) in carRows)
            {
                bool own = cm.Owns(s.Id);
                bool on = cm.State.carSkinId == s.Id;
                info.text = $"{CosmeticsCatalog.RarityLabel(s.Rarity)}  {s.DisplayName}" + (own ? "" : "  <color=#999999>(sale en cofres)</color>");
                SetButton(use, on ? "Puesta" : own ? "Usar" : "No la tenés", own && !on, UIFactory.ButtonColor);
            }

            // Colección
            var sb = new StringBuilder();
            sb.Append($"Tenés {cm.OwnedSkins.Count} de {CosmeticsCatalog.Skins.Count} skins:\n");
            foreach (var s in CosmeticsCatalog.Skins)
            {
                bool own = cm.Owns(s.Id);
                sb.Append(own ? "  * " : "  <color=#777777>-  ");
                sb.Append($"{(own ? CosmeticsCatalog.RarityLabel(s.Rarity) : CosmeticsCatalog.RarityNames[(int)s.Rarity])} {s.DisplayName} ({CosmeticsCatalog.KindName(s.Kind)})");
                sb.Append(own ? "\n" : "</color>\n");
            }
            collectionText.text = sb.ToString();
        }

        void OnClaim(int i)
        {
            if (i < cm.Missions.Count) cm.Claim(cm.Missions[i]);
        }

        void OnBonus() => cm.ClaimAllBonus();

        void OnNewMissionsTest() => cm.NewMissions();

        void OnOpen(ChestDefinition c)
        {
            var text = cm.OpenChest(c);
            if (text != null)
            {
                lastChestText.text = "<b>¡Abriste un cofre!</b> " + text;
                GameEvents.RaiseToast("¡Cofre abierto! Mirá qué te salió");
            }
        }

        void OnBuy(ChestDefinition c) => cm.BuyChest(c);
    }
}
