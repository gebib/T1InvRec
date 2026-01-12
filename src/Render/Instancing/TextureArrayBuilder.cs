using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/// <summary>
///     Builds a <see cref="Texture2D"/> array so each unit frame is its own slice.
///     Slices avoid atlas bleeding and mip-map seams when the isometric camera zooms.
/// </summary>
public static class TextureArrayBuilder {
    public static Texture2D CreateWhitePlaceholder(GraphicsDevice device, int sliceCount, int size = 16) {
        var slices = Math.Max(1, sliceCount);
        var array = new Texture2D(device, size, size, false, SurfaceFormat.Color, slices);
        var pixels = new Color[size * size];
        Array.Fill(pixels, Color.White);
        for (var slice = 0; slice < slices; slice++) {
            array.SetData(0, slice, null, pixels, 0, pixels.Length);
        }

        return array;
    }

    public static Texture2D FromSameSizeFrames(GraphicsDevice device, Texture2D[] frames) {
        if (frames.Length == 0) {
            throw new ArgumentException("Need at least one frame.", nameof(frames));
        }

        var width = frames[0].Width;
        var height = frames[0].Height;
        var array = new Texture2D(device, width, height, false, SurfaceFormat.Color, frames.Length);
        var pixels = new Color[width * height];
        for (var slice = 0; slice < frames.Length; slice++) {
            if (frames[slice].Width != width || frames[slice].Height != height) {
                throw new InvalidOperationException("Texture2DArray slices must share width and height.");
            }

            frames[slice].GetData(pixels);
            array.SetData(0, slice, null, pixels, 0, pixels.Length);
        }

        return array;
    }
}
