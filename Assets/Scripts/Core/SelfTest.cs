using System.Collections;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Prueba automática del garage y las carreras (y del ejército, Etapa 4). GitHub abre la versión web con
    /// "?prueba=carrera" y este código juega solo: arma un garage, compra y mejora un auto,
    /// abre cada circuito y corre una carrera con piloto automático. No guarda nada.
    /// Si algo falla, escribe un error y la prueba de GitHub falla.
    /// </summary>
    public static class SelfTest
    {
        /// <summary>
        /// "?prueba=ciudad": arma una ciudad de muestra con todos los edificios (sin cobrar ni guardar)
        /// para sacar fotos de cómo se ve. GitHub las sube a la rama "capturas".
        /// </summary>
        public static IEnumerator BuildDemoCity(GameManager gm)
        {
            yield return new WaitForSeconds(0.5f);
            Debug.Log("[Juego] Prueba: armando ciudad de muestra");
            var plan = new (string id, int x, int y)[]
            {
                ("casa", 4, 4), ("casa", 5, 4), ("casa", 6, 4), ("casa", 7, 4), ("kiosco", 8, 4),
                ("supermercado", 9, 4), ("restaurante", 11, 4), ("casa", 13, 4), ("casa", 14, 4),
                ("departamentos", 4, 7), ("departamentos", 5, 7), ("banco_central", 6, 7), ("garage", 8, 7),
                ("taller", 10, 7), ("fabrica", 11, 7), ("departamentos", 13, 7), ("departamentos", 14, 7),
                ("armeria", 4, 10), ("casa", 6, 10), ("casa", 7, 10), ("departamentos", 8, 10), ("departamentos", 9, 10),
                ("kiosco", 10, 10), ("casa", 11, 10), ("casa", 12, 10), ("casa", 13, 10), ("casa", 14, 10),
                ("casa", 6, 11), ("taller", 7, 11),
            };
            int i = 0;
            foreach (var p in plan)
            {
                var def = BuildingCatalog.Get(p.id);
                if (def == null) { Debug.LogError("[Prueba] Falta el edificio " + p.id); continue; }
                if (!gm.City.Grid.IsAreaFree(p.x, p.y, def.Size)) continue;
                var b = gm.City.Spawn(def, p.x, p.y, 1 + (i++ % 3), 0);
                // Algunas con pintura y adorno, para ver las skins
                if (i % 5 == 0) { b.SkinId = "pint_menta"; b.RefreshLook(); }
                if (i % 7 == 0) { b.DecorId = "deco_bandera"; b.RefreshLook(); }
            }
            gm.City.Tick(10000); // que aparezcan las monedas para cobrar
            yield return new WaitForSeconds(2f);
            Debug.Log("[Juego] Ciudad de muestra lista");
            yield return new WaitForSeconds(1.5f);

            var cam = Camera.main != null ? Camera.main.GetComponent<CityCamera>() : null;
            if (cam != null) cam.Zoom(14f);
            yield return new WaitForSeconds(1.5f);
            Debug.Log("[Juego] Ciudad de muestra de cerca");
            yield return new WaitForSeconds(1.5f);
            if (cam != null) cam.Zoom(-40f);
            yield return new WaitForSeconds(1.5f);
            Debug.Log("[Juego] Ciudad de muestra de lejos");
            yield return new WaitForSeconds(1.5f);
            Debug.Log("[Juego] Prueba de ciudad OK");
        }

        public static IEnumerator RunRaceTest(GameManager gm)
        {
            yield return new WaitForSeconds(1f);
            Debug.Log("[Juego] Prueba: armando garage");

            var def = BuildingCatalog.Get("garage");
            Building b = null;
            for (int y = 0; y < GameManager.GridHeight && b == null; y++)
                for (int x = 0; x < GameManager.GridWidth && b == null; x++)
                    if (gm.City.Grid.IsAreaFree(x, y, def.Size)) b = gm.City.Spawn(def, x, y, 1, 0);
            var garage = b != null ? b.GetComponent<GarageInterior>() : null;
            if (garage == null) { Debug.LogError("[Prueba] No se pudo armar el garage"); yield break; }

            garage.Open(b);
            yield return new WaitForSeconds(0.5f);
            if (!GarageScreen.IsOpen) Debug.LogError("[Prueba] No se abrió la pantalla del garage");

            gm.Wallet.Add(CurrencyType.Coins, 100000);
            var sedan = GarageCatalog.GetCar("sedan");
            if (!garage.TryBuyCar(sedan)) Debug.LogError("[Prueba] No se pudo comprar el sedán");
            if (!garage.TryUpgradePart(sedan, GarageCatalog.Parts[0])) Debug.LogError("[Prueba] No se pudo mejorar el motor");
            yield return new WaitForSeconds(0.5f);

            // Cada circuito se tiene que poder armar
            foreach (var c in GarageCatalog.Circuits)
            {
                RaceManager.StartRace(garage, c, RaceMode.Bots, autopilot: true);
                yield return null;
                if (!RaceManager.IsRacing) { Debug.LogError("[Prueba] No arrancó la carrera en " + c.DisplayName); yield break; }
                yield return new WaitForSeconds(0.3f);
                RaceManager.Current.End(false);
                yield return null;
            }

            // Una carrera de verdad con piloto automático
            RaceManager.StartRace(garage, GarageCatalog.Circuits[0], RaceMode.Bots, autopilot: true);
            var rm = RaceManager.Current;
            float startProgress = rm.DebugPlayerProgress;
            float limit = Time.realtimeSinceStartup + 120f;
            while (rm != null && rm.DebugRaceTime < 8f && Time.realtimeSinceStartup < limit) yield return null;
            if (rm == null) { Debug.LogError("[Prueba] La carrera se cerró sola"); yield break; }
            Debug.Log($"[Juego] Prueba: corriendo (tiempo {rm.DebugRaceTime:0.0}s, avance {rm.DebugPlayerProgress - startProgress})");
            yield return new WaitForSeconds(2f); // para la captura
            if (rm.DebugPlayerProgress - startProgress < 3) Debug.LogError("[Prueba] El auto no avanzó en la pista");

            rm.DebugFinish();
            yield return new WaitForSeconds(1f);
            rm.End(true);
            yield return new WaitForSeconds(0.5f);
            if (!GarageScreen.IsOpen) Debug.LogError("[Prueba] No se volvió al garage después de la carrera");

            // Contrarreloj
            RaceManager.StartRace(garage, GarageCatalog.Circuits[2], RaceMode.TimeTrial, autopilot: true);
            rm = RaceManager.Current;
            limit = Time.realtimeSinceStartup + 60f;
            while (rm != null && rm.DebugRaceTime < 2f && Time.realtimeSinceStartup < limit) yield return null;
            rm.DebugFinish();
            yield return null;
            rm.End(true);
            yield return null;

            yield return RunArmyTest(gm);
            yield return RunCosmeticsTest(gm);
            yield return RunWorldTest(gm);

            Debug.Log("[Juego] Prueba de carrera OK");
        }

        static Building SpawnSomewhere(GameManager gm, string id)
        {
            var def = BuildingCatalog.Get(id);
            for (int y = 0; y < GameManager.GridHeight; y++)
                for (int x = 0; x < GameManager.GridWidth; x++)
                    if (gm.City.Grid.IsAreaFree(x, y, def.Size)) return gm.City.Spawn(def, x, y, 1, 0);
            return null;
        }

        /// <summary>
        /// Prueba de la Etapa 4: arma banco y armería, entrena tropas, mira una batalla de ataque,
        /// resuelve un ataque de bandidos y abre el simulacro de defensa.
        /// </summary>
        public static IEnumerator RunArmyTest(GameManager gm)
        {
            Debug.Log("[Juego] Prueba: armando banco y armería");
            GarageScreen.Hide();
            var bankB = SpawnSomewhere(gm, "banco_central");
            var armB = SpawnSomewhere(gm, "armeria");
            var bank = bankB != null ? bankB.GetComponent<CentralBankInterior>() : null;
            var armory = armB != null ? armB.GetComponent<ArmoryInterior>() : null;
            if (bank == null || armory == null) { Debug.LogError("[Prueba] No se pudo armar el banco o la armería"); yield break; }
            if (ArmoryInterior.Find() != armory) Debug.LogError("[Prueba] No se encuentra la armería");

            armory.Open(armB);
            yield return new WaitForSeconds(0.5f);
            if (!ArmoryScreen.IsOpen) Debug.LogError("[Prueba] No se abrió la pantalla de la armería");

            gm.Wallet.Add(CurrencyType.Coins, 100000);
            var soldier = ArmyCatalog.GetUnit("soldado");
            var shooter = ArmyCatalog.GetUnit("tirador");
            var tank = ArmyCatalog.GetUnit("blindado");
            for (int i = 0; i < 5; i++) armory.TryTrain(soldier);
            for (int i = 0; i < 3; i++) armory.TryTrain(shooter);
            armory.TryTrain(tank);
            if (armory.Queue.Count != 9) Debug.LogError("[Prueba] No se pusieron las tropas a entrenar: " + armory.Queue.Count);
            armory.DebugFinishTraining();
            if (armory.UsedSpace != 12) Debug.LogError("[Prueba] El ejército no tiene las tropas esperadas: " + armory.UsedSpace);
            if (!armory.TryUpgradeUnit(soldier)) Debug.LogError("[Prueba] No se pudo mejorar el soldado");
            yield return new WaitForSeconds(0.3f);

            // Batalla sin mirar (como los ataques de bandidos)
            var first = ArmyCatalog.EnemyBases[0];
            var quick = new BattleSim(armory.Army(), first.Defenders, first.BankHp, first.TurretDamage, 7);
            quick.RunToEnd();
            Debug.Log($"[Juego] Prueba: batalla rápida {(quick.AttackersWon ? "ganada" : "perdida")} en {quick.Time:0.0}s");

            // Batalla mirada en 3D
            armory.StartAttack(first, 4f);
            yield return null;
            var view = BattleView.Current;
            if (view == null) { Debug.LogError("[Prueba] No arrancó la batalla"); yield break; }
            float limit = Time.realtimeSinceStartup + 60f;
            while (view != null && !view.Sim.Finished && view.Sim.Time < 12f && Time.realtimeSinceStartup < limit) yield return null;
            if (view == null) { Debug.LogError("[Prueba] La batalla se cerró sola"); yield break; }
            Debug.Log($"[Juego] Prueba: batalla en curso (tiempo {view.Sim.Time:0.0}s, tus tropas {view.Sim.AliveCount(BattleSim.Attackers)})");
            if (view.Sim.Time < 1f) Debug.LogError("[Prueba] La batalla no avanzó");
            if (!view.Sim.Finished) view.Sim.Retreat();
            yield return null;
            yield return null;
            if (!view.ResultShown) Debug.LogError("[Prueba] No se mostró el resultado de la batalla");
            view.DebugClose();
            yield return new WaitForSeconds(0.3f);
            if (!ArmoryScreen.IsOpen) Debug.LogError("[Prueba] No se volvió a la armería después de la batalla");
            ArmoryScreen.Hide();

            // Banco: ataque de bandidos resuelto solo y simulacro en 3D
            bank.Open(bankB);
            yield return new WaitForSeconds(0.3f);
            if (!CentralBankScreen.IsOpen) Debug.LogError("[Prueba] No se abrió la pantalla del banco");
            bank.ResolveRaid();
            if (bank.RaidsDefended + bank.RaidsLost != 1) Debug.LogError("[Prueba] No se resolvió el ataque de bandidos");
            bank.WatchDrill(4f);
            yield return new WaitForSeconds(1.5f);
            if (BattleView.Current == null) { Debug.LogError("[Prueba] No arrancó el simulacro"); yield break; }
            BattleView.Current.DebugClose();
            yield return new WaitForSeconds(0.3f);
            if (!CentralBankScreen.IsOpen) Debug.LogError("[Prueba] No se volvió al banco después del simulacro");
            CentralBankScreen.Hide();

            Debug.Log("[Juego] Prueba: ejército OK");
        }

        /// <summary>
        /// Prueba de la Etapa 5: cumple las misiones, cobra los cofres, compra gemas (de prueba) y cofres,
        /// abre todos los cofres, y pone pinturas y adornos en un edificio y en los autos.
        /// </summary>
        public static IEnumerator RunCosmeticsTest(GameManager gm)
        {
            Debug.Log("[Juego] Prueba: misiones y cofres");
            var cm = gm.Cosmetics;
            if (cm == null) { Debug.LogError("[Prueba] No existe el sistema de misiones y cofres"); yield break; }

            foreach (var c in CosmeticsCatalog.Chests)
            {
                float sum = 0;
                foreach (var o in c.Odds) sum += o;
                if (Mathf.Abs(sum - 100f) > 0.01f) Debug.LogError($"[Prueba] Las chances del {c.DisplayName} no suman 100%: {sum}");
            }

            if (cm.Missions.Count != CosmeticsCatalog.MissionsAtOnce) Debug.LogError("[Prueba] No hay misiones: " + cm.Missions.Count);
            CosmeticsScreen.Show(cm);
            yield return new WaitForSeconds(0.5f);
            if (!CosmeticsScreen.IsOpen) Debug.LogError("[Prueba] No se abrió la pantalla de misiones y cofres");

            // Cumplir todas las misiones avisando lo que cuentan
            foreach (var m in cm.Missions)
            {
                var def = CosmeticsCatalog.GetMission(m.missionId);
                GameEvents.RaiseMission(def.Key, def.Target);
            }
            int claimed = 0;
            foreach (var m in cm.Missions) if (cm.Claim(m)) claimed++;
            if (claimed != CosmeticsCatalog.MissionsAtOnce) Debug.LogError("[Prueba] No se pudieron cobrar las misiones: " + claimed);
            if (!cm.ClaimAllBonus()) Debug.LogError("[Prueba] No se pudo cobrar el premio por completar todas");

            // Comprar gemas (prueba, gratis) y un cofre con gemas
            long gems = gm.Wallet.Gems;
            cm.BuyGemPackTest(CosmeticsCatalog.GemPacks[0]);
            if (gm.Wallet.Gems != gems + CosmeticsCatalog.GemPacks[0].Gems) Debug.LogError("[Prueba] No se sumaron las gemas");
            if (!cm.BuyChest(CosmeticsCatalog.Chests[0])) Debug.LogError("[Prueba] No se pudo comprar un cofre");
            yield return new WaitForSeconds(0.3f);

            // Abrir todos los cofres
            int opened = 0;
            foreach (var c in CosmeticsCatalog.Chests)
                while (cm.ChestCount(c) > 0 && opened < 50)
                {
                    if (cm.OpenChest(c) == null) { Debug.LogError("[Prueba] No se pudo abrir " + c.DisplayName); break; }
                    opened++;
                }
            if (opened < 2) Debug.LogError("[Prueba] Se abrieron muy pocos cofres: " + opened);
            if (cm.OwnedSkins.Count == 0) Debug.LogError("[Prueba] Los cofres no dieron skins");
            Debug.Log($"[Juego] Prueba: {opened} cofres abiertos, {cm.OwnedSkins.Count} skins");
            yield return new WaitForSeconds(0.5f);
            CosmeticsScreen.Hide();

            // Pinturas y adornos en un edificio (todos los adornos, para ver que se arman bien)
            var house = SpawnSomewhere(gm, BuildingCatalog.All[0].Id);
            if (house == null) { Debug.LogError("[Prueba] No hay lugar para la casa de prueba"); yield break; }
            foreach (var s in CosmeticsCatalog.Skins)
            {
                cm.DebugGiveSkin(s.Id);
                if (s.Kind == SkinKind.CarPaint) continue;
                if (!cm.ApplyToBuilding(house, s.Kind, s.Id)) Debug.LogError("[Prueba] No se pudo poner " + s.DisplayName);
                yield return null;
            }
            if (house.SkinId != "pint_neon" || house.DecorId != "deco_estatua") Debug.LogError("[Prueba] El edificio no quedó con la skin puesta");
            if (house.transform.Find("Cuerpo/Adorno") == null) Debug.LogError("[Prueba] No se ve el adorno");
            var save = house.ToSave();
            if (save.skinId != "pint_neon" || save.decorId != "deco_estatua") Debug.LogError("[Prueba] La skin no se guarda");

            SkinScreen.Show(house, cm);
            yield return new WaitForSeconds(0.3f);
            if (!SkinScreen.IsOpen) Debug.LogError("[Prueba] No se abrió la pantalla de estilo");
            SkinScreen.Hide();

            if (!cm.SetCarSkin("auto_dorado")) Debug.LogError("[Prueba] No se pudo pintar el auto");
            if (cm.CarColor(Color.black) != CosmeticsCatalog.GetSkin("auto_dorado").Color) Debug.LogError("[Prueba] El auto no tiene la pintura");

            Debug.Log("[Juego] Prueba: misiones y cofres OK");
        }

        /// <summary>
        /// Prueba de la Etapa 6: sin micro no se puede viajar; construye micro y avión en el garage,
        /// viaja a otra provincia (ciudad vacía, colores nuevos), construye ahí, viaja a otro país
        /// y vuelve a casa con todo como estaba (incluido el garage con sus autos).
        /// </summary>
        public static IEnumerator RunWorldTest(GameManager gm)
        {
            Debug.Log("[Juego] Prueba: provincias y países");
            var world = gm.World;
            if (world == null) { Debug.LogError("[Prueba] No existe el sistema de mundos"); yield break; }
            if (world.Current.Id != WorldCatalog.HomeRegionId) Debug.LogError("[Prueba] No se empieza en la provincia de origen");

            var home = world.Current;
            var province = WorldCatalog.GetRegion("costa");
            var country = WorldCatalog.GetRegion("nevalia");
            int homeCount = gm.City.Buildings.Count;
            if (homeCount == 0) { Debug.LogError("[Prueba] No hay edificios en la ciudad de origen"); yield break; }
            if (world.CanTravel(province, out _)) Debug.LogError("[Prueba] Se pudo viajar sin micro");
            if (world.VehicleNeededFor(province).Id != WorldCatalog.BusId) Debug.LogError("[Prueba] A otra provincia no se va en micro");
            if (world.VehicleNeededFor(country).Id != WorldCatalog.PlaneId) Debug.LogError("[Prueba] A otro país no se va en avión");

            WorldScreen.Show(world);
            yield return new WaitForSeconds(0.5f);
            if (!WorldScreen.IsOpen) Debug.LogError("[Prueba] No se abrió el mapa");

            gm.Wallet.Add(CurrencyType.Coins, 100000);
            GarageInterior homeGarage = null;
            foreach (var b in gm.City.Buildings) if (homeGarage == null) homeGarage = b.GetComponent<GarageInterior>();
            if (homeGarage == null) { Debug.LogError("[Prueba] No hay garage para construir el micro"); yield break; }
            foreach (var v in WorldCatalog.Vehicles)
                if (!world.TryBuildVehicle(v, homeGarage)) Debug.LogError("[Prueba] No se pudo construir " + v.DisplayName);
            if (world.Has(WorldCatalog.BusId)) Debug.LogError("[Prueba] El micro quedó listo sin esperar");
            world.DebugFinishVehicles();
            if (!world.Has(WorldCatalog.BusId) || !world.Has(WorldCatalog.PlaneId)) Debug.LogError("[Prueba] El micro o el avión no quedaron listos");
            yield return new WaitForSeconds(0.3f);

            // A otra provincia en micro: ciudad nueva y vacía
            if (!world.TryTravel(province)) { Debug.LogError("[Prueba] No se pudo viajar a " + province.DisplayName); yield break; }
            yield return null;
            if (world.Current != province) Debug.LogError("[Prueba] No se cambió de provincia");
            if (gm.City.Buildings.Count != 0) Debug.LogError("[Prueba] La provincia nueva no está vacía: " + gm.City.Buildings.Count);
            var shop = SpawnSomewhere(gm, "kiosco");
            if (shop == null) { Debug.LogError("[Prueba] No se pudo construir en la provincia nueva"); yield break; }
            if (shop.RegionMultiplier <= 1f) Debug.LogError("[Prueba] El kiosco no tiene el bonus de la costa");
            Debug.Log($"[Juego] Prueba: en {province.DisplayName}, kiosco con bonus x{shop.RegionMultiplier:0.00}");
            yield return new WaitForSeconds(1.5f); // para la captura

            // A otro país en avión
            if (!world.TryTravel(country)) { Debug.LogError("[Prueba] No se pudo viajar a " + country.DisplayName); yield break; }
            yield return null;
            if (gm.City.Buildings.Count != 0) Debug.LogError("[Prueba] El país nuevo no está vacío");
            if (world.BuildingCount(province) != 1) Debug.LogError("[Prueba] No se guardó la ciudad de la costa");

            // Lo que se guarda
            var save = gm.CreateSaveData();
            if (save.worldRegionId != country.Id) Debug.LogError("[Prueba] No se guarda dónde estás");
            if (save.world.cities.Count != 2) Debug.LogError("[Prueba] No se guardan las otras ciudades: " + save.world.cities.Count);
            var json = JsonUtility.ToJson(save);
            var back = JsonUtility.FromJson<SaveData>(json);
            if (back.world.cities.Count != 2 || back.world.vehicles.Count != 2) Debug.LogError("[Prueba] Las ciudades o los vehículos no sobreviven al guardado");

            // Volver a casa (otro país -> se vuelve en avión) con todo como estaba
            if (!world.TryTravel(home)) { Debug.LogError("[Prueba] No se pudo volver a casa"); yield break; }
            yield return null;
            if (gm.City.Buildings.Count != homeCount) Debug.LogError($"[Prueba] Al volver hay {gm.City.Buildings.Count} edificios en vez de {homeCount}");
            GarageInterior garage = null;
            foreach (var b in gm.City.Buildings) if (garage == null) garage = b.GetComponent<GarageInterior>();
            if (garage == null || !garage.Owns(GarageCatalog.GetCar("sedan"))) Debug.LogError("[Prueba] El garage volvió sin sus autos");
            if (ArmoryInterior.Find() == null) Debug.LogError("[Prueba] La armería no volvió");
            if (world.State.trips != 3) Debug.LogError("[Prueba] No se contaron los viajes: " + world.State.trips);
            WorldScreen.Hide();

            Debug.Log("[Juego] Prueba: provincias y países OK");
        }
    }
}