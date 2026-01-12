using System.Runtime.InteropServices;
using T1InvRec.Data.Input;

namespace T1InvRec.Client.Services;

/// <summary>
///     Hooks the frozen text-edit clipboard to SDL (already loaded by DesktopGL) so Ctrl+V can paste from the OS.
/// </summary>
internal static class SdlClipboard {
    public static void Bind() {
        TextClipboard.TryGetOs = Get;
        TextClipboard.TrySetOs = Set;
    }

    private static string Get() {
        try {
            var ptr = SDL_GetClipboardText();
            if (ptr == IntPtr.Zero) {
                return "";
            }

            var text = Marshal.PtrToStringUTF8(ptr) ?? "";
            SDL_free(ptr);
            return text;
        } catch (DllNotFoundException) {
            return "";
        } catch (EntryPointNotFoundException) {
            return "";
        }
    }

    private static void Set(string text) {
        try {
            _ = SDL_SetClipboardText(text ?? "");
        } catch (DllNotFoundException) {
        } catch (EntryPointNotFoundException) {
        }
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_GetClipboardText")]
    private static extern IntPtr SDL_GetClipboardText();

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_SetClipboardText")]
    private static extern int SDL_SetClipboardText([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_free")]
    private static extern void SDL_free(IntPtr mem);
}
