namespace T1InvRec.Data.Gameplay;

/// <summary>
///     Freehand marquee: close an open stroke with a straight chord and test
///     world points with even-odd fill. Client-only; not a sim tick.
/// </summary>
public static class LassoSelect {
    /// <summary>
    ///     Polyline plus a closing chord back to the first vertex when the stroke is open.
    ///     Call on mouse-up only — the live paint stays an open stroke.
    /// </summary>
    public static List<FormationLine.Point> Closed(IReadOnlyList<FormationLine.Point> poly) {
        var closed = new List<FormationLine.Point>(poly.Count + 1);
        closed.AddRange(poly);
        if (closed.Count < 2) {
            return closed;
        }

        var a = closed[0];
        var b = closed[^1];
        if (Dist2(a, b) > 4) {
            closed.Add(a);
        }

        return closed;
    }

    public static bool CanSelect(IReadOnlyList<FormationLine.Point> poly) {
        return poly.Count >= 3;
    }

    /// <summary>Even-odd point-in-polygon. The last vertex wraps to the first.</summary>
    public static bool Contains(IReadOnlyList<FormationLine.Point> poly, int x, int y) {
        var n = poly.Count;
        if (n < 3) {
            return false;
        }

        var inside = false;
        var j = n - 1;
        for (var i = 0; i < n; i++) {
            var pi = poly[i];
            var pj = poly[j];
            if ((pi.Y > y) != (pj.Y > y) && pj.Y != pi.Y) {
                var cross = pj.X + (pi.X - pj.X) * ((y - pj.Y) / (double)(pi.Y - pj.Y));
                if (x < cross) {
                    inside = !inside;
                }
            }

            j = i;
        }

        return inside;
    }

    public static void Bounds(IReadOnlyList<FormationLine.Point> poly, out int minX, out int minY, out int maxX, out int maxY) {
        minX = int.MaxValue;
        minY = int.MaxValue;
        maxX = int.MinValue;
        maxY = int.MinValue;
        for (var i = 0; i < poly.Count; i++) {
            var p = poly[i];
            if (p.X < minX) {
                minX = p.X;
            }

            if (p.Y < minY) {
                minY = p.Y;
            }

            if (p.X > maxX) {
                maxX = p.X;
            }

            if (p.Y > maxY) {
                maxY = p.Y;
            }
        }

        if (poly.Count == 0) {
            minX = minY = maxX = maxY = 0;
        }
    }

    private static int Dist2(FormationLine.Point a, FormationLine.Point b) {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }
}
