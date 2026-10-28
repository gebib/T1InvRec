using System.Runtime.InteropServices;

namespace T1InvRec.Client;

/// <summary>
///     SDL2 entry points shipped with MonoGame DesktopGL. Minimum size, plus
///     position/size for <c>set_default_window_size</c>.
/// </summary>
internal static class SdlWindow {
    private const string NativeLib = "SDL2";

    public const uint WindowFullscreen = 0x00000001;
    public const uint WindowMinimized = 0x00000040;
    public const uint WindowMaximized = 0x00000080;
    public const uint WindowFullscreenDesktop = 0x00001000;

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetWindowMinimumSize")]
    public static extern void SetWindowMinimumSize(IntPtr window, int minWidth, int minHeight);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetWindowSize")]
    public static extern void SetWindowSize(IntPtr window, int width, int height);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetWindowSize")]
    public static extern void GetWindowSize(IntPtr window, out int width, out int height);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetWindowPosition")]
    public static extern void GetWindowPosition(IntPtr window, out int x, out int y);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetWindowPosition")]
    public static extern void SetWindowPosition(IntPtr window, int x, int y);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetWindowFlags")]
    public static extern uint GetWindowFlags(IntPtr window);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_MaximizeWindow")]
    public static extern void MaximizeWindow(IntPtr window);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetWindowDisplayIndex")]
    public static extern int GetWindowDisplayIndex(IntPtr window);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetDesktopDisplayMode")]
    public static extern int GetDesktopDisplayMode(int displayIndex, out SdlDisplayMode mode);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetNumDisplayModes")]
    public static extern int GetNumDisplayModes(int displayIndex);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetDisplayMode")]
    public static extern int GetDisplayMode(int displayIndex, int modeIndex, out SdlDisplayMode mode);

    [StructLayout(LayoutKind.Sequential)]
    public struct SdlDisplayMode {
        public uint Format;
        public int Width;
        public int Height;
        public int RefreshRate;
        public IntPtr DriverData;
    }

    /// <summary>Largest hardware mode on that display (not the DPI-scaled desktop).</summary>
    public static bool TryGetMaxDisplayMode(int displayIndex, out int width, out int height) {
        width = 0;
        height = 0;
        Consider(GetDesktopDisplayMode(displayIndex, out var desktop) == 0 ? desktop : default, ref width, ref height);
        var count = GetNumDisplayModes(displayIndex);
        for (var i = 0; i < count; i++) {
            if (GetDisplayMode(displayIndex, i, out var mode) == 0) {
                Consider(mode, ref width, ref height);
            }
        }

        return width > 0 && height > 0;
    }

    private static void Consider(SdlDisplayMode mode, ref int width, ref int height) {
        if (mode.Width <= 0 || mode.Height <= 0) {
            return;
        }

        if ((long)mode.Width * mode.Height > (long)width * height) {
            width = mode.Width;
            height = mode.Height;
        }
    }

    public static bool IsExclusiveOrDesktopFullscreen(uint flags) {
        return (flags & (WindowFullscreen | WindowFullscreenDesktop)) != 0;
    }
}
