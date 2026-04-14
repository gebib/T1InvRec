using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Localization;

namespace T1InvRec.UI.Core;

/// <summary>
///     Locale flags as 36×24 textures, baked once at 4× then blitted 1:1 (same rule as atlas frames).
///     Geometry follows the real flags closely enough to read at HUD size; no emoji font, no third-party art.
/// </summary>
public static class UiLocaleFlag {
    public const int Width = 36;
    public const int Height = 24;

    private const int Super = 4;

    private static readonly Dictionary<string, Texture2D> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static GraphicsDevice? Device;

    public static Rectangle DestIn(Rectangle slot) {
        var x = slot.X + (slot.Width - Width) / 2;
        var y = slot.Y + (slot.Height - Height) / 2;
        return UiSnap.Rect(new Rectangle(x, y, Width, Height));
    }

    public static void Draw(UiContext context, string localeCode, Rectangle slot) {
        var dest = slot.Width == Width && slot.Height == Height
            ? slot
            : slot.Width >= Width && slot.Height >= Height
                ? DestIn(slot)
                : slot;
        var code = LocaleCatalog.Find(localeCode)?.Code ?? localeCode;
        var texture = Texture(context.GraphicsDevice, code);
        context.SpriteBatch.Draw(texture, dest, Color.White);
    }

    public static void Dispose() {
        foreach (var texture in Cache.Values) {
            texture.Dispose();
        }

        Cache.Clear();
        Device = null;
    }

    private static Texture2D Texture(GraphicsDevice device, string code) {
        if (!ReferenceEquals(Device, device)) {
            Dispose();
            Device = device;
        }

        if (Cache.TryGetValue(code, out var texture)) {
            return texture;
        }

        var raster = new FlagRaster(Width, Height, Super);
        Paint(raster, code);
        texture = raster.Bake(device);
        Cache[code] = texture;
        return texture;
    }

    private static void Paint(FlagRaster g, string code) {
        switch (code) {
            case LocaleCatalog.English:
                PaintUnitedStates(g);
                break;
            case LocaleCatalog.ChineseSimplified:
                PaintChina(g);
                break;
            case LocaleCatalog.Russian:
                g.BandsH(Rgb(255, 255, 255), Rgb(0, 57, 166), Rgb(213, 43, 30));
                break;
            case LocaleCatalog.German:
                g.BandsH(Rgb(0, 0, 0), Rgb(221, 0, 0), Rgb(255, 206, 0));
                break;
            case LocaleCatalog.Spanish:
                PaintSpain(g);
                break;
            case LocaleCatalog.Portuguese:
                PaintBrazil(g);
                break;
            case LocaleCatalog.French:
                g.BandsV(Rgb(0, 35, 149), Rgb(255, 255, 255), Rgb(237, 41, 57));
                break;
            case LocaleCatalog.Japanese:
                PaintJapan(g);
                break;
            case LocaleCatalog.Korean:
                PaintKorea(g);
                break;
            case LocaleCatalog.Polish:
                g.BandsH(Rgb(255, 255, 255), Rgb(220, 20, 60));
                break;
            case LocaleCatalog.Italian:
                g.BandsV(Rgb(0, 146, 70), Rgb(255, 255, 255), Rgb(206, 43, 55));
                break;
            case LocaleCatalog.Turkish:
                PaintTurkey(g);
                break;
            case LocaleCatalog.Czech:
                PaintCzech(g);
                break;
            case LocaleCatalog.Ukrainian:
                g.BandsH(Rgb(0, 87, 183), Rgb(255, 215, 0));
                break;
            default:
                g.FillRect(0, 0, g.W, g.H, Rgb(0, 162, 255));
                break;
        }
    }

