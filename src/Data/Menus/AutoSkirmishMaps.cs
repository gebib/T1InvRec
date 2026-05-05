using T1InvRec.Data.Definitions;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Menus;

/// <summary>One launchable map for <c>list_maps</c> and auto-skirmish cycling.</summary>
public sealed class ListedMapInfo {
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int PlayerSlots { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public string Size => Width + "x" + Height;
}

/// <summary>
///     Skirmish catalog plus packed <see cref="MapDef"/> entries, sorted by name.
/// </summary>
public static class AutoSkirmishMaps {
    public static IReadOnlyList<ListedMapInfo> All(DataPack? pack = null) {
        var rows = new Dictionary<string, ListedMapInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var map in SkirmishMapCatalog.All(pack)) {
            rows[map.Id] = new ListedMapInfo {
                Id = map.Id,
                Name = map.Title,
                PlayerSlots = map.PlayerSlots,
                Width = map.Width,
                Height = map.Height
            };
        }

        if (pack is not null) {
            foreach (var map in pack.Registry.Maps.Values) {
                if (rows.ContainsKey(map.Id)) {
                    continue;
                }

                rows[map.Id] = new ListedMapInfo {
                    Id = map.Id,
                    Name = map.ShownName,
                    PlayerSlots = Math.Max(2, map.Spawns.Count),
                    Width = map.Width,
                    Height = map.Height
                };
            }
        }

        return rows.Values
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<ListedMapInfo> ForRuntime(DebugRuntimeState runtime) {
        return runtime.ListMaps?.Invoke() ?? All();
    }

    public static bool IsCycleToken(string token) {
        return token.Equals("cycle", StringComparison.OrdinalIgnoreCase)
               || token.Equals("cycling", StringComparison.OrdinalIgnoreCase)
               || token.Equals("rotate", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryResolve(
        string token,
        IReadOnlyList<ListedMapInfo> maps,
        out ListedMapInfo map,
        out string? error) {
        map = null!;
        error = null;
        if (string.IsNullOrWhiteSpace(token) || maps.Count == 0) {
            error = "no maps";
            return false;
        }

        var exact = maps.Where(row =>
            row.Id.Equals(token, StringComparison.OrdinalIgnoreCase)
            || row.Name.Equals(token, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count == 1) {
            map = exact[0];
            return true;
        }

        var prefix = maps.Where(row =>
            row.Id.StartsWith(token, StringComparison.OrdinalIgnoreCase)
            || row.Name.StartsWith(token, StringComparison.OrdinalIgnoreCase)).ToList();
        if (prefix.Count == 1) {
            map = prefix[0];
            return true;
        }

        var contains = maps.Where(row =>
            row.Id.Contains(token, StringComparison.OrdinalIgnoreCase)
            || row.Name.Contains(token, StringComparison.OrdinalIgnoreCase)).ToList();
        if (contains.Count == 1) {
            map = contains[0];
            return true;
        }

        if (prefix.Count > 1 || contains.Count > 1) {
            var hits = (prefix.Count > 1 ? prefix : contains).Select(row => row.Id);
            error = "ambiguous map '" + token + "': " + string.Join(", ", hits);
            return false;
        }

        error = "unknown map: " + token;
        return false;
    }

    public static ListedMapInfo TakeForLaunch(DebugRuntimeState runtime, IReadOnlyList<ListedMapInfo> maps) {
        if (maps.Count == 0) {
            var fallback = SkirmishMapCatalog.Default();
            return new ListedMapInfo {
                Id = fallback.Id,
                Name = fallback.Title,
                PlayerSlots = fallback.PlayerSlots,
                Width = fallback.Width,
                Height = fallback.Height
            };
        }

        if (!runtime.AutoSkirmishCycleMaps && TryResolve(runtime.AutoSkirmishMapId, maps, out var pinned, out _)) {
            return pinned;
        }

        var index = runtime.AutoSkirmishCycleIndex;
        if (index < 0 || index >= maps.Count) {
            index = 0;
        }

        var chosen = maps[index];
        runtime.AutoSkirmishCycleIndex = (index + 1) % maps.Count;
        return chosen;
    }

    public static string Status(DebugRuntimeState runtime, IReadOnlyList<ListedMapInfo> maps) {
        if (!runtime.AutoSkirmishCycleMaps && !string.IsNullOrWhiteSpace(runtime.AutoSkirmishMapId)) {
            if (TryResolve(runtime.AutoSkirmishMapId, maps, out var pinned, out _)) {
                return "map " + pinned.Id + " (" + pinned.Name + ")";
            }

            return "map " + runtime.AutoSkirmishMapId + " (missing)";
        }

        if (maps.Count == 0) {
            return "cycle (no maps)";
        }

        var index = runtime.AutoSkirmishCycleIndex;
        if (index < 0 || index >= maps.Count) {
            index = 0;
        }

        var next = maps[index];
        return "cycle next " + next.Id + " (" + next.Name + ")";
    }
}
