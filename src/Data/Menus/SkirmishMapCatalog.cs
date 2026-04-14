using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Menus;

/// <summary>
///     Prototype skirmish / custom maps. Ids are <c>Sk_NvN_name</c> so player count is obvious.
///     All reuse Hilo Bay terrain so the hashed data pack does not change.
/// </summary>
public sealed class SkirmishMapInfo {
    public required string Id { get; init; }
    public required string TerrainMapId { get; init; }
    public required int Versus { get; init; }
    public int PlayerSlots => Versus * 2;
    public int Width { get; init; } = 64;
    public int Height { get; init; } = 64;
    public string Biome { get; init; } = "coast";
    /// <summary>English title baked into the map, never localized (player/custom maps stay as authored).</summary>
    public required string Title { get; init; }
    /// <summary>English place name for lists and filters. Same rule as <see cref="Title"/>.</summary>
    public required string Place { get; init; }
    public string DisplayName => Title;
}

public static class SkirmishMapCatalog {
    public const string TerrainId = "hilo_bay";
    public const string DefaultId = "Sk_4v4_atoll";

    public static IReadOnlyList<SkirmishMapInfo> All(DataPack? pack = null) {
        MapDef? terrain = null;
        pack?.Registry.Maps.TryGetValue(TerrainId, out terrain);
        var width = terrain?.Width ?? 64;
        var height = terrain?.Height ?? 64;
        var biome = string.IsNullOrWhiteSpace(terrain?.Biome) ? "coast" : terrain!.Biome;
        return [
            Map("Sk_1v1_hilo", 1, width, height, biome, "1v1 Hilo Bay", "Hilo Bay"),
            Map("Sk_1v1_dunes", 1, width, height, biome, "1v1 Proving Grounds", "Iron Reach Plains"),
            Map("Sk_2v2_ridge", 2, width, height, biome, "2v2 Team Tactic", "Crimson Basin"),
            Map("Sk_2v2_harbor", 2, width, height, biome, "2v2 Harbor Watch", "Glass Harbor"),
            Map("Sk_3v3_delta", 3, width, height, biome, "3v3 River Delta", "Broken Delta"),
            Map("Sk_3v3_basin", 3, width, height, biome, "3v3 High Basin", "Salt Basin"),
            Map("Sk_4v4_atoll", 4, width, height, biome, "4v4 All or Nothing", "Coral Atoll"),
            Map("Sk_4v4_isthmus", 4, width, height, biome, "4v4 Isthmus", "Narrow Isthmus")
        ];
    }

    public static SkirmishMapInfo Default(DataPack? pack = null) {
        return Find(DefaultId, pack);
    }

    public static SkirmishMapInfo Find(string mapId, DataPack? pack = null) {
        var all = All(pack);
        return all.FirstOrDefault(m => string.Equals(m.Id, mapId, StringComparison.OrdinalIgnoreCase))
               ?? all.First(m => m.Id == DefaultId);
    }

    public static int PlayerSlotsFor(string mapId) {
        var versus = VersusFromId(mapId);
        return versus * 2;
    }

    public static int VersusFromId(string mapId) {
        if (string.IsNullOrWhiteSpace(mapId)) {
            return 4;
        }

        for (var n = 1; n <= 4; n++) {
            var token = n + "v" + n;
            if (mapId.Contains(token, StringComparison.OrdinalIgnoreCase)) {
                return n;
            }
        }

        return 4;
    }

    public static void Apply(MatchSetup setup, SkirmishMapInfo map) {
        setup.MapId = map.Id;
        setup.ResizeSlots(map.PlayerSlots);
        MatchSlotRules.Repair(setup);
    }

    private static SkirmishMapInfo Map(string id, int versus, int width, int height, string biome, string title, string place) {
        return new SkirmishMapInfo {
            Id = id,
            TerrainMapId = TerrainId,
            Versus = versus,
            Width = width,
            Height = height,
            Biome = biome,
            Title = title,
            Place = place
        };
    }
}
