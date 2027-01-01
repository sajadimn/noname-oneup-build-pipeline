using System.IO;
using UnityEditor;
using UnityEngine;

public static class WebTextures
{
    public const string Platform = "WebGL";

    private const string AssetsFolder = "Assets";

    public static int Shrink(WebBuildConfig config)
    {
        if (!config.shrinkTextures)
            return 0;

        int count = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { AssetsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!CanShrink(path) || !(AssetImporter.GetAtPath(path) is TextureImporter importer) || !NeedsSettings(importer))
                    continue;

                importer.SetPlatformTextureSettings(GetSettings(importer.maxTextureSize, config));
                importer.SaveAndReimport();
                count++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        if (count > 0)
            Debug.Log($"WebTextures - Set web size and compression for {count} textures");
        return count;
    }

    public static bool CanShrink(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return !path.Contains("/Editor/") && !path.StartsWith("Assets/Plugins/") && extension != ".exr" && extension != ".hdr";
    }

    public static bool NeedsSettings(TextureImporter importer)
    {
        bool isPicture = importer.textureType == TextureImporterType.Sprite || importer.textureType == TextureImporterType.Default;
        return isPicture && !importer.isReadable && !importer.GetPlatformTextureSettings(Platform).overridden;
    }

    public static TextureImporterPlatformSettings GetSettings(int maxTextureSize, WebBuildConfig config)
    {
        return new TextureImporterPlatformSettings
        {
            name = Platform,
            overridden = true,
            maxTextureSize = Mathf.Min(maxTextureSize, config.maxTextureSize),
            format = config.textures == WebGLTextureSubtarget.ASTC ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.Automatic,
            textureCompression = TextureImporterCompression.Compressed
        };
    }
}
