using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Coverage-AA sprites for 1px polylines and round marks — the same idea as the typeface atlas.
///     A 1×1 white texel has no edge to interpolate, so LinearClamp cannot smooth it.
/// </summary>
public static class UiCoverage {
    public const int StrokeHeight = 8;
    public const int DiscSize = 64;

    private static GraphicsDevice? _device;
    private static Texture2D? _stroke;
    private static Texture2D? _disc;

    public static Texture2D Stroke(GraphicsDevice device) {
        Ensure(device);
        return _stroke!;
    }

    public static Texture2D Disc(GraphicsDevice device) {
        Ensure(device);
        return _disc!;
    }

    public static Color[] StrokePixels() {
        var pixels = new Color[StrokeHeight];
        for (var i = 0; i < StrokeHeight; i++) {
            var v = (i + 0.5f) / StrokeHeight;
            var d = MathF.Abs(v - 0.5f) * 2f;
            pixels[i] = Premul(Math.Clamp(1f - d, 0f, 1f));
        }

        return pixels;
    }

    public static Color[] DiscPixels(int size) {
        var pixels = new Color[size * size];
        var c = (size - 1) * 0.5f;
        var r = size * 0.5f - 0.5f;
        for (var y = 0; y < size; y++) {
            for (var x = 0; x < size; x++) {
                var dist = MathF.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                pixels[y * size + x] = Premul(Math.Clamp(r + 0.5f - dist, 0f, 1f));
            }
        }

        return pixels;
    }

    private static void Ensure(GraphicsDevice device) {
        if (ReferenceEquals(_device, device) && _stroke is { IsDisposed: false } && _disc is { IsDisposed: false }) {
            return;
        }

        _stroke?.Dispose();
        _disc?.Dispose();
        _device = device;
        _stroke = new Texture2D(device, 1, StrokeHeight, false, SurfaceFormat.Color);
        _stroke.SetData(StrokePixels());

        var levels = 1 + (int)MathF.Floor(MathF.Log2(DiscSize));
        _disc = new Texture2D(device, DiscSize, DiscSize, true, SurfaceFormat.Color);
        for (var level = 0; level < Math.Min(levels, _disc.LevelCount); level++) {
            var size = Math.Max(1, DiscSize >> level);
            _disc.SetData(level, null, DiscPixels(size), 0, size * size);
        }
    }

    private static Color Premul(float alpha) {
        var a = (byte)Math.Clamp((int)(alpha * 255f + 0.5f), 0, 255);
        return new Color(a, a, a, a);
    }
}
