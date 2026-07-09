namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Session chrome for the debug terminal window (colors + transparency).
/// </summary>
public static class TerminalDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.RegisterPlayer(
            "term_alpha",
            "term_alpha <intPercent>",
            "Sets window fill transparency (0-100%).",
            "Terminal",
            SetTransparency,
            "set_terminal_transparancy",
            "set_terminal_transparency");
        registry.RegisterPlayer("term_bg", "term_bg <hexColor>", "Sets the terminal background color.", "Terminal", SetColor, "set_terminal_bg");
        registry.RegisterPlayer("term_frame", "term_frame <hexColor>", "Sets the terminal frame color.", "Terminal", SetColor, "set_terminal_frame");
        registry.RegisterPlayer("term_input", "term_input <hexColor>", "Sets the input-line color.", "Terminal", SetColor, "set_terminal_input");
        registry.RegisterPlayer("term_output", "term_output <hexColor>", "Sets output text color.", "Terminal", SetColor, "set_terminal_output");
        registry.RegisterPlayer("term_error", "term_error <hexColor>", "Sets error text color.", "Terminal", SetColor, "set_terminal_error");
        registry.RegisterPlayer("term_command", "term_command <hexColor>", "Sets help command-name color.", "Terminal", SetColor, "set_terminal_command");
        registry.RegisterPlayer("term_reset", "term_reset", "Restores default colors, alpha, and size.", "Terminal", Reset, "set_terminal_reset");
        registry.RegisterPlayer(
            "term_size",
            "term_size " + DebugTerminalWindow.DefaultSizeUsage,
            "Sets the terminal window size in pixels.",
            "Terminal",
            SetWindowSize,
            "set_terminal_window_sizexy",
            "set_terminal_size");
    }

    private static void SetTransparency(DebugCommandContext ctx) {
        var style = ctx.Runtime.Style;
        if (ctx.Args.Count == 0) {
            ctx.Print($"term_alpha: {style.TransparencyPercent}% (fill alpha {style.FillAlpha})");
            return;
        }

        if (!DebugTerminalStyle.TryParsePercent(ctx.Args[0], out var percent)) {
            ctx.PrintError("usage: term_alpha <intPercent>");
            return;
        }

        style.TransparencyPercent = percent;
        ctx.Print($"term_alpha: {style.TransparencyPercent}% (fill alpha {style.FillAlpha})");
    }

    private static void SetColor(DebugCommandContext ctx) {
        var slot = SlotOf(ctx.Name);
        if (slot is null) {
            ctx.PrintError("unknown color slot");
            return;
        }

        if (ctx.Args.Count == 0) {
            ctx.Print($"{Canonical(slot)}: {Read(ctx.Runtime.Style, slot).ToHex()}");
            return;
        }

        if (!DebugRgb.TryParseArgs(ctx.Args, out var rgb)) {
            ctx.PrintError($"usage: {Canonical(slot)} <hexColor>");
            return;
        }

        Write(ctx.Runtime.Style, slot, rgb);
        ctx.Print($"{Canonical(slot)}: {rgb.ToHex()}");
    }

    private static void Reset(DebugCommandContext ctx) {
        ctx.Runtime.Style.Reset();
        ctx.Print("term_reset: defaults restored");
    }

    private static void SetWindowSize(DebugCommandContext ctx) {
        var style = ctx.Runtime.Style;
        if (ctx.Args.Count == 0) {
            ctx.Print($"term_size: {style.WindowWidth}x{style.WindowHeight}");
            return;
        }

        var token = ctx.Args.Count >= 2 ? ctx.Args[0] + "x" + ctx.Args[1] : ctx.Args[0];
        if (!DebugTerminalWindow.TryParseSize(token, out var width, out var height)) {
            ctx.PrintError("usage: term_size " + DebugTerminalWindow.DefaultSizeUsage);
            return;
        }

        style.WindowWidth = width;
        style.WindowHeight = height;
        ctx.Print($"term_size: {style.WindowWidth}x{style.WindowHeight}");
    }

    private static string? SlotOf(string name) {
        if (name.Contains("bg", StringComparison.OrdinalIgnoreCase)) {
            return "bg";
        }

        if (name.Contains("frame", StringComparison.OrdinalIgnoreCase)) {
            return "frame";
        }

        if (name.Contains("input", StringComparison.OrdinalIgnoreCase)) {
            return "input";
        }

        if (name.Contains("output", StringComparison.OrdinalIgnoreCase)) {
            return "output";
        }

        if (name.Contains("error", StringComparison.OrdinalIgnoreCase)) {
            return "error";
        }

        if (name.Contains("command", StringComparison.OrdinalIgnoreCase)) {
            return "command";
        }

        return null;
    }

    private static string Canonical(string slot) {
        return slot switch {
            "bg" => "term_bg",
            "frame" => "term_frame",
            "input" => "term_input",
            "output" => "term_output",
            "error" => "term_error",
            "command" => "term_command",
            _ => "term_bg"
        };
    }

    private static DebugRgb Read(DebugTerminalStyle style, string slot) {
        return slot switch {
            "frame" => style.Frame,
            "input" => style.Input,
            "output" => style.Output,
            "error" => style.Error,
            "command" => style.Command,
            _ => style.Background
        };
    }

    private static void Write(DebugTerminalStyle style, string slot, DebugRgb rgb) {
        switch (slot) {
            case "frame":
                style.Frame = rgb;
                break;
            case "input":
                style.Input = rgb;
                break;
            case "output":
                style.Output = rgb;
                break;
            case "error":
                style.Error = rgb;
                break;
            case "command":
                style.Command = rgb;
                break;
            default:
                style.Background = rgb;
                break;
        }
    }
}
