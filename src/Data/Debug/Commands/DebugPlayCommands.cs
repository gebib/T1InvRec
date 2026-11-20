using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug.Commands;

/// <summary>
    ///     Testing shortcuts. Listed under <c>[DEBUG]</c> in help.
/// </summary>
public static class DebugPlayCommands {
    public const string AutoUsage = "auto_skirmish [isEnabled] [aiDifficultyLevel] [map] [numberOfTeams]";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "start_skirmish",
            "start_skirmish",
            "Starts a default local skirmish (NAAF vs Competent ACF) without the setup screens.",
            "DEBUG",
            QuickySkirmish,
            "quicky_skirmish");
        registry.Register(
            "auto_skirmish",
            AutoUsage,
            "When true, skip the menu and launch a skirmish. Args: on/off, AI 0-7, cycle|<map>, then numberOfTeams 2-8 (always two alliances, split onto the farthest pads).",
            "DEBUG",
            AutoSkirmis,
            "auto_skirmis");
        registry.Register(
            "list_maps",
            "list_maps",
            "Lists every launchable map: name, id, player slots, and size.",
            "DEBUG",
            ListMaps,
            "maps");
    }

    private static void QuickySkirmish(DebugCommandContext ctx) {
        if (ctx.Args.Count > 0) {
            ctx.PrintError("usage: start_skirmish");
            return;
        }

        ctx.Runtime.QuickySkirmishRequested = true;
        ctx.Runtime.CloseOverlayRequested = true;
        var maps = AutoSkirmishMaps.ForRuntime(ctx.Runtime);
        ctx.Print("start_skirmish: " + AutoSkirmishMaps.Status(ctx.Runtime, maps)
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
        var ints = new List<int>();
        bool? cycle = null;
        ListedMapInfo? pinned = null;
        foreach (var arg in ctx.Args) {
            var onOff = DebugLineParser.ParseOnOff(arg);
            if (onOff is not null) {
                toggle = onOff;
                continue;
            }

            if (int.TryParse(arg.Trim(), out var parsedInt)) {
                ints.Add(parsedInt);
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

        if (!TryAssignInts(ints, out var level, out var teams, out var intError)) {
            ctx.PrintError(intError + "   usage: " + AutoUsage);
            return;
        }

        if (level is { } nextLevel) {
            ctx.Runtime.AutoSkirmishDifficulty = nextLevel;
            ctx.Runtime.AutoSkirmishCycleDifficulty = false;
        }

        if (teams is { } nextTeams) {
            ctx.Runtime.AutoSkirmishPlayerCount = AutoSkirmishLayout.ClampPlayers(nextTeams);
            ctx.Runtime.AutoSkirmishCyclePlayers = false;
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
            var mapStatus = AutoSkirmishMaps.Status(ctx.Runtime, maps)
                            + "  " + AutoSkirmishColors.Status(ctx.Runtime)
                            + "  " + AutoSkirmishLayout.Status(ctx.Runtime.AutoSkirmishPlayerCount);
            if (on && !ctx.Runtime.InMatch) {
                ctx.Runtime.QuickySkirmishRequested = true;
                ctx.Runtime.CloseOverlayRequested = true;
                ctx.Print("auto_skirmish: true  AI " + label + "  " + mapStatus + " (launching; persists across restarts)");
                return;
            }

            ctx.Print(on
                ? "auto_skirmish: true  AI " + label + "  " + mapStatus + " (next launch skips the menu)"
                : "auto_skirmish: false  AI " + label + "  " + mapStatus);
            return;
        }

        PrintStatus(ctx, maps);
    }

    private static void PrintStatus(DebugCommandContext ctx, IReadOnlyList<ListedMapInfo> maps) {
        ctx.Print("auto_skirmish: " + CoreDebugCommands.Flag(ctx.Runtime.AutoSkirmish)
                  + "  AI " + AiDifficultyCatalog.DebugLabel(ctx.Runtime.AutoSkirmishDifficulty)
                  + "  " + AutoSkirmishMaps.Status(ctx.Runtime, maps)
                  + "  " + AutoSkirmishColors.Status(ctx.Runtime)
                  + "  " + AutoSkirmishLayout.Status(ctx.Runtime.AutoSkirmishPlayerCount));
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

    private static bool TryAssignInts(IReadOnlyList<int> ints, out int? level, out int? teams, out string error) {
        level = null;
        teams = null;
        error = "";
        if (ints.Count == 0) {
            return true;
        }

        if (ints.Count == 1) {
            var value = ints[0];
            if (value == 8) {
                teams = 8;
                return true;
            }

            if (AiDifficultyCatalog.TryParseLevel(value.ToString(), out var parsedLevel)) {
                level = parsedLevel;
                return true;
            }

            error = "AI 0-7 or numberOfTeams 2-8";
            return false;
        }

        var last = ints[^1];
        if (last is >= AutoSkirmishLayout.MinPlayers and <= AutoSkirmishLayout.MaxPlayers) {
            teams = last;
        } else {
            error = "numberOfTeams must be 2-8";
            return false;
        }

        for (var i = 0; i < ints.Count - 1; i++) {
            if (!AiDifficultyCatalog.TryParseLevel(ints[i].ToString(), out var parsedLevel)) {
                error = "AI 0-7, numberOfTeams 2-8";
                return false;
            }

            level = parsedLevel;
        }

        return true;
    }
}
