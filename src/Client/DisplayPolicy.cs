using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;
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
    ///     Largest mode the monitor can do. DesktopGL <c>CurrentDisplayMode</c> and the
    ///     DPI-scaled desktop are often 1920×1080 on a 4K panel — those are fallbacks only.
    /// </summary>
    public static (int Width, int Height) NativeDesktopSize(IntPtr window = default) {
        var bestW = 0;
        var bestH = 0;
        try {
            var display = 0;
            if (window != IntPtr.Zero) {
                var index = SdlWindow.GetWindowDisplayIndex(window);
                if (index >= 0) {
                    display = index;
                }
            }

            if (SdlWindow.TryGetMaxDisplayMode(display, out var width, out var height)) {
                Consider(width, height, ref bestW, ref bestH);
            }
        } catch (Exception) {
        }

        try {
            var adapter = Microsoft.Xna.Framework.Graphics.GraphicsAdapter.DefaultAdapter;
            foreach (var mode in adapter.SupportedDisplayModes) {
                Consider(mode.Width, mode.Height, ref bestW, ref bestH);
            }

            Consider(adapter.CurrentDisplayMode.Width, adapter.CurrentDisplayMode.Height, ref bestW, ref bestH);
        } catch (Exception) {
        }

        if (OperatingSystem.IsWindows()) {
            ConsiderWin32PhysicalDesktop(ref bestW, ref bestH);
        }

        if (bestW <= 0 || bestH <= 0) {
            return (LetterboxMath.DesignWidth, LetterboxMath.DesignHeight);
        }

        return (bestW, bestH);
    }

    private static void Consider(int width, int height, ref int bestW, ref int bestH) {
        if (width <= 0 || height <= 0) {
            return;
        }

        if ((long)width * height > (long)bestW * bestH) {
            bestW = width;
            bestH = height;
        }
    }

    private const int DesktopHorzRes = 118;
    private const int DesktopVertRes = 117;

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern int GetDeviceCaps(IntPtr hdc, int index);

    private static void ConsiderWin32PhysicalDesktop(ref int bestW, ref int bestH) {
        try {
            var dc = GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) {
                return;
            }

            try {
                Consider(GetDeviceCaps(dc, DesktopHorzRes), GetDeviceCaps(dc, DesktopVertRes), ref bestW, ref bestH);
            } finally {
                ReleaseDC(IntPtr.Zero, dc);
            }
        } catch (Exception) {
        }
    }
}
