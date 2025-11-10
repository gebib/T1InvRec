using T1InvRec.Data.Definitions;
using T1InvRec.Data.Definitions.TechTrees;
using T1InvRec.Data.Hashing;
using T1InvRec.Data.Validation;

namespace T1InvRec.Data.Loading;

/// <summary>
///     Loaded prototype pack: defs, hashes, content root.
/// </summary>
public sealed class DataPack {
    public required string ContentRoot { get; init; }
    public required DefinitionRegistry Registry { get; init; }
    public required string DataHash { get; init; }
    public required string SimulationHash { get; init; }
}

/// <summary>
///     Loads JSON under content/T1InvRec/Data and .map files under Maps/.
/// </summary>
public sealed class DataLoader {
    private readonly DataHashService _dataHash = new();
    private readonly SimulationHashService _simHash = new();
    private readonly DefinitionValidator _validator = new();

    public DataPack Load(string? contentRoot = null, bool validateAssets = true) {
        var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : Path.GetFullPath(contentRoot);
        var dataDir = ContentPaths.DataDirectory(root);
        if (!Directory.Exists(dataDir)) {
            throw new DirectoryNotFoundException($"Missing data pack directory: {dataDir}");
        }

        var pack = DataJson.Required<PackManifest>(Path.Combine(dataDir, "pack.json"));
        var balance = DataJson.Required<BalanceConstants>(Path.Combine(dataDir, "balance.json"));
        var factions = DataJson.Required<NamedList<FactionDef>>(Path.Combine(dataDir, "factions.json")).Factions;
        var buildings = DataJson.Required<NamedList<BuildingDef>>(Path.Combine(dataDir, "buildings.json")).Buildings;
        var units = DataJson.Required<NamedList<UnitDef>>(Path.Combine(dataDir, "units.json")).Units;
        var weapons = DataJson.Required<NamedList<WeaponDef>>(Path.Combine(dataDir, "weapons.json")).Weapons;
        var techTrees = DataJson.Required<NamedList<TechTreeDef>>(Path.Combine(dataDir, "tech_trees.json")).TechTrees;
        var missions = DataJson.Required<NamedList<MissionDef>>(Path.Combine(dataDir, "missions.json")).Missions;
        var maps = LoadMaps(root);

        var registry = new DefinitionRegistry(pack, balance, factions, buildings, units, weapons, techTrees, missions, maps);
        var validation = _validator.Validate(registry, validateAssets ? root : null);
        validation.ThrowIfInvalid();

        return new DataPack {
            ContentRoot = root,
            Registry = registry,
            DataHash = _dataHash.Compute(root),
            SimulationHash = _simHash.Compute(pack, balance)
        };
    }

    public DefinitionValidationResult TryValidate(string? contentRoot = null, bool validateAssets = true) {
        try {
            var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : Path.GetFullPath(contentRoot);
            var dataDir = ContentPaths.DataDirectory(root);
            var pack = DataJson.Required<PackManifest>(Path.Combine(dataDir, "pack.json"));
            var balance = DataJson.Required<BalanceConstants>(Path.Combine(dataDir, "balance.json"));
            var factions = DataJson.Required<NamedList<FactionDef>>(Path.Combine(dataDir, "factions.json")).Factions;
            var buildings = DataJson.Required<NamedList<BuildingDef>>(Path.Combine(dataDir, "buildings.json")).Buildings;
            var units = DataJson.Required<NamedList<UnitDef>>(Path.Combine(dataDir, "units.json")).Units;
            var weapons = DataJson.Required<NamedList<WeaponDef>>(Path.Combine(dataDir, "weapons.json")).Weapons;
            var techTrees = DataJson.Required<NamedList<TechTreeDef>>(Path.Combine(dataDir, "tech_trees.json")).TechTrees;
            var missions = DataJson.Required<NamedList<MissionDef>>(Path.Combine(dataDir, "missions.json")).Missions;
            var maps = LoadMaps(root);
            var registry = new DefinitionRegistry(pack, balance, factions, buildings, units, weapons, techTrees, missions, maps);
            return _validator.Validate(registry, validateAssets ? root : null);
        } catch (Exception ex) {
            var failed = new DefinitionValidationResult();
            failed.Add(ex.Message);
            return failed;
        }
    }

    private static IReadOnlyList<MapDef> LoadMaps(string contentRoot) {
        var mapsDir = ContentPaths.MapsDirectory(contentRoot);
        if (!Directory.Exists(mapsDir)) {
            return [];
        }

        var maps = new Dictionary<string, MapDef>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(mapsDir, "*.map", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal)) {
            var map = DataJson.Required<MapDef>(path);
            map.SourcePath = Path.GetRelativePath(contentRoot, path).Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(map.DisplayNameKey)) {
                map.DisplayNameKey = $"map.{map.Id}.name";
            }

            if (maps.ContainsKey(map.Id)) {
                continue;
            }

            maps[map.Id] = map;
        }

        return maps.Values.ToList();
    }

    private sealed class NamedList<T> {
        public List<T> Factions { get; set; } = [];
        public List<T> Buildings { get; set; } = [];
        public List<T> Units { get; set; } = [];
        public List<T> Weapons { get; set; } = [];
        public List<T> TechTrees { get; set; } = [];
        public List<T> Missions { get; set; } = [];
    }
}
