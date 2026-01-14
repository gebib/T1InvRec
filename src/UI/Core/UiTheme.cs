using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Menu palette from the Figma/screenshot chrome. Widgets draw with these so a later atlas swap keeps the same states.
/// </summary>
public static class UiTheme {
    public static readonly Color Bg = new(10, 15, 26);
    public static readonly Color BgRaised = new(16, 24, 38);
    public static readonly Color Panel = new(14, 22, 36, 230);
    public static readonly Color PanelSolid = new(12, 18, 30);
    public static readonly Color Border = new(160, 196, 255);
    public static readonly Color Cyan = new(0, 162, 255);
    public static readonly Color CyanSoft = new(140, 190, 230);
    public static readonly Color Orange = new(255, 138, 0);
    public static readonly Color OrangeGlow = new(255, 138, 0, 80);
    public static readonly Color Red = new(255, 75, 75);
    public static readonly Color Green = new(80, 210, 120);
    public static readonly Color Text = new(230, 236, 244);
    public static readonly Color TextMuted = new(154, 165, 178);
    public static readonly Color TextAmber = new(245, 166, 35);
    public static readonly Color Gold = new(212, 175, 90);
    public static readonly Color Scanline = new(8, 14, 24, 40);
    public static readonly Color Overlay = new(0, 0, 0, 190);
    public static readonly Color HeaderFill = new(8, 12, 22, 240);
    public static readonly Color FooterFill = new(8, 12, 22, 240);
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
