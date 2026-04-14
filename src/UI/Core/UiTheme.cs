using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Menu palette from the Figma/screenshot chrome. Widgets draw with these so a later atlas swap keeps the same states.
///     Navy plate, steel labels, thin muted borders, cyan hover/focus, amber section headers.
/// </summary>
public static class UiTheme {
    public static readonly Color Bg = new(12, 21, 28);
    public static readonly Color BgRaised = new(18, 32, 45);
    public static readonly Color Panel = new(18, 32, 45, 230);
    public static readonly Color PanelSolid = new(16, 28, 40);
    public static readonly Color Border = new(42, 58, 72);
    public static readonly Color Cyan = new(0, 163, 255);
    public static readonly Color CyanSoft = new(94, 220, 255);
    public static readonly Color Orange = new(232, 110, 56);
    public static readonly Color OrangeGlow = new(0, 163, 255, 64);
    public static readonly Color Red = new(255, 75, 75);
    public static readonly Color Green = new(99, 255, 126);
    public static readonly Color Text = new(165, 185, 199);
    public static readonly Color TextMuted = new(102, 120, 133);
    public static readonly Color TextAmber = new(212, 136, 71);
    public static readonly Color Gold = new(196, 165, 116);
    /// <summary>Local-clock date on replay rows. Time uses <see cref="StampTime"/>.</summary>
    public static readonly Color Stamp = Gold;
    public static readonly Color StampTime = new(132, 158, 176);
    public static readonly Color Ink = new(13, 31, 45);
    public static readonly Color TabOn = new(196, 208, 214);
    public static readonly Color Scanline = new(8, 14, 20, 28);
    public static readonly Color Overlay = new(0, 0, 0, 190);
    public static readonly Color HeaderFill = new(8, 16, 22, 245);
    public static readonly Color FooterFill = new(8, 14, 20, 245);
    public static readonly Color Naaf = new(0x19, 0x82, 0xFF);
    public static readonly Color Acf = new(0xE9, 0x57, 0x57);
    public static readonly Color Kethrani = new(0xC7, 0xD7, 0xEE);
    public static readonly Color[] SlotColors = [
        new(0x29, 0x4D, 0x6F),
        new(0x4D, 0xE1, 0xFD),
        new(0x1C, 0x9F, 0x54),
        new(0xFC, 0x94, 0x32),
        new(0x7F, 0x56, 0xA4),
        Kethrani,
        Acf,
        Naaf
    ];

    public const int HeaderHeight = 72;
    public const int FooterHeight = 56;
    public const int ButtonWidth = 480;
    public const int ButtonHeight = 56;
    public const int AtlasButtonWidth = 320;
    public const int AtlasButtonHeight = 72;
    public const int ButtonGap = 10;
    public const int IconSize = 44;
    public const int EmblemSize = 280;
}
