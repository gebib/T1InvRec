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
///     Shared skirmish / custom-lobby slot constraints.
///     Occupied rows may leave team / pos / faction / color as unassigned ("?");
///     chosen colors and positions stay unique. Teams may be shared. Start needs
///     two occupied seats that can form at least two team groups (A–H).
/// </summary>
public static class MatchSlotRules {
    public const string UnassignedLabel = "?";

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

    public static void ClearAssignments(MatchPlayerSlot slot) {
        slot.Team = 0;
        slot.Position = -1;
        slot.ColorIndex = -1;
        slot.Faction = FactionId.None;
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

    /// <summary>Any occupied seat may pick any team letter A–H, including one already in use.</summary>
    public static bool TeamFree(MatchSetup setup, int slotIndex, int team) {
        _ = setup;
        _ = slotIndex;
        return team >= 1 && team <= SlotPalette.TeamCount;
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
            if (!TeamTaken(setup, slotIndex, team)) {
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

        slot.Team = 0;
        slot.Position = -1;
        slot.ColorIndex = -1;
        slot.Faction = FactionId.None;
        slot.Name = slot.Kind == MatchSlotKind.Human ? "Player" : "CPU";
    }

    public static void Repair(MatchSetup setup) {
        setup.ResizeSlots(setup.PlayerSlots);
        var n = VisibleCount(setup);
        if (setup.Slots.Count == 0) {
            return;
        }

        setup.Slots[0].Kind = MatchSlotKind.Human;
        var usedPos = new HashSet<int>();
        var usedColor = new HashSet<int>();
        for (var i = 0; i < n; i++) {
            var slot = setup.Slots[i];
            if (!Occupied(slot)) {
                ClearOpen(slot);
                continue;
            }

            if (slot.Team < 0 || slot.Team > SlotPalette.TeamCount) {
                slot.Team = 0;
            }

            if (slot.Position >= 0) {
                if (slot.Position >= n || usedPos.Contains(slot.Position)) {
                    slot.Position = FirstUnusedOrNone(n, usedPos);
                }

                if (slot.Position >= 0) {
                    usedPos.Add(slot.Position);
                }
            }

            if (slot.ColorIndex >= 0) {
                if (slot.ColorIndex >= SlotPalette.Count || usedColor.Contains(slot.ColorIndex)) {
                    slot.ColorIndex = FirstUnusedOrNone(SlotPalette.Count, usedColor);
                }

                if (slot.ColorIndex >= 0) {
                    usedColor.Add(slot.ColorIndex);
                }
            }
        }
    }

    public static MatchSlotReport Evaluate(MatchSetup setup) {
        var occupied = OccupiedSlots(setup).ToList();
        var n = VisibleCount(setup);
        var teams = DistinctAssignedTeams(occupied.Select(s => s.Team));
        if (occupied.Count < 2) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.min_players", Occupied = occupied.Count, Teams = teams };
        }

        var colors = occupied.Where(s => s.ColorIndex >= 0).Select(s => s.ColorIndex).ToList();
        if (colors.Count != colors.Distinct().Count()) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.unique_color", Occupied = occupied.Count, Teams = teams };
        }

        var positions = occupied.Where(s => s.Position >= 0).Select(s => s.Position).ToList();
        if (positions.Count != positions.Distinct().Count() || occupied.Any(s => s.Position >= n)) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.unique_pos", Occupied = occupied.Count, Teams = teams };
        }

        if (!CanFormTwoTeams(occupied.Select(s => s.Team))) {
            return new MatchSlotReport { CanStart = false, HintKey = "ui.skirmish.rule.min_teams", Occupied = occupied.Count, Teams = teams };
        }

        return new MatchSlotReport { CanStart = true, Occupied = occupied.Count, Teams = Math.Max(teams, 2) };
    }

    public static bool CanStartLobby(IReadOnlyList<(int Team, bool Empty)> slots, int playerSlots) {
        var filled = slots.Where(s => !s.Empty).Select(s => s.Team).ToList();
        if (filled.Count < 2 || filled.Count > Math.Max(2, playerSlots)) {
            return false;
        }

        return CanFormTwoTeams(filled);
    }

    /// <summary>
    ///     Unassigned team / pos / faction / color are filled for launch. Chosen values stay.
    ///     Teams become at least two groups; colors and positions stay unique.
    /// </summary>
    public static void FinalizeForLaunch(MatchSetup setup) {
        Repair(setup);
        var occupied = OccupiedSlots(setup).ToList();
        if (occupied.Count == 0) {
            return;
        }

        FillFactions(occupied);
        for (var i = 0; i < occupied.Count; i++) {
            var slot = occupied[i];
            var index = setup.Slots.IndexOf(slot);
            if (slot.ColorIndex < 0) {
                slot.ColorIndex = FirstFreeColor(setup, index);
            }

            if (slot.Position < 0) {
                slot.Position = FirstFreePosition(setup, index);
            }
        }

        FillTeams(occupied);
    }

    public static bool CanFormTwoTeams(IEnumerable<int> teams) {
        var list = teams.ToList();
        if (list.Count < 2) {
            return false;
        }

        var assigned = DistinctAssignedTeams(list);
        var unset = list.Count(t => t < 1);
        if (assigned >= 2) {
            return true;
        }

        if (assigned == 1) {
            return unset >= 1;
        }

        return true;
    }

    private static int DistinctAssignedTeams(IEnumerable<int> teams) {
        return teams.Where(t => t >= 1).Distinct().Count();
    }

    private static void FillFactions(List<MatchPlayerSlot> occupied) {
        var seed = occupied.FirstOrDefault(s => Array.IndexOf(CampaignLocks.PlayableEmblems, s.Faction) >= 0)?.Faction
                   ?? FactionId.NAAF;
        var next = 0;
        foreach (var slot in occupied) {
            if (Array.IndexOf(CampaignLocks.PlayableEmblems, slot.Faction) >= 0) {
                continue;
            }

            slot.Faction = next == 0
                ? seed
                : CampaignLocks.PlayableEmblems[next % CampaignLocks.PlayableEmblems.Length];
            next++;
        }
    }

    private static void FillTeams(List<MatchPlayerSlot> occupied) {
        var assigned = occupied.Where(s => s.Team >= 1).Select(s => s.Team).Distinct().ToList();
        var unset = occupied.Where(s => s.Team < 1).ToList();
        if (unset.Count == 0) {
            return;
        }

        if (assigned.Count == 0) {
            var (a, _) = AutoSkirmishLayout.Split(occupied.Count);
            for (var i = 0; i < occupied.Count; i++) {
                occupied[i].Team = i < a ? 1 : 2;
            }

            return;
        }

        if (assigned.Count == 1) {
            var other = assigned[0] == 1 ? 2 : 1;
            foreach (var slot in unset) {
                slot.Team = other;
            }

            return;
        }

        var counts = assigned.ToDictionary(t => t, t => occupied.Count(s => s.Team == t));
        foreach (var slot in unset) {
            var team = counts.OrderBy(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
            slot.Team = team;
            counts[team]++;
        }
    }

    private static int VisibleCount(MatchSetup setup) {
        var n = Math.Clamp(setup.PlayerSlots, 2, MatchSetup.MaxSlots);
        return Math.Min(n, setup.Slots.Count);
    }

    private static int FirstUnusedOrNone(int count, HashSet<int> used) {
        for (var i = 0; i < count; i++) {
            if (!used.Contains(i)) {
                return i;
            }
        }

        return -1;
    }
}
