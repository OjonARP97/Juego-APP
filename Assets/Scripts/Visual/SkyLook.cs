using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoApp
{
    /// <summary>
    /// Luz, sombras, cielo y reflejos del estilo realista.
    /// Todo se arma por código: no hace falta tocar nada en el editor de Unity.
    /// </summary>
    public static class SkyLook
    {
        static Material skyMat;
        static Cubemap reflections;

        /// <summary>Sol, luz ambiente, calidad de sombras y bordes suaves. Se llama una vez al empezar.</summary>
        public static void SetupLighting(Light sun)
        {
            sun.type = LightType.Directional;
            // Sol bajo y de costado: ilumina los frentes y tira sombras largas hacia atrás
            sun.transform.rotation = Quaternion.Euler(40f, 15f, 0f);
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.25f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.68f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.24f);

            bool mobile = Application.isMobilePlatform;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = mobile ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.shadowDistance = 110f;
            QualitySettings.shadowCascades = mobile ? 1 : 2;
            QualitySettings.antiAliasing = mobile ? 2 : 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

            // Reflejos del cielo para vidrios y metales
            if (reflections == null) reflections = MakeSkyCubemap(new Color(0.55f, 0.72f, 0.9f));
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflections;
            RenderSettings.reflectionIntensity = 0.9f;
        }

        /// <summary>Cielo de la cámara de la ciudad, con el tono del lugar donde estás.</summary>
        public static void Apply(Camera cam, Color sky)
        {
            if (cam == null) return;
            var baseSky = RenderSettings.skybox;
            if (baseSky != null && baseSky.HasProperty("_SkyTint"))
            {
                if (skyMat == null) skyMat = new Material(baseSky) { name = "CieloCiudad" };
                skyMat.SetColor("_SkyTint", Color.Lerp(new Color(0.5f, 0.5f, 0.5f), sky, 0.55f));
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.85f);
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.2f);
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.42f, 0.42f, 0.4f));
                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.03f);
                RenderSettings.skybox = skyMat;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            else
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
            }
            cam.backgroundColor = sky;
        }

        /// <summary>Cubo de cielo hecho por código (degradé de horizonte a cielo, y suelo gris).</summary>
        static Cubemap MakeSkyCubemap(Color sky)
        {
            const int size = 32;
            var cube = new Cubemap(size, TextureFormat.RGBA32, true);
            var horizon = new Color(0.85f, 0.88f, 0.9f);
            var top = Color.Lerp(sky, new Color(0.25f, 0.45f, 0.8f), 0.4f);
            var groundC = new Color(0.35f, 0.36f, 0.33f);
            var faces = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
            var px = new Color[size * size];
            foreach (var face in faces)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                        Vector3 dir;
                        switch (face)
                        {
                            case CubemapFace.PositiveX: dir = new Vector3(1, -v, -u); break;
                            case CubemapFace.NegativeX: dir = new Vector3(-1, -v, u); break;
                            case CubemapFace.PositiveY: dir = new Vector3(u, 1, v); break;
                            case CubemapFace.NegativeY: dir = new Vector3(u, -1, -v); break;
                            case CubemapFace.PositiveZ: dir = new Vector3(u, -v, 1); break;
                            default: dir = new Vector3(-u, -v, -1); break;
                        }
                        float h = dir.normalized.y;
                        px[y * size + x] = h >= 0 ? Color.Lerp(horizon, top, Mathf.Pow(h, 0.6f)) : Color.Lerp(horizon, groundC, Mathf.Clamp01(-h * 4f));
                    }
                cube.SetPixels(px, face);
            }
            cube.Apply(true);
            return cube;
        }
    }
}
