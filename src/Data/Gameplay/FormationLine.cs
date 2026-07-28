using T1InvRec.Data.Definitions;
using T1InvRec.Data.World;

namespace T1InvRec.Data.Gameplay;

/*
 * File: src/Data/Gameplay/FormationLine.cs
 *
 * Cheap group-move layout: sample a freehand polyline, spread units along it,
 * extra ranks stacked behind. Heavy firepower takes the front-center. 2+ selected
 * + LMB-drag paints the freehand stroke. Not a sim tick — the client emits ordinary
 * move goals from the slots.
 */

/// <summary>Geometric slots for a drawn defense line.</summary>
public static class FormationLine {
    public const int MaxPoly = 256;
    public const int MaxRaw = 65536;
    public const int SampleStep = 32;
    public const int BeadStep = 96;
    /// <summary>World-X lattice pitch. Paired with <see cref="StampPitchY"/> so screen gaps are even on 2:1 dimetric tiles.</summary>
    public const int StampPitchX = 224;
    /// <summary>World-Y lattice pitch (~2× X) so one cell is square in screen pixels.</summary>
    public const int StampPitchY = 388;
    public const int StampRanks = 1;
    public const int StampRadius = 26;
    public const int MinMembers = 2;
    public const int MaxStrokes = 50;
    public const float GhostSeconds = 10f;

    /// <summary>Comfortable stand spacing (~one infantry diameter plus a little air).</summary>
    public static int Spacing => CollisionBody.InfantryRadius * 2 + 40;

    public readonly struct Point {
        public Point(int x, int y) {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }
    }

    public readonly struct Member {
        public Member(int id, int weight) {
            Id = id;
            Weight = weight;
        }

        public int Id { get; }
        public int Weight { get; }
    }

    public readonly struct Slot {
        public Slot(int id, int x, int y) {
            Id = id;
            X = x;
            Y = y;
        }

        public int Id { get; }
        public int X { get; }
        public int Y { get; }
    }

    public readonly struct Ghost {
        public Ghost(IReadOnlyList<Point> points, float alpha, IReadOnlyList<Stamp> dots) {
            Points = points;
            Alpha = alpha;
            Dots = dots;
        }

        public IReadOnlyList<Point> Points { get; }
        public float Alpha { get; }
        public IReadOnlyList<Stamp> Dots { get; }
    }

    /// <summary>Currently selected units leave their old line and take the new one.</summary>
    public static List<Member> Followers(IReadOnlyList<Member> squad, IReadOnlyCollection<int> selected) {
        var follow = new List<Member>();
        foreach (var member in squad) {
            if (selected.Contains(member.Id)) {
                follow.Add(member);
            }
        }

        return follow;
    }

    /// <summary>Split a squad into <paramref name="lines"/> groups of as-even counts, heaviest first.</summary>
    public static List<Member>[] SplitEvenly(IReadOnlyList<Member> members, int lines) {
        var n = Math.Max(1, lines);
        var buckets = new List<Member>[n];
        for (var i = 0; i < n; i++) {
            buckets[i] = [];
        }

        if (members.Count == 0) {
            return buckets;
        }

        var ranked = members.ToArray();
        Array.Sort(ranked, (a, b) => b.Weight.CompareTo(a.Weight));
        var size = ranked.Length / n;
        var extra = ranked.Length % n;
        var k = 0;
        for (var i = 0; i < n; i++) {
            var take = size + (i < extra ? 1 : 0);
            for (var j = 0; j < take; j++) {
                buckets[i].Add(ranked[k++]);
            }
        }

        return buckets;
    }

    public static void CapOldest<T>(List<T> items, int max) {
        var cap = Math.Max(1, max);
        while (items.Count > cap) {
            items.RemoveAt(0);
        }
    }

    /// <summary>Tanks / high DPS toward the front; harvesters and MCVs toward the back.</summary>
    public static int Firepower(UnitDef def, WeaponDef? weapon) {
        if (def.CanHarvest || def.CanDeploy || weapon is null || weapon.Damage <= 0) {
            return 1 + def.HitPoints / 200;
        }

        var dps = weapon.Damage * 10 / Math.Max(1, weapon.CooldownTicks);
        return dps * 8 + weapon.RangeTiles * 6 + def.HitPoints / 15 + def.CostCredits / 40;
    }

    public static int ArcLength(IReadOnlyList<Point> poly) {
        if (poly.Count < 2) {
            return 0;
        }

        var sum = 0L;
        for (var i = 1; i < poly.Count; i++) {
            sum += Dist(poly[i - 1], poly[i]);
        }

        return (int)Math.Min(int.MaxValue, sum);
    }

