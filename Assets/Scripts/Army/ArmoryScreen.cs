using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Pantalla de la armería (boceto hecho con la interfaz): entrenar tropas, mejorarlas
    /// y elegir una base enemiga para atacar.
    /// </summary>
    public class ArmoryScreen : InteriorScreenBase
    {
        static ArmoryScreen instance;

        ArmoryInterior current;
        Text summaryText, queueText;
        readonly List<(UnitDefinition unit, Text info, Button train, Button upgrade)> unitRows =
            new List<(UnitDefinition, Text, Button, Button)>();
        readonly List<(EnemyBaseDefinition target, Text info, Button attack)> baseRows =
            new List<(EnemyBaseDefinition, Text, Button)>();

        public static bool IsOpen => instance != null && instance.Visible;

        public static void Show(ArmoryInterior armory)
        {
            if (instance == null)
            {
                instance = new GameObject("PantallaArmeria").AddComponent<ArmoryScreen>();
                instance.Build("Armería");
            }
            if (instance.current != null) instance.current.Changed -= instance.Refresh;
            instance.current = armory;
            armory.Changed += instance.Refresh;
            instance.ShowRoot();
        }

        /// <summary>Oculta la pantalla sin volver a la ciudad (al empezar una batalla).</summary>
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
            summaryText = Paragraph("", 64, 20);

            Title("Entrenar tropas");
            queueText = Paragraph("", 30, 18);
            foreach (var u in ArmyCatalog.Units)
            {
                var unit = u;
                var (info, train, upgrade) = Row("Tropa_" + u.Id, 92, () => current?.TryTrain(unit), () => current?.TryUpgradeUnit(unit));
                unitRows.Add((unit, info, train, upgrade));
            }

            Title("Atacar bases enemigas (va todo tu ejército)");
            foreach (var b in ArmyCatalog.EnemyBases)
            {
                var target = b;
                var (info, attack, _) = Row("Base_" + b.Id, 84, () => current?.StartAttack(target));
                baseRows.Add((target, info, attack));
            }

            Paragraph("Las tropas que caen en un ataque se pierden. Las que sobreviven vuelven.\n" +
                      "Tu ejército también defiende el banco central cuando llegan bandidos (ahí no perdés tropas).\n" +
                      "Atacar a otros jugadores llega con el modo online.", 80, 16);
        }

        protected override void Refresh()
        {
            if (current == null) return;
            var b = current.Building;
            var wallet = GameManager.Instance.Wallet;
            titleText.text = b != null ? $"{b.Definition.DisplayName} - Nivel {b.Level} (por dentro)" : "Armería";
            summaryText.text = $"Tus monedas: <b>{UIUtil.Money(wallet.Coins)}</b>\n" + current.Summary;

            if (current.Queue.Count == 0) queueText.text = "Nadie entrenando ahora.";
            else
            {
                var first = ArmyCatalog.GetUnit(current.Queue[0]);
                queueText.text = $"Entrenando: {first.DisplayName} (falta {UIUtil.Duration(current.HeadRemaining)})" +
                                 (current.Queue.Count > 1 ? $" y {current.Queue.Count - 1} más en la cola" : "");
            }

            foreach (var (unit, info, train, upgrade) in unitRows)
            {
                int lvl = current.UnitLevel(unit);
                float f = ArmyCatalog.LevelFactor(lvl);
                info.text = $"<b>{unit.DisplayName}</b>  tenés {current.Count(unit)}   nivel {lvl}/{ArmyCatalog.MaxUnitLevel}\n" +
                            $"{unit.Description}\n" +
                            $"Vida {unit.Hp * f:0}  Daño {unit.Damage * f:0}  Alcance {unit.Range:0.#}m  Lugar {unit.Space}  Tarda {UIUtil.Duration(current.TrainSeconds(unit))}";

                bool canTrain = current.CanTrain(unit, out var why);
                SetButton(train, canTrain ? $"Entrenar\n{UIUtil.Money(unit.Cost)}" : why,
                    canTrain && wallet.CanAfford(CurrencyType.Coins, unit.Cost), UIFactory.GreenColor);
                if (canTrain) train.interactable = true; // Se puede tocar para ver "no te alcanza"

                bool canUp = current.CanUpgradeUnit(unit, out var whyUp);
                long cost = canUp ? ArmyCatalog.UnitUpgradeCost(unit, lvl) : 0;
                SetButton(upgrade, canUp ? $"Mejorar\n{UIUtil.Money(cost)}" : whyUp,
                    canUp && wallet.CanAfford(CurrencyType.Coins, cost), UIFactory.ButtonColor);
                if (canUp) upgrade.interactable = true;
            }

            int myPower = current.Power;
            foreach (var (target, info, attack) in baseRows)
            {
                int enemy = ArmyCatalog.Power(target.Defenders);
                string compare = myPower >= enemy * 1.3f ? "<color=#7CFC7C>fácil</color>"
                               : myPower >= enemy * 0.8f ? "<color=#FFC857>parejo</color>"
                               : "<color=#FF7060>difícil</color>";
                info.text = $"<b>{target.DisplayName}</b>{(current.IsBeaten(target) ? "  (ya ganaste)" : "")}\n{target.Description}\n" +
                            $"Poder enemigo {enemy} (vos {myPower}: {compare})   Banco {target.BankHp:0} de vida";
                bool can = current.CanAttack(target, out var why);
                SetButton(attack, can ? $"Atacar\nPremio {UIUtil.Money(current.RewardFor(target))}" : why, can, UIFactory.RedColor);
            }
        }
    }
}
