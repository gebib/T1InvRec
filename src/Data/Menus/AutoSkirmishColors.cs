using T1InvRec.Data.Debug;

namespace T1InvRec.Data.Menus;

/// <summary>
///     Auto/quicky skirmish walks the eight slot colors so each launch shows a new team paint.
/// </summary>
public static class AutoSkirmishColors {
    public static void ApplyForLaunch(MatchSetup setup, DebugRuntimeState runtime) {
        var start = Wrap(runtime.AutoSkirmishCycleColorIndex);
        var i = 0;
        foreach (var slot in MatchSlotRules.OccupiedSlots(setup)) {
            slot.ColorIndex = (start + i) % SlotPalette.Count;
            i++;
        }

        if (runtime.AutoSkirmishCycleColors) {
            runtime.AutoSkirmishCycleColorIndex = (start + 1) % SlotPalette.Count;
        }
    }

    public static string Status(DebugRuntimeState runtime) {
        var index = Wrap(runtime.AutoSkirmishCycleColorIndex);
        return runtime.AutoSkirmishCycleColors
            ? "color next " + index + " " + SlotPalette.Label(index)
            : "color " + index + " " + SlotPalette.Label(index);
    }

    public static int Wrap(int index) {
        if (SlotPalette.Count <= 0) {
            return 0;
        }

        var n = index % SlotPalette.Count;
        return n < 0 ? n + SlotPalette.Count : n;
    }
}
