using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Prefs;

/// <summary>
///     Default skirmish / match knobs shown on Settings → GAME.
/// </summary>
public static class GameplayOptions {
    public static readonly int[] Speeds = [1, 2, 3, 4, 5];
    public static readonly int[] ScrollSpeeds = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
    public static readonly int[] SuperWeaponLevels = [0, 1, 2, 3];
    public static readonly int[] StartingCredits = [5000, 10000, 20000, 50000];
    public static readonly int[] StartingCounts = [0, 5, 10, 15, 20];
    public static readonly int[] DayHours = [0, 6, 8, 10, 12, 14, 16, 18, 22];

    public static readonly VictoryCondition[] Victories = [
        VictoryCondition.Annihilation,
        VictoryCondition.CaptureHq,
        VictoryCondition.DestroyHq
    ];

    public static int IndexOf(int[] values, int value, int fallback = 0) {
        var i = Array.IndexOf(values, value);
        return i < 0 ? fallback : i;
    }

    public static int ClampDayHour(int hour) {
        var i = Array.IndexOf(DayHours, hour);
        return i < 0 ? 10 : DayHours[i];
    }

    public static int ClampSpeed(int value) {
        return value is >= 1 and <= 5 ? value : 1;
    }

    public static int ClampScrollSpeed(int value) {
        return value is >= 1 and <= 10 ? value : 1;
    }

    public static float SpeedMultiplier(int value) {
        return ClampSpeed(value);
    }

    public static VictoryCondition ParseVictory(string? token) {
        if (Enum.TryParse<VictoryCondition>(token, true, out var victory)
            && Array.IndexOf(Victories, victory) >= 0) {
            return victory;
        }

        return VictoryCondition.Annihilation;
    }

    /// <summary>
    ///     Launch knobs owned by Settings → GAME. Used for auto-skirmish and any
    ///     match that does not set its own victory/speed on the setup screen.
    /// </summary>
    public static void ApplyLaunchPrefs(MatchSetup setup, UserPrefs prefs) {
        setup.GameSpeed = SpeedMultiplier(prefs.DefaultGameSpeed);
        setup.Victory = ParseVictory(prefs.WinCondition);
    }
}
