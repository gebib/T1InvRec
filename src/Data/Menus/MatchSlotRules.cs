using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Menus;

public sealed class MatchSlotReport {
    public bool CanStart { get; init; }
    public string HintKey { get; init; } = "";
    public int Occupied { get; init; }
    public int Teams { get; init; }
}

/// <summary>
///     Shared skirmish / custom-lobby slot constraints: unique team, unique color, unique spawn.
/// </summary>
public static class MatchSlotRules {
    public static bool Occupied(MatchPlayerSlot slot) {
        return slot.Kind is MatchSlotKind.Human or MatchSlotKind.Ai;
    }

    public static IEnumerable<MatchPlayerSlot> OccupiedSlots(MatchSetup setup) {
        return VisibleSlots(setup).Where(Occupied);
    }

    public static IEnumerable<MatchPlayerSlot> VisibleSlots(MatchSetup setup) {
        return setup.Slots.Take(VisibleCount(setup));
    }

    public static int OccupiedCount(MatchSetup setup) {
        return OccupiedSlots(setup).Count();
    }

    public static void ClearOpen(MatchPlayerSlot slot) {
        slot.Kind = MatchSlotKind.Open;
        slot.Faction = FactionId.None;
        slot.Team = 0;
        slot.Position = -1;
        slot.ColorIndex = -1;
        slot.Name = "";
    }

    public static bool Complete(MatchPlayerSlot slot, int playerSlots) {
        return Occupied(slot)
               && slot.Team >= 1 && slot.Team <= SlotPalette.TeamCount
               && slot.Position >= 0 && slot.Position < playerSlots
               && slot.ColorIndex >= 0 && slot.ColorIndex < SlotPalette.Count
               && Array.IndexOf(CampaignLocks.PlayableEmblems, slot.Faction) >= 0;
    }

    public static bool TeamTaken(MatchSetup setup, int slotIndex, int team) {
        var slots = setup.Slots;
        for (var i = 0; i < VisibleCount(setup); i++) {
            if (i == slotIndex || !Occupied(slots[i]) || slots[i].Team < 1) {
                continue;
            }

            if (slots[i].Team == team) {
                return true;
            }
        }

        return false;
    }

    public static bool ColorTaken(MatchSetup setup, int slotIndex, int colorIndex) {
        var slots = setup.Slots;
        for (var i = 0; i < VisibleCount(setup); i++) {
            if (i == slotIndex || !Occupied(slots[i]) || slots[i].ColorIndex < 0) {
                continue;
            }

            if (slots[i].ColorIndex == colorIndex) {
                return true;
            }
        }

        return false;
    }

    public static bool PositionTaken(MatchSetup setup, int slotIndex, int position) {
        var slots = setup.Slots;
        for (var i = 0; i < VisibleCount(setup); i++) {
            if (i == slotIndex || !Occupied(slots[i]) || slots[i].Position < 0) {
                continue;
            }

            if (slots[i].Position == position) {
                return true;
            }
        }

        return false;
    }

    public static bool TeamFree(MatchSetup setup, int slotIndex, int team) {
        return team >= 1 && team <= SlotPalette.TeamCount && !TeamTaken(setup, slotIndex, team);
    }

    public static bool ColorFree(MatchSetup setup, int slotIndex, int colorIndex) {
        return colorIndex >= 0 && colorIndex < SlotPalette.Count && !ColorTaken(setup, slotIndex, colorIndex);
    }

    public static bool PositionFree(MatchSetup setup, int slotIndex, int position) {
        return position >= 0 && position < VisibleCount(setup) && !PositionTaken(setup, slotIndex, position);
    }

    public static bool PositionsExhausted(MatchSetup setup) {
        return OccupiedCount(setup) >= VisibleCount(setup);
    }

    public static bool CanOccupy(MatchSetup setup, int slotIndex) {
        if (slotIndex < 0 || slotIndex >= VisibleCount(setup)) {
            return false;
        }

        if (Occupied(setup.Slots[slotIndex])) {
            return true;
        }

        return OccupiedCount(setup) < VisibleCount(setup);
    }

    public static int FirstFreeTeam(MatchSetup setup, int slotIndex) {
        for (var team = 1; team <= SlotPalette.TeamCount; team++) {
            if (TeamFree(setup, slotIndex, team)) {
                return team;
            }
        }

        return Math.Clamp(slotIndex + 1, 1, SlotPalette.TeamCount);
    }

    public static int FirstFreeColor(MatchSetup setup, int slotIndex) {
        for (var i = 0; i < SlotPalette.Count; i++) {
            if (ColorFree(setup, slotIndex, i)) {
                return i;
            }
        }

        return Math.Clamp(slotIndex, 0, SlotPalette.Count - 1);
    }

    public static int FirstFreePosition(MatchSetup setup, int slotIndex) {
        var n = VisibleCount(setup);
        for (var i = 0; i < n; i++) {
            if (PositionFree(setup, slotIndex, i)) {
                return i;
            }
        }

        return Math.Clamp(slotIndex, 0, n - 1);
    }

    public static MatchPlayerSlot? OccupantAt(MatchSetup setup, int position) {
        foreach (var slot in OccupiedSlots(setup)) {
            if (slot.Position == position) {
                return slot;
            }
        }

        return null;
    }

