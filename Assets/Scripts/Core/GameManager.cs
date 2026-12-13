using System;
using UnityEngine;

namespace JuegoApp
{
    /// <summary>
    /// El "director" del juego: crea la ciudad, la cámara y la interfaz,
    /// carga y guarda la partida, y hace avanzar el tiempo.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // Ajustes de la ciudad
        public const int GridWidth = 20;
        public const int GridHeight = 20;
        public const float CellSize = 2f;
        const float AutoSaveSeconds = 10f;
        const double MaxOfflineHours = 8; // Tope de ganancias mientras el juego está cerrado

        public Wallet Wallet { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public CityManager City { get; private set; }
        public CityController Controller { get; private set; }
        public HUD Hud { get; private set; }
        public CosmeticsManager Cosmetics { get; private set; }

        /// <summary>Modo prueba automática (?prueba=carrera en la dirección web): no guarda la partida.</summary>
        public bool TestMode { get; private set; }

        float autoSaveTimer;
        bool loaded;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            GameEvents.Clear();
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            Debug.Log("[Juego] Iniciando partida");
            var data = SaveSystem.Load();

            Wallet = new Wallet(data.coins, data.gems);
            Progress = new PlayerProgress(data.playerLevel, data.playerXp);
            Cosmetics = new CosmeticsManager(data.cosmetics, data.ownedSkins, Wallet, Progress);

            SetupLight();

            // Terreno
            var grid = new GameObject("Ciudad").AddComponent<CityGrid>();
            grid.transform.SetParent(transform, false);
            grid.Init(GridWidth, GridHeight, CellSize);

            // Lógica de la ciudad
            City = grid.gameObject.AddComponent<CityManager>();
            City.Init(grid, Wallet, Progress);

            // Cámara
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var cityCam = cam.GetComponent<CityCamera>();
            if (cityCam == null) cityCam = cam.gameObject.AddComponent<CityCamera>();
            cityCam.Init(cam, new Vector2(GridWidth * CellSize * 0.5f, GridHeight * CellSize * 0.5f));

            // Controles
            Controller = gameObject.AddComponent<CityController>();
            Controller.Init(City, cityCam);

            // Edificios guardados
            foreach (var bs in data.buildings)
            {
                var def = BuildingCatalog.Get(bs.defId);
                if (def == null || !grid.IsAreaFree(bs.x, bs.y, def.Size)) continue;
                var b = City.Spawn(def, bs.x, bs.y, bs.level, bs.stored);
                b.SkinId = bs.skinId ?? "";
                b.DecorId = bs.decorId ?? "";
                b.RefreshLook();
                if (b.Interior != null && !string.IsNullOrEmpty(bs.interiorJson)) b.Interior.LoadState(bs.interiorJson);
            }

            // Interfaz
            var hud = new GameObject("HUD").AddComponent<HUD>();
            hud.transform.SetParent(transform, false);
            hud.Init(City, Controller);
            Hud = hud;

            // Ganancias mientras el juego estuvo cerrado
            if (data.lastSaveUtcTicks > 0)
            {
                double offline = (DateTime.UtcNow - new DateTime(data.lastSaveUtcTicks, DateTimeKind.Utc)).TotalSeconds;
                offline = Math.Min(Math.Max(0, offline), MaxOfflineHours * 3600);
                if (offline > 5)
                {
                    City.Tick(offline);
                    GameEvents.RaiseToast($"Volviste después de {UIUtil.Duration((float)offline)}. ¡Tus edificios juntaron monedas!");
                }
            }
            else
            {
                GameEvents.RaiseToast("¡Bienvenido! Tocá Construir para levantar tu primera casa");
            }

            loaded = true;
            Debug.Log("[Juego] Juego iniciado");

            // Prueba automática de la versión web (la usa GitHub antes de publicar)
            var url = Application.absoluteURL ?? "";
            if (url.Contains("prueba=carrera"))
            {
                TestMode = true;
                StartCoroutine(SelfTest.RunRaceTest(this));
            }
        }

        void SetupLight()
        {
            var light = FindFirstObjectByType<Light>();
            if (light == null)
            {
                light = new GameObject("Sol").AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
        }

        void Update()
        {
            if (!loaded) return;
            City.Tick(Time.deltaTime);
            Cosmetics.RefreshMissionsIfDue();

            autoSaveTimer += Time.unscaledDeltaTime;
            if (autoSaveTimer >= AutoSaveSeconds)
            {
                autoSaveTimer = 0;
                Save();
            }
        }

        public void Save()
        {
            if (!loaded || TestMode) return;
            var data = new SaveData
            {
                coins = Wallet.Coins,
                gems = Wallet.Gems,
                playerLevel = Progress.Level,
                playerXp = Progress.Xp,
                ownedSkins = new System.Collections.Generic.List<string>(Cosmetics.OwnedSkins),
                cosmetics = Cosmetics.State,
            };
            foreach (var b in City.Buildings) data.buildings.Add(b.ToSave());
            SaveSystem.Save(data);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save(); // En celular, al salir de la app
        }

        void OnApplicationQuit() => Save();

        /// <summary>Borra la partida y vuelve a empezar (útil para probar).</summary>
        public void ResetGame()
        {
            loaded = false;
            SaveSystem.Delete();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        // ---- Trucos para probar (solo en el editor de Unity o builds de desarrollo) ----
        public void DebugAddCoins(long amount) => Wallet.Add(CurrencyType.Coins, amount);
        public void DebugAddXp(long amount) => Progress.AddXp(amount);
    }
}
