using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Gameplay;

/// <summary>
///     Temporary skirmish-playable kit: maps the old NAAF demo ids/sprites onto the current pack
///     so menus can launch a real match before the final sim/art pass.
/// </summary>
public static class SkirmishKit {
    public const string TerrainFallbackId = SkirmishMapCatalog.TerrainId;

    public static bool IsHq(string defId) {
        return defId is "naaf_hq" or "acf_ccc" or "ufo_geo_core"
               || defId.EndsWith("_hq", StringComparison.OrdinalIgnoreCase);
    }

    public static string ResolveUnitId(string id) {
        return id switch {
            "naaf_infantry" => "naaf_ranger_squad",
            "naaf_harvester" => "naaf_extractor",
            "naaf_tank" => "naaf_sentinel_tank",
            "acf_infantry" => "acf_red_guard",
            "acf_harvester" => "acf_ore_truck",
            "acf_tank" => "acf_iron_tank",
            "ufo_infantry" => "ufo_warrior",
            "ufo_harvester" => "ufo_pulse_harvester",
            "ufo_tank" => "ufo_hunter_killer",
            _ => id
        };
    }

    public static string ResolveBuildingId(string id) {
        return id switch {
            "naaf_barracks" => "naaf_training_facility",
            "naaf_warfactory" => "naaf_armor_forge",
            "naaf_turret" => "naaf_radar",
            "acf_barracks" => "acf_boot_camp",
            "acf_warfactory" => "acf_arms_factory",
            "acf_turret" => "acf_radar",
            "ufo_barracks" => "ufo_replication_lab",
            "ufo_warfactory" => "ufo_assembly_plant",
            "ufo_turret" => "ufo_radar",
            _ => id
        };
    }

    public static string RuntimeMapId(string mapId, DefinitionRegistry? registry) {
        if (registry is not null && registry.Maps.ContainsKey(mapId)) {
            return mapId;
        }

        var terrain = SkirmishMapCatalog.Find(mapId).TerrainMapId;
        if (registry is not null && registry.Maps.ContainsKey(terrain)) {
            return terrain;
        }

        if (registry is not null && registry.Maps.ContainsKey(TerrainFallbackId)) {
            return TerrainFallbackId;
        }

        return mapId;
    }

    public static string Sprite(string defId) {
        return defId switch {
            "naaf_ranger_squad" or "acf_red_guard" or "ufo_warrior" => "Factions/NAAF/Sprites/Units/infantry.png",
            "naaf_extractor" or "acf_ore_truck" or "ufo_pulse_harvester" or "ufo_hydro_hauler" => "Factions/NAAF/Sprites/Units/harvester.png",
            "naaf_sentinel_tank" or "naaf_railgun_tank" or "acf_iron_tank" or "acf_type99_dominator"
                or "ufo_hunter_killer" or "ufo_acquisition_skimmer" => "Factions/NAAF/Sprites/Units/tank.png",
            "naaf_hq" or "acf_ccc" or "ufo_geo_core" => "Factions/NAAF/Sprites/Buildings/hq.png",
            "naaf_training_facility" or "acf_boot_camp" or "ufo_replication_lab" => "Factions/NAAF/Sprites/Buildings/barracks.png",
            "naaf_armor_forge" or "acf_arms_factory" or "ufo_assembly_plant" => "Factions/NAAF/Sprites/Buildings/warfactory.png",
            "naaf_radar" or "acf_radar" or "ufo_radar" or "naaf_tempest" or "acf_tsar" or "ufo_gravity_invertor" => "Factions/NAAF/Sprites/Buildings/turret.png",
            _ => CategorySprite(defId)
        };
    }

