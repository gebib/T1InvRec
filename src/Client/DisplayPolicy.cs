using Microsoft.Xna.Framework;
using T1InvRec.Data.Layout;

namespace T1InvRec.Client;

/// <summary>
///     Windowed launch at 1920×1080. The window may grow or go fullscreen, but cannot shrink below that.
///     Back buffer tracks the client area 1:1; menus stay a centered 1920×1080 frame (no upscale).
/// </summary>
public sealed class DisplayPolicy {
    private readonly Game _game;
    private readonly GraphicsDeviceManager _graphics;
    private bool _syncing;

    public DisplayPolicy(Game game, GraphicsDeviceManager graphics) {
        _game = game;
        _graphics = graphics;
    }

    public void ApplyLaunch() {
        _graphics.PreferredBackBufferWidth = LetterboxMath.DesignWidth;
        _graphics.PreferredBackBufferHeight = LetterboxMath.DesignHeight;
        _graphics.HardwareModeSwitch = false;
        _graphics.IsFullScreen = false;
        _game.Window.AllowUserResizing = true;
        _game.Window.ClientSizeChanged += OnClientSizeChanged;
    }

    public void ApplyOsMinimumSize() {
        var handle = _game.Window.Handle;
        if (handle == IntPtr.Zero) {
            return;
        }

        SdlWindow.SetWindowMinimumSize(handle, LetterboxMath.DesignWidth, LetterboxMath.DesignHeight);
    }

    public void SyncBackBuffer() {
        if (_syncing) {
            return;
        }

        var bounds = _game.Window.ClientBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) {
            return;
        }

        var width = Math.Max(bounds.Width, LetterboxMath.DesignWidth);
        var height = Math.Max(bounds.Height, LetterboxMath.DesignHeight);
        if (bounds.Width < LetterboxMath.DesignWidth || bounds.Height < LetterboxMath.DesignHeight) {
            var handle = _game.Window.Handle;
            if (handle != IntPtr.Zero) {
                _syncing = true;
                try {
                    SdlWindow.SetWindowSize(handle, width, height);
                } finally {
                    _syncing = false;
                }
            }

            bounds = _game.Window.ClientBounds;
            width = Math.Max(bounds.Width, LetterboxMath.DesignWidth);
            height = Math.Max(bounds.Height, LetterboxMath.DesignHeight);
        }

        if (_graphics.PreferredBackBufferWidth == width
            && _graphics.PreferredBackBufferHeight == height) {
            return;
        }

        _syncing = true;
        try {
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
        } finally {
            _syncing = false;
        }
    }

    private void OnClientSizeChanged(object? sender, EventArgs e) {
        SyncBackBuffer();
        ResolutionChanged?.Invoke(
            _graphics.PreferredBackBufferWidth,
            _graphics.PreferredBackBufferHeight);
    }

    public void ApplyPreferred(int width, int height, bool fullscreen, bool vsync = true) {
        width = Math.Max(width, LetterboxMath.DesignWidth);
        height = Math.Max(height, LetterboxMath.DesignHeight);
        _syncing = true;
        try {
            _graphics.SynchronizeWithVerticalRetrace = vsync;
            _graphics.IsFullScreen = fullscreen;
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
            if (!fullscreen) {
                var handle = _game.Window.Handle;
                if (handle != IntPtr.Zero) {
                    SdlWindow.SetWindowSize(handle, width, height);
                }
            }

            ApplyOsMinimumSize();
        } finally {
            _syncing = false;
        }

        ResolutionChanged?.Invoke(
            _graphics.PreferredBackBufferWidth,
            _graphics.PreferredBackBufferHeight);
    }

    public event Action<int, int>? ResolutionChanged;

    public static (int Width, int Height) NativeDesktopSize() {
        try {
            var mode = Microsoft.Xna.Framework.Graphics.GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            if (mode.Width > 0 && mode.Height > 0) {
                return (mode.Width, mode.Height);
            }
        } catch (Exception) {
        }

        return (LetterboxMath.DesignWidth, LetterboxMath.DesignHeight);
    }
}
