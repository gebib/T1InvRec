using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Menus;

/// <summary>
///     Prototype skirmish / custom maps. Ids are <c>Sk_NvN_name</c> so player count is obvious.
///     Each entry points at its own terrain <see cref="MapDef"/>.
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
        return [
            Entry(pack, "Sk_1v1_hilo", "hilo_cove", 1, 48, 48, "coast_forest", "1v1 Hilo Cove", "Hilo Cove"),
            Entry(pack, "Sk_1v1_dunes", "proving_dunes", 1, 96, 48, "dry_plains", "1v1 Proving Grounds", "Iron Reach Plains"),
            Entry(pack, "Sk_2v2_ridge", "crimson_ridge", 2, 48, 96, "highland_forest", "2v2 Team Tactic", "Crimson Basin"),
            Entry(pack, "Sk_2v2_harbor", "glass_harbor", 2, 80, 64, "urban_harbor", "2v2 Harbor Watch", "Glass Harbor"),
            Entry(pack, "Sk_3v3_delta", "broken_delta", 3, 128, 72, "river_delta", "3v3 River Delta", "Broken Delta"),
            Entry(pack, "Sk_3v3_basin", "salt_basin", 3, 72, 72, "salt_lake", "3v3 High Basin", "Salt Basin"),
            Entry(pack, "Sk_4v4_atoll", "hilo_bay", 4, 128, 128, "hilo_urban_beach", "4v4 All or Nothing", "Coral Atoll"),
            Entry(pack, "Sk_4v4_isthmus", "narrow_isthmus", 4, 160, 64, "coastal_isthmus", "4v4 Isthmus", "Narrow Isthmus")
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

    private static SkirmishMapInfo Entry(
        DataPack? pack,
        string id,
        string terrainId,
        int versus,
        int fallbackW,
        int fallbackH,
        string biome,
        string title,
        string place) {
        MapDef? terrain = null;
        pack?.Registry.Maps.TryGetValue(terrainId, out terrain);
        return new SkirmishMapInfo {
            Id = id,
            TerrainMapId = terrainId,
            Versus = versus,
            Width = terrain?.Width ?? fallbackW,
            Height = terrain?.Height ?? fallbackH,
            Biome = string.IsNullOrWhiteSpace(terrain?.Biome) ? biome : terrain.Biome,
            Title = title,
            Place = place
        };
    }
}
