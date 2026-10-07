using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Terminal overlay + profiler wiring. Methods are empty when
///     <see cref="DevToolsBuild.Enabled"/> is false (Release without <c>-p:T1DevTools=true</c>).
/// </summary>
public sealed class ClientDevTools {
    public static bool CompiledIn => DevToolsBuild.Enabled;

#if T1_DEVTOOLS
    private readonly DebugRuntimeState _ship = new();
    private DebugTerminalOverlay? _overlay;

    public DebugRuntimeState Runtime => _overlay?.Session.Runtime ?? _ship;
#else
    public DebugRuntimeState Runtime { get; } = new();
#endif

    public bool KeyboardFocus =>
#if T1_DEVTOOLS
        _overlay is { KeyboardFocus: true };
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
    public void Attach(DebugTerminalOverlay overlay) {
        _overlay = overlay;
    }
#endif

    public void SetFont(CodeFont? font) {
#if T1_DEVTOOLS
        if (_overlay is not null) {
            _overlay.Font = font;
        }
#endif
    }

    public void TickWork() {
#if T1_DEVTOOLS
        _overlay?.Session.TickWork();
#endif
    }

    public void Open() {
#if T1_DEVTOOLS
        _overlay?.Open();
#endif
    }

    public void Update(GameTime gameTime, Point pointer, Rectangle workArea) {
#if T1_DEVTOOLS
        _overlay?.Update(gameTime, pointer, workArea);
#endif
    }

    public void Draw(UiContext ctx) {
#if T1_DEVTOOLS
        _overlay?.Draw(ctx);
#endif
    }

    public void InsertText(string text) {
#if T1_DEVTOOLS
        _overlay?.Session.InsertText(text);
#endif
    }

    public void OnTextInput(char character, bool ctrlOrAlt) {
#if T1_DEVTOOLS
        _overlay?.OnTextInput(character, ctrlOrAlt);
#endif
    }

    public Rectangle PanelRect() {
#if T1_DEVTOOLS
        return _overlay?.PanelRect() ?? Rectangle.Empty;
#else
        return Rectangle.Empty;
#endif
    }
}
