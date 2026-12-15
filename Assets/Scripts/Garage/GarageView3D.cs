using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JuegoApp
{
    /// <summary>
    /// El taller por dentro, en 3D (siguiendo el boceto de Toto "Taller de Valdoria"):
    /// paredes de ladrillo con zócalo de piedra y madera arriba, portón abierto a la nieve y las montañas,
    /// tu auto en el medio, el panel de herramientas a la izquierda y la mesa de trabajo a la derecha.
    ///
    /// Tocás una cosa (o un botón de la barra de abajo) y la cámara viaja hasta ahí y se abre su panel:
    /// - Auto: cambiar o comprar auto, pintura, rendimiento, faros y mejoras mecánicas.
    /// - Herramientas: comprar y equipar herramientas (cada una ayuda en algo).
    /// - Mesa de trabajo: fabricar piezas con monedas y repuestos.
    /// - Carreras: la cartelera de la pared izquierda.
    /// - Micro y avión: afuera, en la nieve.
    ///
    /// El garage se arma lejos de la ciudad (en la misma escena), igual que las carreras.
    /// </summary>
    public class GarageView3D : MonoBehaviour
    {
        static GarageView3D instance;
        public static bool IsOpen => instance != null && instance.visible;
        public static GarageStation CurrentStation => instance != null ? instance.station : GarageStation.Overview;

        static readonly Vector3 Origin = new Vector3(-5000, 0, 5000);

        // Colores del estilo "tarjeta de madera" del boceto
        static readonly Color CardColor = new Color(0.19f, 0.12f, 0.07f, 0.95f);
        static readonly Color SubCardColor = new Color(0f, 0f, 0f, 0.28f);
        static readonly Color BorderColor = new Color(0.47f, 0.33f, 0.23f, 1f);
        static readonly Color FrostColor = new Color(0.86f, 0.94f, 1f, 0.9f);
        static readonly Color Amber = new Color(0.99f, 0.9f, 0.66f);
        static readonly Color Muted = new Color(0.92f, 0.84f, 0.7f);
        static readonly Color Orange = new Color(0.85f, 0.47f, 0.1f);
        static readonly Color BuyGreen = new Color(0.16f, 0.58f, 0.32f);
        static readonly Color Disabled = new Color(0.33f, 0.28f, 0.24f);

        GarageInterior garage;
        bool visible;
        GarageStation station = GarageStation.Overview;
        CarDefinition viewing;     // El auto que mirás en la estación del auto (puede no ser tuyo)
        bool headlightsOn = true;
        float revTimer;

        Transform room, carSpot, carModel;
        readonly List<Light> headlights = new List<Light>();
        readonly List<Transform> flakes = new List<Transform>();
        Camera cam, bgCam;
        Camera cityCam;

        // Cámara
        Vector3 camPos, camLook;
        float yaw, yawTarget;
        Rect camRect = new Rect(0, 0, 1, 1);
        bool cameraPlaced;

        // Interfaz
        CanvasScaler scaler;
        GameObject canvasGo;
        RectTransform canvasRect, titleCard, moneyCard, sparesCard, exitBtn, nav, panel, toastRect;
        Text moneyText, sparesText, panelTitle, panelSubtitle, toastText, levelBadge;
        RectTransform content;
        ScrollRect scroll;
        readonly List<(GarageStation station, Button button)> navButtons = new List<(GarageStation, Button)>();
        readonly List<(Vector3 anchor, RectTransform rt, GarageStation station)> tags = new List<(Vector3, RectTransform, GarageStation)>();
        readonly List<Action> liveUpdates = new List<Action>();
        Text carTagText;
        float liveTimer, toastTimer;
        bool? lastPortrait;
        bool listening;

        // Toques
        bool pointerWasDown, gestureOverUI, gestureDrag;
        Vector2 gestureStart, lastPointer;

        // ================= Abrir y cerrar =================

        public static void Show(GarageInterior garage)
        {
            if (instance == null)
            {
                instance = new GameObject("GarageEn3D").AddComponent<GarageView3D>();
                instance.Build();
            }
            instance.Open(garage);
        }

        /// <summary>Oculta el garage sin volver a la ciudad (al empezar una carrera).</summary>
        public static void Suspend()
        {
            if (instance == null) return;
            instance.Listen(false);
            instance.SetVisible(false);
        }

        /// <summary>Cierra el garage y vuelve a la ciudad (también lo usa la prueba automática).</summary>
        public static void CloseIfOpen()
        {
            if (instance != null) instance.Close();
        }

        /// <summary>Lleva la cámara a una parte del taller y abre su panel.</summary>
        public static void GoTo(GarageStation s)
        {
            if (instance != null) instance.SetStation(s);
        }

        void Open(GarageInterior g)
        {
            Listen(false);
            garage = g;
            Listen(true);

            // Se apaga la ciudad mientras estás adentro (cámara, controles y botones de la ciudad)
            var gm = GameManager.Instance;
            var main = Camera.main;
            if (main != null && main != cam) { cityCam = main; cityCam.enabled = false; }
            if (gm != null && gm.Controller != null) gm.Controller.enabled = false;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(false);

            SetVisible(true);
            SetStation(station);
            Debug.Log("[Juego] Garage en 3D abierto");
        }

        void Listen(bool on)
        {
            if (on == listening || garage == null) return;
            listening = on;
            if (on) { garage.Changed += OnGarageChanged; GameEvents.Toast += ShowToast; }
            else { garage.Changed -= OnGarageChanged; GameEvents.Toast -= ShowToast; }
        }

        void Close()
        {
            GarageScreen.Hide();
            Listen(false);
            var gm = GameManager.Instance;
            if (cityCam != null) cityCam.enabled = true;
            if (gm != null && gm.Controller != null) gm.Controller.enabled = true;
            if (gm != null && gm.Hud != null) gm.Hud.gameObject.SetActive(true);
            if (instance == this) instance = null;
            Destroy(gameObject);
            GameEvents.RaiseCityChanged();
        }

        void SetVisible(bool v)
        {
            visible = v;
            room.gameObject.SetActive(v);
            cam.enabled = v;
            bgCam.enabled = v;
            canvasGo.SetActive(v);
            pointerWasDown = false;
        }

        void OnDestroy()
        {
            Listen(false);
            if (instance == this) instance = null;
            if (room != null) Destroy(room.gameObject);
        }

        void OnGarageChanged()
        {
            RebuildCar();
            RebuildPanel(true);
        }

        void SetStation(GarageStation s)
        {
            station = s;
            yawTarget = 0;
            if (s != GarageStation.Car || viewing == null || garage == null) viewing = garage != null ? garage.SelectedCar : null;
            Debug.Log("[Juego] Garage: " + s);
            RebuildCar();
            RebuildPanel(false);
            foreach (var (st, b) in navButtons)
                UIFactory.SetButtonColor(b, st == s ? Orange : new Color(0, 0, 0, 0.35f));
        }

        // ================= Armado del taller =================

        void Build()
        {
            room = new GameObject("Taller por dentro").transform;
            room.position = Origin;

            BuildOutside(room);
            BuildShell(room);
            BuildDecor(room);
            BuildTools(room);
            BuildWorkbench(room);
            BuildRaceBoard(room);
            BuildVehicles(room);

            carSpot = new GameObject("TuAuto").transform;
            carSpot.SetParent(room, false);
            carSpot.localPosition = new Vector3(0, 0, -0.5f);
            carSpot.localRotation = Quaternion.Euler(0, 202, 0);
            carModel = new GameObject("Modelo").transform;
            carModel.SetParent(carSpot, false);
            AddHotspot(carSpot.gameObject, GarageStation.Car, new Vector3(0, 0.9f, 0), new Vector3(2.4f, 1.8f, 4.6f));
            foreach (var x in new[] { -0.68f, 0.68f })
            {
                var l = new GameObject("Faro").AddComponent<Light>();
                l.transform.SetParent(carSpot, false);
                l.transform.localPosition = new Vector3(x, 0.74f, 2.3f);
                l.transform.localRotation = Quaternion.Euler(12, 0, 0);
                l.type = LightType.Spot;
                l.spotAngle = 55;
                l.range = 11;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.92f, 0.7f);
                headlights.Add(l);
            }

            // Luces cálidas del taller
            AddPointLight(new Vector3(0, 4.8f, -0.5f), new Color(1f, 0.85f, 0.6f), 1.1f, 16f);
            AddPointLight(new Vector3(-2.55f, 3.05f, 4.5f), new Color(1f, 0.8f, 0.45f), 1f, 6.5f);
            AddPointLight(new Vector3(3.15f, 3.05f, 4.5f), new Color(1f, 0.8f, 0.45f), 1f, 6.5f);

            // Todo el taller sin sombras y poco brillo (estilo pintado, y más liviano para el celular)
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r.material.HasProperty("_Glossiness")) r.material.SetFloat("_Glossiness", 0.12f);
            }

            // Cámaras: una de fondo que limpia la pantalla y la del taller (que a veces usa solo una parte)
            var bgGo = new GameObject("FondoGarage");
            bgGo.transform.SetParent(transform, false);
            bgCam = bgGo.AddComponent<Camera>();
            bgCam.cullingMask = 0;
            bgCam.depth = 50;
            bgCam.clearFlags = CameraClearFlags.SolidColor;
            bgCam.backgroundColor = new Color(0.08f, 0.05f, 0.03f);

            var camGo = new GameObject("CamaraGarage");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.depth = 51;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.86f, 0.92f, 1f);

            BuildUI();
        }

        void AddPointLight(Vector3 pos, Color c, float intensity, float range)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(room, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default)
            => BuildingVisuals.Part(t, parent, pos, scale, c, euler);

        /// <summary>Un cubo con textura repetida (tiling = cuántas veces se repite).</summary>
        static GameObject T(Transform parent, Vector3 pos, Vector3 scale, Texture2D tex, Vector2 tiling, Color? tint = null)
        {
            var g = BuildingVisuals.Part(PrimitiveType.Cube, parent, pos, scale, tint ?? Color.white);
            var m = g.GetComponent<Renderer>().material;
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
            return g;
        }

        static GameObject ConePart(Transform parent, Vector3 pos, float radius, float height, Color c)
        {
            var g = BuildingVisuals.Part(PrimitiveType.Cube, parent, pos, new Vector3(radius * 2f, height, radius * 2f), c);
            g.GetComponent<MeshFilter>().sharedMesh = GarageTextures.Cone;
            return g;
        }

        void AddHotspot(GameObject go, GarageStation s, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            go.AddComponent<GarageHotspot>().Station = s;
        }

        /// <summary>Afuera: nieve, montañas, pinos y copos cayendo (se ve por el portón y la ventana).</summary>
        void BuildOutside(Transform r)
        {
            var o = new GameObject("Afuera").transform;
            o.SetParent(r, false);
            T(o, new Vector3(0, -0.06f, 26f), new Vector3(90f, 0.1f, 42f), GarageTextures.Snow, new Vector2(20, 10));
            T(o, new Vector3(0, -0.07f, -17f), new Vector3(90f, 0.1f, 20f), GarageTextures.Snow, new Vector2(20, 5)); // nieve adelante del garage
            var rock = new Color(0.46f, 0.52f, 0.6f);
            var snowCap = new Color(0.9f, 0.94f, 0.98f);
            foreach (var (x, z, rad, h) in new[] { (-18f, 48f, 14f, 20f), (-2f, 56f, 18f, 26f), (16f, 50f, 15f, 21f), (32f, 44f, 12f, 16f), (-32f, 42f, 12f, 15f), (6f, 40f, 9f, 11f) })
            {
                ConePart(o, new Vector3(x, 0, z), rad, h, rock);
                ConePart(o, new Vector3(x, h * 0.55f, z), rad * 0.46f, h * 0.46f, snowCap);
            }
            var pine = new Color(0.16f, 0.36f, 0.26f);
            foreach (var (x, z, s) in new[] { (-6f, 13f, 1.3f), (-3.5f, 17f, 1f), (5f, 12f, 1.2f), (8f, 16f, 1.5f), (2.5f, 21f, 1f), (-9f, 19f, 1.4f), (11f, 22f, 1.1f), (-1f, 26f, 1.3f) })
            {
                var p = new GameObject("Pino").transform;
                p.SetParent(o, false);
                p.localPosition = new Vector3(x, 0, z);
                p.localScale = Vector3.one * s;
                P(PrimitiveType.Cylinder, p, new Vector3(0, 0.4f, 0), new Vector3(0.3f, 0.4f, 0.3f), new Color(0.4f, 0.26f, 0.15f));
                for (int i = 0; i < 3; i++)
                    ConePart(p, new Vector3(0, 0.7f + i * 0.9f, 0), 1.3f - i * 0.3f, 1.6f, pine);
                ConePart(p, new Vector3(0, 2.75f, 0), 0.38f, 0.5f, snowCap);
            }
            // Copos de nieve
            for (int i = 0; i < 70; i++)
            {
                float rx = (Hash01(i, 1) - 0.5f) * 20f, ry = Hash01(i, 2) * 9f, rz = 5.6f + Hash01(i, 3) * 14f;
                var f = P(PrimitiveType.Sphere, o, new Vector3(rx, ry, rz), Vector3.one * 0.09f, Color.white).transform;
                flakes.Add(f);
            }
        }

        static float Hash01(int i, int k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f, 1f);

        /// <summary>Piso, paredes (piedra, ladrillo y madera), portón abierto, ventana, vigas y techo.</summary>
        void BuildShell(Transform r)
        {
            T(r, new Vector3(0, -0.05f, -0.9f), new Vector3(15.4f, 0.1f, 12.4f), GarageTextures.Floor, new Vector2(4, 3.5f));
            // Alfombra de trabajo gris oscuro bajo el auto
            P(PrimitiveType.Cube, r, new Vector3(0, 0.012f, -0.5f), new Vector3(3.2f, 0.025f, 4.9f), new Color(0.28f, 0.33f, 0.41f), new Vector3(0, 22, 0));
            // Nieve en la entrada del portón y en el borde de adelante
            T(r, new Vector3(0.3f, 0.025f, 4.85f), new Vector3(5.6f, 0.06f, 1.8f), GarageTextures.Snow, new Vector2(3, 1));
            T(r, new Vector3(0, 0.025f, -7.0f), new Vector3(15.2f, 0.07f, 1.0f), GarageTextures.Snow, new Vector2(6, 1));

            // Paredes de los costados: zócalo de piedra, ladrillo y madera arriba
            foreach (var x in new[] { -7.5f, 7.5f })
                WallLayers(r, new Vector3(x, 0, -0.9f), new Vector3(0.45f, 0, 12.2f), 12.2f);
            // Pared del fondo, a los dos lados del portón
            WallLayers(r, new Vector3(-4.8f, 0, 5.2f), new Vector3(5.4f, 0, 0.5f), 5.4f);
            WallLayers(r, new Vector3(5.15f, 0, 5.2f), new Vector3(4.9f, 0, 0.5f), 4.9f);
            T(r, new Vector3(0.3f, 5.4f, 5.2f), new Vector3(5.2f, 1.6f, 0.5f), GarageTextures.Wood, new Vector2(2.5f, 1));

            // Portón abierto: postes y dintel de roble con nieve encima
            T(r, new Vector3(-2.15f, 2.3f, 5.2f), new Vector3(0.38f, 4.6f, 0.64f), GarageTextures.Wood, new Vector2(0.3f, 2));
            T(r, new Vector3(2.75f, 2.3f, 5.2f), new Vector3(0.38f, 4.6f, 0.64f), GarageTextures.Wood, new Vector2(0.3f, 2));
            T(r, new Vector3(0.3f, 4.6f, 5.2f), new Vector3(5.4f, 0.4f, 0.68f), GarageTextures.Wood, new Vector2(2.5f, 0.3f));
            P(PrimitiveType.Cube, r, new Vector3(0.3f, 4.86f, 5.32f), new Vector3(5.35f, 0.16f, 0.48f), new Color(0.93f, 0.96f, 1f));

            // Ventana iluminada con nieve en el alféizar
            T(r, new Vector3(4.5f, 2.55f, 4.95f), new Vector3(1.45f, 1.25f, 0.1f), GarageTextures.Wood, new Vector2(0.6f, 0.5f));
            P(PrimitiveType.Cube, r, new Vector3(4.5f, 2.55f, 4.9f), new Vector3(1.18f, 0.98f, 0.04f), new Color(1f, 0.9f, 0.55f));
            P(PrimitiveType.Cube, r, new Vector3(4.5f, 2.55f, 4.88f), new Vector3(0.06f, 0.98f, 0.04f), new Color(0.45f, 0.28f, 0.14f));
            P(PrimitiveType.Cube, r, new Vector3(4.5f, 1.94f, 4.8f), new Vector3(1.55f, 0.12f, 0.25f), new Color(0.93f, 0.96f, 1f));

            // Vigas del techo y techo de tablas
            foreach (var z in new[] { 4.8f, 1.5f, -1.8f, -5.0f })
                T(r, new Vector3(0, 5.85f, z), new Vector3(15.2f, 0.34f, 0.34f), GarageTextures.Wood, new Vector2(6, 0.2f));
            T(r, new Vector3(0, 6.15f, -0.9f), new Vector3(15.6f, 0.25f, 12.6f), GarageTextures.Wood, new Vector2(6, 5));

            // Faroles a los lados del portón
            foreach (var x in new[] { -2.55f, 3.15f })
            {
                P(PrimitiveType.Cube, r, new Vector3(x, 3.3f, 4.85f), new Vector3(0.12f, 0.12f, 0.35f), new Color(0.18f, 0.16f, 0.15f));
                P(PrimitiveType.Cylinder, r, new Vector3(x, 3.08f, 4.72f), new Vector3(0.28f, 0.16f, 0.28f), new Color(1f, 0.95f, 0.55f));
            }
        }

        /// <summary>Una pared de tres capas: piedra abajo, ladrillo al medio y madera arriba.</summary>
        static void WallLayers(Transform r, Vector3 center, Vector3 size, float length)
        {
            T(r, new Vector3(center.x, 0.575f, center.z), new Vector3(size.x, 1.15f, size.z), GarageTextures.Stone, new Vector2(length / 2.2f, 1));
            T(r, new Vector3(center.x, 2.525f, center.z), new Vector3(size.x * 0.97f, 2.75f, size.z * 0.98f), GarageTextures.Brick, new Vector2(length / 1.6f, 2.75f / 1.6f));
            T(r, new Vector3(center.x, 5.05f, center.z), new Vector3(size.x, 2.3f, size.z), GarageTextures.Wood, new Vector2(length / 2.4f, 1.2f));
        }

        /// <summary>Neumáticos de invierno apilados, barriles de aceite, cajones y un gato hidráulico.</summary>
        void BuildDecor(Transform r)
        {
            var tire = new Color(0.17f, 0.19f, 0.21f);
            var rim = new Color(0.82f, 0.84f, 0.86f);
            foreach (var (x, z, n) in new[] { (-6.1f, 1.4f, 4), (-5.3f, 2.0f, 3), (6.1f, 0.6f, 3) })
            {
                for (int i = 0; i < n; i++)
                    P(PrimitiveType.Cylinder, r, new Vector3(x, 0.14f + i * 0.28f, z), new Vector3(1.05f, 0.13f, 1.05f), tire);
                P(PrimitiveType.Cylinder, r, new Vector3(x, 0.15f + (n - 1) * 0.28f, z), new Vector3(0.55f, 0.135f, 0.55f), rim);
                P(PrimitiveType.Cylinder, r, new Vector3(x, 0.29f + (n - 1) * 0.28f, z), new Vector3(0.9f, 0.012f, 0.9f), new Color(0.93f, 0.96f, 1f));
            }
            P(PrimitiveType.Cylinder, r, new Vector3(-6.2f, 0.48f, 3.5f), new Vector3(0.66f, 0.48f, 0.66f), new Color(0.78f, 0.2f, 0.17f));
            P(PrimitiveType.Cylinder, r, new Vector3(-5.45f, 0.48f, 4.05f), new Vector3(0.66f, 0.48f, 0.66f), new Color(0.15f, 0.39f, 0.92f));
            foreach (var (x, y, z, s) in new[] { (6.1f, 0.31f, 2.1f, 0.62f), (6.2f, 0.86f, 2.05f, 0.48f), (5.4f, 0.28f, 2.35f, 0.56f) })
                T(r, new Vector3(x, y, z), Vector3.one * s, GarageTextures.Wood, new Vector2(0.4f, 0.4f));
            // Gato hidráulico rojo al lado del auto
            P(PrimitiveType.Cube, r, new Vector3(2.1f, 0.11f, -1.85f), new Vector3(0.28f, 0.14f, 0.68f), new Color(0.78f, 0.2f, 0.17f), new Vector3(0, -29, 0));
            P(PrimitiveType.Cylinder, r, new Vector3(2.3f, 0.5f, -1.5f), new Vector3(0.04f, 0.48f, 0.04f), rim, new Vector3(-35, -29, 0));
        }

        /// <summary>Estación 2: cajonera roja y tablero amarillo con herramientas colgadas (pared del fondo, izquierda).</summary>
        void BuildTools(Transform r)
        {
            var t = new GameObject("PanelDeHerramientas").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(-4.25f, 0, 4.85f);
            var red = new Color(0.78f, 0.2f, 0.17f);
            var chrome = new Color(0.82f, 0.84f, 0.87f);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.59f, -0.26f), new Vector3(2.7f, 1.18f, 0.78f), red);
            for (int row = 0; row < 4; row++)
                foreach (var x in new[] { -0.62f, 0.62f })
                    P(PrimitiveType.Cube, t, new Vector3(x, 0.26f + row * 0.24f, -0.67f), new Vector3(1.05f, 0.045f, 0.06f), chrome);
            T(t, new Vector3(0, 2.28f, -0.02f), new Vector3(2.75f, 1.8f, 0.09f), GarageTextures.Pegboard, new Vector2(4, 3));
            T(t, new Vector3(0, 3.2f, -0.04f), new Vector3(2.88f, 0.1f, 0.14f), GarageTextures.Wood, new Vector2(1, 0.1f));
            // Llaves de distintos tamaños
            for (int i = 0; i < 6; i++)
                P(PrimitiveType.Cube, t, new Vector3(-1.05f + i * 0.16f, 2.68f - i * 0.02f, -0.1f), new Vector3(0.065f, 0.36f + i * 0.05f, 0.035f), chrome);
            // Destornilladores
            var grips = new[] { new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.75f, 0.15f), new Color(0.2f, 0.45f, 0.85f), new Color(0.2f, 0.6f, 0.3f) };
            for (int i = 0; i < 4; i++)
            {
                P(PrimitiveType.Cylinder, t, new Vector3(0.15f + i * 0.14f, 2.78f, -0.1f), new Vector3(0.076f, 0.095f, 0.076f), grips[i]);
                P(PrimitiveType.Cylinder, t, new Vector3(0.15f + i * 0.14f, 2.56f, -0.1f), new Vector3(0.024f, 0.125f, 0.024f), chrome);
            }
            // Serrucho, martillo y taladro
            P(PrimitiveType.Cube, t, new Vector3(-0.62f, 1.88f, -0.1f), new Vector3(0.68f, 0.13f, 0.015f), chrome);
            T(t, new Vector3(-0.98f, 1.88f, -0.11f), new Vector3(0.16f, 0.18f, 0.04f), GarageTextures.Wood, new Vector2(0.1f, 0.1f));
            T(t, new Vector3(0.0f, 2.0f, -0.1f), new Vector3(0.05f, 0.42f, 0.04f), GarageTextures.Wood, new Vector2(0.1f, 0.2f));
            P(PrimitiveType.Cube, t, new Vector3(0.0f, 2.22f, -0.1f), new Vector3(0.22f, 0.08f, 0.06f), new Color(0.3f, 0.32f, 0.35f));
            P(PrimitiveType.Cube, t, new Vector3(0.85f, 1.95f, -0.11f), new Vector3(0.32f, 0.14f, 0.1f), new Color(0.95f, 0.6f, 0.1f));
            P(PrimitiveType.Cube, t, new Vector3(0.8f, 1.8f, -0.11f), new Vector3(0.09f, 0.22f, 0.09f), new Color(0.25f, 0.27f, 0.3f));
            AddHotspot(t.gameObject, GarageStation.Tools, new Vector3(0, 1.65f, -0.4f), new Vector3(3.0f, 3.3f, 1.2f));
        }

        /// <summary>Estación 3: mesa de trabajo de roble con morsa, planos, turbo y lámpara (fondo, derecha).</summary>
        void BuildWorkbench(Transform r)
        {
            var t = new GameObject("MesaDeTrabajo").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(4.3f, 0, 3.45f);
            var iron = new Color(0.22f, 0.22f, 0.24f);
            T(t, new Vector3(0, 1.05f, 0), new Vector3(2.85f, 0.16f, 1.28f), GarageTextures.Wood, new Vector2(1.2f, 0.5f));
            foreach (var x in new[] { -1.3f, 1.3f })
                foreach (var z in new[] { -0.52f, 0.52f })
                    P(PrimitiveType.Cube, t, new Vector3(x, 0.5f, z), new Vector3(0.12f, 1.0f, 0.12f), iron);
            T(t, new Vector3(0, 0.28f, 0), new Vector3(2.55f, 0.07f, 1.08f), GarageTextures.Wood, new Vector2(1.2f, 0.5f));
            // Morsa azul
            P(PrimitiveType.Cube, t, new Vector3(-1.1f, 1.24f, -0.36f), new Vector3(0.3f, 0.24f, 0.36f), new Color(0.2f, 0.4f, 0.75f));
            P(PrimitiveType.Cylinder, t, new Vector3(-1.1f, 1.24f, -0.6f), new Vector3(0.04f, 0.2f, 0.04f), new Color(0.82f, 0.84f, 0.87f), new Vector3(90, 0, 0));
            // Planos azules
            T(t, new Vector3(-0.2f, 1.14f, -0.08f), new Vector3(0.98f, 0.015f, 0.7f), GarageTextures.Blueprint, Vector2.one);
            // Caja de herramientas roja
            P(PrimitiveType.Cube, t, new Vector3(0.86f, 1.31f, 0.25f), new Vector3(0.75f, 0.36f, 0.38f), new Color(0.78f, 0.2f, 0.17f));
            P(PrimitiveType.Cube, t, new Vector3(0.86f, 1.52f, 0.25f), new Vector3(0.4f, 0.05f, 0.05f), new Color(0.82f, 0.84f, 0.87f));
            // Turbo de bronce
            P(PrimitiveType.Cylinder, t, new Vector3(0.32f, 1.27f, -0.25f), new Vector3(0.4f, 0.08f, 0.4f), new Color(0.78f, 0.55f, 0.25f), new Vector3(90, 0, 0));
            P(PrimitiveType.Cylinder, t, new Vector3(0.32f, 1.27f, -0.25f), new Vector3(0.16f, 0.12f, 0.16f), new Color(0.3f, 0.3f, 0.32f), new Vector3(90, 0, 0));
            // Lámpara articulada encendida
            P(PrimitiveType.Cylinder, t, new Vector3(-1.15f, 1.44f, 0.35f), new Vector3(0.04f, 0.32f, 0.04f), iron);
            P(PrimitiveType.Cylinder, t, new Vector3(-0.9f, 1.8f, 0.3f), new Vector3(0.04f, 0.3f, 0.04f), iron, new Vector3(0, 0, -60));
            P(PrimitiveType.Sphere, t, new Vector3(-0.62f, 1.82f, 0.25f), new Vector3(0.24f, 0.18f, 0.24f), new Color(1f, 0.9f, 0.55f));
            AddHotspot(t.gameObject, GarageStation.Workbench, new Vector3(0, 1.0f, 0), new Vector3(3.0f, 2.2f, 1.5f));
        }

        /// <summary>Cartelera de carreras en la pared izquierda: mapa del circuito, bandera a cuadros y trofeo.</summary>
        void BuildRaceBoard(Transform r)
        {
            var t = new GameObject("Carreras").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(-7.2f, 0, 2.5f);
            t.localRotation = Quaternion.Euler(0, -90, 0); // lo de adelante (z negativo) mira hacia el centro del taller
            T(t, new Vector3(0, 2.6f, 0.02f), new Vector3(3.2f, 2.0f, 0.06f), GarageTextures.Wood, new Vector2(1.2f, 0.8f));
            P(PrimitiveType.Cube, t, new Vector3(0, 2.6f, 0), new Vector3(2.9f, 1.7f, 0.06f), new Color(0.15f, 0.36f, 0.24f));
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var p = new Vector3(Mathf.Cos(a) * 1.0f, 2.6f + Mathf.Sin(a) * 0.5f, -0.05f);
                float ang = Mathf.Atan2(Mathf.Cos(a) * 0.5f, -Mathf.Sin(a) * 1.0f) * Mathf.Rad2Deg;
                P(PrimitiveType.Cube, t, p, new Vector3(0.34f, 0.08f, 0.03f), new Color(0.9f, 0.9f, 0.9f), new Vector3(0, 0, ang));
            }
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 2; y++)
                    P(PrimitiveType.Cube, t, new Vector3(-1.1f + x * 0.16f, 3.25f - y * 0.16f, -0.06f), new Vector3(0.16f, 0.16f, 0.02f),
                        (x + y) % 2 == 0 ? Color.white : new Color(0.1f, 0.1f, 0.1f));
            // Estante con trofeo
            T(t, new Vector3(0, 1.3f, -0.2f), new Vector3(1.6f, 0.08f, 0.4f), GarageTextures.Wood, new Vector2(0.6f, 0.2f));
            P(PrimitiveType.Cylinder, t, new Vector3(0.4f, 1.42f, -0.2f), new Vector3(0.2f, 0.06f, 0.2f), UIFactory.Gold);
            P(PrimitiveType.Sphere, t, new Vector3(0.4f, 1.66f, -0.2f), new Vector3(0.32f, 0.36f, 0.32f), UIFactory.Gold);
            P(PrimitiveType.Cube, t, new Vector3(-0.4f, 1.5f, -0.2f), new Vector3(0.3f, 0.36f, 0.06f), new Color(0.85f, 0.85f, 0.88f));
            AddHotspot(t.gameObject, GarageStation.Races, new Vector3(0, 2.2f, -0.2f), new Vector3(3.3f, 2.8f, 0.8f));
        }

        /// <summary>Afuera del portón, en la nieve: el micro y un avión chiquito.</summary>
        void BuildVehicles(Transform r)
        {
            var t = new GameObject("MicroYAvion").transform;
            t.SetParent(r, false);
            t.localPosition = new Vector3(0.3f, 0, 11f);
            var bus = new Color(0.95f, 0.75f, 0.15f);
            var win = new Color(0.6f, 0.8f, 0.95f);
            P(PrimitiveType.Cube, t, new Vector3(0, 1.25f, 0), new Vector3(5.2f, 1.9f, 2.1f), bus);
            P(PrimitiveType.Cube, t, new Vector3(0, 2.22f, 0), new Vector3(5.1f, 0.08f, 2.0f), new Color(0.93f, 0.96f, 1f));
            for (int i = 0; i < 5; i++)
                P(PrimitiveType.Cube, t, new Vector3(-2f + i * 0.95f, 1.6f, -1.06f), new Vector3(0.75f, 0.55f, 0.02f), win);
            foreach (var x in new[] { -1.7f, 1.7f })
                foreach (var z in new[] { -1.0f, 1.0f })
                    P(PrimitiveType.Cylinder, t, new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.12f, 0.8f), new Color(0.12f, 0.12f, 0.14f), new Vector3(90, 0, 0));
            // Avioneta
            var plane = new GameObject("Avion").transform;
            plane.SetParent(t, false);
            plane.localPosition = new Vector3(2.8f, 0, 5f);
            plane.localRotation = Quaternion.Euler(0, -30, 0);
            P(PrimitiveType.Cylinder, plane, new Vector3(0, 1.0f, 0), new Vector3(0.7f, 1.6f, 0.7f), Color.white, new Vector3(90, 0, 0));
            P(PrimitiveType.Cube, plane, new Vector3(0, 1.05f, 0.2f), new Vector3(4.2f, 0.1f, 0.8f), new Color(0.2f, 0.45f, 0.85f));
            P(PrimitiveType.Cube, plane, new Vector3(0, 1.5f, -1.4f), new Vector3(0.1f, 0.8f, 0.5f), new Color(0.2f, 0.45f, 0.85f));
            P(PrimitiveType.Cube, plane, new Vector3(0, 1.1f, -1.4f), new Vector3(1.4f, 0.08f, 0.4f), new Color(0.2f, 0.45f, 0.85f));
            AddHotspot(t.gameObject, GarageStation.Vehicles, new Vector3(0, 1.2f, 0), new Vector3(5.4f, 2.5f, 2.4f));
        }

        /// <summary>Dibuja el auto que estás mirando (tu auto elegido, o uno en venta en la estación del auto).</summary>
        void RebuildCar()
        {
            if (garage == null || carModel == null) return;
            foreach (Transform c in carModel) Destroy(c.gameObject);
            var car = viewing ?? garage.SelectedCar;
            if (car == null) return;
            bool owned = garage.Owns(car);
            var paint = owned ? garage.PaintOf(car) : null;
            var color = owned ? garage.CarColor(car) : Color.Lerp(car.Color, new Color(0.55f, 0.55f, 0.58f), 0.35f);
            RaceCar.BuildVisual(carModel, color, false, paint != null && paint.Stripe);
            foreach (var rend in carModel.GetComponentsInChildren<Renderer>())
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (carTagText != null) carTagText.text = car.DisplayName.ToUpperInvariant();
        }

        // ================= Interfaz =================

        void BuildUI()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("InterfazGarage3D");
            canvas.sortingOrder = 15; // debajo de los menús viejos del garage (20)
            canvas.transform.SetParent(transform, false);
            canvasGo = canvas.gameObject;
            canvasRect = (RectTransform)canvas.transform;
            scaler = canvas.GetComponent<CanvasScaler>();
            var root = canvas.transform;

            // Etiquetas que flotan arriba de cada cosa (solo en la vista general)
            AddTag("COUPÉ DEPORTIVA", new Vector3(0, 2.3f, -0.5f), GarageStation.Car, out carTagText);
            AddTag("PANEL DE HERRAMIENTAS", new Vector3(-4.25f, 3.55f, 4.6f), GarageStation.Tools, out _);
            AddTag("MESA DE TRABAJO", new Vector3(4.3f, 2.25f, 3.2f), GarageStation.Workbench, out _);
            AddTag("CARRERAS", new Vector3(-7.0f, 3.9f, 2.5f), GarageStation.Races, out _);
            AddTag("MICRO Y AVIÓN", new Vector3(0.3f, 2.9f, 10.5f), GarageStation.Vehicles, out _);

            // Arriba a la izquierda: el cartel del taller
            titleCard = Card("Titulo", root);
            var t1 = UIFactory.Label("Nombre", titleCard, "TALLER DE VALDORIA", 24, Amber);
            t1.fontStyle = FontStyle.Bold;
            t1.rectTransform.anchorMin = new Vector2(0, 0.45f);
            t1.rectTransform.anchorMax = new Vector2(1, 1);
            t1.rectTransform.offsetMin = new Vector2(16, 0);
            t1.rectTransform.offsetMax = new Vector2(-90, -6);
            t1.resizeTextForBestFit = true; t1.resizeTextMinSize = 14; t1.resizeTextMaxSize = 24;
            var badge = UIFactory.Panel("Nivel", titleCard, new Color(0.3f, 0.55f, 0.8f, 0.35f));
            ((RectTransform)badge.transform).Place(new Vector2(1, 1), new Vector2(-12, -10), new Vector2(74, 28));
            levelBadge = UIFactory.Label("Texto", badge.transform, "NV. 1", 16, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleCenter);
            levelBadge.rectTransform.Stretch();
            var t2 = UIFactory.Label("Ayuda", titleCard, "Tocá el auto, el panel de herramientas o la mesa de trabajo", 16, Muted);
            t2.rectTransform.anchorMin = new Vector2(0, 0);
            t2.rectTransform.anchorMax = new Vector2(1, 0.45f);
            t2.rectTransform.offsetMin = new Vector2(16, 6);
            t2.rectTransform.offsetMax = new Vector2(-12, 0);
            t2.resizeTextForBestFit = true; t2.resizeTextMinSize = 11; t2.resizeTextMaxSize = 16;

            // Arriba a la derecha: monedas, repuestos y salir
            moneyCard = Card("Monedas", root);
            moneyText = CardValue(moneyCard, "MONEDAS", UIFactory.Gold);
            sparesCard = Card("Repuestos", root);
            sparesText = CardValue(sparesCard, "REPUESTOS", new Color(0.6f, 0.85f, 1f));
            var exit = UIFactory.Button("Salir", root, "Salir", new Color(0.6f, 0.2f, 0.15f), Close, 20);
            exit.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            exitBtn = (RectTransform)exit.transform;
            var exitOutline = exit.gameObject.AddComponent<Outline>();
            exitOutline.effectColor = BorderColor;
            exitOutline.effectDistance = new Vector2(2, -2);

            // Abajo: barra con las estaciones
            nav = Card("Barra", root);
            var navRow = UIFactory.Rect("Botones", nav);
            navRow.Stretch(6);
            navRow.offsetMax = new Vector2(-6, -9);
            UIFactory.Horizontal(navRow.gameObject, 6, 0).childForceExpandWidth = true;
            foreach (var (s, label) in new[] { (GarageStation.Overview, "Vista general"), (GarageStation.Car, "Auto"), (GarageStation.Tools, "Herramientas"),
                                               (GarageStation.Workbench, "Mesa de trabajo"), (GarageStation.Races, "Carreras") })
            {
                var st = s;
                var b = UIFactory.Button("Ir_" + s, navRow, label, new Color(0, 0, 0, 0.35f), () => SetStation(st), 18);
                var bt = b.GetComponentInChildren<Text>();
                bt.fontStyle = FontStyle.Bold;
                bt.color = Amber;
                bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 11; bt.resizeTextMaxSize = 18;
                navButtons.Add((s, b));
            }

            // Panel de la estación (a la derecha en la compu, abajo en el celular parado)
            panel = Card("Panel", root);
            var head = UIFactory.Panel("Encabezado", panel, new Color(0, 0, 0, 0.25f));
            head.rectTransform.anchorMin = new Vector2(0, 1);
            head.rectTransform.anchorMax = new Vector2(1, 1);
            head.rectTransform.pivot = new Vector2(0.5f, 1);
            head.rectTransform.offsetMin = new Vector2(0, -78);
            head.rectTransform.offsetMax = new Vector2(0, -4);
            var dot = UIFactory.Panel("Punto", head.transform, new Color(0.98f, 0.75f, 0.2f));
            ((RectTransform)dot.transform).Place(new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(12, 12));
            panelTitle = UIFactory.Label("Titulo", head.transform, "", 24, Amber);
            panelTitle.fontStyle = FontStyle.Bold;
            panelTitle.rectTransform.anchorMin = new Vector2(0, 0.45f);
            panelTitle.rectTransform.anchorMax = new Vector2(1, 1);
            panelTitle.rectTransform.offsetMin = new Vector2(40, 0);
            panelTitle.rectTransform.offsetMax = new Vector2(-70, -4);
            panelTitle.resizeTextForBestFit = true; panelTitle.resizeTextMinSize = 14; panelTitle.resizeTextMaxSize = 24;
            panelSubtitle = UIFactory.Label("Subtitulo", head.transform, "", 16, Muted);
            panelSubtitle.supportRichText = true;
            panelSubtitle.rectTransform.anchorMin = new Vector2(0, 0);
            panelSubtitle.rectTransform.anchorMax = new Vector2(1, 0.45f);
            panelSubtitle.rectTransform.offsetMin = new Vector2(40, 4);
            panelSubtitle.rectTransform.offsetMax = new Vector2(-70, 0);
            panelSubtitle.resizeTextForBestFit = true; panelSubtitle.resizeTextMinSize = 11; panelSubtitle.resizeTextMaxSize = 16;
            var x = UIFactory.Button("Cerrar", head.transform, "X", new Color(0.3f, 0.16f, 0.08f), () => SetStation(GarageStation.Overview), 22);
            ((RectTransform)x.transform).Place(new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(50, 50));
            x.GetComponentInChildren<Text>().color = Amber;

            var viewport = UIFactory.Rect("Vista", panel);
            viewport.Stretch();
            viewport.offsetMin = new Vector2(10, 10);
            viewport.offsetMax = new Vector2(-10, -84);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            content = UIFactory.Rect("Contenido", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            UIFactory.Vertical(content.gameObject, 10, 4);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            // Avisos ("¡Compraste...!")
            var toast = Card("Aviso", root);
            toastRect = toast;
            toastText = UIFactory.Label("Texto", toast, "", 20, Amber, TextAnchor.MiddleCenter);
            toastText.rectTransform.Stretch(10);
            toastText.resizeTextForBestFit = true; toastText.resizeTextMinSize = 12; toastText.resizeTextMaxSize = 20;
            toast.gameObject.SetActive(false);
        }

        /// <summary>Tarjeta marrón oscuro con borde de madera y una línea de escarcha arriba (estilo del boceto).</summary>
        RectTransform Card(string name, Transform parent)
        {
            var img = UIFactory.Panel(name, parent, CardColor);
            var o = img.gameObject.AddComponent<Outline>();
            o.effectColor = BorderColor;
            o.effectDistance = new Vector2(2, -2);
            var frost = UIFactory.Panel("Escarcha", img.transform, FrostColor);
            frost.raycastTarget = false;
            frost.rectTransform.anchorMin = new Vector2(0, 1);
            frost.rectTransform.anchorMax = new Vector2(1, 1);
            frost.rectTransform.pivot = new Vector2(0.5f, 1);
            frost.rectTransform.offsetMin = new Vector2(8, -3);
            frost.rectTransform.offsetMax = new Vector2(-8, 0);
            return img.rectTransform;
        }

        Text CardValue(RectTransform card, string caption, Color color)
        {
            var c = UIFactory.Label("Leyenda", card, caption, 12, Muted, TextAnchor.UpperLeft);
            c.rectTransform.Stretch();
            c.rectTransform.offsetMin = new Vector2(12, 0);
            c.rectTransform.offsetMax = new Vector2(-6, -6);
            var v = UIFactory.Label("Valor", card, "", 24, color, TextAnchor.LowerLeft);
            v.fontStyle = FontStyle.Bold;
            v.rectTransform.Stretch();
            v.rectTransform.offsetMin = new Vector2(12, 4);
            v.rectTransform.offsetMax = new Vector2(-6, -16);
            v.resizeTextForBestFit = true; v.resizeTextMinSize = 12; v.resizeTextMaxSize = 24;
            return v;
        }

        void AddTag(string text, Vector3 anchor, GarageStation s, out Text label)
        {
            var b = UIFactory.Button("Cartel_" + s, canvasRect, "", CardColor, () => SetStation(s), 18);
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = BorderColor;
            o.effectDistance = new Vector2(2, -2);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(Mathf.Max(120, text.Length * 12 + 56), 42);
            var dot = UIFactory.Panel("Punto", rt, new Color(0.98f, 0.75f, 0.2f));
            dot.raycastTarget = false;
            ((RectTransform)dot.transform).Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(10, 10));
            label = b.GetComponentInChildren<Text>();
            label.text = text;
            label.fontStyle = FontStyle.Bold;
            label.color = Amber;
            label.rectTransform.offsetMin = new Vector2(24, 2);
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 10; label.resizeTextMaxSize = 18;
            tags.Add((anchor, rt, s));
        }

        bool Portrait => canvasRect != null && canvasRect.rect.height > canvasRect.rect.width;

        /// <summary>Acomoda la interfaz según la pantalla: compu (acostada) o celular parado.</summary>
        void ApplyLayout(bool portrait)
        {
            lastPortrait = portrait;
            if (portrait)
            {
                titleCard.anchorMin = new Vector2(0, 1); titleCard.anchorMax = new Vector2(1, 1); titleCard.pivot = new Vector2(0.5f, 1);
                titleCard.offsetMin = new Vector2(12, -88); titleCard.offsetMax = new Vector2(-12, -12);
                moneyCard.Place(new Vector2(0, 1), new Vector2(12, -100), new Vector2(230, 62));
                sparesCard.Place(new Vector2(0, 1), new Vector2(254, -100), new Vector2(170, 62));
                exitBtn.Place(new Vector2(1, 1), new Vector2(-12, -100), new Vector2(150, 62));
                nav.anchorMin = new Vector2(0, 0); nav.anchorMax = new Vector2(1, 0); nav.pivot = new Vector2(0.5f, 0);
                nav.offsetMin = new Vector2(12, 12); nav.offsetMax = new Vector2(-12, 100);
                panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(1, 0.5f); panel.pivot = new Vector2(0.5f, 0);
                panel.offsetMin = new Vector2(12, 112); panel.offsetMax = new Vector2(-12, 0);
                toastRect.Place(new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(600, 64));
            }
            else
            {
                titleCard.Place(new Vector2(0, 1), new Vector2(12, -12), new Vector2(520, 76));
                exitBtn.Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(120, 62));
                sparesCard.Place(new Vector2(1, 1), new Vector2(-144, -12), new Vector2(150, 62));
                moneyCard.Place(new Vector2(1, 1), new Vector2(-306, -12), new Vector2(200, 62));
                nav.anchorMin = new Vector2(0.5f, 0); nav.anchorMax = new Vector2(0.5f, 0); nav.pivot = new Vector2(0.5f, 0);
                float w = Mathf.Min(canvasRect.rect.width - 24, 860);
                nav.anchoredPosition = new Vector2(0, 12);
                nav.sizeDelta = new Vector2(w, 76);
                panel.anchorMin = new Vector2(1, 0); panel.anchorMax = new Vector2(1, 1); panel.pivot = new Vector2(1, 0.5f);
                panel.offsetMin = new Vector2(-12 - 440, 100); panel.offsetMax = new Vector2(-12, -100);
                toastRect.Place(new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(560, 60));
            }
        }

        /// <summary>Parte de la pantalla donde se dibuja el taller (con el panel abierto, al lado o arriba del panel).</summary>
        Rect TargetRect()
        {
            if (station == GarageStation.Overview || canvasRect == null) return new Rect(0, 0, 1, 1);
            if (Portrait) return new Rect(0, 0.5f, 1, 0.5f);
            float f = Mathf.Clamp01(1f - (452f / Mathf.Max(1f, canvasRect.rect.width)));
            return new Rect(0, 0, f, 1);
        }

        // ================= Paneles de cada estación =================

        void RebuildPanel(bool keepScroll)
        {
            if (content == null) return;
            float scrollPos = scroll != null ? scroll.verticalNormalizedPosition : 1f;
            liveUpdates.Clear();
            foreach (Transform c in content) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            panel.gameObject.SetActive(station != GarageStation.Overview && garage != null);
            if (station == GarageStation.Overview || garage == null) return;

            switch (station)
            {
                case GarageStation.Car: BuildCarPanel(); break;
                case GarageStation.Tools: BuildToolsPanel(); break;
                case GarageStation.Workbench: BuildWorkbenchPanel(); break;
                case GarageStation.Races: BuildRacesPanel(); break;
                case GarageStation.Vehicles: BuildVehiclesPanel(); break;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = keepScroll ? scrollPos : 1f;
            foreach (var u in liveUpdates) u();
        }

        void BuildCarPanel()
        {
            var car = viewing ?? garage.SelectedCar;
            bool owned = garage.Owns(car);
            bool selected = garage.IsSelected(car);
            int index = GarageCatalog.Cars.IndexOf(car);
            panelTitle.text = car.DisplayName.ToUpperInvariant();
            panelSubtitle.text = selected ? "Tu auto elegido para correr" : owned ? "Es tuyo (no está elegido)" : "<color=#FCD34D>En venta</color>";

            // Cambiar de auto
            var browse = Row(64, false);
            var prev = UIFactory.Button("Anterior", browse, "<", Orange, () => Browse(-1), 26);
            ((RectTransform)prev.transform).Place(new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(70, 56));
            var next = UIFactory.Button("Siguiente", browse, ">", Orange, () => Browse(1), 26);
            ((RectTransform)next.transform).Place(new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(70, 56));
            var mid = UIFactory.Label("Cual", browse, $"Auto {index + 1} de {GarageCatalog.Cars.Count}\n<size=15>{car.Description}</size>", 18, Amber, TextAnchor.MiddleCenter);
            mid.supportRichText = true;
            mid.rectTransform.Stretch();
            mid.rectTransform.offsetMin = new Vector2(80, 0);
            mid.rectTransform.offsetMax = new Vector2(-80, 0);
            mid.resizeTextForBestFit = true; mid.resizeTextMinSize = 11; mid.resizeTextMaxSize = 18;

            if (!owned)
            {
                bool can = garage.CanBuyCar(car, out var why);
                var r = Row(80);
                RowText(r, $"<b>Comprar {car.DisplayName}</b>\nPrecio: <color=#FCD34D>{UIUtil.Money(car.Price)}</color> monedas", 200);
                var b = RowButton(r, can ? $"Comprar\n{UIUtil.Money(car.Price)}" : why, BuyGreen, () => garage.TryBuyCar(car), 180);
                b.interactable = can;
                Afford(b, can ? car.Price : -1, BuyGreen);
            }
            else if (!selected)
            {
                var r = Row(70, false);
                var b = UIFactory.Button("Usar", r, "Usar este auto para correr", BuyGreen, () => { garage.SelectCar(car); viewing = car; }, 20);
                ((RectTransform)b.transform).Stretch();
            }

            // Pintura
            var paint = garage.PaintOf(car);
            Section("ESQUEMA DE PINTURA", owned ? (paint != null ? paint.DisplayName : "De fábrica") : "");
            if (owned)
            {
                var sw = Row(70, false);
                UIFactory.Horizontal(sw.gameObject, 8, 4).childForceExpandWidth = true;
                AddSwatch(sw, car.Color, paint == null, () => garage.SetPaint(car, null));
                foreach (var p in GarageCatalog.Paints)
                {
                    var pp = p;
                    AddSwatch(sw, p.Color, paint == p, () => garage.SetPaint(car, pp));
                }
            }
            else
            {
                RowText(Row(50, false), "Comprá el auto para pintarlo.", 0, 17);
            }

            // Rendimiento
            var s = garage.StatsOf(car);
            Section("RENDIMIENTO", $"Potencia {s.Rating}");
            Bar("Velocidad punta", $"{s.TopSpeed * 3.6f:0} km/h", s.TopSpeed / 55f, new Color(0.98f, 0.75f, 0.2f));
            Bar("Aceleración", $"{s.Accel:0.0}", s.Accel / 22f, new Color(0.45f, 0.75f, 0.98f));
            Bar("Giro y agarre", $"{s.Handling:0}", s.Handling / 150f, new Color(0.4f, 0.85f, 0.6f));
            Bar("Fuera de la pista", $"{s.OffroadGrip * 100:0}%", s.OffroadGrip, new Color(0.85f, 0.6f, 0.95f));

            // Faros y motor
            var fx = Row(64, false);
            UIFactory.Horizontal(fx.gameObject, 8, 0).childForceExpandWidth = true;
            UIFactory.Button("Faros", fx, headlightsOn ? "Apagar faros" : "Prender faros", new Color(0.45f, 0.27f, 0.12f), ToggleHeadlights, 18);
            UIFactory.Button("Motor", fx, "Acelerar motor", Orange, () => { revTimer = 0.9f; }, 18);

            // Mejoras mecánicas
            Section("MEJORAS MECÁNICAS", garage.HasEffect(ToolEffect.CheaperUpgrades) ? "-10% con la llave" : "");
            foreach (var p in GarageCatalog.Parts)
            {
                var part = p;
                var r = Row(84);
                if (!owned)
                {
                    RowText(r, $"<b>{part.DisplayName}</b>\n{part.Description}", 0);
                    continue;
                }
                int lvl = garage.PartLevel(car, part.Type);
                RowText(r, $"<b>{part.DisplayName}</b>  <color=#FCD34D>Nv.{lvl}/{part.MaxLevel}</color>\n<size=15>{part.Description}</size>", 170);
                bool can = garage.CanUpgradePart(car, part, out var why);
                long cost = can ? garage.UpgradeCost(car, part) : -1;
                var b = RowButton(r, can ? $"Mejorar\n{UIUtil.Money(cost)}" : why, BuyGreen, () => garage.TryUpgradePart(car, part), 150);
                b.interactable = can;
                Afford(b, cost, BuyGreen);
            }
        }

        void Browse(int dir)
        {
            var list = GarageCatalog.Cars;
            int i = list.IndexOf(viewing ?? garage.SelectedCar);
            viewing = list[(i + dir + list.Count) % list.Count];
            RebuildCar();
            RebuildPanel(false);
        }

        void ToggleHeadlights()
        {
            headlightsOn = !headlightsOn;
            RebuildPanel(true);
        }

        void BuildToolsPanel()
        {
            var eq = garage.EquippedTool;
            panelTitle.text = "PANEL DE HERRAMIENTAS";
            panelSubtitle.text = eq != null ? $"Equipada: <color=#FCD34D>{eq.DisplayName}</color>" : "Ninguna equipada";
            RowText(Row(50, false), "Una sola herramienta equipada a la vez. Su ayuda vale mientras la tengas puesta.", 0, 16);
            foreach (var t in GarageCatalog.Tools)
            {
                var tool = t;
                bool owned = garage.OwnsTool(tool);
                bool isEq = eq == tool;
                var r = Row(124);
                if (isEq) r.GetComponent<Image>().color = new Color(0.55f, 0.35f, 0.08f, 0.45f);
                RowText(r, $"<b>{tool.DisplayName}</b>\n<color=#FCD34D>{tool.Bonus}</color>\n<size=15>{tool.Description}</size>", 150);
                string label = isEq ? "Equipada" : owned ? "Equipar" : $"Comprar\n{UIUtil.Money(tool.Price)}";
                var b = RowButton(r, label, owned ? Orange : BuyGreen, () => garage.TryEquipTool(tool), 130);
                b.interactable = !isEq;
                if (isEq) UIFactory.SetButtonColor(b, new Color(0.55f, 0.4f, 0.15f));
                else if (!owned) Afford(b, tool.Price, BuyGreen);
            }
        }

        void BuildWorkbenchPanel()
        {
            panelTitle.text = "MESA DE TRABAJO";
            panelSubtitle.text = $"Tenés <color=#7DD3FC>{garage.Spares} repuestos</color>. Lo que fabricás va en todos tus autos.";
            RowText(Row(50, false), "Los repuestos se ganan corriendo: 1 por carrera, 3 si ganás o hacés récord.", 0, 16);
            foreach (var rc in GarageCatalog.Recipes)
            {
                var recipe = rc;
                bool done = garage.IsCrafted(recipe);
                var r = Row(140);
                long coins = garage.CraftCoins(recipe);
                int spares = garage.CraftSpares(recipe);
                RowText(r, $"<size=14><color=#7DD3FC>{recipe.Category.ToUpperInvariant()}</color></size>\n<b>{recipe.DisplayName}</b>\n" +
                           $"<color=#6EE7B7>{recipe.Bonus}</color>\n<size=15>{UIUtil.Money(coins)} monedas  ·  {spares} repuestos</size>", 150);
                var b = RowButton(r, done ? "Fabricada" : "Fabricar", BuyGreen, () => garage.TryCraft(recipe), 130);
                b.interactable = !done;
                if (done) UIFactory.SetButtonColor(b, new Color(0.25f, 0.4f, 0.3f));
                else
                    liveUpdates.Add(() => UIFactory.SetButtonColor(b,
                        garage.Spares >= spares && GameManager.Instance.Wallet.CanAfford(CurrencyType.Coins, coins) ? BuyGreen : Disabled));
            }
        }

        void BuildRacesPanel()
        {
            panelTitle.text = "CARRERAS";
            panelSubtitle.text = $"Corrés con: <color=#FCD34D>{garage.SelectedCar.DisplayName}</color>   ({garage.RacesRun} corridas, {garage.RacesWon} ganadas)";
            foreach (var c in GarageCatalog.Circuits)
            {
                var circuit = c;
                bool open = garage.IsCircuitUnlocked(circuit);
                var rec = garage.Record(circuit);
                var r = Row(170);
                var info = UIFactory.Label("Info", r, $"<b>{circuit.DisplayName}</b> ({circuit.Laps} vueltas)\n<size=15>{circuit.Description}</size>\n" +
                    (open ? $"<size=15>Récord: vuelta {UIUtil.RaceTime(rec != null ? rec.bestLap : 0)}</size>" : $"<color=#FCD34D>Garage nivel {circuit.UnlockGarageLevel}</color>"),
                    19, Color.white, TextAnchor.UpperLeft);
                info.supportRichText = true;
                info.rectTransform.Stretch();
                info.rectTransform.offsetMin = new Vector2(12, 74);
                info.rectTransform.offsetMax = new Vector2(-12, -8);
                info.resizeTextForBestFit = true; info.resizeTextMinSize = 11; info.resizeTextMaxSize = 19;
                var buttons = UIFactory.Rect("Botones", r);
                buttons.Stretch();
                buttons.offsetMin = new Vector2(10, 8);
                buttons.offsetMax = new Vector2(-10, -104);
                UIFactory.Horizontal(buttons.gameObject, 8, 0).childForceExpandWidth = true;
                UIFactory.Button("Carrera", buttons, $"Carrera vs 3\nPremio {UIUtil.Money(garage.RewardFor(circuit, 1))}", open ? BuyGreen : Disabled, () => Race(circuit, RaceMode.Bots), 17);
                UIFactory.Button("Contrarreloj", buttons, "Contrarreloj", open ? new Color(0.2f, 0.45f, 0.75f) : Disabled, () => Race(circuit, RaceMode.TimeTrial), 17);
            }
            RowText(Row(70, false), "Controles: flechas o W A S D en la compu; botones en pantalla en el celular.", 0, 15);
        }

        void Race(CircuitDefinition circuit, RaceMode mode)
        {
            if (!garage.IsCircuitUnlocked(circuit)) { ShowToast($"Mejorá el garage a nivel {circuit.UnlockGarageLevel}"); return; }
            RaceManager.StartRace(garage, circuit, mode, autopilot: false);
        }

        void BuildVehiclesPanel()
        {
            panelTitle.text = "MICRO Y AVIÓN";
            panelSubtitle.text = "Para viajar a otras regiones (botón Mapa en la ciudad)";
            var world = GameManager.Instance.World;
            foreach (var v in WorldCatalog.Vehicles)
            {
                var vehicle = v;
                var r = Row(130);
                var info = RowText(r, "", 160);
                var b = RowButton(r, "", BuyGreen, () => world.TryBuildVehicle(vehicle, garage), 150);
                liveUpdates.Add(() =>
                {
                    var status = world.StatusOf(vehicle);
                    info.text = $"<b>{vehicle.DisplayName}</b>\n<size=15>{vehicle.Description}</size>\n" +
                        (status == VehicleStatus.Ready ? "<color=#6EE7B7>¡Listo para viajar!</color>"
                         : status == VehicleStatus.Building ? $"<color=#FCD34D>Faltan {UIUtil.Duration(world.SecondsLeft(vehicle))}</color>"
                         : $"<size=15>Tarda {UIUtil.Duration(vehicle.BuildSeconds)}</size>");
                    bool can = world.CanBuildVehicle(vehicle, garage, out var why);
                    UIFactory.SetButtonText(b, can ? $"Construir\n{UIUtil.Money(vehicle.Price)}" : why);
                    b.interactable = can;
                    UIFactory.SetButtonColor(b, can && GameManager.Instance.Wallet.CanAfford(CurrencyType.Coins, vehicle.Price) ? BuyGreen : Disabled);
                });
            }
        }

        // ----- Piezas de los paneles -----

        RectTransform Row(float height, bool card = true)
        {
            var img = UIFactory.Panel("Fila", content, card ? SubCardColor : new Color(0, 0, 0, 0));
            img.Size(height: height);
            if (!card) img.raycastTarget = false;
            return img.rectTransform;
        }

        Text RowText(RectTransform row, string text, float rightSpace, int size = 19)
        {
            var t = UIFactory.Label("Texto", row, text, size, Color.white);
            t.supportRichText = true;
            t.rectTransform.Stretch();
            t.rectTransform.offsetMin = new Vector2(12, 6);
            t.rectTransform.offsetMax = new Vector2(-12 - rightSpace, -6);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = size;
            return t;
        }

        Button RowButton(RectTransform row, string text, Color color, UnityAction onClick, float width)
        {
            var b = UIFactory.Button("Boton", row, text, color, onClick, 18);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-10 - width, 10); rt.offsetMax = new Vector2(-10, -10);
            if (rt.rect.height > 76 || row.GetComponent<LayoutElement>().preferredHeight > 100)
            {
                // En filas altas el botón queda de alto normal, centrado
                rt.anchorMin = new Vector2(1, 0.5f); rt.anchorMax = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(width, 64);
                rt.anchoredPosition = new Vector2(-10, 0);
            }
            var t = b.GetComponentInChildren<Text>();
            t.fontStyle = FontStyle.Bold;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = 18;
            return b;
        }

        /// <summary>El botón se pone gris si no te alcanzan las monedas (se revisa seguido).</summary>
        void Afford(Button b, long cost, Color ok)
        {
            if (cost < 0) { UIFactory.SetButtonColor(b, Disabled); return; }
            liveUpdates.Add(() => UIFactory.SetButtonColor(b, GameManager.Instance.Wallet.CanAfford(CurrencyType.Coins, cost) ? ok : Disabled));
        }

        void Section(string title, string right)
        {
            var r = Row(34, false);
            var l = UIFactory.Label("Seccion", r, title, 16, Muted);
            l.fontStyle = FontStyle.Bold;
            l.rectTransform.Stretch();
            l.rectTransform.offsetMin = new Vector2(4, 0);
            var v = UIFactory.Label("Derecha", r, right, 16, new Color(0.98f, 0.75f, 0.2f), TextAnchor.MiddleRight);
            v.rectTransform.Stretch();
            v.rectTransform.offsetMax = new Vector2(-4, 0);
        }

        void Bar(string name, string value, float pct, Color color)
        {
            var r = Row(46, false);
            var l = UIFactory.Label("Nombre", r, name, 16, Color.white, TextAnchor.UpperLeft);
            l.rectTransform.Stretch();
            l.rectTransform.offsetMin = new Vector2(4, 0);
            var v = UIFactory.Label("Valor", r, value, 16, color, TextAnchor.UpperRight);
            v.fontStyle = FontStyle.Bold;
            v.rectTransform.Stretch();
            v.rectTransform.offsetMax = new Vector2(-4, 0);
            var bg = UIFactory.Panel("Fondo", r, new Color(0.1f, 0.08f, 0.07f));
            bg.raycastTarget = false;
            bg.rectTransform.anchorMin = new Vector2(0, 0); bg.rectTransform.anchorMax = new Vector2(1, 0); bg.rectTransform.pivot = new Vector2(0.5f, 0);
            bg.rectTransform.offsetMin = new Vector2(4, 4); bg.rectTransform.offsetMax = new Vector2(-4, 16);
            var fill = UIFactory.Panel("Relleno", bg.transform, color);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(pct, 0.03f, 1f), 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }

        void AddSwatch(RectTransform row, Color c, bool chosen, UnityAction onClick)
        {
            var b = UIFactory.Button("Color", row, "", c, onClick, 10);
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = chosen ? new Color(1f, 0.85f, 0.3f) : new Color(0, 0, 0, 0.5f);
            o.effectDistance = chosen ? new Vector2(4, -4) : new Vector2(1, -1);
        }

        void ShowToast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastRect.gameObject.SetActive(true);
            toastTimer = 2.4f;
        }

        // ================= Cada cuadro =================

        struct View
        {
            public Vector3 Pos, Look;
            public View(Vector3 p, Vector3 l) { Pos = p; Look = l; }
        }

        static View ViewFor(GarageStation s)
        {
            switch (s)
            {
                case GarageStation.Car: return new View(new Vector3(2.9f, 2.7f, -5.7f), new Vector3(0, 1.0f, -0.5f));
                case GarageStation.Tools: return new View(new Vector3(-4.2f, 2.55f, 1.4f), new Vector3(-4.25f, 2.0f, 4.85f));
                case GarageStation.Workbench: return new View(new Vector3(3.0f, 2.6f, 0.2f), new Vector3(4.3f, 1.25f, 3.45f));
                case GarageStation.Races: return new View(new Vector3(-2.4f, 2.8f, 1.2f), new Vector3(-7.2f, 2.3f, 2.5f));
                case GarageStation.Vehicles: return new View(new Vector3(0.3f, 2.4f, -1.0f), new Vector3(0.8f, 1.4f, 11f));
                default: return new View(new Vector3(0, 4.4f, -11.6f), new Vector3(0, 1.75f, 0.2f));
            }
        }

        void UpdateCamera(float dt)
        {
            float k = cameraPlaced ? 1f - Mathf.Exp(-5f * dt) : 1f;
            var target = TargetRect();
            camRect = new Rect(Mathf.Lerp(camRect.x, target.x, k), Mathf.Lerp(camRect.y, target.y, k),
                               Mathf.Lerp(camRect.width, target.width, k), Mathf.Lerp(camRect.height, target.height, k));
            cam.rect = camRect;

            // Que entre lo que hay que ver: ángulo de vista según la forma de la pantalla.
            // Si la pantalla es muy angosta, la cámara se aleja un poco en vez de deformar la imagen.
            bool portrait = Screen.height > Screen.width;
            float aspect = cam.aspect > 0 ? cam.aspect : 16f / 9f;
            // En el celular parado la vista general recorta un poco los costados para que el taller se vea grande
            float wantH = (portrait ? (station == GarageStation.Overview ? 46f : 58f) : 68f) * Mathf.Deg2Rad;
            float v = 2f * Mathf.Atan(Mathf.Tan(wantH / 2f) / aspect);
            float vClamped = Mathf.Clamp(v, 38f * Mathf.Deg2Rad, (portrait ? 72f : 64f) * Mathf.Deg2Rad);
            float back = Mathf.Max(1f, Mathf.Tan(wantH / 2f) / (Mathf.Tan(vClamped / 2f) * aspect));

            yaw = Mathf.Lerp(yaw, yawTarget, cameraPlaced ? 1f - Mathf.Exp(-8f * dt) : 1f);
            var view = ViewFor(station);
            var look = Origin + view.Look;
            var pos = look + Quaternion.Euler(0, yaw, 0) * (view.Pos - view.Look) * back;
            camPos = Vector3.Lerp(camPos, pos, k);
            camLook = Vector3.Lerp(camLook, look, k);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, vClamped * Mathf.Rad2Deg, k);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(camLook - camPos);
            cameraPlaced = true;
        }

        void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            var reference = Screen.height > Screen.width ? new Vector2(720, 1280) : new Vector2(1280, 720);
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            if (lastPortrait != Portrait) { ApplyLayout(Portrait); RebuildPanel(true); }

            UpdateCamera(dt);
            UpdateTags();
            AnimateScene(dt);

            liveTimer -= dt;
            if (liveTimer <= 0)
            {
                liveTimer = 0.5f;
                moneyText.text = UIUtil.Money(GameManager.Instance.Wallet.Coins);
                if (garage != null)
                {
                    sparesText.text = garage.Spares.ToString();
                    levelBadge.text = $"NV. {garage.BuildingLevel}";
                }
                foreach (var u in liveUpdates) u();
            }
            if (toastTimer > 0)
            {
                toastTimer -= dt;
                if (toastTimer <= 0) toastRect.gameObject.SetActive(false);
            }

            if (GarageScreen.IsOpen) { pointerWasDown = false; return; }
            if (PointerInput.EscapePressed)
            {
                if (station != GarageStation.Overview) SetStation(GarageStation.Overview);
                else { Close(); return; }
            }
            HandlePointer();
        }

        void AnimateScene(float dt)
        {
            foreach (var f in flakes)
            {
                var p = f.localPosition;
                p.y -= 0.9f * dt;
                p.x += Mathf.Sin(Time.time * 0.8f + p.z) * 0.25f * dt;
                if (p.y < 0) p.y += 9f;
                f.localPosition = p;
            }
            foreach (var l in headlights) l.enabled = headlightsOn;
            if (revTimer > 0)
            {
                revTimer -= dt;
                float a = Mathf.Max(0, revTimer);
                carModel.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(Time.time * 45f)) * 0.04f * a, 0);
                carModel.localRotation = Quaternion.Euler(-1.5f * a, 0, Mathf.Sin(Time.time * 38f) * 0.8f * a);
            }
            else if (carModel.localPosition != Vector3.zero)
            {
                carModel.localPosition = Vector3.zero;
                carModel.localRotation = Quaternion.identity;
            }
        }

        void UpdateTags()
        {
            foreach (var (anchor, rt, s) in tags)
            {
                bool show = station == GarageStation.Overview;
                Vector3 sp = Vector3.zero;
                if (show)
                {
                    sp = cam.WorldToScreenPoint(Origin + anchor);
                    show = sp.z > 0 && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
                }
                if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
                if (show && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local))
                    rt.anchoredPosition = local;
            }
        }

        /// <summary>Tocar un objeto lleva la cámara hasta ahí; arrastrar gira un poco la vista.</summary>
        void HandlePointer()
        {
            bool down = PointerInput.PrimaryHeld;
            var pos = PointerInput.PrimaryPosition;
            if (down && !pointerWasDown)
            {
                gestureStart = lastPointer = pos;
                gestureOverUI = UIUtil.IsPointerOverUI(pos);
                gestureDrag = false;
            }
            else if (down && pointerWasDown && !gestureOverUI)
            {
                if ((pos - gestureStart).magnitude > 15f * UIUtil.DpiScale) gestureDrag = true;
                if (gestureDrag) yawTarget = Mathf.Clamp(yawTarget + (pos.x - lastPointer.x) * 0.12f, -25f, 25f);
                lastPointer = pos;
            }
            else if (!down && pointerWasDown && !gestureOverUI && !gestureDrag)
            {
                var spot = HotspotAt(lastPointer);
                if (spot != null) SetStation(spot.Station);
            }
            pointerWasDown = down;
        }

        GarageHotspot HotspotAt(Vector2 screen)
        {
            if (!cam.pixelRect.Contains(screen)) return null;
            var ray = cam.ScreenPointToRay(screen);
            return Physics.Raycast(ray, out var hit, 300f) ? hit.collider.GetComponent<GarageHotspot>() : null;
        }

        // ================= Para la prueba automática =================

        /// <summary>Simula tocar en pantalla el objeto de esa estación (desde la vista general) y dice si se abrió.</summary>
        public static bool DebugTap(GarageStation s)
        {
            if (instance == null) return false;
            instance.SetStation(GarageStation.Overview);
            instance.cameraPlaced = false;
            instance.camRect = new Rect(0, 0, 1, 1);
            instance.UpdateCamera(0);
            foreach (var spot in instance.room.GetComponentsInChildren<GarageHotspot>())
            {
                if (spot.Station != s) continue;
                var sp = instance.cam.WorldToScreenPoint(spot.GetComponent<Collider>().bounds.center);
                var hit = instance.HotspotAt(sp);
                if (hit != null && hit.Station == s)
                {
                    instance.SetStation(s);
                    return instance.station == s && instance.panel.gameObject.activeSelf && instance.content.childCount > 0;
                }
            }
            return false;
        }
    }
}
