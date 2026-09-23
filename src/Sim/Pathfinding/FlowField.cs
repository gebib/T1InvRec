namespace T1InvRec.Sim.Pathfinding;

/// <summary>
///     Integration-field pathing inside a tile rect (one nav sector, or the
///     whole map). Units follow downhill neighbors. Static obstacles only.
/// </summary>
public sealed class FlowField {
    private static readonly (int x, int y)[] Dirs = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1)
    ];

    private int[] _cost = [];
    private readonly Queue<int> _wave = new();
    private int _w;
    private int _h;

    private int _minX;
    private int _minY;
    private int _maxX;
    private int _maxY;

    public int GoalX { get; private set; } = int.MinValue;
    public int GoalY { get; private set; } = int.MinValue;
    public bool Ready { get; private set; }

    public void Build(PathGrid grid, int goalX, int goalY) {
        Build(grid, goalX, goalY, 0, 0, grid.Width, grid.Height);
    }

    public void Build(PathGrid grid, int goalX, int goalY, int minX, int minY, int maxX, int maxY) {
        minX = Math.Clamp(minX, 0, grid.Width);
        minY = Math.Clamp(minY, 0, grid.Height);
        maxX = Math.Clamp(maxX, minX, grid.Width);
        maxY = Math.Clamp(maxY, minY, grid.Height);
        if (!InRect(goalX, goalY, minX, minY, maxX, maxY) || !grid.IsWalkable(goalX, goalY)) {
            (goalX, goalY) = NearestWalkable(grid, goalX, goalY, minX, minY, maxX, maxY);
        }

        if (Ready && GoalX == goalX && GoalY == goalY
            && _w == grid.Width && _h == grid.Height
            && _minX == minX && _minY == minY && _maxX == maxX && _maxY == maxY) {
            return;
        }

        _w = grid.Width;
        _h = grid.Height;
        _minX = minX;
        _minY = minY;
        _maxX = maxX;
        _maxY = maxY;
        GoalX = goalX;
        GoalY = goalY;
        if (_cost.Length != _w * _h) {
            _cost = new int[_w * _h];
        }

        Array.Fill(_cost, int.MaxValue);
        if (!grid.IsWalkable(goalX, goalY) || !InRect(goalX, goalY, minX, minY, maxX, maxY)) {
            Ready = false;
            return;
        }

        var start = goalY * _w + goalX;
        _cost[start] = 0;
        _wave.Clear();
        _wave.Enqueue(start);
        while (_wave.Count > 0) {
            var i = _wave.Dequeue();
            var x = i % _w;
            var y = i / _w;
            var baseCost = _cost[i];
            foreach (var (dx, dy) in Dirs) {
                var nx = x + dx;
                var ny = y + dy;
                if (!InRect(nx, ny, minX, minY, maxX, maxY) || !grid.IsWalkable(nx, ny)) {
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
                _wave.Enqueue(ni);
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
            if (!InRect(cx, cy, _minX, _minY, _maxX, _maxY) || !grid.IsWalkable(cx, cy) || avoid?.Invoke(cx, cy) == true) {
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

    private static bool InRect(int x, int y, int minX, int minY, int maxX, int maxY) {
        return x >= minX && y >= minY && x < maxX && y < maxY;
    }

    private static (int x, int y) NearestWalkable(PathGrid grid, int x, int y, int minX, int minY, int maxX, int maxY) {
        for (var r = 0; r < 10; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    var nx = x + dx;
                    var ny = y + dy;
                    if (InRect(nx, ny, minX, minY, maxX, maxY) && grid.IsWalkable(nx, ny)) {
                        return (nx, ny);
                    }
                }
            }
        }

        return (x, y);
    }
}
