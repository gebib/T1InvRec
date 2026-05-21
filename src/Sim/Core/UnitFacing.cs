namespace T1InvRec.Sim.Core;

/// <summary>
///     32-way facing. 0 is world +X (screen right); 8 is +Y (screen down).
///     Matches the 2:1 camera so a barrel that points +X also points right on screen.
/// </summary>
public static class UnitFacing {
    public const int Dirs = 32;

    public static int FromDelta(int dx, int dy) {
        if (dx == 0 && dy == 0) {
            return 0;
        }

        var turns = Math.Atan2(dy, dx) / (Math.PI * 2.0);
        var dir = (int)Math.Round(turns * Dirs);
        return Wrap(dir);
    }

    public static int Wrap(int dir) {
        var n = dir % Dirs;
        return n < 0 ? n + Dirs : n;
    }

    /// <summary>Snap a 32-dir facing onto an 8 or 16 LOD strip (still 0..31).</summary>
    public static int LodColumn(int facing, int lodDirs) {
        var dirs = lodDirs is 8 or 16 or 32 ? lodDirs : Dirs;
        var step = Dirs / dirs;
        return Wrap(facing) / step * step;
    }
}
