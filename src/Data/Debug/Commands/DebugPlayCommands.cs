using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Testing shortcuts. Listed under <c>[DEBUG]</c> in the terminal help.
/// </summary>
public static class DebugPlayCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "quicky_skirmish",
            "quicky_skirmish",
            "Starts a default local skirmish (NAAF vs Competent ACF) without the setup screens.",
            "DEBUG",
            QuickySkirmish);
        registry.Register(
            "auto_skirmis",
            "auto_skirmis [true|false] [0-7]",
            "When true, skip the menu and launch the default skirmish. Second value is AI difficulty (0 Cannon Fodder … 7 Extinction Event).",
            "DEBUG",
            AutoSkirmis,
            "auto_skirmish");
    }

    private static void QuickySkirmish(DebugCommandContext ctx) {
        if (ctx.Args.Count > 0) {
            ctx.PrintError("usage: quicky_skirmish");
            return;
        }

        ctx.Runtime.QuickySkirmishRequested = true;
        ctx.Runtime.CloseOverlayRequested = true;
        ctx.Print("quicky_skirmish: " + SkirmishMapCatalog.DefaultId + " · NAAF vs ACF ("
                  + AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty) + ")");
    }

    private static void AutoSkirmis(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("auto_skirmis: " + CoreDebugCommands.Flag(ctx.Runtime.AutoSkirmish)
                      + "  AI " + AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: auto_skirmis [true|false] [0-7]");
            return;
        }

        if (ctx.Args.Count >= 2) {
            if (!AiDifficultyCatalog.TryParseLevel(ctx.Args[1], out var level)) {
                ctx.PrintError("usage: auto_skirmis [true|false] [0-7]   (0 Cannon Fodder … 7 Extinction Event)");
                return;
            }

            ctx.Runtime.AutoSkirmishDifficulty = level;
        }

        ctx.Runtime.AutoSkirmish = parsed.Value;
        var label = AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty);
        if (parsed.Value && !ctx.Runtime.InMatch) {
            ctx.Runtime.QuickySkirmishRequested = true;
            ctx.Runtime.CloseOverlayRequested = true;
            ctx.Print("auto_skirmis: true  AI " + label + " (launching default skirmish; persists across restarts)");
            return;
        }

        ctx.Print(parsed.Value
            ? "auto_skirmis: true  AI " + label + " (next launch skips the menu)"
            : "auto_skirmis: false  AI " + label);
    }
}
