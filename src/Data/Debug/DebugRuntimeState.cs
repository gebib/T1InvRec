using T1InvRec.Data.Layout;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Mutable flags the studio profiler reads and writes. Host (Game1) fills hashes / match state.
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
    /// <summary>Default windowed client size from <c>set_default_window_size</c>. Not updated by drag-resize.</summary>
    public int GameWindowX { get; set; }
    public int GameWindowY { get; set; }
    public int GameWindowW { get; set; } = LetterboxMath.DesignWidth;
    public int GameWindowH { get; set; } = LetterboxMath.DesignHeight;
    public bool GameWindowMaximized { get; set; }
    /// <summary>Host applies <c>set_default_window_size</c> to the live OS window (centered).</summary>
    public Action<int, int>? ApplyDefaultWindowSize { get; set; }
    /// <summary>Host reapplies V-Sync and the studio frame cap.</summary>
    public Action? ApplyStudioVideo { get; set; }
    /// <summary>Studio-only FPS cap. 0 = unlimited. Players use V-Sync in Options.</summary>
    public int FrameCap { get; set; }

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
    /// <summary>When true, skip skirmish AI ticks. Commands and movement still run.</summary>
    public bool TurnOffAi {
        get => SimPerfCuts.TurnOffAi;
        set => SimPerfCuts.TurnOffAi = value;
    }
    /// <summary>When true, skip A*, region path, flow fields, and terrain detour. Units still walk at Goal.</summary>
    public bool TurnOffPathFinding {
        get => SimPerfCuts.TurnOffPathFinding;
        set => SimPerfCuts.TurnOffPathFinding = value;
    }
    /// <summary>When true, skip separate / sidestep / make-way. Units may overlap.</summary>
    public bool TurnOffCollision {
        get => SimPerfCuts.TurnOffCollision;
        set => SimPerfCuts.TurnOffCollision = value;
    }
    /// <summary>When true, skip the hash grid. Nearby lookups scan living units.</summary>
    public bool TurnOffSpatialQueries {
        get => SimPerfCuts.TurnOffSpatialQueries;
        set => SimPerfCuts.TurnOffSpatialQueries = value;
    }
    public bool TurnOffCombat {
        get => SimPerfCuts.TurnOffCombat;
        set => SimPerfCuts.TurnOffCombat = value;
    }
    public bool TurnOffMovement {
        get => SimPerfCuts.TurnOffMovement;
        set => SimPerfCuts.TurnOffMovement = value;
    }
    /// <summary>When true, pan is limited by the outer red map edge instead of the blue playable rect (<c>show_outer_edge</c>).</summary>
    public bool PanUnbound { get; set; }
    /// <summary>True when the profiler window has a saved client position.</summary>
    public bool HasStudioWindow { get; set; }
    public int StudioX { get; set; }
    public int StudioY { get; set; }
    public int StudioW { get; set; }
    public int StudioH { get; set; }
    /// <summary>Host recenters the profiler on the next open after a profiler reset.</summary>
    public bool RequestStudioRecenter { get; set; }
    /// <summary>Output-log share of the log/spike split, 0–1. Default 0.5 is centered.</summary>
    public float StudioLogSplit { get; set; } = 0.5f;
    /// <summary>0 = InGame tab, 1 = Profiler tab.</summary>
    public int StudioTab { get; set; }
    public float StudioLeftWidth { get; set; } = 392f;
    public float StudioPlotHeight { get; set; } = 64f;
    /// <summary>Share of leftover right-column height for System Cuts (with timing + logs).</summary>
    public float StudioCutsShare { get; set; } = 0.38f;
    /// <summary>Share of leftover right-column height for Subsystem Timing.</summary>
    public float StudioTableShare { get; set; } = 0.34f;

    public void ResetStudioLayout() {
        HasStudioWindow = false;
        StudioX = 0;
        StudioY = 0;
        StudioW = 0;
        StudioH = 0;
        StudioLogSplit = 0.5f;
        StudioTab = 0;
        StudioLeftWidth = 392f;
        StudioPlotHeight = 64f;
        StudioCutsShare = 0.38f;
        StudioTableShare = 0.34f;
        RequestStudioRecenter = true;
    }
    /// <summary>When true, draw fog of war. Restored from debug prefs; otherwise seeded from player fog.</summary>
    public bool FogOfWar { get; set; }
    /// <summary>When true, skip weapon and superweapon cooldown waits.</summary>
    public bool DisableCooldown { get; set; }
    /// <summary>Studio-only: AI plants tactical marks (including under fog). Off by default.</summary>
    public bool AiCanBookmark { get; set; }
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
    /// <summary>When true (default), each launch uses the next AI difficulty.</summary>
    public bool AutoSkirmishCycleDifficulty { get; set; } = true;
    /// <summary>When true (default), each launch uses the next player count (2–8).</summary>
    public bool AutoSkirmishCyclePlayers { get; set; } = true;
    /// <summary>When true (default), each launch walks the slot-color palette.</summary>
    public bool AutoSkirmishCycleColors { get; set; } = true;
    /// <summary>Pinned map id when not cycling.</summary>
    public string AutoSkirmishMapId { get; set; } = "";
    /// <summary>Index into the alphabetical map list for the next cycle launch.</summary>
    public int AutoSkirmishCycleIndex { get; set; }
    /// <summary>Next slot-palette index for auto/quicky skirmish team colors (0–7).</summary>
    public int AutoSkirmishCycleColorIndex { get; set; }
    /// <summary>Optional live map list (pack + catalog). Falls back to the skirmish catalog.</summary>
    public Func<IReadOnlyList<ListedMapInfo>>? ListMaps { get; set; }
    /// <summary>Optional live pack index for command asset autofill (maps, units, missions).</summary>
    public Func<DebugAssetIndex>? Assets { get; set; }
    /// <summary>Starts a chunked spawn so the profiler can show progress. Null = use <see cref="SpawnSidebarUnits"/> synchronously.</summary>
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
    /// <summary>Writes the current session flags (grid, fog, speeds, auto-skirmish, default window size, profiler box).</summary>
    public Action? PersistSession { get; set; }
    /// <summary>Host deletes locally saved game / debug / profiler files for the given scopes.</summary>
    public Action<IReadOnlyList<DebugResetScope>>? ResetLocal { get; set; }
    public bool QuickySkirmishRequested { get; set; }
    /// <summary>Debug spawn: tab is <c>infantry</c> or <c>vehicles</c>, count is how many. Returns a status line.</summary>
    public Func<string, int, string>? SpawnSidebarUnits { get; set; }
    /// <summary>Debug resources: toAi true fills every match AI; false fills the local player. Returns a status line.</summary>
    public Func<bool, string>? GiveFund { get; set; }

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
