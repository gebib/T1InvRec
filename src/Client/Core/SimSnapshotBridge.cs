using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Snapshots;
using T1InvRec.Sim.Tech;
using T1InvRec.UI.HUD;
using T1InvRec.UI.Localization;

namespace T1InvRec.Client.Core;

/// <summary>Builds HUD view data from SimSnapshot.</summary>
public sealed class SimSnapshotBridge {
    private readonly TechTreeSystem _tech = new();

    public void ApplyHud(
        HudOverlay hud,
        SimSnapshot snapshot,
        DefinitionRegistry data,
        int localPlayer,
        FactionId faction) {
        hud.Credits = At(snapshot.Credits, localPlayer);
        hud.Ore = At(snapshot.OreStock, localPlayer);
        hud.Oil = At(snapshot.Oil, localPlayer);
        hud.Water = At(snapshot.Water, localPlayer);
        hud.Geo = At(snapshot.Geo, localPlayer);
        hud.Specimens = At(snapshot.Specimens, localPlayer);
        hud.PowerProvided = At(snapshot.PowerProvided, localPlayer);
        hud.PowerRequired = At(snapshot.PowerRequired, localPlayer);
        hud.LowPower = hud.PowerRequired > hud.PowerProvided;
        hud.Winner = snapshot.WinnerPlayerId;
        hud.LocalPlayer = localPlayer;
        hud.Faction = faction;
        var mine = snapshot.Buildings.Where(b => b.PlayerId == localPlayer && b.BuildRemaining <= 0).ToList();
        var owned = new HashSet<string>(mine.Select(b => b.DefId), StringComparer.Ordinal);
        hud.BuildingsUnlocked = mine.Any(b => SkirmishKit.IsHq(b.DefId));
        hud.DefenseUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role is "barracks" or "radar" or "tech");
        hud.InfantryUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role == "barracks");
        hud.VehiclesUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role is "factory" or "economy" or "air" or "naval");
        var ready = snapshot.ReadyToPlace.Count > localPlayer ? snapshot.ReadyToPlace[localPlayer] : null;
        var buildings = TabSlots(data, faction, owned, mine, ready, defense: false);
        var defense = TabSlots(data, faction, owned, mine, ready, defense: true);
        var infantry = UnitSlots(data, faction, owned, mine, "infantry");
        var vehicles = UnitSlots(data, faction, owned, mine, "vehicles");
        hud.Slots = hud.Tab switch {
            Ra2Tab.Defense => defense,
            Ra2Tab.Infantry => infantry,
            Ra2Tab.Vehicles => vehicles,
            _ => buildings
        };
        hud.SlotCapacity = Math.Max(Math.Max(buildings.Count, defense.Count), Math.Max(infantry.Count, vehicles.Count));
    }

    private List<HudSlot> TabSlots(
        DefinitionRegistry data,
        FactionId faction,
        HashSet<string> owned,
        List<SnapshotBuilding> mine,
        string? ready,
        bool defense) {
        var slots = new List<HudSlot>();
        foreach (var building in data.BuildingsFor(faction)) {
            if (defense ? !SkirmishKit.SidebarDefense(building) : !SkirmishKit.SidebarBuilding(building)) {
                continue;
            }

            if (!defense && building.Role == "radar") {
                continue;
            }

            if (!_tech.IsUnlocked(data, faction, owned, building.Id)) {
                continue;
            }

            var producing = mine.FirstOrDefault(b => b.Producing == building.Id);
            var ticks = Math.Max(1, building.BuildTicks);
            slots.Add(new HudSlot {
                Id = "produce:" + building.Id,
                Label = UiLocalizationBridge.Get(building.DisplayNameKey),
                IconKey = SkirmishKit.HudIcon(building.Id),
                Cost = building.CostCredits,
                InProgress = producing.Producing is not null,
                Progress = producing.Producing is null ? 0 : 1f - producing.ProductionRemaining / (float)ticks,
                Ready = string.Equals(ready, building.Id, StringComparison.Ordinal)
            });
        }

        return slots;
    }

    private List<HudSlot> UnitSlots(
        DefinitionRegistry data,
        FactionId faction,
        HashSet<string> owned,
        List<SnapshotBuilding> mine,
        string tab) {
        var slots = new List<HudSlot>();
        foreach (var unit in data.UnitsFor(faction).Where(u => SkirmishKit.SidebarUnit(u, tab))) {
            if (!_tech.IsUnlocked(data, faction, owned, unit.Id)) {
                continue;
            }

            var producing = mine.FirstOrDefault(b => b.Producing == unit.Id);
            var ticks = Math.Max(1, unit.BuildTicks);
            slots.Add(new HudSlot {
                Id = "produce:" + unit.Id,
                Label = UiLocalizationBridge.Get(unit.DisplayNameKey),
                IconKey = SkirmishKit.HudIcon(unit.Id),
                Cost = unit.CostCredits,
                InProgress = producing.Producing is not null,
                Progress = producing.Producing is null ? 0 : 1f - producing.ProductionRemaining / (float)ticks
            });
        }

        return slots;
    }

    private static int At(IReadOnlyList<int> values, int index) {
        return values.Count > index ? values[index] : 0;
    }
}