    private static void PaintUnitedStates(FlagRaster g) {
        var red = Rgb(179, 25, 66);
        var white = Rgb(255, 255, 255);
        var blue = Rgb(10, 49, 97);
        const int stripes = 13;
        for (var i = 0; i < stripes; i++) {
            var y0 = g.H * i / stripes;
            var y1 = g.H * (i + 1) / stripes;
            g.FillRect(0, y0, g.W, y1 - y0, i % 2 == 0 ? red : white);
        }

        var cantonH = g.H * 7 / stripes;
        var cantonW = (int)MathF.Round(g.W * 0.40f);
        g.FillRect(0, 0, cantonW, cantonH, blue);

        const int rows = 9;
        for (var row = 0; row < rows; row++) {
            var count = row % 2 == 0 ? 6 : 5;
            var y = cantonH * (row + 1) / (rows + 1);
            for (var col = 0; col < count; col++) {
                var x = count == 6
                    ? cantonW * (col + 1) / 7
                    : cantonW * (col + 1) / 6;
                g.FillStar(x, y, cantonH * 0.055f, white);
            }
        }
    }

    private static void PaintChina(FlagRaster g) {
        g.FillRect(0, 0, g.W, g.H, Rgb(222, 41, 16));
        var gold = Rgb(255, 222, 0);
        var cx = g.W * 5f / 30f;
        var cy = g.H * 5f / 20f;
        var large = g.H * 3f / 20f;
        g.FillStar(cx, cy, large, gold);
        var small = large / 3f;
        ReadOnlySpan<(float X, float Y)> orbit = [
            (10f, 2f), (12f, 4f), (12f, 7f), (10f, 9f)
        ];
        foreach (var (ox, oy) in orbit) {
            var sx = g.W * ox / 30f;
            var sy = g.H * oy / 20f;
            var tip = MathF.Atan2(cy - sy, cx - sx);
            g.FillStar(sx, sy, small, gold, tip);
        }
    }

    private static void PaintSpain(FlagRaster g) {
        var red = Rgb(170, 21, 27);
        var gold = Rgb(241, 191, 0);
        var band = g.H / 4;
        g.FillRect(0, 0, g.W, band, red);
        g.FillRect(0, band, g.W, g.H - band * 2, gold);
        g.FillRect(0, g.H - band, g.W, band, red);
        var ox = g.W * 0.28f;
        var oy = g.H * 0.38f;
        var pillar = Rgb(173, 31, 36);
        g.FillRect((int)ox, (int)oy, Math.Max(2, g.W / 28), (int)(g.H * 0.24f), pillar);
        g.FillRect((int)(ox + g.W * 0.07f), (int)oy, Math.Max(2, g.W / 28), (int)(g.H * 0.24f), pillar);
        g.FillRect((int)(ox - g.W * 0.02f), (int)(oy - g.H * 0.04f), (int)(g.W * 0.13f), Math.Max(2, g.H / 20), Rgb(242, 203, 76));
    }

    private static void PaintBrazil(FlagRaster g) {
        g.FillRect(0, 0, g.W, g.H, Rgb(0, 156, 59));
        var insetX = g.W * 0.07f;
        var insetY = g.H * 0.12f;
        g.FillPolygon(
            [
                new Vector2(g.W * 0.5f, insetY),
                new Vector2(g.W - insetX, g.H * 0.5f),
                new Vector2(g.W * 0.5f, g.H - insetY),
                new Vector2(insetX, g.H * 0.5f)
            ],
            Rgb(255, 223, 0));
        var cx = g.W * 0.5f;
        var cy = g.H * 0.5f;
        var r = g.H * 0.22f;
        g.FillDisc(cx, cy, r, Rgb(0, 39, 118));
        g.FillBandInDisc(cx, cy, r, -0.30f, r * 0.22f, Color.White);
        g.FillDisc(cx - r * 0.15f, cy - r * 0.05f, r * 0.06f, Color.White);
        g.FillDisc(cx + r * 0.22f, cy + r * 0.02f, r * 0.05f, Color.White);
        g.FillDisc(cx + r * 0.02f, cy + r * 0.12f, r * 0.045f, Color.White);
    }

    private static void PaintJapan(FlagRaster g) {
        g.FillRect(0, 0, g.W, g.H, Color.White);
        g.FillDisc(g.W * 0.5f, g.H * 0.5f, g.H * 0.3f, Rgb(188, 0, 45));
    }

