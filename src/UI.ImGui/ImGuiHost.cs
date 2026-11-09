using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
        _ready && PerformancePanel.Open && ImGuiNET.ImGui.GetIO().WantCaptureMouse;
#else
        false;
#endif

    public bool WantCaptureKeyboard =>
#if T1_DEVTOOLS
        _ready && PerformancePanel.Open && ImGuiNET.ImGui.GetIO().WantCaptureKeyboard;
#else
        false;
#endif

    /// <summary>True while a profiler text field is active. Gameplay binds stay off only then.</summary>
    public bool WantTextInput =>
#if T1_DEVTOOLS
        _ready && PerformancePanel.Open && ImGuiNET.ImGui.GetIO().WantTextInput;
#else
        false;
#endif

    public void AddInputText(string text) {
        if (!_ready || string.IsNullOrEmpty(text)) {
            return;
        }

        _renderer.AddInputText(text);
    }

    public void AddInputChar(char character) {
        if (!_ready) {
            return;
        }

        _renderer.AddInputChar(character);
    }

    /// <summary>Profiler window in backbuffer pixels. Empty when the panel is closed or compiled out.</summary>
    public Rectangle OverlayBounds =>
#if T1_DEVTOOLS
        _ready && PerformancePanel.Open ? PerformancePanel.LastScreenRect : default;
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
    ///     Studio profiler on top of the live game. No-op when the panel is closed.
    ///     Does not switch to editor mode and does not freeze sim.
    /// </summary>
    public void DrawLiveOverlay(
        GameTime gameTime,
        SpriteBatch spriteBatch,
        bool updateInput,
        Rectangle debugHudBounds = default,
        bool debugHudVisible = false) {
#if !T1_DEVTOOLS
        return;
#else
        if (!_ready || !PerformancePanel.Open) {
            return;
        }

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _renderer.BeginFrame(gameTime, updateInput);
        PerformancePanel.Draw(debugHudBounds, debugHudVisible);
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
