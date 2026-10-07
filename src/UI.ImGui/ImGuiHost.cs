using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Debug;
using T1InvRec.UI.ImGui.DebugOverlays;
using Vector2 = System.Numerics.Vector2;

namespace T1InvRec.UI.ImGui;

/// <summary>
///     ImGui shell: paused editor mode, plus a live in-game overlay that never stops the sim.
/// </summary>
public sealed class ImGuiHost : IDisposable {
    private readonly ImGuiMonoGameRenderer _renderer = new();
    private bool _ready;

    public bool WantCaptureMouse =>
#if T1_DEVTOOLS
        _ready && RtsProfiler.IsTrackingActive && ImGuiNET.ImGui.GetIO().WantCaptureMouse;
#else
        false;
#endif

    public bool WantCaptureKeyboard =>
#if T1_DEVTOOLS
        _ready && RtsProfiler.IsTrackingActive && ImGuiNET.ImGui.GetIO().WantCaptureKeyboard;
#else
        false;
#endif

    /// <summary>Profiler window in backbuffer pixels. Empty when tracking is off or compiled out.</summary>
    public Rectangle OverlayBounds =>
#if T1_DEVTOOLS
        _ready && RtsProfiler.IsTrackingActive ? PerformancePanel.LastScreenRect : default;
#else
        default;
#endif

    public void Dispose() {
        _renderer.Dispose();
        _ready = false;
    }

    public void Initialize(Game game) {
        _renderer.Initialize(game);
        _renderer.OnResolutionChanged(
            game.GraphicsDevice.PresentationParameters.BackBufferWidth,
            game.GraphicsDevice.PresentationParameters.BackBufferHeight);
        _ready = true;
    }

    public void OnResolutionChanged(int width, int height) {
        _renderer.OnResolutionChanged(width, height);
    }

    /// <returns>True when the user chose to exit back to the main menu.</returns>
    public bool Draw(GameTime gameTime, SpriteBatch spriteBatch, bool updateInput = true) {
        if (!_ready) {
            return false;
        }

        _renderer.BeginFrame(gameTime, updateInput);
        var exitRequested = DrawEditorWindow();
#if T1_DEVTOOLS
        PerformancePanel.Draw();
#endif
        _renderer.EndFrame(spriteBatch);
        return exitRequested;
    }

    /// <summary>
    ///     Hierarchical profiler on top of the live game. No-op when <c>t1_profiler</c> is off.
    ///     Does not switch to editor mode and does not freeze sim.
    /// </summary>
    public void DrawLiveOverlay(GameTime gameTime, SpriteBatch spriteBatch, bool updateInput) {
#if !T1_DEVTOOLS
        return;
#else
        if (!_ready || !RtsProfiler.IsTrackingActive) {
            return;
        }

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _renderer.BeginFrame(gameTime, updateInput);
        PerformancePanel.Draw();
        _renderer.EndFrame(spriteBatch);
        spriteBatch.End();
#endif
    }

    private static bool DrawEditorWindow() {
        ImGuiNET.ImGui.SetNextWindowSize(new Vector2(420, 180), ImGuiCond.FirstUseEver);
        ImGuiNET.ImGui.SetNextWindowPos(new Vector2(40, 40), ImGuiCond.FirstUseEver);
        ImGuiNET.ImGui.Begin("T1InvRec Editor");
        ImGuiNET.ImGui.Text("Editor scaffold — tools not implemented yet.");
        ImGuiNET.ImGui.Spacing();
        var exitRequested = ImGuiNET.ImGui.Button("Exit Editor");
        ImGuiNET.ImGui.End();
        return exitRequested;
    }
}