    private static void PaintKorea(FlagRaster g) {
        g.FillRect(0, 0, g.W, g.H, Color.White);
        var cx = g.W * 0.5f;
        var cy = g.H * 0.5f;
        var r = g.H * 0.28f;
        g.FillTaegeuk(cx, cy, r, Rgb(205, 46, 58), Rgb(4, 52, 117));
        var dist = r * 1.72f;
        var black = Rgb(12, 12, 12);
        g.FillTrigram(cx, cy, dist, MathF.Atan2(-1f, -1f), [false, false, false], black);
        g.FillTrigram(cx, cy, dist, MathF.Atan2(-1f, 1f), [true, false, true], black);
        g.FillTrigram(cx, cy, dist, MathF.Atan2(1f, -1f), [false, true, false], black);
        g.FillTrigram(cx, cy, dist, MathF.Atan2(1f, 1f), [true, true, true], black);
    }

    private static void PaintTurkey(FlagRaster g) {
        g.FillRect(0, 0, g.W, g.H, Rgb(227, 10, 23));
        var cy = g.H * 0.5f;
        var outer = g.H * 0.28f;
        var cx = g.W * 0.38f;
        g.FillDisc(cx, cy, outer, Color.White);
        g.FillDisc(cx + outer * 0.28f, cy, outer * 0.72f, Rgb(227, 10, 23));
        var sx = cx + outer * 0.95f;
        g.FillStar(sx, cy, outer * 0.38f, Color.White, MathF.PI);
    }

    private static void PaintCzech(FlagRaster g) {
        g.BandsH(Color.White, Rgb(215, 20, 26));
        g.FillPolygon(
            [
                new Vector2(0, 0),
                new Vector2(g.W * 0.50f, g.H * 0.5f),
                new Vector2(0, g.H)
            ],
            Rgb(17, 69, 126));
    }

    private static Color Rgb(int r, int g, int b) {
        return new Color((byte)r, (byte)g, (byte)b);
    }

    private sealed class FlagRaster {
        public readonly int W;
        public readonly int H;
        private readonly int _scale;
        private readonly int _hw;
        private readonly int _hh;
        private readonly Color[] _hi;

        public FlagRaster(int width, int height, int scale) {
            W = width;
            H = height;
            _scale = scale;
            _hw = width * scale;
            _hh = height * scale;
            _hi = new Color[_hw * _hh];
        }

        public void BandsH(params Color[] bands) {
            for (var i = 0; i < bands.Length; i++) {
                var y0 = H * i / bands.Length;
                var y1 = H * (i + 1) / bands.Length;
                FillRect(0, y0, W, y1 - y0, bands[i]);
            }
        }

        public void BandsV(params Color[] bands) {
            for (var i = 0; i < bands.Length; i++) {
                var x0 = W * i / bands.Length;
                var x1 = W * (i + 1) / bands.Length;
                FillRect(x0, 0, x1 - x0, H, bands[i]);
            }
        }

        public void FillRect(int x, int y, int w, int h, Color color) {
            var x0 = Math.Clamp(x * _scale, 0, _hw);
            var y0 = Math.Clamp(y * _scale, 0, _hh);
            var x1 = Math.Clamp((x + w) * _scale, 0, _hw);
            var y1 = Math.Clamp((y + h) * _scale, 0, _hh);
            for (var py = y0; py < y1; py++) {
                var row = py * _hw;
                for (var px = x0; px < x1; px++) {
                    _hi[row + px] = color;
                }
            }
        }

        public void FillDisc(float cx, float cy, float radius, Color color) {
            var s = _scale;
            var rcx = cx * s;
            var rcy = cy * s;
            var r = radius * s;
            var r2 = r * r;
            var x0 = Math.Max(0, (int)MathF.Floor(rcx - r - 1));
            var y0 = Math.Max(0, (int)MathF.Floor(rcy - r - 1));
            var x1 = Math.Min(_hw, (int)MathF.Ceiling(rcx + r + 1));
            var y1 = Math.Min(_hh, (int)MathF.Ceiling(rcy + r + 1));
            for (var py = y0; py < y1; py++) {
                var dy = py + 0.5f - rcy;
                var row = py * _hw;
                for (var px = x0; px < x1; px++) {
                    var dx = px + 0.5f - rcx;
                    if (dx * dx + dy * dy <= r2) {
                        _hi[row + px] = color;
                    }
                }
            }
        }