    public static void FillNewOccupant(MatchSetup setup, int slotIndex) {
        if (slotIndex < 0 || slotIndex >= VisibleCount(setup)) {
            return;
        }

        var slot = setup.Slots[slotIndex];
        if (!Occupied(slot)) {
            return;
        }

        if (slot.Team < 1 || slot.Team > SlotPalette.TeamCount || TeamTaken(setup, slotIndex, slot.Team)) {
            slot.Team = FirstFreeTeam(setup, slotIndex);
        }

        if (slot.Position < 0 || !PositionFree(setup, slotIndex, slot.Position)) {
            slot.Position = FirstFreePosition(setup, slotIndex);
        }

        if (slot.ColorIndex < 0 || !ColorFree(setup, slotIndex, slot.ColorIndex)) {
            slot.ColorIndex = FirstFreeColor(setup, slotIndex);
        }

        if (Array.IndexOf(CampaignLocks.PlayableEmblems, slot.Faction) < 0) {
            slot.Faction = slotIndex == 0
                ? FactionId.NAAF
                : MatchSetup.OpponentOf(setup.Slots[0].Faction);
        }

        slot.Name = slot.Kind == MatchSlotKind.Human ? "Player" : "CPU";
    }

    public static void Repair(MatchSetup setup) {
        setup.ResizeSlots(setup.PlayerSlots);
        var n = VisibleCount(setup);
        if (setup.Slots.Count == 0) {
            return;
        }

        setup.Slots[0].Kind = MatchSlotKind.Human;
        EnsureHostDefaults(setup.Slots[0], n);
        var usedPos = new HashSet<int>();
        var usedColor = new HashSet<int>();
        var usedTeam = new HashSet<int>();
        if (setup.Slots[0].Position >= 0) {
            usedPos.Add(setup.Slots[0].Position);
        }

        if (setup.Slots[0].ColorIndex >= 0) {
            usedColor.Add(setup.Slots[0].ColorIndex);
        }

        if (setup.Slots[0].Team >= 1) {
            usedTeam.Add(setup.Slots[0].Team - 1);
        }

        for (var i = 1; i < n; i++) {
            var slot = setup.Slots[i];
            if (!Occupied(slot)) {
                ClearOpen(slot);
                continue;
            }

            if (slot.Team >= 1) {
                var teamIndex = slot.Team - 1;
                if (teamIndex >= SlotPalette.TeamCount || usedTeam.Contains(teamIndex)) {
                    slot.Team = FirstUnused(SlotPalette.TeamCount, usedTeam) + 1;
                }

                usedTeam.Add(slot.Team - 1);
            }

            if (slot.Position >= 0) {
                if (slot.Position >= n || usedPos.Contains(slot.Position)) {
                    slot.Position = FirstUnused(n, usedPos);
                }

                usedPos.Add(slot.Position);
            }

            if (slot.ColorIndex >= 0) {
                if (slot.ColorIndex >= SlotPalette.Count || usedColor.Contains(slot.ColorIndex)) {
                    slot.ColorIndex = FirstUnused(SlotPalette.Count, usedColor);
                }

                usedColor.Add(slot.ColorIndex);
            }
        }
    }

    public static MatchSlotReport Evaluate(MatchSetup setup) {
        var occupied = OccupiedSlots(setup).ToList();
        var n = VisibleCount(setup);
        var teams = occupied.Where(s => s.Team >= 1).Select(s => s.Team).Distinct().Count();
        if (occupied.Count < 2) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.min_players", Occupied = occupied.Count, Teams = teams };
        }

        if (occupied.Any(s => !Complete(s, n))) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.incomplete", Occupied = occupied.Count, Teams = teams };
        }

        if (teams < 2 || teams != occupied.Count) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.unique_team", Occupied = occupied.Count, Teams = teams };
        }

        var colors = occupied.Select(s => s.ColorIndex).ToHashSet();
        if (colors.Count != occupied.Count) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.unique_color", Occupied = occupied.Count, Teams = teams };
        }

        var positions = occupied.Select(s => s.Position).ToHashSet();
        if (positions.Count != occupied.Count || occupied.Any(s => s.Position < 0 || s.Position >= n)) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.unique_pos", Occupied = occupied.Count, Teams = teams };
        }

        return new MatchSlotReport { CanStart = true, Occupied = occupied.Count, Teams = teams };
    }

    public static bool CanStartLobby(IReadOnlyList<(int Team, bool Empty)> slots, int playerSlots) {
        var filled = slots.Where(s => !s.Empty).ToList();
        if (filled.Count < 2) {
            return false;
        }

        if (filled.Select(s => s.Team).Distinct().Count() < 2) {
            return false;
        }

        return filled.Count <= Math.Max(2, playerSlots);
    }

    private static int VisibleCount(MatchSetup setup) {
        var n = Math.Clamp(setup.PlayerSlots, 2, MatchSetup.MaxSlots);
        return Math.Min(n, setup.Slots.Count);
    }

    private static void EnsureHostDefaults(MatchPlayerSlot host, int playerSlots) {
        if (host.Team < 1 || host.Team > SlotPalette.TeamCount) {
            host.Team = 1;
        }

        if (Array.IndexOf(CampaignLocks.PlayableEmblems, host.Faction) < 0) {
            host.Faction = FactionId.NAAF;
        }

        if (host.ColorIndex < 0 || host.ColorIndex >= SlotPalette.Count) {
            host.ColorIndex = SlotPalette.DefaultIndex(host.Faction);
        }

        if (host.Position < 0 || host.Position >= playerSlots) {
            host.Position = 0;
        }
    }

    private static int FirstUnused(int count, HashSet<int> used) {
        for (var i = 0; i < count; i++) {
            if (!used.Contains(i)) {
                return i;
            }
        }

        return Math.Clamp(used.Count, 0, Math.Max(0, count - 1));
    }
}
