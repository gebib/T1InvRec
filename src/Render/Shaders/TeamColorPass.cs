using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Shaders;

/// <summary>
///     Engine team-color remap. Player-owned sprites (units, buildings, placement
///     ghosts, sidebar cameos) author a magenta uniform patch; this pass paints
///     those texels with the slot color and leaves the rest of the art alone.
///     Same contract as Westwood / OpenRA chroma-key: luminance stays, hue is team.
/// </summary>
public sealed class TeamColorPass : IDisposable {
    public const string ContentName = "Shaders/TeamColor";

    private readonly Dictionary<(int Source, uint Team), Texture2D> _cameos = new();

    public Effect? Effect { get; set; }

    /// <summary>True when the GPU remap shader is bound. World sprites must use this path.</summary>
    public bool Ready => Effect is not null;

    public void BeginOwned(SpriteBatch spriteBatch, Color ambient, Vector3? lightScale = null) {
        if (Effect is not null) {
            var light = DayNightCycle.Albedo(ambient).ToVector3();
            if (lightScale is { } scale) {
                light *= scale;
            }

            Effect.Parameters["Ambient"]?.SetValue(light);
            var device = spriteBatch.GraphicsDevice;
            Effect.Parameters["MatrixTransform"]?.SetValue(
                SpriteProjection(device.Viewport.Width, device.Viewport.Height, device.UseHalfPixelOffset));
        }

        DrawBatch.Begin(spriteBatch, effect: Effect);
    }

    /// <summary>
    ///     Same ortho SpriteBatch uses. Custom effects do not inherit it, so owned
    ///     sprites would land in clip space as raw pixels and disappear.
    /// </summary>
    public static Matrix SpriteProjection(int width, int height, bool halfPixelOffset = false) {
        Matrix.CreateOrthographicOffCenter(0, width, height, 0, 0, -1, out var projection);
        if (halfPixelOffset) {
            projection.M41 += -0.5f * projection.M11;
            projection.M42 += -0.5f * projection.M22;
        }

        return projection;
    }

    /// <summary>
    ///     Vertex color for an owned sprite. The shader reads RGB as the team paint
    ///     (magenta key only). Shadows use <see cref="Shadow"/>.
    /// </summary>
    public Color Paint(Color team, byte alpha = 255) {
        if (!Ready) {
            return new Color((byte)255, (byte)255, (byte)255, alpha);
        }

        return new Color(team.R, team.G, team.B, alpha);
    }

    public static Color Shadow(byte alpha = 80) {
        return new Color((byte)0, (byte)0, (byte)0, alpha);
    }

    /// <summary>
    ///     CPU remap for surfaces that are not in the world sprite pass (HUD cameos).
    ///     Same key as the shader; cached per source texture and team color.
    /// </summary>
    public Texture2D Recolor(GraphicsDevice device, Texture2D source, Color team) {
        var key = (source.GetHashCode(), team.PackedValue);
        if (_cameos.TryGetValue(key, out var cached) && !cached.IsDisposed) {
            return cached;
        }

        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        TeamColorKey.RemapPixels(pixels, team);
        var copy = new Texture2D(device, source.Width, source.Height, false, source.Format);
        copy.SetData(pixels);
        if (_cameos.Remove(key, out var stale)) {
            stale.Dispose();
        }

        _cameos[key] = copy;
        return copy;
    }

    public void ClearCameos() {
        foreach (var tex in _cameos.Values) {
            tex.Dispose();
        }

        _cameos.Clear();
    }

    public void Dispose() {
        ClearCameos();
        Effect = null;
    }
}
