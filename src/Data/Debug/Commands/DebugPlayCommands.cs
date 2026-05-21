using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Testing shortcuts. Listed under <c>[DEBUG]</c> in the terminal help.
/// </summary>
public static class DebugPlayCommands {
    public const string AutoUsage = "auto_skirmis [true|false] [0-7] [cycle|<map>]";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "quicky_skirmish",
            "quicky_skirmish",
            "Starts a default local skirmish (NAAF vs Competent ACF) without the setup screens.",
            "DEBUG",
            QuickySkirmish);
        registry.Register(
            "auto_skirmis",
            AutoUsage,
            "When true, skip the menu and launch a skirmish. Args can be in any order: on/off, AI 0-7, cycle maps alphabetically, or a map from list_maps. No map name means cycle.",
            "DEBUG",
            AutoSkirmis,
            "auto_skirmish");
        registry.Register(
            "list_maps",
            "list_maps",
            "Lists every launchable map: name, id, player slots, and size.",
            "DEBUG",
            ListMaps);
    }

    private static void QuickySkirmish(DebugCommandContext ctx) {
        if (ctx.Args.Count > 0) {
            ctx.PrintError("usage: quicky_skirmish");
            return;
        }

        ctx.Runtime.QuickySkirmishRequested = true;
        ctx.Runtime.CloseOverlayRequested = true;
        var maps = AutoSkirmishMaps.ForRuntime(ctx.Runtime);
        ctx.Print("quicky_skirmish: " + AutoSkirmishMaps.Status(ctx.Runtime, maps)
                  + "  " + AutoSkirmishColors.Status(ctx.Runtime)
                  + " · NAAF vs ACF ("
                  + AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty) + ")");
    }

    private static void AutoSkirmis(DebugCommandContext ctx) {
        var maps = AutoSkirmishMaps.ForRuntime(ctx.Runtime);
        if (ctx.Args.Count == 0) {
            PrintStatus(ctx, maps);
            return;
        }

        bool? toggle = null;
        int? level = null;
        bool? cycle = null;
        ListedMapInfo? pinned = null;
        foreach (var arg in ctx.Args) {
            var onOff = DebugLineParser.ParseOnOff(arg);
            if (onOff is not null) {
                toggle = onOff;
                continue;
            }

            if (int.TryParse(arg.Trim(), out _)) {
                if (!AiDifficultyCatalog.TryParseLevel(arg, out var parsedLevel)) {
                    ctx.PrintError("usage: auto_skirmis [true|false] [0-7] [cycle|<map>]   (0 Cannon Fodder … 7 Extinction Event)");
                    return;
                }

                level = parsedLevel;
                continue;
            }

            if (AutoSkirmishMaps.IsCycleToken(arg)) {
                cycle = true;
                pinned = null;
                continue;
            }

            if (!AutoSkirmishMaps.TryResolve(arg, maps, out var map, out var error)) {
                ctx.PrintError((error ?? "unknown argument: " + arg) + "   usage: " + AutoUsage);
                return;
            }

            pinned = map;
            cycle = false;
        }

        if (level is { } nextLevel) {
            ctx.Runtime.AutoSkirmishDifficulty = nextLevel;
        }

        if (cycle is true) {
            ctx.Runtime.AutoSkirmishCycleMaps = true;
            ctx.Runtime.AutoSkirmishMapId = "";
        } else if (pinned is not null) {
            ctx.Runtime.AutoSkirmishCycleMaps = false;
            ctx.Runtime.AutoSkirmishMapId = pinned.Id;
        }

        if (toggle is { } on) {
            ctx.Runtime.AutoSkirmish = on;
            var label = AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty);
            var mapStatus = AutoSkirmishMaps.Status(ctx.Runtime, maps) + "  " + AutoSkirmishColors.Status(ctx.Runtime);
            if (on && !ctx.Runtime.InMatch) {
                ctx.Runtime.QuickySkirmishRequested = true;
                ctx.Runtime.CloseOverlayRequested = true;
                ctx.Print("auto_skirmis: true  AI " + label + "  " + mapStatus + " (launching; persists across restarts)");
                return;
            }

            ctx.Print(on
                ? "auto_skirmis: true  AI " + label + "  " + mapStatus + " (next launch skips the menu)"
                : "auto_skirmis: false  AI " + label + "  " + mapStatus);
            return;
        }

        PrintStatus(ctx, maps);
    }

    private static void PrintStatus(DebugCommandContext ctx, IReadOnlyList<ListedMapInfo> maps) {
        ctx.Print("auto_skirmis: " + CoreDebugCommands.Flag(ctx.Runtime.AutoSkirmish)
                  + "  AI " + AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty)
                  + "  " + AutoSkirmishMaps.Status(ctx.Runtime, maps)
                  + "  " + AutoSkirmishColors.Status(ctx.Runtime));
    }

    private static void ListMaps(DebugCommandContext ctx) {
        if (ctx.Args.Count > 0) {
            ctx.PrintError("usage: list_maps");
            return;
        }

        var maps = AutoSkirmishMaps.ForRuntime(ctx.Runtime);
        if (maps.Count == 0) {
            ctx.Print("list_maps: none");
            return;
        }

        ctx.Print("list_maps: " + maps.Count + " maps  (name  id  slots  size)");
        foreach (var map in maps) {
            ctx.Print("  " + map.Name + "  " + map.Id + "  " + map.PlayerSlots + " players  " + map.Size);
        }
    }
}
