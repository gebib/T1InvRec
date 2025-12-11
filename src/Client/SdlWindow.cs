using System.Runtime.InteropServices;

namespace T1InvRec.Client;

/// <summary>
///     SDL2 entry points shipped with MonoGame DesktopGL. Used to pin the OS window minimum size.
/// </summary>
internal static class SdlWindow {
    private const string NativeLib = "SDL2";

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetWindowMinimumSize")]
    public static extern void SetWindowMinimumSize(IntPtr window, int minWidth, int minHeight);

    [DllImport(NativeLib, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetWindowSize")]
    public static extern void SetWindowSize(IntPtr window, int width, int height);
}
