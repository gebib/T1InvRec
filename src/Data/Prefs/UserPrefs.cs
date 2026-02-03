namespace T1InvRec.Data.Prefs;

/// <summary>
///     Player options persisted next to campaign flags. Language defaults to English.
/// </summary>
public sealed class UserPrefs {
    public string Locale { get; set; } = "en";
    public int MasterVolume { get; set; } = 100;
    public int MusicVolume { get; set; } = 100;
    public int SfxVolume { get; set; } = 100;
    public int VoiceVolume { get; set; } = 100;
    public int AmbientVolume { get; set; } = 100;
    public int MaxAudioChannels { get; set; } = 10;
    public int DynamicRangeCompression { get; set; } = 100;
    public int UnitBarkFrequency { get; set; } = 100;
    public string AudioQuality { get; set; } = QualityPresets.UltraHighest;
    public string Resolution { get; set; } = "1920x1080";
    public string DisplayMode { get; set; } = "Windowed";
    public bool VSync { get; set; } = true;
    public int FrameCap { get; set; } = 60;
    public bool IntegerScaling { get; set; } = true;
    public string GraphicsQuality { get; set; } = QualityPresets.UltraHighest;
    public string SpriteQuality { get; set; } = QualityPresets.High;
    public string DynamicLightLimit { get; set; } = QualityPresets.Severe;
    public string ShadowQuality { get; set; } = QualityPresets.High;
    public string GlobalIllumination { get; set; } = QualityPresets.High;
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
            MaxAudioChannels = MaxAudioChannels,
            DynamicRangeCompression = DynamicRangeCompression,
            UnitBarkFrequency = UnitBarkFrequency,
            AudioQuality = AudioQuality,
            Resolution = Resolution,
            DisplayMode = DisplayMode,
            VSync = VSync,
            FrameCap = FrameCap,
            IntegerScaling = IntegerScaling,
            GraphicsQuality = GraphicsQuality,
            SpriteQuality = SpriteQuality,
            DynamicLightLimit = DynamicLightLimit,
            ShadowQuality = ShadowQuality,
            GlobalIllumination = GlobalIllumination,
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

    public void CopyFrom(UserPrefs other) {
        Locale = other.Locale;
        MasterVolume = other.MasterVolume;
        MusicVolume = other.MusicVolume;
        SfxVolume = other.SfxVolume;
        VoiceVolume = other.VoiceVolume;
        AmbientVolume = other.AmbientVolume;
        MaxAudioChannels = other.MaxAudioChannels;
        DynamicRangeCompression = other.DynamicRangeCompression;
        UnitBarkFrequency = other.UnitBarkFrequency;
        AudioQuality = other.AudioQuality;
        Resolution = other.Resolution;
        DisplayMode = other.DisplayMode;
        VSync = other.VSync;
        FrameCap = other.FrameCap;
        IntegerScaling = other.IntegerScaling;
        GraphicsQuality = other.GraphicsQuality;
        SpriteQuality = other.SpriteQuality;
        DynamicLightLimit = other.DynamicLightLimit;
        ShadowQuality = other.ShadowQuality;
        GlobalIllumination = other.GlobalIllumination;
        FogOfWar = other.FogOfWar;
        SeenMultiplayerIntro = other.SeenMultiplayerIntro;
        RankLevel = other.RankLevel;
        RankVariant = other.RankVariant;
        HideSystemRank = other.HideSystemRank;
        MatchmakingArea = other.MatchmakingArea;
        GameNickname = other.GameNickname;
        HideServiceStatus = other.HideServiceStatus;
        InvertScrollVertical = other.InvertScrollVertical;
        InvertScrollHorizontal = other.InvertScrollHorizontal;
    }
}
