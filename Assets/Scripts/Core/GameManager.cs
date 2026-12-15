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
        public const int GridWidth = CityMap.Size;   // Mapa de Valdoria: 128 x 128
        public const int GridHeight = CityMap.Size;
        public const float CellSize = 2f;
        const float AutoSaveSeconds = 10f;
        const double MaxOfflineHours = 8; // Tope de ganancias mientras el juego está cerrado

        public Wallet Wallet { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public CityManager City { get; private set; }
        public CityController Controller { get; private set; }
        public HUD Hud { get; private set; }
        public CosmeticsManager Cosmetics { get; private set; }
        public WorldManager World { get; private set; }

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
            long migrationRefund = MigrateSave(data);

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
            cityCam.SetScreenBounds(Landscape.ScreenBounds(CellSize));
            // Arranca un poco más arriba del pueblo para que se vean el río, el tren y la fortaleza
            cityCam.LookAt(grid.AreaCenter(CityMap.Center + 6, CityMap.Center + 6, 2, 2));

            // Controles
            Controller = gameObject.AddComponent<CityController>();
            Controller.Init(City, cityCam);

            // Etapa 6: provincia o país donde estás (cada uno tiene su ciudad)
            // "?lugar=bosque": arranca en esa provincia o país (para las capturas de prueba de cada país)
            string startUrl = Application.absoluteURL ?? "";
            int li = startUrl.IndexOf("lugar=");
            if (li >= 0)
            {
                string id = "";
                for (int k = li + 6; k < startUrl.Length && (char.IsLetter(startUrl[k]) || startUrl[k] == '-'); k++) id += startUrl[k];
                if (WorldCatalog.GetRegion(id) != null && (data.buildings == null || data.buildings.Count == 0)) data.worldRegionId = id;
            }
            World = new WorldManager(data.world, data.worldRegionId);
            grid.ApplyTheme(World.Current);

            // Calles, cercos y edificios guardados (de la ciudad donde estás)
            grid.LoadStreets(data.roads, data.fences);
            City.LoadBuildings(data.buildings);
            // Partida nueva: el pueblo arranca con unas casas, calles y una plaza (no vacío)
            if (data.lastSaveUtcTicks == 0 && (data.buildings == null || data.buildings.Count == 0) &&
                (data.roads == null || data.roads.Count == 0) &&
                !(Application.absoluteURL ?? "").Contains("prueba=") && !(Application.absoluteURL ?? "").Contains("demo="))
                City.BuildStarterVillage();
            if (migrationRefund > 0)
                GameEvents.RaiseToast($"¡Tu ciudad se mudó al mapa nuevo de Valdoria! El kiosco ya no existe: te devolvimos {migrationRefund} monedas");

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
            // "?seleccionar=1": abre el panel del primer edificio (para la captura del celular)
            if (url.Contains("seleccionar=1") && City.Buildings.Count > 0)
            {
                Building pick = null;
                foreach (var bb in City.Buildings) if (bb != null && !bb.Definition.IsDecoration) { pick = bb; break; }
                if (pick != null) Controller.Select(pick);
            }
            // "?zoom=30": arranca con la cámara más lejos (para ver toda la pintura del paisaje)
            int zi = url.IndexOf("zoom=");
            if (zi >= 0)
            {
                string num = "";
                for (int k = zi + 5; k < url.Length && char.IsDigit(url[k]); k++) num += url[k];
                var zc = Camera.main != null ? Camera.main.GetComponent<CityCamera>() : null;
                if (zc != null && int.TryParse(num, out int z)) zc.SetZoom(z);
            }
            if (url.Contains("prueba=garage-celular") || url.Contains("prueba=carrera-celular"))
            {
                TestMode = true;
                var st = url.Contains("estacion=auto") ? GarageStation.Car
                       : url.Contains("estacion=herramientas") ? GarageStation.Tools
                       : url.Contains("estacion=mesa") ? GarageStation.Workbench
                       : url.Contains("estacion=carreras") ? GarageStation.Races : GarageStation.Overview;
                StartCoroutine(SelfTest.RunGaragePhoneShots(this, url.Contains("prueba=carrera-celular"), st));
            }
            else if (url.Contains("prueba=carrera"))
            {
                TestMode = true;
                StartCoroutine(SelfTest.RunRaceTest(this));
            }
            else if (url.Contains("demo=valdoria"))
            {
                // Ciudad de muestra con todos los dibujos de Valdoria (no se guarda)
                TestMode = true;
                StartCoroutine(SelfTest.RunValdoriaDemo(this));
            }
            else if (url.Contains("demo=gemini"))
            {
                // Barrio de muestra con los dibujos nuevos de Gemini (no se guarda)
                TestMode = true;
                StartCoroutine(GeminiDemo.Run(this));
            }
        }

        /// <summary>
        /// Partidas viejas (mapa chico de 20 x 20): se pasan al mapa grande de Valdoria.
        /// Devuelve las monedas que se devolvieron por los kioscos (que ya no existen).
        /// </summary>
        static long MigrateSave(SaveData data)
        {
            if (data.version >= SaveData.CurrentVersion) return 0;
            long refund = CityManager.MigrateOldCity(data.buildings);
            if (data.world != null)
                foreach (var c in data.world.cities) refund += CityManager.MigrateOldCity(c.buildings);
            data.coins += refund;
            data.version = SaveData.CurrentVersion;
            Debug.Log("[Juego] Partida pasada al mapa de Valdoria");
            return refund;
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
            SaveSystem.Save(CreateSaveData());
        }

        /// <summary>Junta todo lo que se guarda de la partida.</summary>
        public SaveData CreateSaveData()
        {
            var data = new SaveData
            {
                coins = Wallet.Coins,
                gems = Wallet.Gems,
                playerLevel = Progress.Level,
                playerXp = Progress.Xp,
                ownedSkins = new System.Collections.Generic.List<string>(Cosmetics.OwnedSkins),
                cosmetics = Cosmetics.State,
                worldRegionId = World.Current.Id,
                world = World.State,
            };
            foreach (var b in City.Buildings) data.buildings.Add(b.ToSave());
            data.roads = City.Grid.StreetList(StreetKind.Road);
            data.fences = City.Grid.StreetList(StreetKind.Fence);
            return data;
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
