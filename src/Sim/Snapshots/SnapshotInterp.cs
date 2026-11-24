using T1InvRec.Data.World;

namespace T1InvRec.Sim.Snapshots;

/// <summary>
///     Presentation blend between two sim snapshots. Sim stays 10 Hz; draw lerps unit
///     XY so motion is smooth. Does not touch authoritative state.
/// </summary>
public sealed class SnapshotInterp {
    /// <summary>Jumps farther than this (two tiles) snap — spawn, teleport, hitch catch-up.</summary>
    public static readonly int SnapDistanceSq = 2 * WorldMetrics.UnitsPerTile * (2 * WorldMetrics.UnitsPerTile);

    private readonly List<SnapshotUnit> _units = new(256);
    private readonly Dictionary<int, (int X, int Y)> _prev = [];
    private SimSnapshot? _prevSnap;

    public SimSnapshot Blend(SimSnapshot previous, SimSnapshot current, float alpha) {
        if (ReferenceEquals(previous, current) || alpha <= 0f || previous.Units.Count == 0) {
            return alpha <= 0f ? previous : current;
        }

        if (alpha >= 1f) {
            return current;
        }

        if (!ReferenceEquals(previous, _prevSnap)) {
            _prev.Clear();
            foreach (var unit in previous.Units) {
                _prev[unit.Id.Value] = (unit.X, unit.Y);
            }

            _prevSnap = previous;
        }

        _units.Clear();
        if (_units.Capacity < current.Units.Count) {
            _units.Capacity = current.Units.Count;
        }

        foreach (var unit in current.Units) {
            if (_prev.TryGetValue(unit.Id.Value, out var from)) {
                var dx = unit.X - from.X;
                var dy = unit.Y - from.Y;
                if ((long)dx * dx + (long)dy * dy < SnapDistanceSq) {
                    _units.Add(unit.WithXY(Lerp(from.X, unit.X, alpha), Lerp(from.Y, unit.Y, alpha)));
                    continue;
                }
            }

            _units.Add(unit);
        }

        return current.WithUnits(_units);
    }

    public static int Lerp(int from, int to, float t) {
        return from + (int)MathF.Round((to - from) * t);
    }
}
