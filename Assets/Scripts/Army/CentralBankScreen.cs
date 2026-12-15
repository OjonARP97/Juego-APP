using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla del banco central (boceto hecho con la interfaz): el tesoro, la defensa,
    /// el próximo ataque de bandidos y un simulacro para mirar la defensa en 3D.
    /// </summary>
    public class CentralBankScreen : InteriorScreenBase
    {
        static CentralBankScreen instance;

        CentralBankInterior current;
        Text summaryText, defenseText, raidText;
        Button drillBtn, armoryBtn, raidNowBtn, setupBtn;
        Text setupInfo;

        public static bool IsOpen => instance != null && instance.Visible;

        public static void Show(CentralBankInterior bank)
        {
            if (instance == null)
            {
                instance = new GameObject("PantallaBanco").AddComponent<CentralBankScreen>();
                instance.Build("Banco Central");
            }
            if (instance.current != null) instance.current.Changed -= instance.Refresh;
            instance.current = bank;
            bank.Changed += instance.Refresh;
            instance.ShowRoot();
        }

        public static void Hide()
        {
            if (instance == null) return;
            if (instance.current != null) instance.current.Changed -= instance.Refresh;
            instance.HideRoot();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        protected override bool HasTarget => current != null;

        protected override void OnClose()
        {
            if (current != null) current.Changed -= Refresh;
            current = null;
        }

        protected override void BuildContent()
        {
            summaryText = Paragraph("", 90, 20);

            Title("Defensa");
            defenseText = Paragraph("", 120, 18);

            Title("Escenario de defensa");
            var (sInfo, sBtn, _) = Row("Escenario", 84, OpenSetup);
            setupInfo = sInfo;
            setupBtn = sBtn;

            Title("Bandidos");
            raidText = Paragraph("", 110, 18);

            var (_, drill, armory) = Row("Acciones", 84, () => current?.WatchDrill(), OpenArmory);
            drillBtn = drill;
            armoryBtn = armory;
            var (raidInfo, raidNow, _) = Row("Prueba", 70, () => current?.RaidNow());
            raidInfo.text = "<color=#C9A0FF>Prueba: que los bandidos lleguen ya (se saca antes de lanzar el juego).</color>";
            raidNowBtn = raidNow;

            Paragraph("Mejorá el banco desde la ciudad (botón Mejorar) para que tenga más vida y una torreta más fuerte.\n" +
                      "Recolectá seguido: los bandidos solo se llevan lo que el banco tiene guardado.\n" +
                      "Los ataques de otros jugadores llegan con el modo online.", 80, 16);
        }

        void OpenSetup()
        {
            var b = current;
            if (b == null) return;
            HideRoot();
            OnClose();
            DefenseSetupScreen.Show(b);
        }

        void OpenArmory()
        {
            var armory = ArmoryInterior.Find();
            if (armory == null) { GameEvents.RaiseToast("Construí una armería para tener ejército"); return; }
            HideRoot();
            OnClose();
            armory.Open(armory.Building);
        }

        protected override void Refresh()
        {
            if (current == null) return;
            var b = current.Building;
            var wallet = GameManager.Instance.Wallet;
            titleText.text = b != null ? $"{b.Definition.DisplayName} - Nivel {b.Level} (por dentro)" : "Banco Central";

            summaryText.text = $"Tus monedas: <b>{UIUtil.Money(wallet.Coins)}</b>\n" +
                               (b != null ? $"Tesoro en el banco (sin recolectar): <b>{UIUtil.Money(b.CollectableAmount)}</b> / {UIUtil.Money(b.Storage)}\n" : "") +
                               $"En riesgo si te roban: {ArmyCatalog.RaidStealShare * 100:0}% del tesoro";

            var armory = ArmoryInterior.Find();
            defenseText.text =
                $"Vida del banco: {current.BankHp:0}   Torreta: {current.TurretDamage:0} de daño   Defensas del escenario: +{current.DefensesPower}\n" +
                (armory != null
                    ? $"Tu ejército: {armory.UsedSpace}/{armory.Capacity} lugares, poder {armory.Power}\n"
                    : "<color=#FFC857>No tenés armería: solo defiende la torreta.</color>\n") +
                $"Poder de defensa total: <b>{current.DefensePower}</b>";

            int raidPower = current.NextRaidPower;
            string risk = current.DefensePower >= raidPower * 1.3f ? "<color=#7CFC7C>tranqui</color>"
                        : current.DefensePower >= raidPower * 0.8f ? "<color=#FFC857>parejo</color>"
                        : "<color=#FF7060>peligro</color>";
            raidText.text =
                $"Próximo ataque en <b>{UIUtil.Duration(current.SecondsToNextRaid)}</b>. Poder de los bandidos: {raidPower} ({risk})\n" +
                $"Defendidos: {current.RaidsDefended}   Perdidos: {current.RaidsLost}   Te robaron en total: {UIUtil.Money(current.TotalStolen)}\n" +
                (string.IsNullOrEmpty(current.LastRaidText) ? "Todavía no hubo ataques." : "Último ataque: " + current.LastRaidText);

            setupInfo.supportRichText = true;
            setupInfo.text = $"Los bandidos no entran a tu pueblo: atacan el escenario que armás acá.\n" +
                             $"Escenario: <b>{current.Scenario.Name}</b>   Defensas puestas: {current.Defenses.Count} (+{current.DefensesPower} de poder)";
            SetButton(setupBtn, "Armar defensa", true, new Color(0.95f, 0.6f, 0.15f));
            SetButton(drillBtn, "Mirar simulacro\n(no pasa nada)", true, UIFactory.GreenColor);
            SetButton(armoryBtn, armory != null ? "Ir a la armería" : "Sin armería", armory != null, UIFactory.ButtonColor);
            SetButton(raidNowBtn, "Bandidos ya", true, new Color(0.5f, 0.2f, 0.6f));
        }
    }
}
