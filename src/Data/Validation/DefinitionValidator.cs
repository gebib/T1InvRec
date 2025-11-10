using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Validation;

/// <summary>
///     Schema and reference integrity validation. Faction folders must be NAAF, ACF, or UFO_Kethrani.
/// </summary>
public sealed class DefinitionValidator {
    private static readonly HashSet<string> LegalFolders = new(StringComparer.Ordinal) {
        "NAAF",
        "ACF",
        "UFO_Kethrani"
    };

    private static readonly HashSet<string> LegalResourceNodes = new(StringComparer.OrdinalIgnoreCase) {
        "ore",
        "oil",
        "water",
        "geo"
    };

    public DefinitionValidationResult Validate(DefinitionRegistry registry, string? contentRoot = null) {
        var result = new DefinitionValidationResult();
        ValidateFactions(registry, result);
        ValidateBuildings(registry, result);
        ValidateUnits(registry, result);
        ValidateWeapons(registry, result);
        ValidateTechTrees(registry, result);
        ValidateMissions(registry, result);
        ValidateMaps(registry, result);
        if (!string.IsNullOrWhiteSpace(contentRoot)) {
            ValidateAssets(registry, contentRoot, result);
        }

        return result;
    }

    private static void ValidateFactions(DefinitionRegistry registry, DefinitionValidationResult result) {
        if (registry.Factions.Count != 3) {
            result.Add($"Expected 3 playable factions, found {registry.Factions.Count}.");
        }

        foreach (var faction in registry.Factions.Values) {
            if (faction.Id is not FactionId.NAAF and not FactionId.ACF and not FactionId.UFO_Kethrani) {
                result.Add($"Faction {faction.Id} is not a playable folder code.");
            }

            if (!LegalFolders.Contains(faction.Folder)) {
                result.Add($"Faction {faction.Id} has illegal folder '{faction.Folder}'. Use NAAF, ACF, or UFO_Kethrani.");
            }

            if (faction.Id.ToString() is "NAAF" or "ACF" && faction.Folder != faction.Id.ToString()) {
                result.Add($"Faction {faction.Id} folder must match the id.");
            }

            if (faction.Id == FactionId.UFO_Kethrani && faction.Folder != "UFO_Kethrani") {
                result.Add("UFO faction folder must be UFO_Kethrani.");
            }

            Require(result, faction.DisplayNameKey, $"Faction {faction.Id} displayNameKey");
            RequireRef(result, registry.Buildings, faction.StartingBuildingId, $"Faction {faction.Id} startingBuildingId");
            RequireRef(result, registry.Units, faction.StartingUnitId, $"Faction {faction.Id} startingUnitId");
        }
    }

    private static void ValidateBuildings(DefinitionRegistry registry, DefinitionValidationResult result) {
        if (registry.Buildings.Count == 0) {
            result.Add("No buildings loaded.");
        }

        foreach (var building in registry.Buildings.Values) {
            Require(result, building.Id, "Building id");
            Require(result, building.DisplayNameKey, $"Building {building.Id} displayNameKey");
            Require(result, building.SpriteAtlas, $"Building {building.Id} spriteAtlas");
            if (building.HitPoints <= 0) {
                result.Add($"Building {building.Id} hitPoints must be > 0.");
            }

            if (building.Faction is not FactionId.NAAF and not FactionId.ACF and not FactionId.UFO_Kethrani and not FactionId.Common) {
                result.Add($"Building {building.Id} has illegal faction {building.Faction}.");
            }

            foreach (var prereq in building.Prerequisites) {
                if (!registry.Buildings.ContainsKey(prereq)) {
                    result.Add($"Building {building.Id} prerequisite '{prereq}' is missing.");
                }
            }

            foreach (var unitId in building.ProducesUnitIds) {
                if (!registry.Units.ContainsKey(unitId)) {
                    result.Add($"Building {building.Id} produces unknown unit '{unitId}'.");
                }
            }

            if (!string.IsNullOrWhiteSpace(building.WeaponId) && !registry.Weapons.ContainsKey(building.WeaponId)) {
                result.Add($"Building {building.Id} weapon '{building.WeaponId}' is missing.");
            }
        }
    }

