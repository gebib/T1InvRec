using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Shaders;

/// <summary>
///     C&amp;C-style magenta key: authored (R,0,B) patches remap to the player color,
///     keeping the texel brightness as shading.
/// </summary>
public static class TeamColorKey {
    public static bool IsKey(byte r, byte g, byte b) {
        return g < 40 && r > 72 && b > 72 && Math.Abs(r - b) < 40;
    }

    public static Color Remap(Color texel, Color team) {
        if (texel.A == 0 || !IsKey(texel.R, texel.G, texel.B)) {
            return texel;
        }

        var shade = Math.Max(texel.R, texel.B) / 255f;
        return new Color(
            (byte)Math.Clamp((int)(team.R * shade), 0, 255),
            (byte)Math.Clamp((int)(team.G * shade), 0, 255),
            (byte)Math.Clamp((int)(team.B * shade), 0, 255),
            texel.A);
    }

    public static void RemapPixels(Color[] pixels, Color team) {
        for (var i = 0; i < pixels.Length; i++) {
            pixels[i] = Remap(pixels[i], team);
        }
    }
}
