using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Arma y maneja una carrera (Etapa 3): el circuito, los autos, la cámara que sigue a tu auto,
    /// los controles en pantalla, la cuenta regresiva y el resultado.
    ///
    /// El circuito se arma lejos de la ciudad (en la misma escena) y se borra al terminar.
    /// Más adelante se puede pasar a una escena aparte sin cambiar el resto.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        static RaceManager instance;
        public static bool IsRacing => instance != null;
        public static RaceManager Current => instance;

        static readonly Vector3 TrackOrigin = new Vector3(5000, 0, 5000);
        static readonly string[] BotNames = { "Turbo Tito", "La Flecha", "Rayo Ramírez" };
        static readonly Color[] BotColors = { new Color(0.95f, 0.5f, 0.1f), new Color(0.6f, 0.3f, 0.8f), new Color(0.2f, 0.75f, 0.75f) };

        enum Phase { Countdown, Racing, Finished }

        GarageInterior garage;
        CircuitDefinition circuit;
        RaceMode mode;
        bool autopilot;

        RaceTrack track;
        RaceCar player;
        readonly List<RaceCar> cars = new List<RaceCar>();
        Phase phase;
        float countdown = 3f;
        float raceTime;

        Camera raceCam;
        Camera cityCam;

        // Interfaz
        GameObject canvasGo;
        CanvasScaler scaler;
        Text infoText, countdownText, resultText;
        GameObject resultPanel;
        HoldButton leftBtn, rightBtn, gasBtn, brakeBtn;

        /// <summary>Empieza una carrera con el auto elegido del garage.</summary>
        public static void StartRace(GarageInterior garage, CircuitDefinition circuit, RaceMode mode, bool autopilot)
        {
            if (instance != null) return;
            GarageScreen.Hide();
            GarageView3D.Suspend();
            var go = new GameObject("Carrera");
            instance = go.AddComponent<RaceManager>();
            instance.Setup(garage, circuit, mode, autopilot);
        }

        void Setup(GarageInterior garage, CircuitDefinition circuit, RaceMode mode, bool autopilot)
        {
            this.garage = garage;
            this.circuit = circuit;
            this.mode = mode;
            this.autopilot = autopilot;
            Debug.Log($"[Juego] Carrera: {circuit.DisplayName} ({mode})");

            track = RaceTrack.Build(circuit, TrackOrigin);
            track.transform.SetParent(transform, true);

            // Grilla de largada: detrás de la línea, de a dos
            var myCar = garage.SelectedCar;
            int n = track.Count;
            var myColor = GameManager.Instance != null && GameManager.Instance.Cosmetics != null
                ? GameManager.Instance.Cosmetics.CarColor(garage.CarColor(myCar)) : garage.CarColor(myCar); // Etapa 5: pintura de cofre
            player = SpawnCar(garage.StatsOf(myCar), myColor, n - 1, -track.Width * 0.22f, "Vos", true);
            if (mode == RaceMode.Bots)
            {
                var botBase = GarageCatalog.GetCar(GarageCatalog.StarterCarId).BaseStats;
                for (int i = 0; i < 3; i++)
                {
                    int slot = i + 1;
                    float lateral = (slot % 2 == 0 ? -1 : 1) * track.Width * 0.22f;
                    float skill = circuit.BotSkill * Random.Range(0.94f, 1.05f);
                    SpawnCar(botBase * skill, BotColors[i], n - 1 - (slot / 2) * 2, lateral, BotNames[i], false);
                }
            }

            // Cámara de la carrera (la de la ciudad se apaga mientras tanto)
            var gm = GameManager.Instance;
            cityCam = gm.City != null ? Camera.main : null;
            if (cityCam != null) cityCam.enabled = false;
            if (gm.Controller != null) gm.Controller.enabled = false;
            if (gm.Hud != null) gm.Hud.gameObject.SetActive(false);

            var camGo = new GameObject("CamaraCarrera");
            camGo.transform.SetParent(transform, false);
            raceCam = camGo.AddComponent<Camera>();
            raceCam.fieldOfView = 60f;
            raceCam.nearClipPlane = 0.3f;
            raceCam.farClipPlane = 700f;
            raceCam.clearFlags = CameraClearFlags.SolidColor;
            raceCam.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
            PlaceCamera(1f);

            BuildUI();
            phase = Phase.Countdown;
        }

        RaceCar SpawnCar(CarStats stats, Color color, int index, float lateral, string driver, bool isPlayer)
        {
            var go = new GameObject("Auto");
            go.transform.SetParent(transform, false);
            var car = go.AddComponent<RaceCar>();
            car.Init(track, stats, color, index, lateral, driver, isPlayer);
            cars.Add(car);
            return car;
        }

        // ================= Interfaz =================

        void BuildUI()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazCarrera");
            canvas.sortingOrder = 25;
            canvas.transform.SetParent(transform, false);
            canvasGo = canvas.gameObject;
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            var infoBg = UIFactory.Panel("Info", root, UIFactory.PanelColor);
            infoBg.rectTransform.Place(new Vector2(0, 1), new Vector2(12, -12), new Vector2(300, 150));
            infoText = UIFactory.Label("Texto", infoBg.transform, "", 22, Color.white, TextAnchor.UpperLeft);
            infoText.supportRichText = true;
            infoText.rectTransform.Stretch(10);

            var exit = UIFactory.Button("Salir", root, "Salir", UIFactory.RedColor, () => End(false), 20);
            ((RectTransform)exit.transform).Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(150, 56));
            var reset = UIFactory.Button("VolverPista", root, "Volver a la pista", UIFactory.ButtonColor, () => player.ResetToTrack(), 18);
            ((RectTransform)reset.transform).Place(new Vector2(1, 1), new Vector2(-12, -76), new Vector2(150, 56));

            countdownText = UIFactory.Label("Cuenta", root, "3", 110, UIFactory.Gold, TextAnchor.MiddleCenter);
            countdownText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(600, 160));
            var outline = countdownText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(3, -3);

            // Controles en pantalla: izquierda/derecha abajo a la izquierda, acelerar/frenar abajo a la derecha
            leftBtn = Hold("Izquierda", root, "<", new Vector2(0, 0), new Vector2(20, 20), UIFactory.ButtonColor);
            rightBtn = Hold("Derecha", root, ">", new Vector2(0, 0), new Vector2(170, 20), UIFactory.ButtonColor);
            brakeBtn = Hold("Frenar", root, "Freno", new Vector2(1, 0), new Vector2(-170, 20), UIFactory.RedColor);
            gasBtn = Hold("Acelerar", root, "Acelerar", new Vector2(1, 0), new Vector2(-20, 20), UIFactory.GreenColor);

            // Resultado (aparece al terminar)
            var panel = UIFactory.Panel("Resultado", root, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 400));
            resultText = UIFactory.Label("Texto", panel.transform, "", 24, Color.white, TextAnchor.UpperCenter);
            resultText.supportRichText = true;
            resultText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(560, 280));
            resultText.resizeTextForBestFit = true; resultText.resizeTextMinSize = 14; resultText.resizeTextMaxSize = 24;
            var row = UIFactory.Rect("Botones", panel.transform);
            row.Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(540, 70));
            UIFactory.Horizontal(row.gameObject, 16, 0).childForceExpandWidth = true;
            UIFactory.Button("OtraVez", row, "Correr de nuevo", UIFactory.ButtonColor, Restart, 22);
            UIFactory.Button("Garage", row, "Volver al garage", UIFactory.GreenColor, () => End(true), 22);
            resultPanel = panel.gameObject;
            resultPanel.SetActive(false);
        }

        static HoldButton Hold(string name, Transform root, string label, Vector2 anchor, Vector2 pos, Color color)
        {
            var btn = UIFactory.Panel(name, root, new Color(color.r, color.g, color.b, 0.75f));
            btn.rectTransform.Place(anchor, pos, new Vector2(140, 140));
            var t = UIFactory.Label("Texto", btn.transform, label, label.Length > 2 ? 24 : 56, Color.white, TextAnchor.MiddleCenter);
            t.rectTransform.Stretch(4);
            return btn.gameObject.AddComponent<HoldButton>();
        }

        // ================= Juego =================

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            ApplyOrientation(Screen.height > Screen.width);

            if (PointerInput.EscapePressed && phase != Phase.Finished) { End(false); return; }

            if (phase == Phase.Countdown)
            {
                countdown -= dt;
                countdownText.text = countdown > 0 ? Mathf.CeilToInt(countdown).ToString() : "¡YA!";
                if (countdown <= 0) phase = Phase.Racing;
            }
            else
            {
                raceTime += dt;
                if (countdownText.gameObject.activeSelf && raceTime > 1f) countdownText.gameObject.SetActive(false);

                foreach (var car in cars)
                {
                    float throttle, steer;
                    if (car.IsPlayer && phase == Phase.Finished) { throttle = 0; steer = 0; }
                    else if (car.IsPlayer && !autopilot) ReadPlayerInput(out throttle, out steer);
                    else car.AutoInput(out throttle, out steer);
                    car.Drive(throttle, steer, dt);
                    bool justFinished = car.UpdateProgress(raceTime, circuit.Laps);
                    if (justFinished && car == player) OnPlayerFinished();
                }
            }

            PlaceCamera(dt * 5f);
            RefreshInfo();
        }

        int layoutPortrait = -1;

        /// <summary>
        /// Celular parado: la cámara ve más ancho y desde un poco más arriba (si no, la pista queda muy angosta),
        /// y los botones de manejo están un poco más arriba, lejos del borde de la pantalla.
        /// </summary>
        void ApplyOrientation(bool portrait)
        {
            if (raceCam != null)
            {
                float aspect = raceCam.aspect > 0 ? raceCam.aspect : 16f / 9f;
                // Ángulo vertical que da unos 65 grados de ancho, entre 60 y 95 para que no se deforme
                float wantH = 65f * Mathf.Deg2Rad;
                float v = 2f * Mathf.Atan(Mathf.Tan(wantH / 2f) / aspect) * Mathf.Rad2Deg;
                raceCam.fieldOfView = Mathf.Clamp(v, 60f, 95f);
            }
            int p = portrait ? 1 : 0;
            if (p == layoutPortrait) return;
            layoutPortrait = p;
            float size = 140f; // en el celular parado entran justo los cuatro sin tocarse
            float gap = 8f, edge = 12f, bottom = portrait ? 60f : 20f;
            void Put(HoldButton b, Vector2 anchor, float x)
            {
                var rt = (RectTransform)b.transform;
                rt.Place(anchor, new Vector2(x, bottom), new Vector2(size, size));
            }
            Put(leftBtn, new Vector2(0, 0), edge);
            Put(rightBtn, new Vector2(0, 0), edge + size + gap);
            Put(brakeBtn, new Vector2(1, 0), -(edge + size + gap));
            Put(gasBtn, new Vector2(1, 0), -edge);
        }

        void ReadPlayerInput(out float throttle, out float steer)
        {
            var k = PointerInput.KeyboardMove;
            steer = Mathf.Clamp(k.x + (rightBtn.Held ? 1 : 0) - (leftBtn.Held ? 1 : 0), -1, 1);
            throttle = Mathf.Clamp(k.y + (gasBtn.Held ? 1 : 0) - (brakeBtn.Held ? 1 : 0), -1, 1);
        }

        void PlaceCamera(float lerp)
        {
            if (raceCam == null || player == null) return;
            var t = player.transform;
            bool portrait = Screen.height > Screen.width;
            var wantPos = t.position - t.forward * (portrait ? 10f : 9f) + Vector3.up * (portrait ? 6.5f : 4.5f);
            var cam = raceCam.transform;
            cam.position = Vector3.Lerp(cam.position, wantPos, Mathf.Clamp01(lerp));
            cam.rotation = Quaternion.LookRotation(t.position + t.forward * 5f + Vector3.up - cam.position);
        }

        int PlayerPlace()
        {
            int place = 1;
            foreach (var c in cars)
            {
                if (c == player) continue;
                if (c.Finished && (!player.Finished || c.FinishTime < player.FinishTime)) place++;
                else if (!c.Finished && !player.Finished && c.Progress > player.Progress) place++;
            }
            return place;
        }

        void RefreshInfo()
        {
            int lap = Mathf.Clamp(player.Lap + 1, 1, circuit.Laps);
            string text = $"<b>{circuit.DisplayName}</b>\nVuelta {lap}/{circuit.Laps}\n";
            if (mode == RaceMode.Bots) text += $"Puesto {PlayerPlace()}/{cars.Count}\n";
            else
            {
                var rec = garage.Record(circuit);
                text += $"Récord vuelta: {UIUtil.RaceTime(rec != null ? rec.bestLap : 0)}\n";
            }
            text += $"Tiempo {UIUtil.RaceTime(player.Finished ? player.FinishTime : raceTime)}   {Mathf.Abs(player.Speed) * 3.6f:0} km/h";
            if (player.OffTrack) text += "\n<color=#FFA040>¡Fuera de la pista!</color>";
            infoText.text = text;
        }

        void OnPlayerFinished()
        {
            phase = Phase.Finished;
            int place = PlayerPlace();
            string summary = garage.FinishRace(circuit, mode, place, player.FinishTime, player.BestLap);
            resultText.text = $"<b>{circuit.DisplayName}</b>\n\n{summary}";
            resultPanel.SetActive(true);
            foreach (var b in new[] { leftBtn, rightBtn, gasBtn, brakeBtn }) b.gameObject.SetActive(false);
            Debug.Log($"[Juego] Carrera terminada: puesto {place}, tiempo {UIUtil.RaceTime(player.FinishTime)}");
        }

        void Restart()
        {
            var g = garage; var c = circuit; var m = mode; var a = autopilot;
            Cleanup();
            StartRace(g, c, m, a);
        }

        /// <summary>Termina la carrera y vuelve al garage. Si se sale antes de terminar, no hay premio.</summary>
        public void End(bool finished)
        {
            if (!finished && phase != Phase.Finished) GameEvents.RaiseToast("Saliste de la carrera (sin premio)");
            var g = garage;
            Cleanup();
            if (g != null) GarageView3D.Show(g);
        }

        void Cleanup()
        {
            var gm = GameManager.Instance;
            if (cityCam != null) cityCam.enabled = true;
            if (gm != null && gm.Controller != null) gm.Controller.enabled = true;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(true);
            if (instance == this) instance = null;
            Destroy(gameObject);
        }

        // ================= Para la prueba automática =================

        public float DebugRaceTime => raceTime;
        public float DebugPlayerProgress => player != null ? player.Progress : 0;

        /// <summary>Termina la carrera ya, como si el jugador hubiera cruzado la meta (solo para la prueba).</summary>
        public void DebugFinish()
        {
            if (phase == Phase.Finished) return;
            phase = Phase.Racing;
            OnPlayerFinished();
        }
    }
}
