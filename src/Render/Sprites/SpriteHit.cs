using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Sprites;

/// <summary>
///     Screen pick against the same dest rect and origin the world drawer uses.
///     Opaque texels only — empty cell padding does not count as a hover.
/// </summary>
public sealed class SpriteHitCache {
    public const byte MinAlpha = 16;
    private readonly Dictionary<Texture2D, byte[]> _alpha = [];

    public bool Hit(
        Texture2D tex,
        Rectangle source,
        Vector2 pos,
        Vector2 origin,
        float zoom,
        int mx,
        int my,
        SpriteEffects flip = SpriteEffects.None) {
        if (!OpaqueAt(Mask(tex), tex.Width, tex.Height, source, pos, origin, zoom, mx, my, flip != SpriteEffects.None)) {
            return false;
        }

        return true;
    }

    public static bool OpaqueAt(
        byte[] alpha,
        int texW,
        int texH,
        Rectangle source,
        Vector2 pos,
        Vector2 origin,
        float zoom,
        float mx,
        float my,
        bool flip,
        byte minAlpha = MinAlpha) {
        if (zoom <= 0.0001f || source.Width <= 0 || source.Height <= 0 || alpha.Length < texW * texH) {
            return false;
        }

        var dest = DestRect(pos, origin, source.Width, source.Height, zoom);
        if (mx < dest.X || my < dest.Y || mx >= dest.X + dest.Width || my >= dest.Y + dest.Height) {
            return false;
        }

        var u = (mx - dest.X) / zoom;
        var v = (my - dest.Y) / zoom;
        if (flip) {
            u = source.Width - 1f - u;
        }

        var sx = source.X + (int)MathF.Floor(u);
        var sy = source.Y + (int)MathF.Floor(v);
        if ((uint)sx >= (uint)texW || (uint)sy >= (uint)texH) {
            return false;
        }

        return alpha[sy * texW + sx] >= minAlpha;
    }

    public static Rectangle DestRect(Vector2 pos, Vector2 origin, int width, int height, float zoom) {
        var x = pos.X - origin.X * zoom;
        var y = pos.Y - origin.Y * zoom;
        return new Rectangle(
            (int)MathF.Floor(x),
            (int)MathF.Floor(y),
            Math.Max(1, (int)MathF.Ceiling(width * zoom)),
            Math.Max(1, (int)MathF.Ceiling(height * zoom)));
    }

    private byte[] Mask(Texture2D tex) {
        if (_alpha.TryGetValue(tex, out var cached)) {
            return cached;
        }

        var pixels = new Color[tex.Width * tex.Height];
        tex.GetData(pixels);
        var mask = new byte[pixels.Length];
        for (var i = 0; i < pixels.Length; i++) {
            mask[i] = pixels[i].A;
        }

        _alpha[tex] = mask;
        return mask;
    }
}