        public void FillBandInDisc(float cx, float cy, float radius, float angle, float half, Color color) {
            var s = _scale;
            var rcx = cx * s;
            var rcy = cy * s;
            var r = radius * s;
            var r2 = r * r;
            var c = MathF.Cos(angle);
            var sn = MathF.Sin(angle);
            var h = half * s;
            var x0 = Math.Max(0, (int)MathF.Floor(rcx - r - 1));
            var y0 = Math.Max(0, (int)MathF.Floor(rcy - r - 1));
            var x1 = Math.Min(_hw, (int)MathF.Ceiling(rcx + r + 1));
            var y1 = Math.Min(_hh, (int)MathF.Ceiling(rcy + r + 1));
            for (var py = y0; py < y1; py++) {
                var dy = py + 0.5f - rcy;
                var row = py * _hw;
                for (var px = x0; px < x1; px++) {
                    var dx = px + 0.5f - rcx;
                    if (dx * dx + dy * dy > r2) {
                        continue;
                    }

                    var ry = -dx * sn + dy * c;
                    if (MathF.Abs(ry) <= h) {
                        _hi[row + px] = color;
                    }
                }
            }
        }

        public void FillTaegeuk(float cx, float cy, float radius, Color red, Color blue) {
            var s = _scale;
            var rcx = cx * s;
            var rcy = cy * s;
            var r = radius * s;
            var r2 = r * r;
            var half = r * 0.5f;
            var half2 = half * half;
            var x0 = Math.Max(0, (int)MathF.Floor(rcx - r - 1));
            var y0 = Math.Max(0, (int)MathF.Floor(rcy - r - 1));
            var x1 = Math.Min(_hw, (int)MathF.Ceiling(rcx + r + 1));
            var y1 = Math.Min(_hh, (int)MathF.Ceiling(rcy + r + 1));
            for (var py = y0; py < y1; py++) {
                var dy = py + 0.5f - rcy;
                var row = py * _hw;
                for (var px = x0; px < x1; px++) {
                    var dx = px + 0.5f - rcx;
                    if (dx * dx + dy * dy > r2) {
                        continue;
                    }

                    var left = dx + half;
                    var right = dx - half;
                    Color paint;
                    if (left * left + dy * dy <= half2) {
                        paint = red;
                    } else if (right * right + dy * dy <= half2) {
                        paint = blue;
                    } else {
                        paint = dy <= 0 ? red : blue;
                    }

                    _hi[row + px] = paint;
                }
            }
        }

        public void FillTrigram(float flagCx, float flagCy, float dist, float radial, bool[] broken, Color color) {
            var tx = flagCx + MathF.Cos(radial) * dist;
            var ty = flagCy + MathF.Sin(radial) * dist;
            var barLen = H * 0.18f;
            var barTh = H * 0.028f;
            var gap = H * 0.045f;
            var along = radial;
            var across = radial + MathF.PI * 0.5f;
            for (var i = 0; i < 3; i++) {
                var k = i - 1;
                var bx = tx + MathF.Cos(along) * k * gap;
                var by = ty + MathF.Sin(along) * k * gap;
                if (broken[i]) {
                    var split = barLen * 0.18f;
                    var half = (barLen - split) * 0.5f;
                    FillRotatedRect(bx - MathF.Cos(across) * (split * 0.5f + half * 0.5f), by - MathF.Sin(across) * (split * 0.5f + half * 0.5f), half, barTh, across, color);
                    FillRotatedRect(bx + MathF.Cos(across) * (split * 0.5f + half * 0.5f), by + MathF.Sin(across) * (split * 0.5f + half * 0.5f), half, barTh, across, color);
                } else {
                    FillRotatedRect(bx, by, barLen, barTh, across, color);
                }
            }
        }

