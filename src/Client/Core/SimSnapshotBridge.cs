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
        hud.HasRadar = AtBool(snapshot.HasRadar, localPlayer);
        var mine = snapshot.Buildings.Where(b => b.PlayerId == localPlayer && b.BuildRemaining <= 0).ToList();
        var owned = new HashSet<string>(mine.Select(b => b.DefId), StringComparer.Ordinal);
        hud.BuildingsUnlocked = mine.Any(b => SkirmishKit.IsHq(b.DefId));
        hud.DefenseUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role is "barracks" or "radar" or "tech");
        hud.InfantryUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role == "barracks");
        hud.VehiclesUnlocked = owned.Any(id => data.TryGetBuilding(id, out var def) && def.Role is "factory" or "economy" or "air" or "naval");
        var swMine = snapshot.Buildings.Where(b =>
            b.PlayerId == localPlayer && b.BuildRemaining <= 0
            && data.TryGetBuilding(b.DefId, out var def) && def.IsSuperweapon).ToList();
        hud.SuperweaponsUnlocked = swMine.Count > 0;
        hud.SuperweaponReady = swMine.Any(b => b.Cooldown <= 0);
        if (!hud.SuperweaponsUnlocked && hud.Tab == Ra2Tab.Superweapons) {
            hud.Tab = Ra2Tab.Buildings;
        }
        var queue = snapshot.Production.Where(j => j.PlayerId == localPlayer).ToList();
        var readyStructure = queue.FirstOrDefault(j => j.Ready && j.IsBuilding).DefId;
        var front = queue.Count > 0 ? queue[0] : default;
        var buildings = TabSlots(data, faction, owned, snapshot, localPlayer, queue, front, readyStructure, defense: false, hud.LowPower);
        var defense = TabSlots(data, faction, owned, snapshot, localPlayer, queue, front, readyStructure, defense: true, hud.LowPower);
        var infantry = UnitSlots(data, faction, owned, snapshot, localPlayer, queue, front, "infantry", hud.LowPower);
        var vehicles = UnitSlots(data, faction, owned, snapshot, localPlayer, queue, front, "vehicles", hud.LowPower);
        var superweapons = SuperweaponSlots(data, swMine, hud.LowPower);
        hud.TabReady[0] = buildings.Any(s => s.Ready);
        hud.TabReady[1] = defense.Any(s => s.Ready);
        hud.TabReady[2] = infantry.Any(s => s.Ready);
        hud.TabReady[3] = vehicles.Any(s => s.Ready);
        hud.TabReady[4] = superweapons.Any(s => s.Ready) || hud.SuperweaponReady;
        hud.Slots = hud.Tab switch {
            Ra2Tab.Defense => defense,
            Ra2Tab.Infantry => infantry,
            Ra2Tab.Vehicles => vehicles,
            Ra2Tab.Superweapons => superweapons,
            _ => buildings
        };
        hud.SlotCapacity = Math.Max(
            Math.Max(Math.Max(buildings.Count, defense.Count), Math.Max(infantry.Count, vehicles.Count)),
            superweapons.Count);
    }

    private static List<HudSlot> SuperweaponSlots(DefinitionRegistry data, List<SnapshotBuilding> mine, bool lowPower) {
        var slots = new List<HudSlot>();
        foreach (var building in mine) {
            var def = data.Building(building.DefId);
            var max = Math.Max(1, data.Weapon(def.WeaponId)?.CooldownTicks ?? 1);
            var ready = building.Cooldown <= 0;
            slots.Add(new HudSlot {
                Id = "sw:" + building.Id.Value,
                Label = UiLocalizationBridge.Get(def.DisplayNameKey),
                IconKey = SkirmishKit.HudIcon(building.DefId),
                Progress = ready ? 1f : Math.Clamp(1f - building.Cooldown / (float)max, 0f, 1f),
                Ready = ready,
                CameoClock = true,
                ReadyDot = true,
                InProgress = !ready,
                Pause = HudPauseCopy.Resolve(standby: false, stalled: !ready, lowPower, noFund: false)
            });
        }

        return slots;
    }

    private List<HudSlot> TabSlots(
        DefinitionRegistry data,
        FactionId faction,
        HashSet<string> owned,
        SimSnapshot snapshot,
        int localPlayer,
        List<SnapshotQueueJob> queue,
        SnapshotQueueJob front,
        string? readyStructure,
        bool defense,
        bool lowPower) {
        var slots = new List<HudSlot>();
        var holdStructures = !string.IsNullOrEmpty(readyStructure);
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

            var ofDef = queue.Where(j => string.Equals(j.DefId, building.Id, StringComparison.Ordinal)).ToList();
            var active = string.Equals(front.DefId, building.Id, StringComparison.Ordinal) && !front.Ready && !front.Standby;
            var ready = string.Equals(readyStructure, building.Id, StringComparison.Ordinal);
            var constructing = snapshot.Buildings.Any(b =>
                b.PlayerId == localPlayer && b.DefId == building.Id && b.BuildRemaining > 0);
            var standby = ofDef.Any(j => j.Standby);
            var live = snapshot.Buildings.Count(b => b.PlayerId == localPlayer && b.DefId == building.Id);
            var uniqueHeld = building.IsSuperweapon && (live > 0 || ofDef.Count > 0);
            slots.Add(new HudSlot {
                Id = "produce:" + building.Id,
                Label = UiLocalizationBridge.Get(building.DisplayNameKey),
                IconKey = SkirmishKit.HudIcon(building.Id),
                Cost = building.CostCredits,
                InProgress = active,
                Progress = active ? 1f - front.Remaining / (float)Math.Max(1, front.Total) : 0,
                Ready = ready,
                Standby = standby,
                Pause = HudPauseCopy.Resolve(
                    standby,
                    stalled: active || constructing,
                    lowPower && building.Role != "power",
                    noFund: false),
                Dimmed = (holdStructures && !ready) || (uniqueHeld && !ready),
                QueueCount = ofDef.Count,
                OwnedCount = live
            });
        }

        return slots;
    }

    private List<HudSlot> UnitSlots(
        DefinitionRegistry data,
        FactionId faction,
        HashSet<string> owned,
        SimSnapshot snapshot,
        int localPlayer,
        List<SnapshotQueueJob> queue,
        SnapshotQueueJob front,
        string tab,
        bool lowPower) {
        var slots = new List<HudSlot>();
        foreach (var unit in data.UnitsFor(faction).Where(u => SkirmishKit.SidebarUnit(u, tab))) {
            if (!_tech.IsUnlocked(data, faction, owned, unit.Id)) {
                continue;
            }

            var ofDef = queue.Where(j => string.Equals(j.DefId, unit.Id, StringComparison.Ordinal)).ToList();
            var active = string.Equals(front.DefId, unit.Id, StringComparison.Ordinal) && !front.Ready && !front.Standby;
            var standby = ofDef.Any(j => j.Standby);
            slots.Add(new HudSlot {
                Id = "produce:" + unit.Id,
                Label = UiLocalizationBridge.Get(unit.DisplayNameKey),
                IconKey = SkirmishKit.HudIcon(unit.Id),
                Cost = unit.CostCredits,
                InProgress = active,
                Progress = active ? 1f - front.Remaining / (float)Math.Max(1, front.Total) : 0,
                Standby = standby,
                Ready = ofDef.Any(j => j.Ready),
                Pause = HudPauseCopy.Resolve(standby, stalled: active, lowPower, noFund: false),
                QueueCount = ofDef.Count,
                OwnedCount = snapshot.Units.Count(u => u.PlayerId == localPlayer && u.DefId == unit.Id)
            });
        }

        return slots;
    }

    private static int At(IReadOnlyList<int> values, int index) {
        return values.Count > index ? values[index] : 0;
    }

    private static bool AtBool(IReadOnlyList<bool> values, int index) {
        return values.Count > index && values[index];
    }
}
