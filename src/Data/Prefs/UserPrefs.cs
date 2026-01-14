namespace T1InvRec.Data.Prefs;

/// <summary>
///     Player options persisted next to campaign flags. Language defaults to English.
/// </summary>
public sealed class UserPrefs {
    public string Locale { get; set; } = "en";
    public int MasterVolume { get; set; } = 100;
    public int MusicVolume { get; set; } = 80;
    public int SfxVolume { get; set; } = 100;
    public int VoiceVolume { get; set; } = 100;
    public int AmbientVolume { get; set; } = 70;
    public string Resolution { get; set; } = "1920x1080";
    public string DisplayMode { get; set; } = "Windowed";
    public bool VSync { get; set; } = true;
    public bool FogOfWar { get; set; } = true;
    public bool SeenMultiplayerIntro { get; set; }
    public int RankLevel { get; set; }
    public string RankVariant { get; set; } = "a";
    public bool HideSystemRank { get; set; } = true;
    public string MatchmakingArea { get; set; } = "global";
    public string GameNickname { get; set; } = "";
    public bool HideServiceStatus { get; set; }
    public bool InvertScrollVertical { get; set; }
    public bool InvertScrollHorizontal { get; set; }

    public (int Width, int Height) ParseResolution() {
        var parts = Resolution.Split('x', 'X');
        if (parts.Length == 2
            && int.TryParse(parts[0], out var width)
            && int.TryParse(parts[1], out var height)
            && width >= 1920
            && height >= 1080) {
            return (width, height);
        }

        return (1920, 1080);
    }

    public bool IsFullscreen =>
        string.Equals(DisplayMode, "Fullscreen", StringComparison.OrdinalIgnoreCase);

    public UserPrefs Clone() {
        return new UserPrefs {
            Locale = Locale,
            MasterVolume = MasterVolume,
            MusicVolume = MusicVolume,
            SfxVolume = SfxVolume,
            VoiceVolume = VoiceVolume,
            AmbientVolume = AmbientVolume,
            Resolution = Resolution,
            DisplayMode = DisplayMode,
            VSync = VSync,
            FogOfWar = FogOfWar,
            SeenMultiplayerIntro = SeenMultiplayerIntro,
            RankLevel = RankLevel,
            RankVariant = RankVariant,
            HideSystemRank = HideSystemRank,
            MatchmakingArea = MatchmakingArea,
            GameNickname = GameNickname,
            HideServiceStatus = HideServiceStatus,
            InvertScrollVertical = InvertScrollVertical,
            InvertScrollHorizontal = InvertScrollHorizontal
        };
    }
}
