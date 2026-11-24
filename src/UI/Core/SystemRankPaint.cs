using Microsoft.Xna.Framework;
using T1InvRec.Data.Hardware;

namespace T1InvRec.UI.Core;

/// <summary>Hardware-rank ink (UH / HE / MR / LE) for callsigns and the system panel.</summary>
public static class SystemRankPaint {
    public static Color Color(string? tag) {
        var rgb = SystemRankCatalog.Color(tag);
        return new Color(rgb.R, rgb.G, rgb.B);
    }

    public static Color Band(string band) {
        var rgb = SystemRankCatalog.ColorForBand(band);
        return new Color(rgb.R, rgb.G, rgb.B);
    }
}
