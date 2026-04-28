namespace T1InvRec.Sim.Pathfinding;

/// <summary>
///     Rudimentary integration-field pathing. One field per destination; units follow
///     downhill neighbors. Permanent sim module — later work can add portals / sectors.
/// </summary>
public sealed class FlowField {
    private static readonly (int x, int y)[] Dirs = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1)
    ];

    private int[] _cost = [];
    private int _w;
    private int _h;

    public int GoalX { get; private set; } = int.MinValue;
    public int GoalY { get; private set; } = int.MinValue;
    public bool Ready { get; private set; }

    public void Build(PathGrid grid, int goalX, int goalY) {
        if (!grid.IsWalkable(goalX, goalY)) {
            (goalX, goalY) = NearestWalkable(grid, goalX, goalY);
        }

        if (Ready && GoalX == goalX && GoalY == goalY && _w == grid.Width && _h == grid.Height) {
            return;
        }

        _w = grid.Width;
        _h = grid.Height;
        GoalX = goalX;
        GoalY = goalY;
        if (_cost.Length != _w * _h) {
            _cost = new int[_w * _h];
        }

        Array.Fill(_cost, int.MaxValue);
        if (!grid.IsWalkable(goalX, goalY)) {
            Ready = false;
            return;
        }

        var start = goalY * _w + goalX;
        _cost[start] = 0;
        var q = new Queue<int>();
        q.Enqueue(start);
        while (q.Count > 0) {
            var i = q.Dequeue();
            var x = i % _w;
            var y = i / _w;
            var baseCost = _cost[i];
            foreach (var (dx, dy) in Dirs) {
                var nx = x + dx;
                var ny = y + dy;
                if (!grid.IsWalkable(nx, ny)) {
                    continue;
                }

                if (dx != 0 && dy != 0
                    && (!grid.IsWalkable(x + dx, y) || !grid.IsWalkable(x, y + dy))) {
                    continue;
                }

                var ni = ny * _w + nx;
                var step = dx == 0 || dy == 0 ? 10 : 14;
                var next = baseCost + step;
                if (next >= _cost[ni]) {
                    continue;
                }

                _cost[ni] = next;
                q.Enqueue(ni);
            }
        }

        Ready = true;
    }

    public int Cost(int x, int y) {
        if ((uint)x >= (uint)_w || (uint)y >= (uint)_h) {
            return int.MaxValue;
        }

        return _cost[y * _w + x];
    }

    public bool TryNext(PathGrid grid, int x, int y, Func<int, int, bool>? avoid, out int nx, out int ny) {
        nx = x;
        ny = y;
        if (!Ready) {
            return false;
        }

        var best = Cost(x, y);
        var found = false;
        foreach (var (dx, dy) in Dirs) {
            var cx = x + dx;
            var cy = y + dy;
            if (!grid.IsWalkable(cx, cy) || avoid?.Invoke(cx, cy) == true) {
                continue;
            }

            if (dx != 0 && dy != 0
                && (!grid.IsWalkable(x + dx, y) || !grid.IsWalkable(x, y + dy))) {
                continue;
            }

            var c = Cost(cx, cy);
            if (c >= best) {
                continue;
            }

            best = c;
            nx = cx;
            ny = cy;
            found = true;
        }

        return found;
    }

    private static (int x, int y) NearestWalkable(PathGrid grid, int x, int y) {
        for (var r = 0; r < 10; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (grid.IsWalkable(x + dx, y + dy)) {
                        return (x + dx, y + dy);
                    }
                }
            }
        }

        return (x, y);
    }
}
