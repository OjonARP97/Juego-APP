using UnityEditor;
using UnityEngine;

namespace JuegoApp.EditorTools
{
    /// <summary>
    /// Los dibujos de Valdoria (Assets/Resources/Valdoria y Gemini) y de los otros países (Resources/Paises) se importan solos como sprites 2D:
    /// con el punto de apoyo abajo al centro (la punta de abajo del rombo), comprimidos y con mipmaps
    /// para que se vean bien de lejos. Así no hay que tocar nada a mano en Unity.
    /// </summary>
    public class ValdoriaSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            // Los dibujos de los otros países (Resources/Paises/NovaVerde/...) tienen la misma forma que los de
            // Valdoria (Resources/Gemini/...), así que se importan igual
            int p = path.IndexOf("/Resources/Paises/");
            if (p >= 0)
            {
                int slash = path.IndexOf('/', p + "/Resources/Paises/".Length);
                if (slash > 0) path = path.Substring(0, p) + "/Resources/Gemini" + path.Substring(slash);
            }
            bool gemini = path.Contains("/Resources/Gemini/");
            if (!gemini && !path.Contains("/Resources/Valdoria/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = gemini ? 1024 : 512;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = 60;
            if (path.Contains("/Gemini/Fondo/"))
            {
                // El fondo pintado es grande y se ve de cerca: sin achicar y con buena calidad
                importer.maxTextureSize = 4096;
                importer.crunchedCompression = false;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            // Dibujos nuevos (Gemini): los objetos sueltos tienen nieve y sombra suave abajo,
            // así que se apoyan un poco más arriba del borde de la imagen.
            if (gemini)
            {
                Vector2? pivot = null;
                if (path.Contains("/Gemini/Props/")) pivot = new Vector2(0.5f, 0.07f);
                else if (path.Contains("/Gemini/Defensas/")) pivot = new Vector2(0.5f, 0.06f);
                else if (path.Contains("/Gemini/Autos/auto-")) pivot = new Vector2(0.5f, 0.3f);
                else if (path.Contains("/Gemini/Autos/")) pivot = new Vector2(0.5f, 0.04f);
                if (pivot.HasValue)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot.Value;
                }
            }
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }
    }
}
