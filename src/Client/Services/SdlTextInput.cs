using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using T1InvRec.Data.Text;

namespace T1InvRec.Client.Services;

/// <summary>
///     MonoGame DesktopGL drops UTF-8 code points above U+FFFF (emoji). This watch reads the
///     raw SDL_TEXTINPUT buffer as UTF-8 so surrogate pairs reach chat and fields.
/// </summary>
internal static class SdlTextInput {
    public const uint TextInputType = 0x303;
    private const int TextOffset = 12;

    private static readonly ConcurrentQueue<string> Queue = new();
    private static readonly SdlEventFilter Filter = OnEvent;

    public static bool Enabled { get; private set; }

    public static void Start() {
        if (Enabled) {
            return;
        }

        try {
            SDL_AddEventWatch(Filter, IntPtr.Zero);
            Enabled = true;
        } catch (DllNotFoundException) {
            Enabled = false;
        } catch (EntryPointNotFoundException) {
            Enabled = false;
        }
    }

    public static void Stop() {
        if (!Enabled) {
            return;
        }

        try {
            SDL_DelEventWatch(Filter, IntPtr.Zero);
        } catch (DllNotFoundException) {
        } catch (EntryPointNotFoundException) {
        }

        Enabled = false;
        while (Queue.TryDequeue(out _)) {
        }
    }

    public static bool TryDequeue(out string text) {
        return Queue.TryDequeue(out text!);
    }

    private static int OnEvent(IntPtr userdata, IntPtr evt) {
        _ = userdata;
        if (evt == IntPtr.Zero || Marshal.ReadInt32(evt) != unchecked((int)TextInputType)) {
            return 1;
        }

        var utf8 = Marshal.PtrToStringUTF8(evt + TextOffset);
        if (string.IsNullOrEmpty(utf8) || utf8.IndexOf('\uFFFD') >= 0) {
            return 1;
        }

        var clean = Utf8Text.Sanitize(utf8).Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
        if (clean.Length > 0) {
            Queue.Enqueue(clean);
        }

        return 1;
    }

    private delegate int SdlEventFilter(IntPtr userdata, IntPtr evt);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_AddEventWatch")]
    private static extern void SDL_AddEventWatch(SdlEventFilter filter, IntPtr userdata);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_DelEventWatch")]
    private static extern void SDL_DelEventWatch(SdlEventFilter filter, IntPtr userdata);
}
