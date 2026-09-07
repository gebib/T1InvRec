using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Snapshots;

/// <summary>
///     O(units) selection queries. Do not nest <c>foreach selected</c> inside
///     <c>foreach snapshot.Units</c> — that is N² at 8k.
/// </summary>
public static class SelectionScan {
    public struct Flags {
        public bool Combat;
        public bool Harvester;
        public bool Deploy;
        public bool Engineer;
    }

    public static Flags Classify(
        IReadOnlyList<SnapshotUnit> units,
        HashSet<int> selected,
        DefinitionRegistry data) {
        var flags = default(Flags);
        var want = selected.Count;
        if (want <= 0) {
            return flags;
        }

        var found = 0;
        var n = units.Count;
        for (var i = 0; i < n; i++) {
            var unit = units[i];
            if (!selected.Contains(unit.Id.Value)) {
                continue;
            }

            found++;
            if (data.TryGetUnit(unit.DefId, out var def)) {
                if (def.CanHarvest) {
                    flags.Harvester = true;
                } else {
                    flags.Combat = true;
                }

                if (def.CanDeploy) {
                    flags.Deploy = true;
                }

                if (def.IsEngineer) {
                    flags.Engineer = true;
                }
            }

            if (found >= want) {
                break;
            }
        }

        return flags;
    }

    public static int Collect(
        IReadOnlyList<SnapshotUnit> units,
        HashSet<int> selected,
        List<SnapshotUnit> into,
        int max) {
        into.Clear();
        if (selected.Count <= 0 || max <= 0) {
            return 0;
        }

        var n = units.Count;
        for (var i = 0; i < n && into.Count < max; i++) {
            var unit = units[i];
            if (selected.Contains(unit.Id.Value)) {
                into.Add(unit);
            }
        }

        return into.Count;
    }
}