    /// <summary>
    /// Commit a sample when the cursor has moved far enough from the last
    /// vertex. The live tip is painted separately so the stroke stays fluid.
    /// Freehand is kept as drawn.
    /// </summary>
    public static bool TryAppend(List<Point> poly, int x, int y) {
        var p = new Point(x, y);
        if (poly.Count == 0) {
            poly.Add(p);
            return true;
        }

        if (Dist(poly[^1], p) < SampleStep) {
            return false;
        }

        if (poly.Count < MaxRaw) {
            poly.Add(p);
        } else {
            poly[^1] = p;
        }

        return true;
    }

    /// <summary>Raw stroke plus live cursor. No smoothing.</summary>
    public static List<Point> Paint(IReadOnlyList<Point> poly, int tipX, int tipY) {
        var raw = new List<Point>(poly.Count + 1);
        raw.AddRange(poly);
        var tip = new Point(tipX, tipY);
        if (raw.Count == 0 || Dist(raw[^1], tip) > 2) {
            raw.Add(tip);
        }

        return raw;
    }

    /// <summary>Evenly spaced beads along the raw stroke. Shape is never simplified.</summary>
    public static List<Point> Beads(IReadOnlyList<Point> poly, int step = 0) {
        var gap = step > 0 ? step : BeadStep;
        var points = new List<Point>();
        if (poly.Count == 0) {
            return points;
        }

        points.Add(poly[0]);
        if (poly.Count == 1) {
            return points;
        }

        var carry = 0;
        for (var i = 1; i < poly.Count; i++) {
            var a = poly[i - 1];
            var b = poly[i];
            var seg = Dist(a, b);
            if (seg <= 0) {
                continue;
            }

            var acc = carry;
            while (acc + seg >= gap && points.Count < MaxRaw) {
                var t = (gap - acc) / (float)seg;
                points.Add(new Point(
                    (int)MathF.Round(a.X + (b.X - a.X) * t),
                    (int)MathF.Round(a.Y + (b.Y - a.Y) * t)));
                seg -= gap - acc;
                a = points[^1];
                acc = 0;
            }

            carry = acc + seg;
        }

        var last = poly[^1];
        if (Dist(points[^1], last) > gap / 3) {
            points.Add(last);
        } else {
            points[^1] = last;
        }

        return points;
    }

    public readonly struct Stamp {
        public Stamp(int x, int y, int radius) {
            X = x;
            Y = y;
            Radius = radius;
        }

        public int X { get; }
        public int Y { get; }
        public int Radius { get; }
    }

    /// <summary>
    /// Dimetric lattice stipple along the raw stroke. Cells are world-axis aligned
    /// (the brush does not rotate with the tangent), spaced evenly in screen pixels,
    /// and unique — self-overlap does not stack a second stamp.
    /// </summary>
    public static List<Stamp> Stamps(IReadOnlyList<Point> poly) {
        var stamps = new List<Stamp>();
        FillStamps(poly, stamps);
        return stamps;
    }

    public static void FillStamps(IReadOnlyList<Point> poly, List<Stamp> dst) {
        FillStamps(poly, dst, null);
    }

    public static void FillStamps(IReadOnlyList<Point> poly, List<Stamp> dst, HashSet<long>? seen) {
        dst.Clear();
        if (poly.Count == 0) {
            return;
        }

        seen ??= new HashSet<long>();
        seen.Clear();
        if (poly.Count == 1) {
            Cover(dst, seen, poly[0].X, poly[0].Y);
            return;
        }

        var step = StampPitchX * 0.5f;
        Cover(dst, seen, poly[0].X, poly[0].Y);
        var carry = 0f;
        for (var i = 1; i < poly.Count; i++) {
            var a = poly[i - 1];
            var b = poly[i];
            var seg = DistIso(a.X, a.Y, b.X, b.Y);
            if (seg <= 0.5f) {
                continue;
            }

            var acc = carry;
            var ax = (float)a.X;
            var ay = (float)a.Y;
            var remain = seg;
            while (acc + remain >= step) {
                var t = (step - acc) / remain;
                ax += (b.X - ax) * t;
                ay += (b.Y - ay) * t;
                remain -= step - acc;
                acc = 0f;
                Cover(dst, seen, ax, ay);
            }

            carry = acc + remain;
        }

        Cover(dst, seen, poly[^1].X, poly[^1].Y);
    }