        public void FillStar(float cx, float cy, float outer, Color color, float tipAngle = -MathF.PI / 2f) {
            var inner = outer * 0.382f;
            var pts = new Vector2[10];
            for (var i = 0; i < 10; i++) {
                var ang = tipAngle + i * MathF.PI / 5f;
                var r = (i & 1) == 0 ? outer : inner;
                pts[i] = new Vector2(cx + MathF.Cos(ang) * r, cy + MathF.Sin(ang) * r);
            }

            FillPolygon(pts, color);
        }

        public void FillRotatedRect(float cx, float cy, float w, float h, float angle, Color color) {
            var hx = w * 0.5f;
            var hy = h * 0.5f;
            var c = MathF.Cos(angle);
            var s = MathF.Sin(angle);
            Vector2 Corner(float lx, float ly) {
                return new Vector2(cx + lx * c - ly * s, cy + lx * s + ly * c);
            }

            FillPolygon([Corner(-hx, -hy), Corner(hx, -hy), Corner(hx, hy), Corner(-hx, hy)], color);
        }

        public void FillPolygon(Vector2[] destPts, Color color) {
            var pts = new Vector2[destPts.Length];
            var minY = _hh;
            var maxY = 0;
            for (var i = 0; i < destPts.Length; i++) {
                pts[i] = destPts[i] * _scale;
                minY = Math.Min(minY, (int)MathF.Floor(pts[i].Y));
                maxY = Math.Max(maxY, (int)MathF.Ceiling(pts[i].Y));
            }

            minY = Math.Clamp(minY, 0, _hh - 1);
            maxY = Math.Clamp(maxY, 0, _hh);
            var xs = new List<float>(pts.Length);
            for (var y = minY; y < maxY; y++) {
                var ys = y + 0.5f;
                xs.Clear();
                for (var i = 0; i < pts.Length; i++) {
                    var a = pts[i];
                    var b = pts[(i + 1) % pts.Length];
                    if (a.Y == b.Y) {
                        continue;
                    }

                    var y0 = MathF.Min(a.Y, b.Y);
                    var y1 = MathF.Max(a.Y, b.Y);
                    if (ys < y0 || ys >= y1) {
                        continue;
                    }

                    xs.Add(a.X + (ys - a.Y) / (b.Y - a.Y) * (b.X - a.X));
                }

                xs.Sort();
                var row = y * _hw;
                for (var i = 0; i + 1 < xs.Count; i += 2) {
                    var x0 = Math.Clamp((int)MathF.Ceiling(xs[i]), 0, _hw);
                    var x1 = Math.Clamp((int)MathF.Floor(xs[i + 1]) + 1, 0, _hw);
                    for (var x = x0; x < x1; x++) {
                        _hi[row + x] = color;
                    }
                }
            }
        }

        public Texture2D Bake(GraphicsDevice device) {
            var pixels = new Color[W * H];
            var s2 = _scale * _scale;
            for (var y = 0; y < H; y++) {
                for (var x = 0; x < W; x++) {
                    var r = 0;
                    var g = 0;
                    var b = 0;
                    var covered = 0;
                    for (var sy = 0; sy < _scale; sy++) {
                        var row = (y * _scale + sy) * _hw + x * _scale;
                        for (var sx = 0; sx < _scale; sx++) {
                            var p = _hi[row + sx];
                            if (p.A == 0 && p.R == 0 && p.G == 0 && p.B == 0) {
                                continue;
                            }

                            r += p.R;
                            g += p.G;
                            b += p.B;
                            covered++;
                        }
                    }

                    if (covered == 0) {
                        continue;
                    }

                    pixels[y * W + x] = new Color(
                        (byte)(r / covered),
                        (byte)(g / covered),
                        (byte)(b / covered),
                        (byte)(covered * 255 / s2));
                }
            }

            var texture = new Texture2D(device, W, H, false, SurfaceFormat.Color);
            texture.SetData(pixels);
            return texture;
        }
    }
}
