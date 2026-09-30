using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Instancing;

/*
 * File: src/Render/Instancing/ViewCull.cs
 *
 * 2D AABB vs the monitor viewport. Units that fail this test never enter the
 * instance buffer — that is the memory-throughput save at the 8k/10k cap. This is not a 3D
 * frustum: IsometricCamera is a 2:1 dimetric projection onto screen pixels.
 *
 * Padding must cover the sprite (cell + shadow offset). Too tight and feet pop
 * off the edge; too loose and we upload off-screen armies.
 */

/// <summary>Allocation-free screen-space reject for instanced sprites.</summary>
public static class ViewCull {
    /// <summary>
    /// True when <paramref name="screenPos"/> (sprite foot / origin) can overlap
    /// the viewport, expanded by <paramref name="padX"/> / <paramref name="padY"/>.
    /// </summary>
    public static bool OnScreen(Vector2 screenPos, float padX, float padY, int viewportWidth, int viewportHeight) {
        return screenPos.X >= -padX
            && screenPos.X <= viewportWidth + padX
            && screenPos.Y >= -padY
            && screenPos.Y <= viewportHeight + padY;
    }

    /// <summary>Typical unit-sheet pad: one 96×80 cell at the current view scale, plus slack.</summary>
    public static void UnitPad(float viewScale, out float padX, out float padY) {
        var z = Math.Max(0.01f, viewScale);
        padX = 96f * z + 32f;
        padY = 80f * z + 48f;
    }
}
