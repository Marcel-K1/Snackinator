using UnityEngine;

/// <summary>
/// Centralized Hybrid Concept 1 + 2 Design Tokens for Snackinator (Outrun Sunset & Cobalt Ultra-Violet).
/// ZERO generic AI turquoise:
/// - 60% Obsidian Base:        #090B10 / #070912
/// - 30% Indigo & Retro-Violet:#191C38 / #8D00FF (subtle edge/panel trim)
/// - <=10% Signal Accents:     #004DFF (Cobalt Outline), #FF007F / #E60067 (CTA/Pressed), #FFB000 / #FFE500 (Amber/Gold)
/// </summary>
public static class SnackinatorTheme
{
    // 60% Base (Obsidian / Deep Dark Anchors)
    public static readonly Color Obsidian = new Color32(0x09, 0x0B, 0x10, 0xFF);       // #090B10
    public static readonly Color ObsidianDeep = new Color32(0x07, 0x09, 0x12, 0xFF);   // #070912
    public static readonly Color ObsidianPanel = new Color32(0x0B, 0x0D, 0x1A, 0xF5);  // #0B0D1A (96% alpha)

    // 30% Surfaces & Cards (Deep Indigo / Retro-Violet)
    public static readonly Color DeepIndigo = new Color32(0x19, 0x1C, 0x38, 0xFF);     // #191C38
    public static readonly Color IndigoSurface = new Color32(0x11, 0x14, 0x28, 0xFA);  // #111428
    public static readonly Color IndigoLocked = new Color32(0x0D, 0x0F, 0x20, 0xE0);   // #0D0F20
    public static readonly Color IndigoBorder = new Color32(0x38, 0x40, 0x70, 0xA6);   // #384070
    public static readonly Color UltraViolet = new Color32(0x8D, 0x00, 0xFF, 0xFF);    // #8D00FF

    // <= 10% Signal Accents
    public static readonly Color LaserCobalt = new Color32(0x00, 0x4D, 0xFF, 0xFF);    // #004DFF
    public static readonly Color CobaltHalo = new Color32(0x2E, 0x74, 0xFF, 0xFF);     // #2E74FF
    public static readonly Color SunsetMagenta = new Color32(0xFF, 0x00, 0x7F, 0xFF);  // #FF007F
    public static readonly Color MagentaDeep = new Color32(0xE6, 0x00, 0x67, 0xFF);    // #E60067
    public static readonly Color CoralNeon = new Color32(0xFF, 0x3D, 0x5A, 0xFF);      // #FF3D5A (title tube warmth)
    public static readonly Color AmberGlow = new Color32(0xFF, 0xB0, 0x00, 0xFF);      // #FFB000
    public static readonly Color SunGold = new Color32(0xFF, 0xE5, 0x00, 0xFF);        // #FFE500

    // Typography & Semantic
    public static readonly Color IceWhite = new Color32(0xF5, 0xF7, 0xFF, 0xFF);       // #F5F7FF
    public static readonly Color MutedLavender = new Color32(0x8A, 0x93, 0xBF, 0xFF);  // #8A93BF
    public static readonly Color SignalRed = new Color32(0xFF, 0x29, 0x4A, 0xFF);      // #FF294A
    public static readonly Color SemanticBonusGreen = new Color32(0x3C, 0xE6, 0x7A, 0xFF); // #3CE67A (strictly semantic bonus tags)

    // TMP Rich-Text Hex Constants
    public const string HexObsidian = "#090B10";
    public const string HexIndigo = "#191C38";
    public const string HexCobalt = "#3A7BFF";
    public const string HexViolet = "#8D00FF";
    public const string HexMagenta = "#FF007F";
    public const string HexAmber = "#FFB000";
    public const string HexSunGold = "#FFE500";
    public const string HexIceWhite = "#F5F7FF";
    public const string HexMuted = "#8A93BF";
}
