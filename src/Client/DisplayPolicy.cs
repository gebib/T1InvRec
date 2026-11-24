using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Layout;

namespace T1InvRec.Client;

/// <summary>
///     Windowed launch at 1920×1080, then Settings resolution of the window’s display.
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

    /// <summary>
    ///     Reads the OS window when it is a normal windowed (or maximized) frame.
    ///     Skips fullscreen and minimized so we do not persist a 0×0 or off-desktop box.
    /// </summary>
    public bool TryReadPlacement(out GameWindowPlacement placement) {
        placement = default;
        var handle = _game.Window.Handle;
        if (handle == IntPtr.Zero) {
            return false;
        }

        var flags = SdlWindow.GetWindowFlags(handle);
        if (SdlWindow.IsExclusiveOrDesktopFullscreen(flags)
            || (flags & SdlWindow.WindowMinimized) != 0) {
            return false;
        }

        SdlWindow.GetWindowPosition(handle, out var x, out var y);
        SdlWindow.GetWindowSize(handle, out var w, out var h);
        if (w < LetterboxMath.DesignWidth || h < LetterboxMath.DesignHeight) {
            var bounds = _game.Window.ClientBounds;
            if (bounds.Width > 0 && bounds.Height > 0) {
                w = bounds.Width;
                h = bounds.Height;
            }
        }

        placement = new GameWindowPlacement(x, y, w, h, (flags & SdlWindow.WindowMaximized) != 0);
        return placement.HasSize;
    }

    public void ApplyPlacement(GameWindowPlacement placement) {
        if (_graphics.IsFullScreen || !placement.HasSize) {
            return;
        }

        var desktop = NativeDesktopSize(_game.Window.Handle);
        var box = placement.ClampToDesktop(desktop.Width, desktop.Height);
        var handle = _game.Window.Handle;
        _syncing = true;
        try {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = box.Width;
            _graphics.PreferredBackBufferHeight = box.Height;
            _graphics.ApplyChanges();
            if (handle != IntPtr.Zero) {
                SdlWindow.SetWindowSize(handle, box.Width, box.Height);
                SdlWindow.SetWindowPosition(handle, box.X, box.Y);
                if (box.Maximized) {
                    SdlWindow.MaximizeWindow(handle);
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

    /// <summary>
    ///     Usable size of the display the window is on (SDL bounds / desktop mode).
    ///     Does not scan every GPU timing or the virtual desktop spanning other monitors —
    ///     a docked laptop’s 4K panel must not become the size of an external 1440p screen.
    /// </summary>
    public static (int Width, int Height) NativeDesktopSize(IntPtr window = default) {
        try {
            var display = SdlWindow.DisplayIndexForWindow(window);
            if (SdlWindow.TryGetDisplayBounds(display, out var boundW, out var boundH)) {
                return (boundW, boundH);
            }

            if (SdlWindow.TryGetDesktopDisplayMode(display, out var deskW, out var deskH)) {
                return (deskW, deskH);
            }

            if (SdlWindow.TryGetMaxDisplayMode(display, out var maxW, out var maxH)) {
                return (maxW, maxH);
            }
        } catch (Exception) {
        }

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