    public static string HudIcon(string defId) {
        var id = ResolveBuildingId(ResolveUnitId(defId));
        if (id.Contains("training_facility", StringComparison.Ordinal) || id.Contains("boot_camp", StringComparison.Ordinal)
            || id.Contains("replication_lab", StringComparison.Ordinal) || id.Contains("barracks", StringComparison.Ordinal)) {
            return "icon_barracks";
        }

        if (id.Contains("armor_forge", StringComparison.Ordinal) || id.Contains("arms_factory", StringComparison.Ordinal)
            || id.Contains("assembly_plant", StringComparison.Ordinal) || id.Contains("warfactory", StringComparison.Ordinal)) {
            return "icon_warfactory";
        }

        if (id.Contains("radar", StringComparison.Ordinal) || id.Contains("turret", StringComparison.Ordinal)) {
            return "icon_turret";
        }

        if (id.Contains("ranger", StringComparison.Ordinal) || id.Contains("red_guard", StringComparison.Ordinal)
            || id.Contains("warrior", StringComparison.Ordinal) || id.Contains("infantry", StringComparison.Ordinal)) {
            return "icon_infantry";
        }

        if (id.Contains("extractor", StringComparison.Ordinal) || id.Contains("ore_truck", StringComparison.Ordinal)
            || id.Contains("harvester", StringComparison.Ordinal) || id.Contains("hydro_hauler", StringComparison.Ordinal)) {
            return "icon_harvester";
        }

        if (id.Contains("tank", StringComparison.Ordinal) || id.Contains("dominator", StringComparison.Ordinal)
            || id.Contains("hunter_killer", StringComparison.Ordinal)) {
            return "icon_tank";
        }

        return "icon_hq";
    }

    public static bool SidebarBuilding(BuildingDef building) {
        if (IsHq(building.Id) || building.Role is "wall" or "superweapon") {
            return false;
        }

        return building.Role is "power" or "economy" or "barracks" or "factory" or "radar" or "repair" or "tech";
    }

    public static bool SidebarDefense(BuildingDef building) {
        return building.Role is "radar" || building.IsSuperweapon;
    }

    public static bool SidebarUnit(UnitDef unit, string tab) {
        return tab switch {
            "infantry" => unit.Category is "infantry",
            "vehicles" => unit.Category is "harvester" or "vehicle",
            _ => false
        };
    }

    public static UnitDef? FirstOf(DefinitionRegistry data, FactionId faction, string category) {
        return data.UnitsFor(faction).FirstOrDefault(u => string.Equals(u.Category, category, StringComparison.OrdinalIgnoreCase));
    }

    public static BuildingDef? FirstRole(DefinitionRegistry data, FactionId faction, string role) {
        return data.BuildingsFor(faction).FirstOrDefault(b => string.Equals(b.Role, role, StringComparison.OrdinalIgnoreCase));
    }

    public static BuildingDef? HqOf(DefinitionRegistry data, FactionId faction) {
        if (data.TryGetFaction(faction, out var def) && data.TryGetBuilding(def.StartingBuildingId, out var hq)) {
            return hq;
        }

        return data.BuildingsFor(faction).FirstOrDefault(b => b.Role == "hq");
    }

    private static string CategorySprite(string defId) {
        if (defId.Contains("hq", StringComparison.OrdinalIgnoreCase) || defId.Contains("ccc", StringComparison.OrdinalIgnoreCase)
            || defId.Contains("geo_core", StringComparison.OrdinalIgnoreCase)) {
            return "Factions/NAAF/Sprites/Buildings/hq.png";
        }

        if (defId.Contains("plant", StringComparison.OrdinalIgnoreCase) || defId.Contains("generator", StringComparison.OrdinalIgnoreCase)
            || defId.Contains("power", StringComparison.OrdinalIgnoreCase) || defId.Contains("refinery", StringComparison.OrdinalIgnoreCase)
            || defId.Contains("collector", StringComparison.OrdinalIgnoreCase)) {
            return "Factions/NAAF/Sprites/Buildings/hq.png";
        }

        return defId.Contains("infantry", StringComparison.OrdinalIgnoreCase) || defId.Contains("guard", StringComparison.OrdinalIgnoreCase)
            ? "Factions/NAAF/Sprites/Units/infantry.png"
            : "Factions/NAAF/Sprites/Buildings/barracks.png";
    }
}
