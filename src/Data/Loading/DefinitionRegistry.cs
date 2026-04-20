using T1InvRec.Data.Definitions;
using T1InvRec.Data.Definitions.TechTrees;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;

namespace T1InvRec.Data.Loading;

/// <summary>
///     Runtime lookup for compiled definition handles.
/// </summary>
public sealed class DefinitionRegistry {
    public DefinitionRegistry(
        PackManifest pack,
        BalanceConstants balance,
        IEnumerable<FactionDef> factions,
        IEnumerable<BuildingDef> buildings,
        IEnumerable<UnitDef> units,
        IEnumerable<WeaponDef> weapons,
        IEnumerable<TechTreeDef> techTrees,
        IEnumerable<MissionDef> missions,
        IEnumerable<MapDef> maps) {
        Pack = pack;
        Balance = balance;
        Factions = Index(factions, f => f.Id.ToString());
        Buildings = Index(buildings, b => b.Id);
        Units = Index(units, u => u.Id);
        Weapons = Index(weapons, w => w.Id);
        TechTrees = Index(techTrees, t => t.Id);
        Missions = Index(missions, m => m.Id);
        Maps = Index(maps, m => m.Id);
    }

    public PackManifest Pack { get; }
    public BalanceConstants Balance { get; }
    public IReadOnlyDictionary<string, FactionDef> Factions { get; }
    public IReadOnlyDictionary<string, BuildingDef> Buildings { get; }
    public IReadOnlyDictionary<string, UnitDef> Units { get; }
    public IReadOnlyDictionary<string, WeaponDef> Weapons { get; }
    public IReadOnlyDictionary<string, TechTreeDef> TechTrees { get; }
    public IReadOnlyDictionary<string, MissionDef> Missions { get; }
    public IReadOnlyDictionary<string, MapDef> Maps { get; }

    public bool TryGetBuilding(string id, out BuildingDef def) {
        return Buildings.TryGetValue(SkirmishKit.ResolveBuildingId(id), out def!);
    }

    public bool TryGetUnit(string id, out UnitDef def) {
        return Units.TryGetValue(SkirmishKit.ResolveUnitId(id), out def!);
    }

    public bool TryGetWeapon(string id, out WeaponDef def) {
        return Weapons.TryGetValue(id, out def!);
    }

    public bool TryGetMap(string id, out MapDef def) {
        return Maps.TryGetValue(id, out def!);
    }

    public bool TryGetFaction(FactionId id, out FactionDef def) {
        return Factions.TryGetValue(id.ToString(), out def!);
    }

    public bool HasUnit(string id) => TryGetUnit(id, out _);
    public bool HasBuilding(string id) => TryGetBuilding(id, out _);

    public UnitDef Unit(string id) {
        return TryGetUnit(id, out var def) ? def : throw new KeyNotFoundException("Unit " + id);
    }

    public BuildingDef Building(string id) {
        return TryGetBuilding(id, out var def) ? def : throw new KeyNotFoundException("Building " + id);
    }

    public MapDef Map(string id) {
        var runtime = SkirmishKit.RuntimeMapId(id, this);
        return TryGetMap(runtime, out var def) ? def : throw new KeyNotFoundException("Map " + id);
    }

    public WeaponDef? Weapon(string id) {
        return string.IsNullOrWhiteSpace(id) ? null : Weapons.GetValueOrDefault(id);
    }

    public FactionDef Faction(string id) {
        if (Factions.TryGetValue(id, out var def)) {
            return def;
        }

        foreach (var pair in Factions) {
            if (pair.Key.Equals(id, StringComparison.OrdinalIgnoreCase)) {
                return pair.Value;
            }
        }

        throw new KeyNotFoundException("Faction " + id);
    }

    public IEnumerable<BuildingDef> BuildingsFor(FactionId faction) {
        return Buildings.Values.Where(b => b.Faction == faction || b.Faction == FactionId.Common);
    }

    public IEnumerable<UnitDef> UnitsFor(FactionId faction) {
        return Units.Values.Where(u => u.Faction == faction);
    }

    private static IReadOnlyDictionary<string, T> Index<T>(IEnumerable<T> items, Func<T, string> key) {
        var map = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items) {
            var id = key(item);
            if (string.IsNullOrWhiteSpace(id)) {
                continue;
            }

            map[id] = item;
        }

        return map;
    }
}
