using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Menus;

/// <summary>
///     Eight player colors from the menu mock. Last three are faction defaults:
///     Kethrani, ACF, NAAF.
/// </summary>
public static class SlotPalette {
    public static readonly (byte R, byte G, byte B)[] Hex = [
        (0x29, 0x4D, 0x6F),
        (0x4D, 0xE1, 0xFD),
        (0x1C, 0x9F, 0x54),
        (0xFC, 0x94, 0x32),
        (0x7F, 0x56, 0xA4),
        (0xC7, 0xD7, 0xEE),
        (0xE9, 0x57, 0x57),
        (0x19, 0x82, 0xFF)
    ];

    public const int KethraniIndex = 5;
    public const int AcfIndex = 6;
    public const int NaafIndex = 7;

    public static int Count => Hex.Length;
    public const int TeamCount = 8;

    public static string TeamLetter(int index) {
        return ((char)('A' + Math.Clamp(index, 0, TeamCount - 1))).ToString();
    }

    public static int DefaultIndex(FactionId faction) {
        return faction switch {
            FactionId.NAAF => NaafIndex,
            FactionId.ACF => AcfIndex,
            FactionId.UFO_Kethrani => KethraniIndex,
            _ => NaafIndex
        };
    }

    public static string Label(int index) {
        index = Math.Clamp(index, 0, Hex.Length - 1);
        var (r, g, b) = Hex[index];
        return $"#{r:X2}{g:X2}{b:X2}";
    }
}
