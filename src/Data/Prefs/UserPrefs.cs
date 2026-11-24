using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Prefs;

/// <summary>
///     Player options persisted next to campaign flags. Language defaults to English.
/// </summary>
public sealed class UserPrefs {
    public string Locale { get; set; } = "en";
    public int MasterVolume { get; set; } = AudioMixer.Center;
    public int MusicVolume { get; set; } = AudioMixer.Center;
    public int SfxVolume { get; set; } = AudioMixer.Center;
    public int VoiceVolume { get; set; } = AudioMixer.Center;
    public int AmbientVolume { get; set; } = AudioMixer.Center;
    public int MaxAudioChannels { get; set; } = 10;
    public int DynamicRangeCompression { get; set; } = AudioMixer.Center;
    public int UnitBarkFrequency { get; set; } = AudioMixer.Center;
    public string AudioQuality { get; set; } = QualityPresets.UltraHighest;
    public string Resolution { get; set; } = "1920x1080";
    public string DisplayMode { get; set; } = "Windowed";
    public bool VSync { get; set; } = true;
    /// <summary>Unused by player Options (V-Sync only). Kept so old JSON still loads.</summary>
    public int FrameCap { get; set; }
    public bool IntegerScaling { get; set; } = true;
    public string GraphicsQuality { get; set; } = QualityPresets.Medium;
    public string SpriteQuality { get; set; } = QualityPresets.Medium;
    public string DynamicLightLimit { get; set; } = QualityPresets.Low;
    public string ShadowQuality { get; set; } = QualityPresets.Medium;
    public string GlobalIllumination { get; set; } = QualityPresets.Low;
    public bool FogOfWar { get; set; } = true;
    public int DefaultGameSpeed { get; set; } = 1;
    /// <summary>Keyboard and screen-edge pan multiplier (1–10). Mouse-wheel zoom is unchanged.</summary>
    public int DefaultScrollSpeed { get; set; } = 1;
    public bool CommandCenterRepair { get; set; }
    public int SuperWeapons { get; set; } = 3;
    /// <summary>When true, ISO shipping containers appear as map/logistics cargo. JSON key stays SupplyCrates for save compatibility.</summary>
    public bool SupplyCrates { get; set; }
    public string WinCondition { get; set; } = nameof(VictoryCondition.Annihilation);
    public int StartingCredits { get; set; } = 10000;
    public int StartingVehicles { get; set; } = 5;
    public int StartingInfantry { get; set; } = 10;
    /// <summary>When true, the in-match clock and lighting run. Off freezes them at the current moment.</summary>
    public bool DayNightCycle { get; set; } = true;
    /// <summary>Unused by player Options (cycle on/off only). Kept so old JSON still loads.</summary>
    public int DayNightHour { get; set; } = 10;
    public bool SeenMultiplayerIntro { get; set; }
    public int RankLevel { get; set; }
    public string RankVariant { get; set; } = "a";
    /// <summary>When true, the hardware rank prefix is omitted from the callsign.</summary>
    public bool HideSystemRank { get; set; }
    public string MatchmakingArea { get; set; } = "global";
    public string GameNickname { get; set; } = "";
    public bool HideServiceStatus { get; set; }
    /// <summary>Debug: show the frozen menu-key legend tab in Settings. Off by default.</summary>
    public bool ShowMenuKeys { get; set; }
    /// <summary>Debug: live telemetry overlay from boot (FPS, sim, memory). Off by default; persists once toggled.</summary>
    public bool ShowDebugInfo { get; set; }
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

    /// <summary>
    ///     Older saves stored every audio slider at 100 (max). Snap that bundle to center so
    ///     new defaults take effect without a manual reset.
    /// </summary>
    public bool MigrateLegacyMaxAudioSliders() {
        if (MasterVolume != 100
            || MusicVolume != 100
            || SfxVolume != 100
            || VoiceVolume != 100
            || AmbientVolume != 100) {
            return false;
        }

        MasterVolume = AudioMixer.Center;
        MusicVolume = AudioMixer.Center;
        SfxVolume = AudioMixer.Center;
        VoiceVolume = AudioMixer.Center;
        AmbientVolume = AudioMixer.Center;
        if (DynamicRangeCompression == 100) {
            DynamicRangeCompression = AudioMixer.Center;
        }

        if (UnitBarkFrequency == 100) {
            UnitBarkFrequency = AudioMixer.Center;
        }

        return true;
    }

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
            DefaultGameSpeed = DefaultGameSpeed,
            DefaultScrollSpeed = DefaultScrollSpeed,
            CommandCenterRepair = CommandCenterRepair,
            SuperWeapons = SuperWeapons,
            SupplyCrates = SupplyCrates,
            WinCondition = WinCondition,
            StartingCredits = StartingCredits,
            StartingVehicles = StartingVehicles,
            StartingInfantry = StartingInfantry,
            DayNightCycle = DayNightCycle,
            DayNightHour = DayNightHour,
            SeenMultiplayerIntro = SeenMultiplayerIntro,
            RankLevel = RankLevel,
            RankVariant = RankVariant,
            HideSystemRank = HideSystemRank,
            MatchmakingArea = MatchmakingArea,
            GameNickname = GameNickname,
            HideServiceStatus = HideServiceStatus,
            ShowMenuKeys = ShowMenuKeys,
            ShowDebugInfo = ShowDebugInfo,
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
        DefaultGameSpeed = other.DefaultGameSpeed;
        DefaultScrollSpeed = other.DefaultScrollSpeed;
        CommandCenterRepair = other.CommandCenterRepair;
        SuperWeapons = other.SuperWeapons;
        SupplyCrates = other.SupplyCrates;
        WinCondition = other.WinCondition;
        StartingCredits = other.StartingCredits;
        StartingVehicles = other.StartingVehicles;
        StartingInfantry = other.StartingInfantry;
        DayNightCycle = other.DayNightCycle;
        DayNightHour = other.DayNightHour;
        SeenMultiplayerIntro = other.SeenMultiplayerIntro;
        RankLevel = other.RankLevel;
        RankVariant = other.RankVariant;
        HideSystemRank = other.HideSystemRank;
        MatchmakingArea = other.MatchmakingArea;
        GameNickname = other.GameNickname;
        HideServiceStatus = other.HideServiceStatus;
        ShowMenuKeys = other.ShowMenuKeys;
        ShowDebugInfo = other.ShowDebugInfo;
        InvertScrollVertical = other.InvertScrollVertical;
        InvertScrollHorizontal = other.InvertScrollHorizontal;
    }
}
