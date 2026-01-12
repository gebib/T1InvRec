using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Render.Instancing;

namespace T1InvRec.Render;

/// <summary>
///     Match world draw. Units go through GPU instancing + Texture2DArray — never SpriteBatch.
///     HUD chrome stays in <c>T1InvRec.UI</c>.
/// </summary>
public sealed class WorldRenderer : IDisposable {
    private readonly InstancedUnitRenderer _units;
    private readonly UnitDrawItem[] _items;

    public WorldRenderer(GraphicsDevice device, Effect? instancingEffect, int capacity = InstancedUnitRenderer.DefaultCapacity) {
        _units = new InstancedUnitRenderer(device, instancingEffect, capacity);
        _items = new UnitDrawItem[capacity];
    }

    public InstancedUnitRenderer Units => _units;
    public UnitDrawItem[] Items => _items;

    public void Draw(in Matrix viewProjection, int unitCount) {
        _units.Upload(_items, unitCount);
        _units.Draw(in viewProjection);
    }

    public void Dispose() {
        _units.Dispose();
    }
}
