using UnityEditor;

namespace JuegoApp.EditorTools
{
    /// <summary>
    /// Ajustes automáticos para las texturas de fotos (Assets/Resources/Texturas): que se repitan
    /// sin cortes, con mipmaps y a 1024 como máximo, así la versión web pesa poco y se ve nítida.
    /// </summary>
    public class TextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Texturas/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.sRGBTexture = true;
        }
    }
}
