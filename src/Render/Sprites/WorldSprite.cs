using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Sprites;

/// <summary>Shared sprite lookup so draw and mouse-pick use the same cell, origin, and flip.</summary>
public static class WorldSprite {
    public static Vector2 CellOrigin(int width, int height) {
        return new Vector2(width * 0.5f, height - 10f);
    }

    public static Vector2 FootOrigin(int width, int height) {
        return new Vector2(width * 0.5f, height - 8f);
    }

    public static bool TryUnit(
        DefinitionRegistry data,
        IReadOnlyDictionary<string, Texture2D> textures,
        SnapshotUnit unit,
        int tick,
        int lodDirs,
        out Texture2D tex,
        out Rectangle source,
        out Vector2 origin,
        out SpriteEffects flip) {
        tex = default!;
        source = default;
        origin = default;
        flip = SpriteEffects.None;
        if (!data.TryGetUnit(unit.DefId, out var def)) {
            return false;
        }

        var stem = Stem(def.Sprite);
        var anim = unit.Wrecking ? "idle" : unit.Firing ? "attack" : unit.Moving ? "walk" : "idle";
        var frameCount = unit.Wrecking || (!unit.Firing && !unit.Moving) ? UnitSpriteSheets.IdleFrames
            : unit.Firing ? UnitSpriteSheets.AttackFrames
            : UnitSpriteSheets.WalkFrames;
        var frame = unit.Firing && !unit.Wrecking
            ? tick % UnitSpriteSheets.AttackFrames
            : unit.Moving && !unit.Wrecking
                ? (tick / 2 + unit.Id.Value) % UnitSpriteSheets.WalkFrames
                : (tick / 8 + unit.Id.Value) % UnitSpriteSheets.IdleFrames;
        if (textures.TryGetValue(stem + "_" + anim + "_32", out var sheet) && sheet is not null) {
            tex = sheet;
            source = UnitSpriteSheets.Cell(unit.Facing, frame, lodDirs, frameCount);
            origin = CellOrigin(source.Width, source.Height);
            return true;
        }

        var legacyFrame = unit.Moving ? (tick / 3 + unit.Id.Value) % 4 : 0;
        Texture2D? found = null;
        if (textures.TryGetValue(stem + "_" + legacyFrame, out var legacy) && legacy is not null) {
            found = legacy;
        } else if (textures.TryGetValue(def.Sprite, out var body) && body is not null) {
            found = body;
        }

        if (found is null) {
            return false;
        }

        tex = found;
        source = new Rectangle(0, 0, tex.Width, tex.Height);
        origin = FootOrigin(tex.Width, tex.Height);
        flip = unit.Facing is >= 12 and <= 20 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        return true;
    }

    public static bool TryBuilding(
        DefinitionRegistry data,
        IReadOnlyDictionary<string, Texture2D> textures,
        string defId,
        out Texture2D tex,
        out Rectangle source,
        out Vector2 origin) {
        tex = default!;
        source = default;
        origin = default;
        if (!data.TryGetBuilding(defId, out var def)
            || !textures.TryGetValue(def.Sprite, out var found)
            || found is null) {
            return false;
        }

        tex = found;
        source = new Rectangle(0, 0, tex.Width, tex.Height);
        origin = FootOrigin(tex.Width, tex.Height);
        return true;
    }

    private static string Stem(string sprite) {
        var stem = sprite.Replace('\\', '/');
        if (stem.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
            stem = stem[..^4];
        }

        return stem;
    }
}
