namespace T1InvRec.Data.Hardware;

/// <summary>Packed RGB for UI (Data does not reference XNA).</summary>
public readonly record struct Rgb8(byte R, byte G, byte B);

/// <summary>
///     Hardware ladder: UH / HE / MR / LE, each L1 (best in band) through L5 (floor of that band).
///     Component scores are 1 (best) through 10 (least). Overall 1 maps to UH-L1; 10 maps to LE-L5.
///     Anything above UH-L1 stays UH-L1; anything below LE-L5 stays LE-L5.
/// </summary>
public static class SystemRankCatalog {
    public const string UltraHigh = "UH";
    public const string HighEnd = "HE";
    public const string MidRange = "MR";
    public const string LowEnd = "LE";

    public static readonly string[] Bands = [UltraHigh, HighEnd, MidRange, LowEnd];

    public static readonly Rgb8 UltraColor = new(0xA5, 0x42, 0x3C);
    public static readonly Rgb8 HighColor = new(0xFC, 0x94, 0x32);
    public static readonly Rgb8 MidColor = new(0x19, 0x82, 0xFF);
    public static readonly Rgb8 LowColor = new(0x1C, 0x9F, 0x54);

    public const int MinScore = 1;
    public const int MaxScore = 10;
    public const int LevelsPerBand = 5;
    public const int LabelCount = 20;

    public static int ClampScore(int score) {
        return Math.Clamp(score, MinScore, MaxScore);
    }

    public static double ClampOverall(double overall) {
        if (double.IsNaN(overall) || double.IsInfinity(overall)) {
            return 5;
        }

        return Math.Clamp(overall, MinScore, MaxScore);
    }

    public static double CatalogAverage(int cpu, int gpu, int ram, int display) {
        return (ClampScore(cpu) + ClampScore(gpu) + ClampScore(ram) + ClampScore(display)) / 4.0;
    }

    /// <summary>
    ///     Position 0 is the best machine in the pool. Maps onto 1 (best) … 10 (least).
    ///     A solo player keeps their catalog average.
    /// </summary>
    public static int PeerBand(int index, int count, double catalogAverage) {
        if (count <= 1) {
            return ClampScore((int)Math.Round(ClampOverall(catalogAverage)));
        }

        var i = Math.Clamp(index, 0, count - 1);
        return ClampScore(1 + i * 9 / (count - 1));
    }

    public static double Blend(double catalogAverage, int peerBand) {
        return (ClampOverall(catalogAverage) + ClampScore(peerBand)) / 2.0;
    }

    public static int LabelIndex(double overall) {
        var t = (ClampOverall(overall) - MinScore) / (MaxScore - MinScore);
        return Math.Clamp((int)Math.Round(t * (LabelCount - 1)), 0, LabelCount - 1);
    }

    public static string TagFromOverall(double overall) {
        var index = LabelIndex(overall);
        return Bands[index / LevelsPerBand] + "-L" + (index % LevelsPerBand + 1);
    }

    public static bool TryParseTag(string? text, out string band, out int level) {
        band = "";
        level = 0;
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var raw = text.Trim();
        if (raw.Length >= 2 && raw[0] == '[' && raw[^1] == ']') {
            raw = raw[1..^1];
        }

        var parts = raw.Split("-L", StringSplitOptions.None);
        if (parts.Length != 2) {
            return false;
        }

        var token = parts[0].Trim().ToUpperInvariant();
        if (Array.IndexOf(Bands, token) < 0) {
            return false;
        }

        if (!int.TryParse(parts[1], out var n) || n < 1 || n > LevelsPerBand) {
            return false;
        }

        band = token;
        level = n;
        return true;
    }

    public static string Bracket(string tag) {
        var t = (tag ?? "").Trim();
        if (t.Length == 0) {
            return "";
        }

        if (t[0] == '[') {
            return t;
        }

        return "[" + t + "]";
    }

    public static Rgb8 Color(string? tag) {
        return TryParseTag(tag, out var band, out _) ? ColorForBand(band) : UltraColor;
    }

    public static Rgb8 ColorForBand(string band) {
        return band.ToUpperInvariant() switch {
            HighEnd => HighColor,
            MidRange => MidColor,
            LowEnd => LowColor,
            _ => UltraColor
        };
    }

    public static string Title(string? tag) {
        if (!TryParseTag(tag, out var band, out var level)) {
            return "";
        }

        return BandTitle(band) + " Level " + level;
    }

    public static string BandTitle(string band) {
        return band.ToUpperInvariant() switch {
            HighEnd => "High End",
            MidRange => "Mid Range",
            LowEnd => "Low End",
            _ => "Ultra High End"
        };
    }

    public static string Ordinal(int rank) {
        var n = ClampScore(rank);
        var suffix = n % 10 == 1 && n != 11 ? "ST"
            : n % 10 == 2 && n != 12 ? "ND"
            : n % 10 == 3 && n != 13 ? "RD"
            : "TH";
        return n + suffix;
    }
}
