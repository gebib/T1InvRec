using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Mutable flags the debug terminal reads and writes. Host (Game1) fills hashes / match state.
/// </summary>
public sealed class DebugRuntimeState {
    public string Version { get; set; } = "0.0.0";
    public string DataHash { get; set; } = "";
    public string SimulationHash { get; set; } = "";
    public bool InMatch { get; set; }
    public bool UnlockCampaigns { get; set; }
    public bool UnlockSpeedrun { get; set; }
    public bool CloseOverlayRequested { get; set; }
    public bool OpenCreditsRequested { get; set; }
    public string? GotoScreenRequested { get; set; }
    public bool PauseSim { get; set; }
    public float SimSpeed { get; set; } = 1f;
    public int GameSpeedSetting { get; set; } = DebugTimeScale.Default;
    public int DayNightCycleSpeed { get; set; } = DebugTimeScale.Default;
    /// <summary>When set, the match day/night cycle stays locked at this fraction of a day (0–1).</summary>
    public float? FrozenTimeOfDay { get; set; }
    /// <summary>Hour part of <see cref="FrozenTimeOfDay"/> for older prefs and tests. Null when the clock is free.</summary>
    public int? FrozenHour {
        get => FrozenTimeOfDay is { } time ? DebugDayClock.HourOf(time) : null;
        set => FrozenTimeOfDay = value is { } hour ? DebugDayClock.AtHour(hour) : null;
    }
    /// <summary>Host captures the live clock into <see cref="FrozenTimeOfDay"/> on the next frame.</summary>
    public bool FreezeDayAtNow { get; set; }
    /// <summary>Live match clock, 0–1. Used by <c>freeze_the_day true</c>.</summary>
    public Func<float>? ReadMatchTimeOfDay { get; set; }
    /// <summary>When true, match simulation holds at the current tick until cleared.</summary>
    public bool FreezeGame { get; set; }
    /// <summary>When true, draw the iso tile grid overlay. Off by default.</summary>
    public bool ShowTileGrid { get; set; }
    /// <summary>When true, draw unit collision circles and building footprint rectangles.</summary>
    public bool ShowCollisionBox { get; set; }
    /// <summary>When true, draw the live gameplay debug overlay (top-left). Off by default.</summary>
    public bool ShowDebugInfo { get; set; }
    /// <summary>When true, pan is limited by the outer red map edge instead of the blue playable rect.</summary>
    public bool PanUnbound { get; set; }
    /// <summary>When true, draw fog of war. Restored from debug prefs; otherwise seeded from player fog.</summary>
    public bool FogOfWar { get; set; }
    /// <summary>When true, play enemy base-control VO (training, construction complete, etc.). Off by default.</summary>
    public bool HearEnemyBaseControl { get; set; }
    /// <summary>When true, skip menus on boot and launch the default local skirmish.</summary>
    public bool AutoSkirmish { get; set; }
    /// <summary>AI opponent level for auto/quicky skirmish: 0 Cannon Fodder … 7 Extinction Event.</summary>
    public int AutoSkirmishDifficulty { get; set; } = 2;
    /// <summary>When true (default), each launch uses the next map in alphabetical order.</summary>
    public bool AutoSkirmishCycleMaps { get; set; } = true;
    /// <summary>Pinned map id when not cycling.</summary>
    public string AutoSkirmishMapId { get; set; } = "";
    /// <summary>Index into the alphabetical map list for the next cycle launch.</summary>
    public int AutoSkirmishCycleIndex { get; set; }
    /// <summary>Next slot-palette index for auto/quicky skirmish team colors (0–7).</summary>
    public int AutoSkirmishCycleColorIndex { get; set; }
    /// <summary>Optional live map list (pack + catalog). Falls back to the skirmish catalog.</summary>
    public Func<IReadOnlyList<ListedMapInfo>>? ListMaps { get; set; }
    /// <summary>Optional live pack index for terminal asset autofill (maps, units, missions).</summary>
    public Func<DebugAssetIndex>? Assets { get; set; }
    /// <summary>Starts a chunked spawn so the terminal can show progress. Null = use <see cref="SpawnSidebarUnits"/> synchronously.</summary>
    public Func<string, int, IDebugTerminalWork?>? BeginSpawnWork { get; set; }
    public Action<bool>? PersistUnlockCampaigns { get; set; }
    public Action<bool>? PersistUnlockSpeedrun { get; set; }
    public Action<string>? CompleteMission { get; set; }
    public Action? ResetProgress { get; set; }
    public Action<bool>? PersistMpFirstTime { get; set; }
    public Action<string>? SetRank { get; set; }
    public Action<bool>? PersistHideServiceStatus { get; set; }
    public bool ShowMenuKeys { get; set; }
    public Action<bool>? PersistShowMenuKeys { get; set; }
    public Action<bool>? PersistShowDebugInfo { get; set; }
    /// <summary>Writes the current session flags (grid, fog, speeds, terminal chrome, auto-skirmish).</summary>
    public Action? PersistSession { get; set; }
    public bool QuickySkirmishRequested { get; set; }
    /// <summary>Debug spawn: tab is <c>infantry</c> or <c>vehicles</c>, count is how many. Returns a terminal line.</summary>
    public Func<string, int, string>? SpawnSidebarUnits { get; set; }
    public DebugTerminalStyle Style { get; } = new();

    public bool ConsumeCloseOverlay() {
        if (!CloseOverlayRequested) {
            return false;
        }

        CloseOverlayRequested = false;
        return true;
    }

    public bool ConsumeOpenCredits() {
        if (!OpenCreditsRequested) {
            return false;
        }

        OpenCreditsRequested = false;
        return true;
    }

    public string? ConsumeGotoScreen() {
        var name = GotoScreenRequested;
        GotoScreenRequested = null;
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    public bool ConsumeQuickySkirmish() {
        if (!QuickySkirmishRequested) {
            return false;
        }

        QuickySkirmishRequested = false;
        return true;
    }
}
