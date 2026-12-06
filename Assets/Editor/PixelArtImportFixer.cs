using UnityEditor;
using UnityEngine;

public class PixelArtImportFixer : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/") && !assetPath.StartsWith("Assets/Map/"))
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;

        if (assetPath.Contains("Map0_Full") || assetPath.Contains("Map2_Full"))
            importer.maxTextureSize = 8192;

        if (assetPath.StartsWith("Assets/Resources/NROPlayer/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsToUnits = 68f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 6f / 64f);
            importer.SetTextureSettings(settings);
        }
        else if (assetPath.StartsWith("Assets/Resources/NROApe/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsToUnits = 225f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 32f / 320f);
            importer.SetTextureSettings(settings);
        }
        else if (assetPath.StartsWith("Assets/Resources/Bosses/Ginyu/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsToUnits = 64f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 8f / 64f);
            importer.SetTextureSettings(settings);
        }
        else if (assetPath.StartsWith("Assets/Resources/Bosses/Dodoria/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 42f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 6f / 96f);
            importer.SetTextureSettings(settings);
        }
        else if (assetPath.StartsWith("Assets/Resources/Mobs/frieza_"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 42f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.06f);
            importer.SetTextureSettings(settings);
        }
        else if (assetPath.StartsWith("Assets/Resources/Props/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 42f;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.04f);
            importer.SetTextureSettings(settings);
        }
    }

    [MenuItem("NRO/Fix Crisp Pixel Art Imports")]
    public static void ReimportAllCrisp()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources", "Assets/Map" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        Debug.Log($"Reimported {guids.Length} textures with Point filter & Uncompressed.");
    }
}
