namespace T1InvRec.Data.Debug;

/// <summary>24-hour clock helpers for the debug day/night freeze command.</summary>
public static class DebugDayClock {
    public const int MinutesPerDay = 24 * 60;

    public static float Wrap(float timeOfDay) {
        var t = timeOfDay % 1f;
        if (t < 0f) {
            t += 1f;
        }

        return t;
    }

    public static float AtHour(int hour) {
        return Math.Clamp(hour, 0, 23) / 24f;
    }

    public static float AtHourMinute(int hour, int minute) {
        var h = Math.Clamp(hour, 0, 23);
        var m = Math.Clamp(minute, 0, 59);
        return (h * 60 + m) / (float)MinutesPerDay;
    }

    public static int HourOf(float timeOfDay) {
        return MinutesOf(timeOfDay) / 60;
    }

    public static int MinutesOf(float timeOfDay) {
        var total = (int)MathF.Floor(Wrap(timeOfDay) * MinutesPerDay);
        if (total < 0) {
            total = 0;
        }

        return total % MinutesPerDay;
    }

    public static string Format(float timeOfDay) {
        var total = MinutesOf(timeOfDay);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    public static bool TryParse(string? token, out float timeOfDay) {
        timeOfDay = 0f;
        if (string.IsNullOrWhiteSpace(token)) {
            return false;
        }

        var text = token.Trim();
        var colon = text.IndexOf(':');
        if (colon < 0) {
            if (!int.TryParse(text, out var hour) || hour < 0 || hour > 23) {
                return false;
            }

            timeOfDay = AtHour(hour);
            return true;
        }

        if (!int.TryParse(text[..colon], out var h) || h < 0 || h > 23) {
            return false;
        }

        var rest = text[(colon + 1)..];
        var second = rest.IndexOf(':');
        if (second >= 0) {
            rest = rest[..second];
        }

        if (!int.TryParse(rest, out var minute) || minute < 0 || minute > 59) {
            return false;
        }

        timeOfDay = AtHourMinute(h, minute);
        return true;
    }
}
