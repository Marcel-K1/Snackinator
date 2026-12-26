using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically enforces consistent Unity 6000.7 Sprite import settings for all
/// Snackinator 2D/VFX sprites under Assets/Sprites/ (Gemini 2D workflow + optional Blender VFX).
/// </summary>
public class SnackinatorAssetPostprocessor : AssetPostprocessor
{
    private static readonly string[] OpaqueBackgroundNames =
    {
        "menu_alley_bg.png",
        "vendingmachine_neon.png",
    };

    private static readonly string[] UncompressedPrefixes =
    {
        "snack_",
        "powerup_",
        "hazard_",
        "malus_",
        "menu_robot_",
        "robot_arm_",
        "icon_",
        "vfx_",
        "menu_lights_",
        "ad_banner_",
    "ui_",
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/"))
        {
            return;
        }

        string fileName = System.IO.Path.GetFileName(assetPath).ToLowerInvariant();
        if (fileName.EndsWith("_n.png"))
        {
            TextureImporter normImp = (TextureImporter)assetImporter;
            normImp.textureType = TextureImporterType.NormalMap;
            normImp.mipmapEnabled = false;
            normImp.sRGBTexture = false;
            normImp.npotScale = TextureImporterNPOTScale.None;
            normImp.maxTextureSize = 2048;
            normImp.textureCompression = TextureImporterCompression.CompressedHQ;
            normImp.filterMode = FilterMode.Bilinear;
            return;
        }
        bool isOpaqueBg = false;
        for (int i = 0; i < OpaqueBackgroundNames.Length; i++)
        {
            if (fileName == OpaqueBackgroundNames[i])
            {
                isOpaqueBg = true;
                break;
            }
        }

        bool isUncompressed = false;
        if (!isOpaqueBg)
        {
            for (int i = 0; i < UncompressedPrefixes.Length; i++)
            {
                if (fileName.StartsWith(UncompressedPrefixes[i]))
                {
                    isUncompressed = true;
                    break;
                }
            }
        }

        if (!isOpaqueBg && !isUncompressed)
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = !isOpaqueBg;
        importer.maxTextureSize = 2048;
        importer.textureCompression = isOpaqueBg
            ? TextureImporterCompression.CompressedHQ
            : TextureImporterCompression.Uncompressed;
        importer.sRGBTexture = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(0.5f, 0.5f);
        if (fileName.StartsWith("menu_lights_"))
        {
            // Keep full 1080x1920 rect so additive UI light masks align pixel-for-pixel with menu_alley_bg!
            settings.spriteMeshType = SpriteMeshType.FullRect;
        }
        else if (fileName == "ui_neon_rim.png")
        {
            settings.spriteBorder = new Vector4(64f, 64f, 64f, 64f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
        }
        else if (fileName == "vfx_thruster_plume.png")
        {
            // Top-center nozzle pivot so scaling/pulsing keeps jets locked onto both boot soles!
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.94f);
        }
        importer.SetTextureSettings(settings);
    }
}
