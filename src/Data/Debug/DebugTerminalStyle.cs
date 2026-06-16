using System.Globalization;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Session chrome for the debug terminal window. 100% transparency stays slightly visible.
/// </summary>
public sealed class DebugTerminalStyle {
    public const int OpaqueFillAlpha = 230;
    public const int GhostFillAlpha = 36;
    /// <summary>Navy plate, same family as menu <c>UiTheme.Bg</c>.</summary>
    public static readonly DebugRgb DefaultBackground = new(10, 16, 22);
    /// <summary>Steel border, same as menu chrome.</summary>
    public static readonly DebugRgb DefaultFrame = new(42, 58, 72);
    /// <summary>Amber prompt, same family as menu section headers.</summary>
    public static readonly DebugRgb DefaultInput = new(255, 176, 88);
    /// <summary>Cool telemetry, not neon green.</summary>
    public static readonly DebugRgb DefaultOutput = new(198, 224, 236);
    public static readonly DebugRgb DefaultError = new(255, 132, 118);
    /// <summary>Desert gold for command names.</summary>
    public static readonly DebugRgb DefaultCommand = new(245, 214, 128);

    public static readonly DebugRgb LegacyBackground = new(8, 12, 22);
    public static readonly DebugRgb LegacyFrame = new(42, 58, 72);
    public static readonly DebugRgb LegacyInput = new(255, 158, 48);
    public static readonly DebugRgb LegacyOutput = new(110, 214, 132);
    public static readonly DebugRgb LegacyError = new(255, 86, 74);
    public static readonly DebugRgb LegacyCommand = new(255, 210, 90);
    public static readonly DebugRgb DullInput = new(212, 136, 71);
    public static readonly DebugRgb DullOutput = new(154, 176, 186);
    public static readonly DebugRgb DullError = new(232, 118, 108);
    public static readonly DebugRgb DullCommand = new(196, 165, 116);

    public int TransparencyPercent { get; set; }
    public DebugRgb Background { get; set; } = DefaultBackground;
    public DebugRgb Frame { get; set; } = DefaultFrame;
    public DebugRgb Input { get; set; } = DefaultInput;
    public DebugRgb Output { get; set; } = DefaultOutput;
    public DebugRgb Error { get; set; } = DefaultError;
    public DebugRgb Command { get; set; } = DefaultCommand;
    public int WindowWidth { get; set; } = DebugTerminalWindow.DefaultWidth;
    public int WindowHeight { get; set; } = DebugTerminalWindow.DefaultHeight;

    public byte FillAlpha {
        get {
            var t = Math.Clamp(TransparencyPercent, 0, 100) / 100.0;
            return (byte)Math.Round(OpaqueFillAlpha + (GhostFillAlpha - OpaqueFillAlpha) * t);
        }
    }

    public byte CaptionAlpha => (byte)Math.Clamp(FillAlpha + 48, GhostFillAlpha, 255);

    public void Reset() {
        TransparencyPercent = 0;
        Background = DefaultBackground;
        Frame = DefaultFrame;
        Input = DefaultInput;
        Output = DefaultOutput;
        Error = DefaultError;
        Command = DefaultCommand;
        WindowWidth = DebugTerminalWindow.DefaultWidth;
        WindowHeight = DebugTerminalWindow.DefaultHeight;
    }

    public static bool TryParsePercent(string? text, out int percent) {
        percent = 0;
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var token = text.Trim();
        if (token.EndsWith('%')) {
            token = token[..^1].Trim();
        }

        if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) {
            return false;
        }

        percent = Math.Clamp(value, 0, 100);
        return true;
    }

    /// <summary>Maps a previous factory default to the current theme. Custom colors are left alone.</summary>
    public static DebugRgb UpgradeLegacy(DebugRgb value, DebugRgb legacy, DebugRgb current) {
        return value.Equals(legacy) ? current : value;
    }

    public static DebugRgb UpgradeFactory(DebugRgb value, DebugRgb oldest, DebugRgb previous, DebugRgb current) {
        return UpgradeLegacy(UpgradeLegacy(value, oldest, current), previous, current);
    }
}
