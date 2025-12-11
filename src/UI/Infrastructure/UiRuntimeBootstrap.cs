using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;
using T1InvRec.UI.Screens;

namespace T1InvRec.UI.Infrastructure;

/// <summary>
///     Boots the custom MonoGame player UI stack (screens, widgets, localization bridge).
/// </summary>
public sealed class UiRuntimeBootstrap {
    private UiContext? _context;

    public UiScreenManager Screens { get; } = new();

    public Func<string>? StatusLine { get; set; }

    public event Action? EditorRequested;

    public void Initialize(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch, SpriteFont font, Texture2D pixel) {
        _context = new UiContext(graphicsDevice, spriteBatch, font, pixel);
    }

    public void LoadPrimaryScreen() {
        Screens.SetScreen(new MainMenuScreen(() => EditorRequested?.Invoke(), () => StatusLine?.Invoke() ?? ""));
    }

    public void Update(GameTime gameTime) {
        if (_context is null) {
            return;
        }

        Screens.Update(_context);
    }

    public void Draw() {
        if (_context is null) {
            return;
        }

        Screens.Draw(_context);
    }

    public void DrawOverlay(Action<UiContext> draw, SamplerState? sampler = null) {
        if (_context is null) {
            return;
        }

        _context.BeginFrame(sampler);
        draw(_context);
        _context.EndFrame();
    }
}
