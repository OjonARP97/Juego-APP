using System.Collections;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// Prueba automática del garage y las carreras. GitHub abre la versión web con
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

            Debug.Log("[Juego] Prueba de carrera OK");
        }
    }
}
