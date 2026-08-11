using System.Runtime.InteropServices;

namespace T1InvRec.Client;

/// <summary>
///     SDL2 entry points shipped with MonoGame DesktopGL. Minimum size, plus
///     position/size for <c>remember_window_pos_and_size</c>.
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

    public static bool IsExclusiveOrDesktopFullscreen(uint flags) {
        return (flags & (WindowFullscreen | WindowFullscreenDesktop)) != 0;
    }
}
