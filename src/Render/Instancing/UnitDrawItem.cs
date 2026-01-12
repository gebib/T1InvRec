using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Instancing;

/// <summary>
///     CPU-side draw record. Independent of Sim entity objects so the render loop can
///     marshal a packed array without touching gameplay stores (and without heap traffic).
/// </summary>
public struct UnitDrawItem {
    public Vector2 Position;
    public float Depth;
    public float Width;
    public float Height;
    public int TextureSlice;
    public Color Tint;
}
