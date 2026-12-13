using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Etapa 6: pantalla "Mapa" (boceto hecho con la interfaz). Muestra dónde estás, el micro y el avión,
    /// y las provincias y países para viajar. Más adelante se reemplaza por un mapa dibujado.
    /// </summary>
    public class WorldScreen : InteriorScreenBase
    {
        static WorldScreen instance;

        WorldManager world;
        Text headerText;
        readonly List<(TravelVehicleDefinition v, Text info, Button btn)> vehicleRows = new List<(TravelVehicleDefinition, Text, Button)>();
        readonly List<(RegionDefinition r, Text info, Button btn)> regionRows = new List<(RegionDefinition, Text, Button)>();

        public static bool IsOpen => instance != null && instance.Visible;

        public static void Show(WorldManager world)
        {
            if (world == null) return;
            if (instance == null)
            {
                instance = new GameObject("PantallaMapa").AddComponent<WorldScreen>();
                instance.Build("Mapa");
            }
            if (instance.world != null) instance.world.Changed -= instance.Refresh;
            instance.world = world;
            world.Changed += instance.Refresh;
            instance.ShowRoot();
        }

        public static void Hide()
        {
            if (instance == null) return;
            if (instance.world != null) instance.world.Changed -= instance.Refresh;
            instance.HideRoot();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        protected override bool HasTarget => world != null;

        protected override void OnClose()
        {
            if (world != null) world.Changed -= Refresh;
            world = null;
        }

        protected override void BuildContent()
        {
            headerText = Paragraph("", 90, 19);

            Title("Vehículos para viajar (se construyen en el garage)");
            foreach (var v in WorldCatalog.Vehicles)
            {
                var vehicle = v;
                var r = Row("Vehiculo_" + v.Id, 74, () => world?.TryBuildVehicle(vehicle));
                vehicleRows.Add((v, r.info, r.a));
            }

            Title($"Provincias de {WorldCatalog.Home.CountryName} (en micro)");
            foreach (var reg in WorldCatalog.Regions)
                if (reg.CountryId == WorldCatalog.HomeCountryId) AddRegionRow(reg);

            Title("Otros países (en avión)");
            foreach (var reg in WorldCatalog.Regions)
                if (reg.CountryId != WorldCatalog.HomeCountryId) AddRegionRow(reg);

            Paragraph("Cada provincia y cada país tiene su propia ciudad. Las monedas, las gemas y tu nivel son los mismos en todos lados.\n" +
                      "Las ciudades donde no estás siguen juntando monedas (hasta 8 horas) y te las pagan cuando volvés.\n" +
                      "El micro y el avión son tuyos para siempre: sirven para ir y volver todas las veces que quieras.", 90, 16);
        }

        void AddRegionRow(RegionDefinition reg)
        {
            var region = reg;
            var r = Row("Lugar_" + reg.Id, 96, () => OnTravel(region));
            regionRows.Add((reg, r.info, r.a));
        }

        void OnTravel(RegionDefinition region)
        {
            if (world == null || !world.TryTravel(region)) return;
            // Al llegar se cierra el mapa para ver la ciudad nueva
            Hide();
            world = null;
        }

        protected override void Refresh()
        {
            if (world == null) return;
            var gm = GameManager.Instance;
            var here = world.Current;
            titleText.text = "Mapa - viajar";
            headerText.text =
                $"Estás en <b>{here.DisplayName}</b> ({here.CountryName}). {here.Description}\n" +
                $"<color=#7CE38B>Bonus de acá: {WorldCatalog.BonusText(here)}</color>\n" +
                $"Tus monedas: <b>{UIUtil.Money(gm.Wallet.Coins)}</b>   Viajes hechos: {world.State.trips}";

            foreach (var (v, info, btn) in vehicleRows)
            {
                var status = world.StatusOf(v);
                string state = status == VehicleStatus.Ready ? "<color=#7CE38B>¡Listo! Ya lo podés usar</color>"
                    : status == VehicleStatus.Building ? $"<color=#FFC857>Construyéndose: faltan {UIUtil.Duration(world.SecondsLeft(v))}</color>"
                    : $"Tarda {UIUtil.Duration(v.BuildSeconds)} en construirse";
                info.text = $"<b>{v.DisplayName}</b>: {v.Description}\n{state}";
                if (status != VehicleStatus.None)
                    SetButton(btn, status == VehicleStatus.Ready ? "Lo tenés" : "En el garage...", false, UIFactory.GreenColor);
                else if (!world.CanBuildVehicle(v, out var why))
                    SetButton(btn, why, false, UIFactory.GreenColor);
                else
                    SetButton(btn, $"Construir\n{UIUtil.Money(v.Price)}", true,
                        gm.Wallet.CanAfford(CurrencyType.Coins, v.Price) ? UIFactory.GreenColor : UIFactory.DisabledColor);
            }

            foreach (var (r, info, btn) in regionRows)
            {
                bool isHere = r == here;
                int count = world.BuildingCount(r);
                string city = isHere ? "<color=#7CE38B>ESTÁS ACÁ</color>"
                    : world.HasCity(r) ? $"Tu ciudad de acá: {count} edificios" : "Todavía no construiste nada acá";
                info.text = $"<b>{r.DisplayName}</b> - {r.Description}\n" +
                            $"{WorldCatalog.BonusText(r)}\n{city}";
                if (world.CanTravel(r, out var reason))
                    SetButton(btn, $"Viajar en\n{world.VehicleNeededFor(r).DisplayName.ToLower()}", true, UIFactory.ButtonColor);
                else
                    SetButton(btn, reason, false, UIFactory.ButtonColor);
            }
        }
    }
}
