namespace T1InvRec.Data.Hardware;

/// <summary>Attaches or strips the hardware rank prefix on a player nickname.</summary>
public static class CallsignFormat {
    public static string Shown(string? nickname, string? tag, bool hidePrefix) {
        var nick = (nickname ?? "").Trim();
        if (hidePrefix || string.IsNullOrWhiteSpace(tag) || nick.Length == 0) {
            return nick;
        }

        var token = SystemRankCatalog.Bracket(tag);
        if (nick.StartsWith(token, StringComparison.OrdinalIgnoreCase)) {
            return nick;
        }

        return token + nick;
    }

    public static bool TrySplit(string? shown, out string tag, out string nickname) {
        tag = "";
        nickname = (shown ?? "").Trim();
        if (nickname.Length < 6 || nickname[0] != '[') {
            return false;
        }

        var close = nickname.IndexOf(']');
        if (close < 4) {
            return false;
        }

        var inner = nickname[1..close];
        if (!SystemRankCatalog.TryParseTag(inner, out _, out _)) {
            return false;
        }

        tag = inner.ToUpperInvariant();
        nickname = nickname[(close + 1)..].TrimStart();
        return true;
    }
}
