using T1InvRec.Data.Definitions.TechTrees;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Tech;

/*
 * File: src/Sim/Tech/TechTreeSystem.cs
 *
 * Spine unlocks from TechTreeDef nodes (and BuildingDef/UnitDef prerequisites as fallback).
 */

/// <summary>Tier 1/2 unlock validation and production gating.</summary>
public sealed class TechTreeSystem {
    public bool IsUnlocked(DefinitionRegistry data, FactionId faction, IReadOnlyCollection<string> completedBuildingIds, string entityId) {
        if (string.IsNullOrWhiteSpace(entityId)) {
            return false;
        }

        var id = entityId;
        if (data.HasBuilding(id)) {
            id = data.Building(id).Id;
        } else if (data.HasUnit(id)) {
            id = data.Unit(id).Id;
        }

        foreach (var prereq in Prerequisites(data, faction, id)) {
            if (!Owns(data, completedBuildingIds, prereq)) {
                return false;
            }
        }

        return true;
    }

    public HashSet<string> CompletedBuildings(BuildingStore buildings, int playerId) {
        var owned = new HashSet<string>(StringComparer.Ordinal);
        CompletedBuildings(buildings, playerId, owned);
        return owned;
    }

    public void CompletedBuildings(BuildingStore buildings, int playerId, HashSet<string> dest) {
        dest.Clear();
        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId && building.IsComplete) {
                dest.Add(building.DefId);
            }
        }
    }

    public IReadOnlyList<string> Prerequisites(DefinitionRegistry data, FactionId faction, string entityId) {
        var tree = TreeFor(data, faction);
        var node = tree?.Nodes.FirstOrDefault(n => string.Equals(n.EntityId, entityId, StringComparison.Ordinal));
        if (node is not null) {
            return node.Prerequisites;
        }

        if (data.TryGetBuilding(entityId, out var building)) {
            return building.Prerequisites;
        }

        if (data.TryGetUnit(entityId, out var unit)) {
            return unit.Prerequisites.Length > 0
                ? unit.Prerequisites
                : string.IsNullOrWhiteSpace(unit.ProducedFromBuildingId) ? [] : [unit.ProducedFromBuildingId];
        }

        return [];
    }

    public static TechTreeDef? TreeFor(DefinitionRegistry data, FactionId faction) {
        foreach (var tree in data.TechTrees.Values) {
            if (tree.Faction == faction) {
                return tree;
            }
        }

        return null;
    }

    private static bool Owns(DefinitionRegistry data, IReadOnlyCollection<string> completedBuildingIds, string prereq) {
        if (completedBuildingIds.Contains(prereq)) {
            return true;
        }

        if (data.HasBuilding(prereq) && completedBuildingIds.Contains(data.Building(prereq).Id)) {
            return true;
        }

        if (data.HasUnit(prereq)) {
            var from = data.Unit(prereq).ProducedFromBuildingId;
            return !string.IsNullOrWhiteSpace(from) && completedBuildingIds.Contains(from);
        }

        return false;
    }
}
