using T1InvRec.Data.Debug;
using T1InvRec.UI.Core;
#if T1_DEVTOOLS
using T1InvRec.UI.ImGui.DebugOverlays;
#endif

namespace T1InvRec.Client.Debug;

/// <summary>
///     Studio profiler wiring. Methods are empty when
///     <see cref="DevToolsBuild.Enabled"/> is false (Release without <c>-p:T1DevTools=true</c>).
/// </summary>
public sealed class ClientDevTools {
    public static bool CompiledIn => DevToolsBuild.Enabled;

#if T1_DEVTOOLS
    private readonly DebugRuntimeState _ship = new();
    private DebugTerminalSession? _session;

    public DebugRuntimeState Runtime => _session?.Runtime ?? _ship;
    public DebugTerminalSession? Session => _session;
    public bool StudioVisible { get; private set; }
#else
    public DebugRuntimeState Runtime { get; } = new();
    public bool StudioVisible => false;
#endif

    public bool KeyboardFocus =>
#if T1_DEVTOOLS
        StudioVisible;
#else
        false;
#endif

    public void InitShip(string version, string dataHash, string simulationHash, bool fogOfWar, bool unlockCampaigns) {
        Runtime.Version = version;
        Runtime.DataHash = dataHash;
        Runtime.SimulationHash = simulationHash;
        Runtime.FogOfWar = fogOfWar;
        Runtime.UnlockCampaigns = unlockCampaigns;
        Runtime.ShowDebugInfo = false;
        RtsProfiler.Reset();
    }

#if T1_DEVTOOLS
    public void Attach(DebugTerminalSession session) {
        _session = session;
        PerformancePanel.Bind(session);
    }
#endif

    public void SetFont(CodeFont? font) {
    }

    public void TickWork() {
#if T1_DEVTOOLS
        _session?.TickWork();
#endif
    }

    public void Open() {
#if T1_DEVTOOLS
        StudioVisible = true;
        PerformancePanel.Open = true;
        RtsProfiler.SetActive(true);
#endif
    }

    public void Close() {
#if T1_DEVTOOLS
        StudioVisible = false;
        PerformancePanel.Open = false;
        PerformancePanel.ForgetPlacement();
        RtsProfiler.SetActive(false);
#endif
    }
}
