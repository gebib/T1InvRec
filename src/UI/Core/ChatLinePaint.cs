using Microsoft.Xna.Framework;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Text;

namespace T1InvRec.UI.Core;

/// <summary>One colored slice of a chat or log line.</summary>
public readonly record struct UiGlyphRun(string Text, Color Color);

/// <summary>
///     Pause-2 chat line: cyan clock, faction rank tag, clan, orange callsign, steel body.
/// </summary>
public static class ChatLinePaint {
    public static string Stamp(DateTimeOffset when) {
        return when.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string FactionCode(FactionId faction) {
        return faction switch {
            FactionId.ACF => "AC",
            FactionId.UFO_Kethrani => "KE",
            _ => "NA"
        };
    }

    public static string RankToken(FactionId faction, int rankLevel) {
        return "[" + FactionCode(faction) + "-L" + RankCatalog.ClampLevel(rankLevel) + "]";
    }

    public static Color RankColor(FactionId faction) {
        return faction switch {
            FactionId.ACF => UiTheme.Acf,
            FactionId.UFO_Kethrani => UiTheme.Kethrani,
            _ => UiTheme.Naaf
        };
    }

    public static string Plain(string stamp, string rankToken, string clan, string name, string body, string? systemTag = null) {
        var line = stamp + " " + rankToken;
        if (!string.IsNullOrWhiteSpace(clan)) {
            line += " [" + clan.Trim() + "]";
        }

        return line + " " + CallsignFormat.Shown(name, systemTag, hidePrefix: false) + ": " + body;
    }

    public static IReadOnlyList<UiGlyphRun> Match(
        string stamp,
        string rankToken,
        Color rankColor,
        string clan,
        string name,
        string body,
        string? systemTag = null) {
        var runs = new List<UiGlyphRun> {
            new(stamp, UiTheme.CyanSoft),
            new(" " + rankToken, rankColor)
        };
        if (!string.IsNullOrWhiteSpace(clan)) {
            runs.Add(new(" [" + clan.Trim() + "]", UiTheme.CyanSoft));
        }

        var nick = name.Trim();
        if (!string.IsNullOrWhiteSpace(systemTag)) {
            runs.Add(new(" " + SystemRankCatalog.Bracket(systemTag), SystemRankPaint.Color(systemTag)));
            runs.Add(new(nick + ":", UiTheme.Orange));
        } else {
            runs.Add(new(" " + nick + ":", UiTheme.Orange));
        }

        if (!string.IsNullOrEmpty(body)) {
            runs.Add(new(" " + body, UiTheme.Text));
        }

        return runs;
    }

    public static List<UiGlyphRun> Slice(IReadOnlyList<UiGlyphRun> runs, int start, int length) {
        var sliced = new List<UiGlyphRun>();
        var cursor = 0;
        var end = start + Math.Max(0, length);
        foreach (var run in runs) {
            var runEnd = cursor + run.Text.Length;
            var a = Utf8Text.AlignDown(run.Text, Math.Max(start, cursor) - cursor);
            var b = Utf8Text.AlignDown(run.Text, Math.Min(end, runEnd) - cursor);
            if (b > a) {
                sliced.Add(new UiGlyphRun(run.Text[a..b], run.Color));
            }

            cursor = runEnd;
            if (cursor >= end) {
                break;
            }
        }

        return sliced;
    }

    /// <summary>Lobby / whisper lines stored as <c>Name: body</c>.</summary>
    public static IReadOnlyList<UiGlyphRun> Menu(string line) {
        var split = line.IndexOf(':');
        if (split <= 0) {
            return [new UiGlyphRun(line, UiTheme.Text)];
        }

        var name = line[..split];
        var body = line[split..].Length > 1 ? line[(split + 1)..] : "";
        if (CallsignFormat.TrySplit(name, out var tag, out var nick)) {
            return [
                new UiGlyphRun(SystemRankCatalog.Bracket(tag), SystemRankPaint.Color(tag)),
                new UiGlyphRun(nick + ":", UiTheme.Orange),
                new UiGlyphRun(body, UiTheme.Text)
            ];
        }

        return [
            new UiGlyphRun(name + ":", UiTheme.Orange),
            new UiGlyphRun(body, UiTheme.Text)
        ];
    }
}