    private static void Cover(List<Stamp> dst, HashSet<long> seen, float x, float y) {
        var iy0 = (int)MathF.Round(y / StampPitchY);
        var radius = StampRanks * StampPitchX + StampPitchX * 0.35f;
        var radiusSq = radius * radius;
        for (var iy = iy0 - StampRanks; iy <= iy0 + StampRanks; iy++) {
            var odd = (iy & 1) != 0;
            var ox = odd ? StampPitchX * 0.5f : 0f;
            var ix0 = (int)MathF.Round((x - ox) / StampPitchX);
            for (var ix = ix0 - StampRanks; ix <= ix0 + StampRanks; ix++) {
                var cx = ix * StampPitchX + ox;
                var cy = iy * (float)StampPitchY;
                var du = cx - x;
                var dv = (cy - y) * 0.5f;
                if (du * du + dv * dv > radiusSq) {
                    continue;
                }

                if (!seen.Add(CellKey(ix, iy))) {
                    continue;
                }

                dst.Add(new Stamp((int)MathF.Round(cx), (int)MathF.Round(cy), StampRadius));
            }
        }
    }

    private static long CellKey(int ix, int iy) {
        return ((long)ix << 32) | (uint)iy;
    }

    /// <summary>World distance compensated for 2:1 dimetric tiles (Y is half as tall on screen).</summary>
    private static float DistIso(float ax, float ay, float bx, float by) {
        var dx = bx - ax;
        var dy = (by - ay) * 0.5f;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    public readonly struct Transit {
        public Transit(int id, int distToLine) {
            Id = id;
            DistToLine = distToLine;
        }

        public int Id { get; }
        public int DistToLine { get; }
    }

    /// <summary>Farthest from their current line, up to <paramref name="take"/>.</summary>
    public static List<int> PeelFarthest(IReadOnlyList<Transit> free, int take) {
        var n = Math.Max(0, take);
        if (n == 0 || free.Count == 0) {
            return [];
        }

        var ranked = free.ToArray();
        Array.Sort(ranked, (a, b) => b.DistToLine.CompareTo(a.DistToLine));
        var ids = new List<int>(Math.Min(n, ranked.Length));
        for (var i = 0; i < ranked.Length && ids.Count < n; i++) {
            ids.Add(ranked[i].Id);
        }

        return ids;
    }

    public static int DistToPoly(int x, int y, IReadOnlyList<Point> poly) {
        if (poly.Count == 0) {
            return int.MaxValue;
        }

        if (poly.Count == 1) {
            return Dist(new Point(x, y), poly[0]);
        }

        var best = int.MaxValue;
        var p = new Point(x, y);
        for (var i = 1; i < poly.Count; i++) {
            var d = DistToSeg(p, poly[i - 1], poly[i]);
            if (d < best) {
                best = d;
            }
        }

        return best;
    }

    public static List<Slot> Place(
        IReadOnlyList<Point> poly,
        IReadOnlyList<Member> members,
        int behindX,
        int behindY,
        int spacing = 0) {
        var slots = new List<Slot>(members.Count);
        if (members.Count == 0 || poly.Count == 0) {
            return slots;
        }

        var gap = spacing > 0 ? spacing : Spacing;
        var ranked = members.ToArray();
        Array.Sort(ranked, (a, b) => b.Weight.CompareTo(a.Weight));
        var samples = Resample(poly, gap);
        var length = Math.Max(1, ArcLength(samples));
        var (bx, by) = BehindAxis(samples, behindX, behindY);
        var perRow = Math.Max(1, 1 + length / gap);
        var i = 0;
        var row = 0;
        while (i < ranked.Length) {
            var take = ranked.Length <= perRow ? ranked.Length : Math.Min(perRow, ranked.Length - i);
            FillRow(slots, ranked.AsSpan(i, take), samples, length, bx, by, row, gap);
            i += take;
            row++;
        }

        return slots;
    }

    private static void FillRow(
        List<Slot> slots,
        ReadOnlySpan<Member> row,
        IReadOnlyList<Point> samples,
        int length,
        float bx,
        float by,
        int rank,
        int gap) {
        var n = row.Length;
        var order = CenterOut(n);
        for (var k = 0; k < n; k++) {
            var along = n == 1 ? 0.5f : order[k] / (float)(n - 1);
            var (px, py, nx, ny) = At(samples, along * length, bx, by);
            var x = (int)MathF.Round(px + rank * gap * nx);
            var y = (int)MathF.Round(py + rank * gap * ny);
            slots.Add(new Slot(row[k].Id, x, y));
        }
    }

    /// <summary>Heaviest first into the middle of the row, then alternating outward.</summary>
    public static int[] CenterOut(int count) {
        var order = new int[Math.Max(0, count)];
        if (count <= 0) {
            return order;
        }

        var a = (count - 1) / 2;
        var b = count / 2;
        var i = 0;
        order[i++] = a;
        if (b != a && i < count) {
            order[i++] = b;
        }

        for (var d = 1; i < count; d++) {
            var left = a - d;
            var right = b + d;
            if (left >= 0) {
                order[i++] = left;
            }

            if (i < count && right < count) {
                order[i++] = right;
            }
        }

        return order;
    }

    private static List<Point> Resample(IReadOnlyList<Point> poly, int gap) {
        var points = new List<Point>(poly.Count);
        if (poly.Count == 0) {
            return points;
        }

        points.Add(poly[0]);
        var step = Math.Max(16, gap / 8);
        var carry = 0;
        for (var i = 1; i < poly.Count; i++) {
            var a = poly[i - 1];
            var b = poly[i];
            var seg = Dist(a, b);
            if (seg <= 0) {
                continue;
            }

            var acc = carry;
            while (acc + seg >= step && points.Count < MaxPoly * 8) {
                var t = (step - acc) / (float)seg;
                points.Add(new Point(
                    (int)MathF.Round(a.X + (b.X - a.X) * t),
                    (int)MathF.Round(a.Y + (b.Y - a.Y) * t)));
                seg -= step - acc;
                a = points[^1];
                acc = 0;
            }

            carry = acc + seg;
        }

        var last = poly[^1];
        if (points.Count == 0 || Dist(points[^1], last) > 4) {
            points.Add(last);
        } else {
            points[^1] = last;
        }

        return points;
    }

    private static (float X, float Y, float Nx, float Ny) At(
        IReadOnlyList<Point> samples,
        float distance,
        float bx,
        float by) {
        if (samples.Count == 1) {
            return (samples[0].X, samples[0].Y, bx, by);
        }

        var remain = Math.Max(0f, distance);
        for (var i = 1; i < samples.Count; i++) {
            var a = samples[i - 1];
            var b = samples[i];
            var seg = Dist(a, b);
            if (seg <= 0) {
                continue;
            }

            if (remain > seg && i < samples.Count - 1) {
                remain -= seg;
                continue;
            }

            var t = Math.Clamp(remain / seg, 0f, 1f);
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var (nx, ny) = Normal(dx, dy, bx, by);
            return (a.X + dx * t, a.Y + dy * t, nx, ny);
        }

        var end = samples[^1];
        var prev = samples[^2];
        var (enx, eny) = Normal(end.X - prev.X, end.Y - prev.Y, bx, by);
        return (end.X, end.Y, enx, eny);
    }

    private static (float X, float Y) BehindAxis(IReadOnlyList<Point> samples, int behindX, int behindY) {
        var mx = 0L;
        var my = 0L;
        foreach (var p in samples) {
            mx += p.X;
            my += p.Y;
        }

        var midX = mx / samples.Count;
        var midY = my / samples.Count;
        var bx = behindX - midX;
        var by = behindY - midY;
        var len = MathF.Sqrt(bx * bx + by * by);
        if (len < 8f) {
            var a = samples[0];
            var b = samples[^1];
            return Normal(b.X - a.X, b.Y - a.Y, 0, 1);
        }

        return ((float)(bx / len), (float)(by / len));
    }

    private static (float X, float Y) Normal(int dx, int dy, float preferX, float preferY) {
        var len = MathF.Sqrt((long)dx * dx + (long)dy * dy);
        if (len < 1f) {
            var pl = MathF.Sqrt(preferX * preferX + preferY * preferY);
            return pl < 0.01f ? (0f, 1f) : (preferX / pl, preferY / pl);
        }

        var nx = -dy / len;
        var ny = dx / len;
        if (nx * preferX + ny * preferY < 0f) {
            nx = -nx;
            ny = -ny;
        }

        return (nx, ny);
    }

    private static int DistToSeg(Point p, Point a, Point b) {
        var dx = (long)b.X - a.X;
        var dy = (long)b.Y - a.Y;
        var lenSq = dx * dx + dy * dy;
        if (lenSq == 0) {
            return Dist(p, a);
        }

        var t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (double)lenSq;
        t = Math.Clamp(t, 0d, 1d);
        var ex = p.X - (a.X + t * dx);
        var ey = p.Y - (a.Y + t * dy);
        return (int)Math.Sqrt(ex * ex + ey * ey);
    }

    private static int Dist(Point a, Point b) {
        var dx = (long)a.X - b.X;
        var dy = (long)a.Y - b.Y;
        return (int)Math.Sqrt(dx * dx + dy * dy);
    }
}
