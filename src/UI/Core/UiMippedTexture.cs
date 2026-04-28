using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Builds a mip chain so LinearClamp minification of large PNGs (superweapons, emblems)
///     uses a pre-filtered level instead of one bilinear tap on the full-res image.
/// </summary>
public static class UiMippedTexture {
    public const int MinSizeForMips = 48;

    public static Texture2D FromFile(GraphicsDevice device, string path) {
        var source = Texture2D.FromFile(device, path);
        var mipped = Build(device, source);
        if (!ReferenceEquals(mipped, source)) {
            source.Dispose();
        }

        return mipped;
    }

    public static Texture2D Build(GraphicsDevice device, Texture2D source, int minSizeForMips = MinSizeForMips) {
        var width = source.Width;
        var height = source.Height;
        if (Math.Max(width, height) < minSizeForMips) {
            return source;
        }

        var level0 = new Color[width * height];
        source.GetData(level0);
        var tex = new Texture2D(device, width, height, true, SurfaceFormat.Color);
        tex.SetData(0, null, level0, 0, level0.Length);
        var pixels = level0;
        var pw = width;
        var ph = height;
        for (var level = 1; level < tex.LevelCount; level++) {
            var lw = Math.Max(1, width >> level);
            var lh = Math.Max(1, height >> level);
            pixels = DownsampleArea(pixels, pw, ph, lw, lh);
            tex.SetData(level, null, pixels, 0, pixels.Length);
            pw = lw;
            ph = lh;
        }

        return tex;
    }

    public static Color[] DownsampleArea(Color[] source, int srcW, int srcH, int dstW, int dstH) {
        var dest = new Color[dstW * dstH];
        for (var y = 0; y < dstH; y++) {
            var y0 = y * srcH / dstH;
            var y1 = Math.Max(y0 + 1, (y + 1) * srcH / dstH);
            for (var x = 0; x < dstW; x++) {
                var x0 = x * srcW / dstW;
                var x1 = Math.Max(x0 + 1, (x + 1) * srcW / dstW);
                var r = 0;
                var g = 0;
                var b = 0;
                var a = 0;
                var n = 0;
                for (var sy = y0; sy < y1 && sy < srcH; sy++) {
                    var row = sy * srcW;
                    for (var sx = x0; sx < x1 && sx < srcW; sx++) {
                        var c = source[row + sx];
                        r += c.R * c.A;
                        g += c.G * c.A;
                        b += c.B * c.A;
                        a += c.A;
                        n++;
                    }
                }

                n = Math.Max(1, n);
                if (a == 0) {
                    dest[y * dstW + x] = Color.Transparent;
                    continue;
                }

                dest[y * dstW + x] = new Color(
                    (byte)(r / a),
                    (byte)(g / a),
                    (byte)(b / a),
                    (byte)(a / n));
            }
        }

        return dest;
    }
}
