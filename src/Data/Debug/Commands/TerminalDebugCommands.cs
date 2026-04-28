namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Session chrome for the debug terminal window (colors + transparency).
/// </summary>
public static class TerminalDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "set_terminal_transparancy",
            "set_terminal_transparancy <0-100%>",
            "Sets window fill transparency (0-100%).",
            "Terminal",
            SetTransparency,
            "set_terminal_transparency",
            "term_alpha");
        registry.Register("set_terminal_bg", "set_terminal_bg <#rrggbb>", "Sets the terminal background color.", "Terminal", SetColor, "term_bg");
        registry.Register("set_terminal_frame", "set_terminal_frame <#rrggbb>", "Sets the terminal frame color.", "Terminal", SetColor, "term_frame");
        registry.Register("set_terminal_input", "set_terminal_input <#rrggbb>", "Sets the input-line color.", "Terminal", SetColor, "term_input");
        registry.Register("set_terminal_output", "set_terminal_output <#rrggbb>", "Sets output text color.", "Terminal", SetColor, "term_output");
        registry.Register("set_terminal_error", "set_terminal_error <#rrggbb>", "Sets error text color.", "Terminal", SetColor, "term_error");
        registry.Register("set_terminal_command", "set_terminal_command <#rrggbb>", "Sets help command-name color.", "Terminal", SetColor, "term_command");
        registry.Register("set_terminal_reset", "set_terminal_reset", "Restores default colors, alpha, and size.", "Terminal", Reset, "term_reset");
        registry.Register(
            "set_terminal_window_sizexy",
            "set_terminal_window_sizexy " + DebugTerminalWindow.DefaultSizeUsage,
            "Sets the terminal window size in pixels.",
            "Terminal",
            SetWindowSize,
            "set_terminal_size",
            "term_size");
    }

    private static void SetTransparency(DebugCommandContext ctx) {
        var style = ctx.Runtime.Style;
        if (ctx.Args.Count == 0) {
            ctx.Print($"set_terminal_transparancy: {style.TransparencyPercent}% (fill alpha {style.FillAlpha})");
            return;
        }

        if (!DebugTerminalStyle.TryParsePercent(ctx.Args[0], out var percent)) {
            ctx.PrintError("usage: set_terminal_transparancy <0-100%>");
            return;
        }

        style.TransparencyPercent = percent;
        ctx.Print($"set_terminal_transparancy: {style.TransparencyPercent}% (fill alpha {style.FillAlpha})");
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
            ctx.PrintError($"usage: {Canonical(slot)} <#rrggbb>");
            return;
        }

        Write(ctx.Runtime.Style, slot, rgb);
        ctx.Print($"{Canonical(slot)}: {rgb.ToHex()}");
    }

    private static void Reset(DebugCommandContext ctx) {
        ctx.Runtime.Style.Reset();
        ctx.Print("set_terminal_reset: defaults restored");
    }

    private static void SetWindowSize(DebugCommandContext ctx) {
        var style = ctx.Runtime.Style;
        if (ctx.Args.Count == 0) {
            ctx.Print($"set_terminal_window_sizexy: {style.WindowWidth}x{style.WindowHeight}");
            return;
        }

        var token = ctx.Args.Count >= 2 ? ctx.Args[0] + "x" + ctx.Args[1] : ctx.Args[0];
        if (!DebugTerminalWindow.TryParseSize(token, out var width, out var height)) {
            ctx.PrintError("usage: set_terminal_window_sizexy " + DebugTerminalWindow.DefaultSizeUsage);
            return;
        }

        style.WindowWidth = width;
        style.WindowHeight = height;
        ctx.Print($"set_terminal_window_sizexy: {style.WindowWidth}x{style.WindowHeight}");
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
            "bg" => "set_terminal_bg",
            "frame" => "set_terminal_frame",
            "input" => "set_terminal_input",
            "output" => "set_terminal_output",
            "error" => "set_terminal_error",
            "command" => "set_terminal_command",
            _ => "set_terminal_bg"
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
