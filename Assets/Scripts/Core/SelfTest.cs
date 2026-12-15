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
        public static IEnumerator RunRaceTest(GameManager gm)
        {
            yield return new WaitForSeconds(1f);
            yield return RunValdoriaTest(gm);

            Debug.Log("[Juego] Prueba: armando garage");
            var b = SpawnSomewhere(gm, "garage");
            var garage = b != null ? b.GetComponent<GarageInterior>() : null;
            if (garage == null) { Debug.LogError("[Prueba] No se pudo armar el garage"); yield break; }

            garage.Open(b);
            yield return new WaitForSeconds(0.5f);
            if (!GarageView3D.IsOpen) Debug.LogError("[Prueba] No se abrió el garage en 3D");
            // Tocar cada cosa del taller tiene que llevar la cámara ahí y abrir su panel
            foreach (var st in new[] { GarageStation.Car, GarageStation.Tools, GarageStation.Workbench, GarageStation.Races, GarageStation.Vehicles })
            {
                if (!GarageView3D.DebugTap(st)) Debug.LogError("[Prueba] No se pudo tocar en el garage: " + st);
                yield return null;
            }
            GarageView3D.GoTo(GarageStation.Overview);
            yield return null;

            gm.Wallet.Add(CurrencyType.Coins, 100000);
            var sedan = GarageCatalog.GetCar("sedan");
            if (!garage.TryBuyCar(sedan)) Debug.LogError("[Prueba] No se pudo comprar el sedán");
            if (!garage.TryUpgradePart(sedan, GarageCatalog.Parts[0])) Debug.LogError("[Prueba] No se pudo mejorar el motor");
            // Taller: pintura, herramienta y una pieza de la mesa de trabajo
            garage.SetPaint(sedan, GarageCatalog.Paints[2]);
            if (garage.CarColor(sedan) != GarageCatalog.Paints[2].Color) Debug.LogError("[Prueba] No se pintó el auto");
            float before = garage.StatsOf(sedan).Accel;
            if (!garage.TryEquipTool(GarageCatalog.GetTool("analizador"))) Debug.LogError("[Prueba] No se pudo comprar la herramienta");
            if (!garage.TryCraft(GarageCatalog.GetRecipe("inyeccion"))) Debug.LogError("[Prueba] No se pudo fabricar en la mesa de trabajo");
            if (garage.StatsOf(sedan).Accel <= before) Debug.LogError("[Prueba] La pieza fabricada no mejoró el auto");
            GarageView3D.GoTo(GarageStation.Car);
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
            if (!GarageView3D.IsOpen) Debug.LogError("[Prueba] No se volvió al garage después de la carrera");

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

        /// <summary>
        /// Capturas del garage en el celular: "?prueba=garage-celular" abre la pantalla del garage,
        /// y "?prueba=carrera-celular" arranca una carrera con piloto automático. No guarda nada.
        /// </summary>
        public static IEnumerator RunGaragePhoneShots(GameManager gm, bool race, GarageStation station = GarageStation.Overview)
        {
            yield return new WaitForSeconds(1f);
            var b = SpawnSomewhere(gm, "garage");
            var garage = b != null ? b.GetComponent<GarageInterior>() : null;
            if (garage == null) { Debug.LogError("[Prueba] No se pudo armar el garage"); yield break; }
            gm.Wallet.Add(CurrencyType.Coins, 20000);
            garage.Open(b);
            yield return new WaitForSeconds(1.5f);
            if (!race)
            {
                if (station != GarageStation.Overview)
                {
                    GarageView3D.GoTo(station);
                    yield return new WaitForSeconds(2f); // que la cámara llegue
                }
                Debug.Log("[Juego] Garage celular: foto");
                yield return new WaitForSecondsRealtime(25f); // la captura tarda en el navegador de prueba
                Debug.Log("[Juego] Garage celular listo");
                yield break;
            }
            RaceManager.StartRace(garage, GarageCatalog.Circuits[0], RaceMode.Bots, autopilot: true);
            var rm = RaceManager.Current;
            float limit = Time.realtimeSinceStartup + 120f;
            while (rm != null && rm.DebugRaceTime < 3f && Time.realtimeSinceStartup < limit) yield return null;
            Debug.Log("[Juego] Carrera celular: foto");
            yield return new WaitForSecondsRealtime(25f); // la captura tarda en el navegador de prueba
            if (rm != null) rm.End(false);
            Debug.Log("[Juego] Carrera celular lista");
        }

        static Building SpawnSomewhere(GameManager gm, string id)
        {
            var def = BuildingCatalog.Get(id);
            var start = def.Category == BuildingCategory.CentralBank ? CityMap.BankZone.position : new Vector2Int(CityMap.Center - 4, CityMap.Center - 4);
            if (!gm.City.FindFreeSpot(def, start.x, start.y, out var spot)) return null;
            var b = gm.City.Spawn(def, spot.x, spot.y, 1, 0);
            gm.City.RecomputeHappiness();
            return b;
        }

        /// <summary>
        /// Prueba de Valdoria: que estén todos los dibujos (cada edificio en los niveles 1, 4, 7 y 10 y cada modelo,
        /// y cada modelo de decoración), las zonas del mapa, el Banco Central en su zona aparte, las calles con semáforos
        /// solos en los cruces y que la decoración sume felicidad (más monedas).
        /// </summary>
        public static IEnumerator RunValdoriaTest(GameManager gm)
        {
            Debug.Log("[Juego] Prueba: Valdoria");
            int missing = 0, total = 0;
            foreach (var def in BuildingCatalog.All)
            {
                var models = def.HasModels ? def.Models : new[] { new ModelOption { Id = "" } };
                foreach (var m in models)
                {
                    if (def.IsDecoration) { total++; if (IsoView.Load(def.SpritePath(m.Id, 1)) == null) missing++; continue; }
                    foreach (int lvl in new[] { 1, 4, 7, 10 })
                    {
                        total++;
                        if (IsoView.Load(def.SpritePath(m.Id, lvl)) == null) { missing++; Debug.LogError("[Prueba] Falta el dibujo " + def.SpritePath(m.Id, lvl)); }
                    }
                }
            }
            if (missing > 0) Debug.LogError($"[Prueba] Faltan {missing} de {total} dibujos de Valdoria");
            else Debug.Log($"[Juego] Prueba: {total} dibujos de Valdoria cargados");
            if (BuildingCatalog.Get("kiosco") != null) Debug.LogError("[Prueba] El kiosco tendría que haberse eliminado");

            // Zonas del mapa
            var city = gm.City;
            var casa = BuildingCatalog.Get("casa");
            int c = CityMap.Center;
            if (!city.CanPlace(casa, c, c)) Debug.LogError("[Prueba] No se puede construir en el centro");
            if (city.CanPlace(casa, 2, 60)) Debug.LogError("[Prueba] Se pudo construir en el paisaje");
            if (gm.Progress.Level < 5 && city.CanPlace(casa, c - 25, c)) Debug.LogError("[Prueba] Se pudo construir en un anillo todavía cerrado");
            var bankDef = BuildingCatalog.Get("banco_central");
            if (city.CanPlace(bankDef, c, c)) Debug.LogError("[Prueba] El banco se pudo poner fuera de su zona");
            if (!city.CanPlace(bankDef, CityMap.BankZone.x, CityMap.BankZone.y)) Debug.LogError("[Prueba] El banco no entra en su zona");
            if (city.CanPlace(casa, CityMap.BankZone.x, CityMap.BankZone.y)) Debug.LogError("[Prueba] Se pudo construir una casa en la zona del banco");

            // Calles: una cruz con semáforo en el medio
            int y0 = c + 6;
            for (int x = c - 3; x <= c + 3; x++) city.SetStreet(x, y0, StreetKind.Road);
            for (int y = y0 - 3; y <= y0 + 3; y++) city.SetStreet(c, y, StreetKind.Road);
            yield return null;
            if (city.Grid.StreetAt(c, y0) != StreetKind.Road) Debug.LogError("[Prueba] No se pusieron las calles");
            if (city.Grid.TrafficLightCount < 1) Debug.LogError("[Prueba] No apareció el semáforo en el cruce");
            if (city.CanPlace(casa, c + 1, y0)) Debug.LogError("[Prueba] Se pudo construir encima de una calle");
            for (int x = c - 3; x <= c + 3; x++) city.SetStreet(x, y0 - 4, StreetKind.Fence);
            if (city.Grid.StreetAt(c - 3, y0 - 4) != StreetKind.Fence) Debug.LogError("[Prueba] No se pusieron los cercos");

            // Felicidad: una casa sola y después con una plaza al lado
            var house = city.Spawn(casa, c - 2, y0 + 1, 1, 0, "iglu");
            city.RecomputeHappiness();
            long before = house.IncomePerCycle * 1000;
            city.Spawn(BuildingCatalog.Get("plaza"), c - 2, y0 + 3, 1, 0, "n1"); // la casa ocupa 2 x 2
            city.RecomputeHappiness();
            if (house.HappinessPercent <= 0 || house.IncomePerCycle * 1000 <= before) Debug.LogError("[Prueba] La plaza no sumó felicidad a la casa");
            Debug.Log($"[Juego] Prueba: casa con felicidad +{house.HappinessPercent}%");

            // Los dibujos cambian en el nivel 4 y los accesorios aparecen en los niveles del medio
            house.LevelUp();
            yield return null;
            if (house.transform.Find("Cuerpo/Accesorios") != null) Debug.LogError("[Prueba] Al mejorar no tiene que aparecer nada fuera del terreno");
            house.LevelUp(); house.LevelUp();
            yield return null;
            var sr = house.transform.Find("Cuerpo/Dibujo")?.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null || !sr.sprite.name.Contains("n4")) Debug.LogError("[Prueba] La casa no cambió de dibujo en el nivel 4");

            // Mover: la casa se muda a otro lugar libre
            city.Grid.Free(house.GridX, house.GridY, casa.SizeX, casa.SizeZ);
            city.MoveTo(house, c - 6, y0 + 1);
            if (city.BuildingAt(c - 6, y0 + 1) != house || city.BuildingAt(c - 2, y0 + 1) == house) Debug.LogError("[Prueba] No se pudo mudar la casa");
            if (BuildingCatalog.Get("garage").SizeX != BuildingCatalog.Get("taller").SizeX || BuildingCatalog.Get("garage").SizeX < 4 || BuildingCatalog.Get("supermercado").SizeX < 3) Debug.LogError("[Prueba] Los comercios tienen que ser más grandes que las casas");

            var save = gm.CreateSaveData();
            if (save.roads.Count < 10 || save.fences.Count < 5) Debug.LogError("[Prueba] No se guardan las calles o los cercos");
            if (!save.buildings.Exists(x => x.model == "iglu")) Debug.LogError("[Prueba] No se guarda el modelo de la casa");

            // Partida vieja (mapa chico): se muda al centro y se saca el kiosco
            var old = new System.Collections.Generic.List<BuildingSave>
            {
                new BuildingSave { defId = "kiosco", x = 1, y = 1 },
                new BuildingSave { defId = "casa", x = 0, y = 0 },
            };
            long refund = CityManager.MigrateOldCity(old);
            if (refund != 120 || old.Count != 1 || CityMap.UnlockLevelAt(old[0].x, old[0].y) != 1) Debug.LogError("[Prueba] No se pasó bien la partida vieja");

            Debug.Log("[Juego] Prueba: Valdoria OK");
        }

        /// <summary>
        /// Ciudad de muestra con todos los dibujos de Valdoria (se abre con "?demo=valdoria" en la dirección web).
        /// No se guarda nada: sirve para ver cómo queda todo junto.
        /// </summary>
        public static IEnumerator RunValdoriaDemo(GameManager gm)
        {
            yield return null;
            var city = gm.City;
            gm.Progress.AddXp(200000); // nivel alto: todo el terreno y todos los modelos abiertos
            gm.Wallet.Add(CurrencyType.Coins, 50000);
            int c = CityMap.Center;

            // Calles en cuadrícula: manzanas de 6 x 6
            int[] lines = { c - 15, c - 8, c - 1, c + 6, c + 13 };
            foreach (int l in lines)
                for (int k = c - 15; k <= c + 13; k++)
                {
                    city.SetStreet(l, k, StreetKind.Road);
                    city.SetStreet(k, l, StreetKind.Road);
                }
            // Ruta que llega desde la entrada principal
            for (int y = CityMap.BuildMin; y <= c - 15; y++) city.SetStreet(CityMap.HighwayX + 1, y, StreetKind.Road);
            for (int x = c + 13; x <= CityMap.HighwayX + 1; x++) city.SetStreet(x, c - 15, StreetKind.Road);

            void Put(string id, int x, int y, int level, string model = null)
            {
                var def = BuildingCatalog.Get(id);
                if (def != null && city.Grid.IsAreaFree(x, y, def.SizeX, def.SizeZ)) city.Spawn(def, x, y, level, 0, model);
            }

            int[] lv = { 1, 4, 7, 10 };
            // Manzana 1: casas (3 modelos x 4 niveles)
            string[] houses = { "cabana", "iglu", "piedra" };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 4; j++)
                    Put("casa", c - 14 + j * 2, c - 14 + i * 2, lv[j], houses[i]);
            // Manzana 2: departamentos
            string[] deptos = { "torre", "escalonado", "fortaleza" };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 4; j++)
                    Put("departamentos", c - 7 + j * 2, c - 14 + i * 2, lv[j], deptos[i]);
            for (int i = 0; i < 3; i++)
            {
                Put("pino", c - 10, c - 14 + i * 2, 1, new[] { "n3", "n6", "n10" }[i]);
                Put("naranjo", c - 3, c - 14 + i * 2, 1, new[] { "n4", "n7", "n10" }[i]);
            }
            // Manzanas 3 y 4: comercios, producción y especiales (2 x 2)
            Put("supermercado", c, c - 14, 1); Put("restaurante", c + 2, c - 14, 4); Put("taller", c + 4, c - 14, 7);
            Put("fabrica", c, c - 11, 10); Put("garage", c + 2, c - 11, 4); Put("armeria", c + 4, c - 11, 7);
            Put("supermercado", c + 7, c - 14, 10); Put("restaurante", c + 9, c - 14, 7); Put("espionaje", c + 11, c - 14, 10);
            Put("taller", c + 7, c - 11, 1); Put("fabrica", c + 9, c - 11, 4); Put("espionaje", c + 11, c - 11, 1);
            // Banco Central en su zona aparte
            Put("banco_central", CityMap.BankZone.x + 3, CityMap.BankZone.y + 3, 10);
            // Defensas: se arman dentro del banco (escenario de defensa): la foto muestra esa pantalla
            var demoBank = city.BuildingAt(CityMap.BankZone.x + 3, CityMap.BankZone.y + 3)?.GetComponent<CentralBankInterior>();

            // Manzanas de decoración (fila del medio)
            Put("plaza", c - 14, c - 7, 1, "n10"); Put("fuente", c - 12, c - 7, 1, "n7"); Put("estatua", c - 11, c - 7, 1, "n10");
            Put("estanque", c - 14, c - 4, 1, "n10"); Put("carrusel", c - 12, c - 4, 1, "n8"); Put("cantero", c - 10, c - 4, 1, "n8");
            Put("futbol", c - 7, c - 7, 1, "n10"); Put("basquet", c - 4, c - 7, 1, "n9");
            Put("parque", c - 7, c - 4, 1, "n10"); Put("parrilla", c - 5, c - 4, 1, "n9"); Put("bandera", c - 4, c - 4, 1, "n10");
            Put("parada", c, c - 7, 1, "n10"); Put("diarios", c + 1, c - 7, 1, "n10"); Put("farol", c + 2, c - 7, 1, "n9");
            Put("naranjo", c + 3, c - 7, 1, "n10"); Put("frondoso", c + 4, c - 7, 1, "n10"); Put("pino", c + 5, c - 7, 1, "n10");
            for (int k = 0; k < 6; k++) Put("sendero", c + k, c - 5, 1, "n5");
            Put("plaza", c, c - 4, 1, "n3"); Put("estanque", c + 2, c - 4, 1, "n4"); Put("carrusel", c + 4, c - 4, 1, "n3");
            // Árboles y cercos alrededor
            string[] trees = { "pino", "frondoso", "naranjo" };
            for (int k = 0; k < 6; k++)
            {
                Put(trees[k % 3], c + 7 + k, c - 7, 1, k % 2 == 0 ? "n6" : "n3");
                city.SetStreet(c + 7 + k, c - 2, StreetKind.Fence);
            }
            Put("estatua", c + 8, c - 5, 1, "n5"); Put("fuente", c + 10, c - 5, 1, "n4");

            city.RecomputeHappiness();
            GameEvents.RaiseCityChanged();
            var cam = Object.FindFirstObjectByType<CityCamera>();
            if (cam != null)
            {
                // La foto muestra la fortaleza con el banco y sus defensas
                cam.LookAt(city.Grid.AreaCenter(CityMap.BankZone.x, CityMap.BankZone.y, CityMap.BankZone.width, CityMap.BankZone.height));
                cam.SetZoom(12f);
            }
            if (demoBank != null)
            {
                gm.Wallet.Add(CurrencyType.Coins, 20000);
                string[] ids = { "muralla", "vigia", "barricada", "arqueros", "porton", "ballesta", "guardia", "canon" };
                int[] demoSlots = { 1, 6, 11, 16, 21, 3, 8, 13, 18, 23, 4, 14 };
                for (int k = 0; k < demoSlots.Length; k++) demoBank.TryPlaceDefense(demoSlots[k], DefenseCatalog.Get(ids[k % ids.Length]), out _);
                DefenseSetupScreen.Show(demoBank);
            }
            yield return new WaitForSeconds(1.5f);
            Debug.Log("[Juego] Demo Valdoria: foto");
            yield return new WaitForSeconds(3f);
            Debug.Log("[Juego] Demo Valdoria lista");
        }

        /// <summary>
        /// Prueba de la Etapa 4: arma banco y armería, entrena tropas, mira una batalla de ataque,
        /// resuelve un ataque de bandidos y abre el simulacro de defensa.
        /// </summary>
        public static IEnumerator RunArmyTest(GameManager gm)
        {
            Debug.Log("[Juego] Prueba: armando banco y armería");
            GarageScreen.Hide();
            GarageView3D.CloseIfOpen();
            yield return null;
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
            // Escenario de defensa: se elige el escenario y se ponen defensas adentro del banco
            bank.SetScenario("puente");
            if (bank.Scenario.Id != "puente") Debug.LogError("[Prueba] No se cambió el escenario de defensa");
            int before = bank.DefensePower;
            int firstSlot = -1;
            for (int i = 0; i < DefenseCatalog.Cols * DefenseCatalog.Rows && firstSlot < 0; i++) if (bank.Scenario.HasSlot(i)) firstSlot = i;
            if (!bank.TryPlaceDefense(firstSlot, DefenseCatalog.Get("canon"), out var why)) Debug.LogError("[Prueba] No se pudo poner una defensa: " + why);
            bank.TryPlaceDefense(firstSlot + 1, DefenseCatalog.Get("muralla"), out _);
            if (bank.TryPlaceDefense(0, DefenseCatalog.Get("vigia"), out _)) Debug.LogError("[Prueba] Se pudo poner una defensa fuera del escenario");
            if (bank.DefensePower <= before) Debug.LogError("[Prueba] Las defensas no suman poder");
            DefenseSetupScreen.Show(bank);
            yield return new WaitForSeconds(0.3f);
            if (!DefenseSetupScreen.IsOpen) Debug.LogError("[Prueba] No se abrió el escenario de defensa");
            DefenseSetupScreen.Current.Close(false);
            var withDefenses = new BattleSim(ArmyCatalog.RaidArmy(1, 0), null, 2000, 18, 3);
            withDefenses.AddStructures(bank.Defenses);
            withDefenses.RunToEnd();
            if (IsoView.Load("Gemini/Defensas/torre-canon") == null) Debug.LogError("[Prueba] Falta el dibujo de las defensas");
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
            var province = WorldCatalog.GetRegion("sierras");   // otra provincia de Valdoria
            var country = WorldCatalog.GetRegion("bosque");      // Nova Verde, otro país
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
            var shop = SpawnSomewhere(gm, "fabrica");
            if (shop == null) { Debug.LogError("[Prueba] No se pudo construir en la provincia nueva"); yield break; }
            if (shop.RegionMultiplier <= 1f) Debug.LogError("[Prueba] La fábrica no tiene el bonus de las sierras");
            Debug.Log($"[Juego] Prueba: en {province.DisplayName}, fábrica con bonus x{shop.RegionMultiplier:0.00}");
            yield return new WaitForSeconds(1.5f); // para la captura

            // A otro país en avión
            if (!world.TryTravel(country)) { Debug.LogError("[Prueba] No se pudo viajar a " + country.DisplayName); yield break; }
            yield return null;
            if (gm.City.Buildings.Count != 0) Debug.LogError("[Prueba] El país nuevo no está vacío");
            // Cada país usa su carpeta de dibujos; lo que todavía no tiene se toma de Valdoria
            if (IsoView.ArtFolder != WorldCatalog.CountryOf(country).ArtFolder) Debug.LogError("[Prueba] No se cambiaron los dibujos al país nuevo: " + IsoView.ArtFolder);
            if (IsoView.Load(BuildingCatalog.Get("casa").SpritePath(null, 1)) == null) Debug.LogError("[Prueba] En el país nuevo la casa no tiene dibujo");
            var house = SpawnSomewhere(gm, "casa");
            if (house == null) Debug.LogError("[Prueba] No se pudo construir en " + country.DisplayName);
            yield return new WaitForSeconds(1.5f); // para la captura del país nuevo
            if (world.BuildingCount(province) != 1) Debug.LogError("[Prueba] No se guardó la ciudad de las sierras");

            // Lo que se guarda
            var save = gm.CreateSaveData();
            if (save.worldRegionId != country.Id) Debug.LogError("[Prueba] No se guarda dónde estás");
            if (save.world.cities.Count != 2) Debug.LogError("[Prueba] No se guardan las otras ciudades: " + save.world.cities.Count);
            var json = JsonUtility.ToJson(save);
            var back = JsonUtility.FromJson<SaveData>(json);
            if (WorldCatalog.MigrateRegionId("nevalia") != "lagos") Debug.LogError("[Prueba] Las partidas viejas en Nevalia no se mudan");
            if (back.world.cities.Count != 2 || back.world.vehicles.Count != 2) Debug.LogError("[Prueba] Las ciudades o los vehículos no sobreviven al guardado");

            // Volver a casa (otro país -> se vuelve en avión) con todo como estaba
            if (!world.TryTravel(home)) { Debug.LogError("[Prueba] No se pudo volver a casa"); yield break; }
            yield return null;
            if (IsoView.ArtFolder != WorldCatalog.ValdoriaArt) Debug.LogError("[Prueba] Al volver no se usan los dibujos de Valdoria");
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