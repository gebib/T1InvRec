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
        var file = defId switch {
            "naaf_ranger_squad" or "acf_red_guard" or "ufo_warrior"
                or "naaf_combat_engineer" or "acf_field_engineer" => "infantry_disposable.png",
            "naaf_extractor" or "acf_ore_truck" or "ufo_pulse_harvester" or "ufo_hydro_hauler"
                or "naaf_container_truck" or "acf_container_truck" => "harvester_disposable.png",
            "naaf_sentinel_tank" or "acf_iron_tank" or "ufo_hunter_killer" => "tank_disposable.png",
            "naaf_railgun_tank" or "acf_type99_dominator" or "ufo_acquisition_skimmer" => "heavytank_disposable.png",
            "naaf_strike_viper" or "acf_swift_interceptor" or "ufo_recon_saucer" => "aircraft_disposable.png",
            "naaf_patrol_boat" or "acf_attack_speedboat" or "ufo_hydro_skimmer" => "boat_disposable.png",
            "naaf_hq" or "acf_ccc" or "ufo_geo_core" => "hq_disposable.png",
            "naaf_power_plant" or "acf_generator" or "ufo_geo_rig" => "power_disposable.png",
            "naaf_refinery" or "acf_ore_collector" or "ufo_ore_harmonizer" or "ufo_water_processor" => "refinery_disposable.png",
            "naaf_training_facility" or "acf_boot_camp" or "ufo_replication_lab" => "barracks_disposable.png",
            "naaf_armor_forge" or "acf_arms_factory" or "ufo_assembly_plant" => "factory_disposable.png",
            "naaf_radar" or "acf_radar" or "ufo_radar" => "radar_disposable.png",
            "naaf_airfield" or "acf_airbase" => "airfield_disposable.png",
            "naaf_naval_yard" or "acf_sub_pen" => "naval_disposable.png",
            "naaf_tech_lab" or "acf_tech_lab" or "ufo_psionic_amp" or "naaf_particle_accelerator" => "tech_disposable.png",
            "naaf_repair_row" or "acf_repair_bay" or "ufo_nanite_foundry" => "repair_disposable.png",
            "naaf_antimatter" or "naaf_tempest" or "acf_tsar" or "acf_swarm"
                or "ufo_gravity_invertor" or "ufo_event_horizon" => "superweapon_disposable.png",
            _ => CategorySprite(defId).Contains("infantry", StringComparison.Ordinal) ? "infantry_disposable.png" : "hq_disposable.png"
        };
        return "_disposable/sprites/" + file;
    }

    public static string HudIcon(string defId) {
        var id = ResolveBuildingId(ResolveUnitId(defId));
        if (id.Contains("power", StringComparison.Ordinal) || id.Contains("generator", StringComparison.Ordinal)
            || id.Contains("geo_rig", StringComparison.Ordinal)) {
            return "icon_power";
        }

        if (id.Contains("refinery", StringComparison.Ordinal) || id.Contains("collector", StringComparison.Ordinal)
            || id.Contains("harmonizer", StringComparison.Ordinal) || id.Contains("water_processor", StringComparison.Ordinal)) {
            return "icon_refinery";
        }

        if (id.Contains("training_facility", StringComparison.Ordinal) || id.Contains("boot_camp", StringComparison.Ordinal)
            || id.Contains("replication_lab", StringComparison.Ordinal) || id.Contains("barracks", StringComparison.Ordinal)) {
            return "icon_barracks";
        }

        if (id.Contains("armor_forge", StringComparison.Ordinal) || id.Contains("arms_factory", StringComparison.Ordinal)
            || id.Contains("assembly_plant", StringComparison.Ordinal) || id.Contains("warfactory", StringComparison.Ordinal)
            || id.Contains("factory", StringComparison.Ordinal)) {
            return "icon_factory";
        }

        if (id.Contains("radar", StringComparison.Ordinal) || id.Contains("turret", StringComparison.Ordinal)) {
            return "icon_radar";
        }

        if (id.Contains("airfield", StringComparison.Ordinal) || id.Contains("airbase", StringComparison.Ordinal)) {
            return "icon_airfield";
        }

        if (id.Contains("naval", StringComparison.Ordinal) || id.Contains("sub_pen", StringComparison.Ordinal)) {
            return "icon_naval";
        }

        if (id.Contains("tech", StringComparison.Ordinal) || id.Contains("particle", StringComparison.Ordinal)
            || id.Contains("psionic", StringComparison.Ordinal)) {
            return "icon_tech";
        }

        if (id.Contains("repair", StringComparison.Ordinal) || id.Contains("nanite", StringComparison.Ordinal)) {
            return "icon_repair";
        }

        if (id.Contains("antimatter", StringComparison.Ordinal)) {
            return "AntimatterAnnihilator";
        }

        if (id.Contains("tempest", StringComparison.Ordinal)) {
            return "TempestGenerator";
        }

        if (id.Contains("tsar", StringComparison.Ordinal)) {
            return "TsarDevastator";
        }

        if (id.Contains("swarm", StringComparison.Ordinal)) {
            return "SwarmProtocol";
        }

        if (id.Contains("gravity", StringComparison.Ordinal)) {
            return "GravityInverter";
        }

        if (id.Contains("event_horizon", StringComparison.Ordinal)) {
            return "EventHorizonWeapon";
        }

        if (id.Contains("ranger", StringComparison.Ordinal) || id.Contains("red_guard", StringComparison.Ordinal)
            || id.Contains("warrior", StringComparison.Ordinal) || id.Contains("infantry", StringComparison.Ordinal)) {
            return "icon_infantry";
        }

        if (id.Contains("extractor", StringComparison.Ordinal) || id.Contains("ore_truck", StringComparison.Ordinal)
            || id.Contains("harvester", StringComparison.Ordinal) || id.Contains("hydro_hauler", StringComparison.Ordinal)) {
            return "icon_harvester";
        }

        if (id.Contains("railgun", StringComparison.Ordinal) || id.Contains("dominator", StringComparison.Ordinal)
            || id.Contains("skimmer", StringComparison.Ordinal)) {
            return "icon_heavytank";
        }

        if (id.Contains("tank", StringComparison.Ordinal) || id.Contains("hunter_killer", StringComparison.Ordinal)) {
            return "icon_tank";
        }

        if (id.Contains("viper", StringComparison.Ordinal) || id.Contains("interceptor", StringComparison.Ordinal)
            || id.Contains("saucer", StringComparison.Ordinal) || id.Contains("aircraft", StringComparison.Ordinal)) {
            return "icon_aircraft";
        }

        if (id.Contains("boat", StringComparison.Ordinal) || id.Contains("hydro_skimmer", StringComparison.Ordinal)) {
            return "icon_boat";
        }

        return "icon_hq";
    }

    public static bool SidebarBuilding(BuildingDef building) {
        if (IsHq(building.Id) || building.Role is "wall" or "superweapon") {
            return false;
        }

        return building.Role is "power" or "economy" or "barracks" or "factory" or "air" or "naval" or "repair" or "tech";
    }

    public static bool SidebarDefense(BuildingDef building) {
        return building.Role is "radar" || building.IsSuperweapon || building.Role == "superweapon";
    }

    public static bool SidebarUnit(UnitDef unit, string tab) {
        return tab switch {
            "infantry" => unit.Category is "infantry",
            "vehicles" => unit.Category is "harvester" or "vehicle" or "aircraft" or "naval",
            _ => false
        };
    }

    /// <summary>
    ///     Debug spawn_infantry / spawn_vehicle pick: infantry squad or the basic tank,
    ///     not the first sidebar slot (that is the ore miner on the vehicles tab).
    /// </summary>
    public static UnitDef? DebugSpawnUnit(DefinitionRegistry data, FactionId faction, string tab) {
        return tab switch {
            "infantry" => FirstOf(data, faction, "infantry"),
            "vehicles" => FirstOf(data, faction, "vehicle"),
            _ => null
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
