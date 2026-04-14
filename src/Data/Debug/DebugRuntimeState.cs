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
