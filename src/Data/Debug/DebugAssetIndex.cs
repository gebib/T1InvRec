using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
///     In-memory ids the studio commands can suggest. Built from the loaded pack; lookup is cheap.
/// </summary>
public sealed class DebugAssetIndex {
    public IReadOnlyList<(string Id, string Name)> Maps { get; init; } = [];
    public IReadOnlyList<string> Missions { get; init; } = [];
    public IReadOnlyList<string> Units { get; init; } = [];
    public IReadOnlyList<string> Buildings { get; init; } = [];
    public IReadOnlyList<string> Weapons { get; init; } = [];

    public static DebugAssetIndex FromRuntime(DebugRuntimeState runtime) {
        if (runtime.Assets is not null) {
            return runtime.Assets();
        }

        return FromMaps(AutoSkirmishMaps.ForRuntime(runtime));
    }

    public static DebugAssetIndex FromPack(DataPack pack) {
        var maps = AutoSkirmishMaps.All(pack)
            .Select(map => (map.Id, map.Name))
            .ToArray();
        return new DebugAssetIndex {
            Maps = maps,
            Missions = pack.Registry.Missions.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray(),
            Units = pack.Registry.Units.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray(),
            Buildings = pack.Registry.Buildings.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray(),
            Weapons = pack.Registry.Weapons.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }

    public static DebugAssetIndex FromMaps(IReadOnlyList<ListedMapInfo> maps) {
        return new DebugAssetIndex {
            Maps = maps.Select(map => (map.Id, map.Name)).ToArray()
        };
    }
}
