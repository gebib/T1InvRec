using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vector2 = System.Numerics.Vector2;

namespace T1InvRec.UI.ImGui;

/// <summary>
///     ImGui shell for the in-game editor mode.
/// </summary>
public sealed class ImGuiHost : IDisposable {
    private readonly ImGuiMonoGameRenderer _renderer = new();

    public void Dispose() {
        _renderer.Dispose();
    }

    public void Initialize(Game game) {
        _renderer.Initialize(game);
        _renderer.OnResolutionChanged(
            game.GraphicsDevice.PresentationParameters.BackBufferWidth,
            game.GraphicsDevice.PresentationParameters.BackBufferHeight);
    }

    public void OnResolutionChanged(int width, int height) {
        _renderer.OnResolutionChanged(width, height);
    }

    /// <returns>True when the user chose to exit back to the main menu.</returns>
    public bool Draw(GameTime gameTime, SpriteBatch spriteBatch, bool updateInput = true) {
        _renderer.BeginFrame(gameTime, updateInput);
        var exitRequested = DrawEditorWindow();
        _renderer.EndFrame(spriteBatch);
        return exitRequested;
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
