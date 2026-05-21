using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Sprites;

/// <summary>
///     Prototype unit sheets: 32 columns, animation rows. Runtime snaps to 16 or 8.
///     Files: {stem}_{idle|walk|attack}_32.png next to the unit sprite.
/// </summary>
public static class UnitSpriteSheets {
    public const int Dirs = 32;
    public const int CellWidth = 96;
    public const int CellHeight = 80;
    public const int IdleFrames = 2;
    public const int WalkFrames = 4;
    public const int AttackFrames = 2;

    public static int LodDirs(float zoom, int unitCount) {
        if (unitCount > 280 || zoom < 0.55f) {
            return 8;
        }

        if (zoom < 0.9f) {
            return 16;
        }

        return Dirs;
    }

    public static int Column(int facing, int lodDirs) {
        var dirs = lodDirs is 8 or 16 or 32 ? lodDirs : Dirs;
        var step = Dirs / dirs;
        var wrapped = facing % Dirs;
        if (wrapped < 0) {
            wrapped += Dirs;
        }

        return wrapped / step * step;
    }

    public static Rectangle Cell(int facing, int frame, int lodDirs, int frameCount) {
        var col = Column(facing, lodDirs);
        var row = Math.Clamp(frame, 0, Math.Max(0, frameCount - 1));
        return new Rectangle(col * CellWidth, row * CellHeight, CellWidth, CellHeight);
    }
}
