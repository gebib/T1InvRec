using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Gameplay;

/// <summary>Tactical bookmark kinds. One type per flag. Default is Danger.</summary>
public enum TacticalMarkKind {
    Attack = 0,
    Defend = 1,
    Danger = 2,
    Build = 3
}

/// <summary>
///     Match rules for planted flags. Lifetime is 60 seconds of simulation time
///     (600 ticks at 10 Hz). Game speed shortens wall duration the same way it
///     shortens everything else — lockstep cannot use a wall clock.
/// </summary>
public static class TacticalMarkRules {
    public const int MaxPerPlayer = 3;
    public const int LifeTicks = 600;
    public const int MaxNoteChars = 48;
    public const int DecodeChebyshev = 1;
    public const int HqKeepoutChebyshev = 8;
    public const int AiNearHqMin = 10;
    public const int AiNearHqMax = 14;

    public static string FactionTag(FactionId faction) {
        return faction switch {
            FactionId.ACF => "ACF",
            FactionId.UFO_Kethrani => "UFO",
            _ => "NAAF"
        };
    }

    public static string Token(TacticalMarkKind kind) {
        return kind switch {
            TacticalMarkKind.Attack => "attack",
            TacticalMarkKind.Defend => "defend",
            TacticalMarkKind.Build => "build",
            _ => "danger"
        };
    }

    public static TacticalMarkKind ParseKind(string? token) {
        if (string.Equals(token, "attack", StringComparison.OrdinalIgnoreCase)) {
            return TacticalMarkKind.Attack;
        }

        if (string.Equals(token, "defend", StringComparison.OrdinalIgnoreCase)) {
            return TacticalMarkKind.Defend;
        }

        if (string.Equals(token, "build", StringComparison.OrdinalIgnoreCase)) {
            return TacticalMarkKind.Build;
        }

        return TacticalMarkKind.Danger;
    }

    public static bool Beside(int ax, int ay, int bx, int by) {
        return Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by)) <= DecodeChebyshev;
    }

    public static bool InHqKeepout(int tileX, int tileY, int hqX, int hqY, int footprintW, int footprintH) {
        var cx = hqX + Math.Max(1, footprintW) / 2;
        var cy = hqY + Math.Max(1, footprintH) / 2;
        return Math.Max(Math.Abs(tileX - cx), Math.Abs(tileY - cy)) <= HqKeepoutChebyshev;
    }

    /// <summary>
    ///     Allies and the owner always read the note. Enemies see a faction cover line
    ///     unless a friendly engineer is decoding beside the flag.
    /// </summary>
    public static string HoverLine(bool friendly, bool decoding, TacticalMarkKind kind, string note, FactionId faction, string coverFormat) {
        if (friendly || decoding) {
            if (!string.IsNullOrWhiteSpace(note)) {
                return note;
            }

            return kind switch {
                TacticalMarkKind.Attack => "ATTACK!",
                TacticalMarkKind.Defend => "DEFEND",
                TacticalMarkKind.Build => "BUILD",
                _ => "DANGER"
            };
        }

        return string.Format(coverFormat, FactionTag(faction));
    }

    public static (byte R, byte G, byte B) TypeRgb(TacticalMarkKind kind) {
        return kind switch {
            TacticalMarkKind.Attack => (220, 36, 36),
            TacticalMarkKind.Defend => (48, 140, 220),
            TacticalMarkKind.Build => (48, 180, 72),
            _ => (232, 196, 48)
        };
    }
}

/// <summary>Packs kind + note into <c>GameCommand.DefId</c> for lockstep.</summary>
public static class TacticalMarkCodec {
    public static string Pack(TacticalMarkKind kind, string? note) {
        return TacticalMarkRules.Token(kind) + "|" + Sanitize(note);
    }

    public static bool TryParse(string? payload, out TacticalMarkKind kind, out string note) {
        kind = TacticalMarkKind.Danger;
        note = "";
        if (string.IsNullOrEmpty(payload)) {
            return false;
        }

        var split = payload.IndexOf('|');
        if (split < 0) {
            kind = TacticalMarkRules.ParseKind(payload);
            return true;
        }

        kind = TacticalMarkRules.ParseKind(payload[..split]);
        note = Sanitize(payload[(split + 1)..]);
        return true;
    }

    public static string Sanitize(string? note) {
        if (string.IsNullOrEmpty(note)) {
            return "";
        }

        var chars = new char[Math.Min(note.Length, TacticalMarkRules.MaxNoteChars)];
        var n = 0;
        foreach (var c in note) {
            if (n >= chars.Length) {
                break;
            }

            if (c is '|' or '\n' or '\r' or '\0') {
                continue;
            }

            chars[n++] = c;
        }

        return n == 0 ? "" : new string(chars, 0, n).Trim();
    }
}
