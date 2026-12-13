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
    }
}
