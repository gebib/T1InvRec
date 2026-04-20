using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Snapshots;
using T1InvRec.UI.HUD;
using T1InvRec.UI.Localization;

namespace T1InvRec.Client.Core;

/*
 * File: src/Client/Core/SimSnapshotBridge.cs
 *
 * Snapshot → HUD slots. Presentation only; no sim mutation.
 */

/// <summary>Builds HUD view data from SimSnapshot.</summary>
public sealed class SimSnapshotBridge {
    public void ApplyHud(
        HudOverlay hud,
        SimSnapshot snapshot,
        DefinitionRegistry data,
        int localPlayer,
        FactionId faction,
        ref string? lastReady,
        Action<string>? beginPlace) {
        hud.Credits = snapshot.Credits.Count > localPlayer ? snapshot.Credits[localPlayer] : 0;
        hud.Winner = snapshot.WinnerPlayerId;
        hud.LocalPlayer = localPlayer;
        var mine = snapshot.Buildings.Where(b => b.PlayerId == localPlayer && b.BuildRemaining <= 0).ToList();
        hud.BuildingsUnlocked = mine.Any(b => SkirmishKit.IsHq(b.DefId));
        hud.DefenseUnlocked = mine.Any(b => data.TryGetBuilding(b.DefId, out var def) && def.Role is "barracks" or "radar");
        hud.InfantryUnlocked = mine.Any(b => data.TryGetBuilding(b.DefId, out var def) && def.Role == "barracks");
        hud.VehiclesUnlocked = mine.Any(b => data.TryGetBuilding(b.DefId, out var def) && def.Role is "factory" or "economy");
        var ready = snapshot.ReadyToPlace.Count > localPlayer ? snapshot.ReadyToPlace[localPlayer] : null;
        if (ready is not null && ready != lastReady) {
            beginPlace?.Invoke(ready);
        }

        lastReady = ready;
        var slots = new List<HudSlot>();
        if (hud.Tab is Ra2Tab.Buildings or Ra2Tab.Defense) {
            var defense = hud.Tab == Ra2Tab.Defense;
            foreach (var building in data.BuildingsFor(faction)) {
                if (defense ? !SkirmishKit.SidebarDefense(building) : !SkirmishKit.SidebarBuilding(building)) {
                    continue;
                }

                if (!defense && building.Role == "radar") {
                    continue;
                }

                var producing = mine.FirstOrDefault(b => b.Producing == building.Id);
                var ticks = Math.Max(1, building.BuildTicks);
                slots.Add(new HudSlot {
                    Id = "produce:" + building.Id,
                    Label = UiLocalizationBridge.Get(building.DisplayNameKey).ToUpperInvariant(),
                    IconKey = SkirmishKit.HudIcon(building.Id),
                    Cost = building.CostCredits,
                    InProgress = producing.Producing is not null,
                    Progress = producing.Producing is null ? 0 : 1f - producing.ProductionRemaining / (float)ticks,
                    Ready = string.Equals(ready, building.Id, StringComparison.Ordinal)
                });
            }
        } else {
            var tab = hud.Tab == Ra2Tab.Vehicles ? "vehicles" : "infantry";
            foreach (var unit in data.UnitsFor(faction).Where(u => SkirmishKit.SidebarUnit(u, tab))) {
                var producing = mine.FirstOrDefault(b => b.Producing == unit.Id);
                var ticks = Math.Max(1, unit.BuildTicks);
                slots.Add(new HudSlot {
                    Id = "produce:" + unit.Id,
                    Label = UiLocalizationBridge.Get(unit.DisplayNameKey).ToUpperInvariant(),
                    IconKey = SkirmishKit.HudIcon(unit.Id),
                    Cost = unit.CostCredits,
                    InProgress = producing.Producing is not null,
                    Progress = producing.Producing is null ? 0 : 1f - producing.ProductionRemaining / (float)ticks
                });
            }
        }

        hud.Slots = slots;
    }
}