    private static void ValidateUnits(DefinitionRegistry registry, DefinitionValidationResult result) {
        if (registry.Units.Count == 0) {
            result.Add("No units loaded.");
        }

        foreach (var unit in registry.Units.Values) {
            Require(result, unit.Id, "Unit id");
            Require(result, unit.DisplayNameKey, $"Unit {unit.Id} displayNameKey");
            Require(result, unit.SpriteAtlas, $"Unit {unit.Id} spriteAtlas");
            if (unit.HitPoints <= 0) {
                result.Add($"Unit {unit.Id} hitPoints must be > 0.");
            }

            if (unit.Faction is not FactionId.NAAF and not FactionId.ACF and not FactionId.UFO_Kethrani) {
                result.Add($"Unit {unit.Id} has illegal faction {unit.Faction}.");
            }

            if (!string.IsNullOrWhiteSpace(unit.WeaponId) && !registry.Weapons.ContainsKey(unit.WeaponId)) {
                result.Add($"Unit {unit.Id} weapon '{unit.WeaponId}' is missing.");
            }

            if (!string.IsNullOrWhiteSpace(unit.ProducedFromBuildingId) && !registry.Buildings.ContainsKey(unit.ProducedFromBuildingId)) {
                result.Add($"Unit {unit.Id} producedFromBuildingId '{unit.ProducedFromBuildingId}' is missing.");
            }

            foreach (var prereq in unit.Prerequisites) {
                if (!registry.Buildings.ContainsKey(prereq) && !registry.Units.ContainsKey(prereq)) {
                    result.Add($"Unit {unit.Id} prerequisite '{prereq}' is missing.");
                }
            }
        }
    }

    private static void ValidateWeapons(DefinitionRegistry registry, DefinitionValidationResult result) {
        foreach (var weapon in registry.Weapons.Values) {
            Require(result, weapon.Id, "Weapon id");
            if (weapon.Damage <= 0 || weapon.RangeTiles <= 0 || weapon.CooldownTicks <= 0) {
                result.Add($"Weapon {weapon.Id} needs damage, rangeTiles, and cooldownTicks > 0.");
            }
        }
    }

    private static void ValidateTechTrees(DefinitionRegistry registry, DefinitionValidationResult result) {
        foreach (var tree in registry.TechTrees.Values) {
            if (tree.Nodes.Count == 0) {
                result.Add($"Tech tree {tree.Id} has no nodes.");
            }

            foreach (var node in tree.Nodes) {
                if (!registry.Buildings.ContainsKey(node.EntityId) && !registry.Units.ContainsKey(node.EntityId)) {
                    result.Add($"Tech tree {tree.Id} node '{node.EntityId}' is not a building or unit.");
                }

                foreach (var prereq in node.Prerequisites) {
                    if (!registry.Buildings.ContainsKey(prereq) && !registry.Units.ContainsKey(prereq)) {
                        result.Add($"Tech tree {tree.Id} node '{node.EntityId}' prerequisite '{prereq}' is missing.");
                    }
                }
            }
        }
    }

    private static void ValidateMissions(DefinitionRegistry registry, DefinitionValidationResult result) {
        if (registry.Missions.Count != 6) {
            result.Add($"Expected 6 campaign missions, found {registry.Missions.Count}.");
        }

        foreach (var mission in registry.Missions.Values) {
            Require(result, mission.TitleKey, $"Mission {mission.Id} titleKey");
            Require(result, mission.BriefingKey, $"Mission {mission.Id} briefingKey");
            RequireRef(result, registry.Maps, mission.MapId, $"Mission {mission.Id} mapId");
            if (mission.Objectives.Count == 0) {
                result.Add($"Mission {mission.Id} has no objectives.");
            }

            Require(result, mission.Win.TextKey, $"Mission {mission.Id} win textKey");
            if (!string.IsNullOrWhiteSpace(mission.NextMissionId) && !registry.Missions.ContainsKey(mission.NextMissionId)) {
                result.Add($"Mission {mission.Id} nextMissionId '{mission.NextMissionId}' is missing.");
            }
        }
    }

