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
    /// <summary>When set, the match day/night cycle stays locked at this 24-hour clock hour (0–23).</summary>
    public int? FrozenHour { get; set; }
    /// <summary>When true, draw the iso tile grid overlay. Off by default.</summary>
    public bool ShowTileGrid { get; set; }
    /// <summary>When true, draw fog of war. Seeded from match setup on launch.</summary>
    public bool FogOfWar { get; set; }
    /// <summary>When true, play enemy base-control VO (training, construction complete, etc.). Off by default.</summary>
    public bool HearEnemyBaseControl { get; set; }
    public Action<bool>? PersistUnlockCampaigns { get; set; }
    public Action<bool>? PersistUnlockSpeedrun { get; set; }
    public Action<string>? CompleteMission { get; set; }
    public Action? ResetProgress { get; set; }
    public Action<bool>? PersistMpFirstTime { get; set; }
    public Action<string>? SetRank { get; set; }
    public Action<bool>? PersistHideServiceStatus { get; set; }
    public bool ShowMenuKeys { get; set; }
    public Action<bool>? PersistShowMenuKeys { get; set; }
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
}
