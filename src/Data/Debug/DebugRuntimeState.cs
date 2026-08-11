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
    /// <summary>Live match clock, 0–1. Lighting always follows this.</summary>
    public float TimeOfDay { get; set; } = 0.35f;
    /// <summary>Host jumps the match clock to this value once, then clears it.</summary>
    public float? JumpTimeOfDay { get; set; }
    /// <summary>
    ///     When true, the clock and lighting stay put. Sim still runs.
    ///     Set by <c>time_of_day</c> (a time or <c>true</c>); cleared by <c>false</c>.
    /// </summary>
    public bool FreezeDay { get; set; }
    /// <summary>When true, match simulation holds at the current tick until cleared.</summary>
    public bool FreezeGame { get; set; }
    /// <summary>When true, draw the iso tile grid overlay. Off by default.</summary>
    public bool ShowTileGrid { get; set; }
    /// <summary>When true, draw unit collision circles and building footprint rectangles.</summary>
    public bool ShowCollisionBox { get; set; }
    /// <summary>When true, draw the live telemetry overlay from boot (top-left). Off by default.</summary>
    public bool ShowDebugInfo { get; set; }
    /// <summary>When true, persist and restore the OS game window position and size. On by default.</summary>
    public bool RememberGameWindow { get; set; } = true;
    /// <summary>Last windowed client box. Valid when <see cref="GameWindowW"/> meets the design minimum.</summary>
    public int GameWindowX { get; set; }
    public int GameWindowY { get; set; }
    public int GameWindowW { get; set; }
    public int GameWindowH { get; set; }
    public bool GameWindowMaximized { get; set; }

    public GameWindowPlacement GameWindow {
        get => new(GameWindowX, GameWindowY, GameWindowW, GameWindowH, GameWindowMaximized);
        set {
            GameWindowX = value.X;
            GameWindowY = value.Y;
            GameWindowW = value.Width;
            GameWindowH = value.Height;
            GameWindowMaximized = value.Maximized;
        }
    }
    /// <summary>When true, show the hierarchical Performance Analytics Dashboard on the live game loop.</summary>
    public bool ShowHpDebug {
        get => RtsProfiler.IsTrackingActive;
        set => RtsProfiler.SetActive(value);
    }
    /// <summary>When true, pan is limited by the outer red map edge instead of the blue playable rect.</summary>
    public bool PanUnbound { get; set; }
    /// <summary>When true, draw fog of war. Restored from debug prefs; otherwise seeded from player fog.</summary>
    public bool FogOfWar { get; set; }
    /// <summary>When true, skip weapon and superweapon cooldown waits.</summary>
    public bool DisableCooldown { get; set; }
    /// <summary>When true, play enemy base-control VO (training, construction complete, etc.). Off by default.</summary>
    public bool HearEnemyBaseControl { get; set; }
    /// <summary>When true, skip menus on boot and launch the default local skirmish.</summary>
    public bool AutoSkirmish { get; set; }
    /// <summary>AI opponent level for auto/quicky skirmish: 0 Cannon Fodder … 7 Extinction Event.</summary>
    public int AutoSkirmishDifficulty { get; set; } = 2;
    /// <summary>Occupied players for auto-skirmish (2–8), always split into two teams.</summary>
    public int AutoSkirmishPlayerCount { get; set; } = AutoSkirmishLayout.MinPlayers;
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
    /// <summary>Writes the current session flags (grid, fog, speeds, terminal chrome, auto-skirmish, remember_window_pos_and_size).</summary>
    public Action? PersistSession { get; set; }
    public bool QuickySkirmishRequested { get; set; }
    /// <summary>Debug spawn: tab is <c>infantry</c> or <c>vehicles</c>, count is how many. Returns a terminal line.</summary>
    public Func<string, int, string>? SpawnSidebarUnits { get; set; }
    /// <summary>Debug resources: toAi true fills every match AI; false fills the local player. Returns a terminal line.</summary>
    public Func<bool, string>? GiveFund { get; set; }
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