    private static void ValidateMaps(DefinitionRegistry registry, DefinitionValidationResult result) {
        if (!registry.Maps.ContainsKey("hilo_bay")) {
            result.Add("Shared skirmish/MP map 'hilo_bay' is missing.");
        }

        foreach (var map in registry.Maps.Values) {
            if (map.Width <= 0 || map.Height <= 0) {
                result.Add($"Map {map.Id} needs width and height > 0.");
            }

            if (map.Spawns.Count < 2) {
                result.Add($"Map {map.Id} needs at least two spawns.");
            }

            foreach (var spawn in map.Spawns) {
                if (spawn.X < 0 || spawn.Y < 0 || spawn.X >= map.Width || spawn.Y >= map.Height) {
                    result.Add($"Map {map.Id} spawn slot {spawn.Slot} is out of bounds.");
                }
            }

            if (map.Resources.Count == 0) {
                result.Add($"Map {map.Id} has no resource nodes.");
            }

            foreach (var node in map.Resources) {
                if (!LegalResourceNodes.Contains(node.Type)) {
                    result.Add($"Map {map.Id} resource type '{node.Type}' is not ore/oil/water/geo.");
                }
            }
        }
    }

    private static void ValidateAssets(DefinitionRegistry registry, string contentRoot, DefinitionValidationResult result) {
        foreach (var building in registry.Buildings.Values) {
            RequireFile(result, contentRoot, building.SpriteAtlas, $"Building {building.Id} spriteAtlas");
            RequireOptionalPng(result, contentRoot, building.HudIcon, $"Building {building.Id} hudIcon");
            RequireOptionalPng(result, contentRoot, building.Portrait, $"Building {building.Id} portrait");
        }

        foreach (var unit in registry.Units.Values) {
            RequireFile(result, contentRoot, unit.SpriteAtlas, $"Unit {unit.Id} spriteAtlas");
            RequireOptionalPng(result, contentRoot, unit.HudIcon, $"Unit {unit.Id} hudIcon");
            RequireOptionalPng(result, contentRoot, unit.Portrait, $"Unit {unit.Id} portrait");
        }

        foreach (var faction in registry.Factions.Values) {
            RequireOptionalPng(result, contentRoot, faction.Emblem, $"Faction {faction.Id} emblem");
        }

        var tileset = Path.Combine(contentRoot, "Environment", "Terrain", "atl_terrain_prototype.png");
        if (!File.Exists(tileset)) {
            result.Add("Missing tileset Environment/Terrain/atl_terrain_prototype.png");
        }
    }

    private static void Require(DefinitionValidationResult result, string value, string label) {
        if (string.IsNullOrWhiteSpace(value)) {
            result.Add($"{label} is empty.");
        }
    }

    private static void RequireRef<T>(DefinitionValidationResult result, IReadOnlyDictionary<string, T> map, string id, string label) {
        if (string.IsNullOrWhiteSpace(id) || !map.ContainsKey(id)) {
            result.Add($"{label} '{id}' is missing.");
        }
    }

    private static void RequireFile(DefinitionValidationResult result, string contentRoot, string relativeNoExt, string label) {
        if (string.IsNullOrWhiteSpace(relativeNoExt)) {
            result.Add($"{label} is empty.");
            return;
        }

        var png = Path.Combine(contentRoot, relativeNoExt.Replace('/', Path.DirectorySeparatorChar) + ".png");
        if (!File.Exists(png)) {
            result.Add($"{label} file not found: {relativeNoExt}.png");
        }
    }

    private static void RequireOptionalPng(DefinitionValidationResult result, string contentRoot, string relativeNoExt, string label) {
        if (string.IsNullOrWhiteSpace(relativeNoExt)) {
            return;
        }

        RequireFile(result, contentRoot, relativeNoExt, label);
    }
}
