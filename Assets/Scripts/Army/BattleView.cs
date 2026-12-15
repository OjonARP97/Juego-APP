using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// Muestra una batalla en 3D (boceto con formas simples). La lógica está en BattleSim:
    /// esto solo la hace avanzar y la dibuja. Se arma lejos de la ciudad y se borra al terminar,
    /// igual que las carreras.
    /// Tus tropas se ven azules y las enemigas rojas. El banco es la torre dorada.
    /// </summary>
    public class BattleView : MonoBehaviour
    {
        static BattleView instance;
        public static bool IsOpen => instance != null;
        public static BattleView Current => instance;

        static readonly Vector3 Origin = new Vector3(-5000, 0, 5000);
        static readonly Color MyColor = new Color(0.25f, 0.5f, 0.95f);
        static readonly Color EnemyColor = new Color(0.9f, 0.25f, 0.2f);
        const float StepSeconds = 0.05f;

        BattleSim sim;
        int myTeam;
        float speed = 1f;
        float accumulator;
        bool resultShown;
        Func<BattleSim, string> onFinished;
        Action onClose;

        readonly Dictionary<BattleSim.Fighter, GameObject> bodies = new Dictionary<BattleSim.Fighter, GameObject>();
        readonly List<(GameObject go, float until)> shots = new List<(GameObject, float)>();
        Transform bankHpFill;

        Camera cam;
        Camera cityCam;

        GameObject resultPanel;
        Text infoText, resultText;
        Button speedBtn;
        CanvasScaler scaler;

        /// <summary>
        /// Abre la batalla. playerAttacks = true si sos el que ataca (si no, defendés el banco).
        /// onFinished paga premios o descuenta tropas y devuelve el texto del resultado.
        /// onClose se llama al tocar "Volver".
        /// </summary>
        public static void Show(BattleSim sim, string title, Color ground, bool playerAttacks, float speed,
                                Func<BattleSim, string> onFinished, Action onClose, DefenseScenario scenario = null)
        {
            if (instance != null) return;
            var go = new GameObject("Batalla");
            instance = go.AddComponent<BattleView>();
            instance.scenario = scenario;
            instance.Setup(sim, title, ground, playerAttacks, speed, onFinished, onClose);
        }

        DefenseScenario scenario;
        readonly List<SpriteRenderer> billboards = new List<SpriteRenderer>();

        /// <summary>Un dibujo parado mirando a la cámara (defensas, pinos).</summary>
        SpriteRenderer Billboard(string path, Vector3 localPos, float width)
        {
            var sprite = IsoView.Load(path);
            if (sprite == null) return null;
            var go = new GameObject(path);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            float w = sprite.bounds.size.x;
            go.transform.localScale = Vector3.one * (w > 0 ? width / w : 1f);
            billboards.Add(sr);
            return sr;
        }

        /// <summary>Lo que se ve del escenario de defensa: río con puente o pinos a los costados.</summary>
        void BuildScenario()
        {
            if (scenario == null) return;
            if (scenario.River)
            {
                BuildingVisuals.Part(PrimitiveType.Cube, transform, new Vector3(-21, 0.02f, 0), new Vector3(7, 0.04f, 60), new Color(0.45f, 0.65f, 0.8f));
                BuildingVisuals.Part(PrimitiveType.Cube, transform, new Vector3(-21, 0.25f, 0), new Vector3(8, 0.5f, 6.5f), new Color(0.6f, 0.6f, 0.6f));
            }
            if (scenario.Forest)
            {
                var rng = new System.Random(5);
                for (int i = 0; i < 46; i++)
                {
                    float x = -40 + (float)rng.NextDouble() * 70;
                    float side = rng.Next(2) == 0 ? -1 : 1;
                    float z = side * (14 + (float)rng.NextDouble() * 14);
                    if (x > 8 && Mathf.Abs(z) < 22) continue; // lugar de las defensas y el banco
                    Billboard("Gemini/Props/pino-grande", new Vector3(x, 0, z), 3.5f + (float)rng.NextDouble() * 2f);
                }
            }
        }

        void Setup(BattleSim sim, string title, Color ground, bool playerAttacks, float speed,
                   Func<BattleSim, string> onFinished, Action onClose)
        {
            this.sim = sim;
            this.speed = speed;
            this.onFinished = onFinished;
            this.onClose = onClose;
            myTeam = playerAttacks ? BattleSim.Attackers : BattleSim.Defenders;
            Debug.Log("[Juego] Batalla: " + title);

            transform.position = Origin;
            BuildingVisuals.Part(PrimitiveType.Cube, transform, new Vector3(0, -0.5f, 0), new Vector3(110, 1, 60), ground);
            // Camino del atacante hasta el banco
            BuildingVisuals.Part(PrimitiveType.Cube, transform, new Vector3(-2, 0.01f, 0), new Vector3(66, 0.02f, 6),
                scenario != null ? scenario.Path : new Color(0.6f, 0.55f, 0.45f));

            BuildScenario();
            foreach (var f in sim.Fighters) bodies[f] = CreateBody(f);
            sim.Hit += OnHit;

            // Cámara de la batalla (la de la ciudad se apaga mientras tanto)
            var gm = GameManager.Instance;
            cityCam = Camera.main;
            if (cityCam != null) cityCam.enabled = false;
            if (gm != null && gm.Controller != null) gm.Controller.enabled = false;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(false);

            var camGo = new GameObject("CamaraBatalla");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
            PlaceCamera();

            BuildUI(title);
        }

        GameObject CreateBody(BattleSim.Fighter f)
        {
            var color = f.Team == myTeam ? MyColor : EnemyColor;
            var pos = new Vector3(f.Pos.x, 0, f.Pos.y);
            if (f.Structure != null)
            {
                var sr = Billboard(f.Structure.SpritePath, pos, 5.5f);
                if (sr != null) return sr.gameObject;
                return BuildingVisuals.Part(PrimitiveType.Cube, transform, pos + new Vector3(0, 1.5f, 0), new Vector3(3, 3, 3), new Color(0.55f, 0.55f, 0.6f));
            }
            if (f.IsBank)
            {
                var bank = new GameObject("Banco").transform;
                bank.SetParent(transform, false);
                bank.localPosition = pos;
                BuildingVisuals.Part(PrimitiveType.Cube, bank, new Vector3(0, 3f, 0), new Vector3(5, 6, 5), new Color(0.9f, 0.8f, 0.3f));
                BuildingVisuals.Part(PrimitiveType.Cube, bank, new Vector3(0, 6.3f, 0), new Vector3(5.6f, 0.6f, 5.6f), color);
                BuildingVisuals.Part(PrimitiveType.Cylinder, bank, new Vector3(0, 7.2f, 0), new Vector3(1.2f, 0.6f, 1.2f), new Color(0.3f, 0.3f, 0.3f));
                // Barra de vida del banco
                BuildingVisuals.Part(PrimitiveType.Cube, bank, new Vector3(0, 9f, 0), new Vector3(6, 0.5f, 0.3f), new Color(0.15f, 0.15f, 0.15f));
                var fill = BuildingVisuals.Part(PrimitiveType.Cube, bank, new Vector3(0, 9f, -0.1f), new Vector3(6, 0.5f, 0.3f), new Color(0.3f, 0.9f, 0.3f));
                bankHpFill = fill.transform;
                return bank.gameObject;
            }

            var root = new GameObject(f.Unit.DisplayName).transform;
            root.SetParent(transform, false);
            root.localPosition = pos;
            float s = f.Unit.Scale;
            switch (f.Unit.Shape)
            {
                case UnitShape.Capsule:
                    BuildingVisuals.Part(PrimitiveType.Capsule, root, new Vector3(0, s, 0), new Vector3(s * 0.7f, s, s * 0.7f), color);
                    break;
                case UnitShape.Cylinder:
                    BuildingVisuals.Part(PrimitiveType.Cylinder, root, new Vector3(0, s, 0), new Vector3(s * 0.7f, s, s * 0.7f), color);
                    BuildingVisuals.Part(PrimitiveType.Cube, root, new Vector3(0, s * 1.3f, s * 0.5f), new Vector3(0.15f, 0.15f, s), new Color(0.2f, 0.2f, 0.2f));
                    break;
                default:
                    BuildingVisuals.Part(PrimitiveType.Cube, root, new Vector3(0, s * 0.4f, 0), new Vector3(s, s * 0.8f, s * 1.3f), color);
                    BuildingVisuals.Part(PrimitiveType.Cube, root, new Vector3(0, s * 0.95f, s * 0.4f), new Vector3(0.2f, 0.2f, s), new Color(0.2f, 0.2f, 0.2f));
                    break;
            }
            return root.gameObject;
        }

        void OnHit(BattleSim.Fighter from, BattleSim.Fighter to)
        {
            if (from.Unit != null && from.Unit.Range < 3f) return; // Cuerpo a cuerpo: sin disparo
            if (shots.Count > 40) return;
            var a = new Vector3(from.Pos.x, from.IsBank ? 7.2f : from.Structure != null ? 4f : 1f, from.Pos.y);
            var b = new Vector3(to.Pos.x, to.IsBank ? 3f : to.Structure != null ? 2f : 0.8f, to.Pos.y);
            var shot = BuildingVisuals.Part(PrimitiveType.Cube, transform, (a + b) * 0.5f,
                new Vector3(0.12f, 0.12f, Vector3.Distance(a, b)), new Color(1f, 0.9f, 0.4f));
            shot.transform.localRotation = Quaternion.LookRotation(b - a);
            shots.Add((shot, Time.unscaledTime + 0.12f));
        }

        // ================= Interfaz =================

        void BuildUI(string title)
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazBatalla");
            canvas.sortingOrder = 25;
            canvas.transform.SetParent(transform, false);
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            var infoBg = UIFactory.Panel("Info", root, UIFactory.PanelColor);
            infoBg.rectTransform.Place(new Vector2(0, 1), new Vector2(12, -12), new Vector2(360, 160));
            infoText = UIFactory.Label("Texto", infoBg.transform, title, 20, Color.white, TextAnchor.UpperLeft);
            infoText.supportRichText = true;
            infoText.rectTransform.Stretch(10);

            var exit = UIFactory.Button("Salir", root, myTeam == BattleSim.Attackers ? "Retirarse" : "Salir",
                UIFactory.RedColor, OnExit, 20);
            ((RectTransform)exit.transform).Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(160, 56));
            speedBtn = UIFactory.Button("Velocidad", root, "", UIFactory.ButtonColor, ToggleSpeed, 20);
            ((RectTransform)speedBtn.transform).Place(new Vector2(1, 1), new Vector2(-12, -76), new Vector2(160, 56));
            UpdateSpeedText();

            var panel = UIFactory.Panel("Resultado", root, UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 300));
            resultText = UIFactory.Label("Texto", panel.transform, "", 26, Color.white, TextAnchor.MiddleCenter);
            resultText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(520, 190));
            var back = UIFactory.Button("Volver", panel.transform, "Volver", UIFactory.GreenColor, Close, 24);
            ((RectTransform)back.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(260, 64));
            resultPanel = panel.gameObject;
            resultPanel.SetActive(false);
        }

        void ToggleSpeed()
        {
            speed = speed >= 4f ? 1f : speed * 2f;
            UpdateSpeedText();
        }

        void UpdateSpeedText() => UIFactory.SetButtonText(speedBtn, $"Velocidad x{speed:0}");

        void OnExit()
        {
            if (!sim.Finished)
            {
                sim.Retreat();
                ShowResult();
                return;
            }
            Close();
        }

        void ShowResult()
        {
            if (resultShown) return;
            resultShown = true;
            string text = onFinished != null ? onFinished(sim) : (sim.AttackersWon ? "Ganó el atacante" : "Ganó el defensor");
            Debug.Log("[Juego] Batalla terminada: " + text.Replace("\n", " | "));
            resultText.text = text;
            resultPanel.SetActive(true);
        }

        // ================= Cada frame =================

        void Update()
        {
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            PlaceCamera();
            foreach (var sr in billboards) if (sr != null) sr.transform.rotation = cam.transform.rotation;

            if (!sim.Finished)
            {
                accumulator += Time.deltaTime * speed;
                int steps = 0;
                while (accumulator >= StepSeconds && steps++ < 40)
                {
                    accumulator -= StepSeconds;
                    sim.Step(StepSeconds);
                }
                if (sim.Finished) ShowResult();
            }
            else if (!resultShown) ShowResult();

            foreach (var kv in bodies)
            {
                var f = kv.Key;
                var go = kv.Value;
                if (f.IsBank)
                {
                    float hp = Mathf.Clamp01(f.Hp / f.MaxHp);
                    bankHpFill.localScale = new Vector3(6 * hp, 0.5f, 0.3f);
                    bankHpFill.localPosition = new Vector3(-3 * (1 - hp), 9f, -0.1f);
                    if (!f.Alive) go.transform.localScale = new Vector3(1, 0.3f, 1);
                    continue;
                }
                if (go.activeSelf != f.Alive) go.SetActive(f.Alive);
                if (!f.Alive) continue;
                if (f.Structure != null)
                {
                    // Las defensas no se mueven: solo titilan en rojo cuando les pegan
                    var sr = go.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = sim.Time - f.LastHitTime < 0.15f ? new Color(1f, 0.6f, 0.6f) : Color.white;
                    continue;
                }
                var target = new Vector3(f.Pos.x, 0, f.Pos.y);
                var delta = target - go.transform.localPosition;
                go.transform.localPosition = target;
                if (f.Target != null)
                {
                    var look = new Vector3(f.Target.Pos.x - f.Pos.x, 0, f.Target.Pos.y - f.Pos.y);
                    if (look.sqrMagnitude > 0.01f) go.transform.localRotation = Quaternion.LookRotation(look);
                }
                else if (delta.sqrMagnitude > 0.0001f) go.transform.localRotation = Quaternion.LookRotation(delta);
                // Saltito cuando recibe un golpe
                float since = sim.Time - f.LastHitTime;
                go.transform.localScale = Vector3.one * (since < 0.15f ? 1.15f : 1f);
            }

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < shots[i].until) continue;
                Destroy(shots[i].go);
                shots.RemoveAt(i);
            }

            int mine = sim.AliveCount(myTeam);
            int enemies = sim.AliveCount(1 - myTeam);
            infoText.text =
                $"<b>{(myTeam == BattleSim.Attackers ? "Atacás" : "Defendés")}</b>   Tiempo: {UIUtil.Duration(Mathf.Max(0, sim.TimeLimit - sim.Time))}\n" +
                $"<color=#6FA8FF>Tus tropas: {mine}</color>\n" +
                $"<color=#FF7060>Enemigos: {enemies}</color>\n" +
                $"Banco {(myTeam == BattleSim.Defenders ? "tuyo" : "enemigo")}: {Mathf.CeilToInt(Mathf.Max(0, sim.Bank.Hp))} / {Mathf.CeilToInt(sim.Bank.MaxHp)}";

            if (PointerInput.CancelPressed) OnExit();
        }

        void PlaceCamera()
        {
            float aspect = cam.aspect > 0 ? cam.aspect : 1.6f;
            float dist = 58f * Mathf.Max(1f, 1.5f / aspect);
            cam.transform.position = Origin + new Vector3(0, dist * 0.8f, -dist * 0.6f);
            cam.transform.LookAt(Origin);
        }

        void Close()
        {
            var after = onClose;
            Cleanup();
            after?.Invoke();
        }

        void Cleanup()
        {
            if (sim != null) sim.Hit -= OnHit;
            var gm = GameManager.Instance;
            if (cityCam != null) cityCam.enabled = true;
            if (gm != null && gm.Controller != null) gm.Controller.enabled = true;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(true);
            if (instance == this) instance = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ================= Para la prueba automática =================

        public BattleSim Sim => sim;
        public bool ResultShown => resultShown;
        public void DebugClose() => Close();
    }
}
