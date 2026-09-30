using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/// <summary>
///     8k/10k-unit path: one static quad (stream 0) + a discard-mapped instance buffer (stream 1),
///     drawn with <see cref="GraphicsDevice.DrawInstancedPrimitives"/>. Bypasses SpriteBatch.
///     All scratch arrays are allocated at construction; Upload/Draw do not hit the heap.
/// </summary>
public sealed class InstancedUnitRenderer : IDisposable {
    public const int DefaultCapacity = 10_000;
    public const string EffectContentName = "Shaders/RtsInstancing";

    private readonly GraphicsDevice _device;
    private readonly Effect? _effect;
    private readonly VertexBuffer _quad;
    private readonly IndexBuffer _indices;
    private readonly DynamicVertexBuffer _instances;
    private readonly RtsInstanceData[] _scratch;
    private readonly VertexBufferBinding[] _bindings;
    private Texture2D _slices;
    private int _count;
    private bool _ownsSlices;

    public InstancedUnitRenderer(GraphicsDevice device, Effect? effect, int capacity = DefaultCapacity) {
        _device = device;
        _effect = effect;
        Capacity = Math.Max(1, capacity);
        _quad = UnitQuadMesh.CreateVertexBuffer(device);
        _indices = UnitQuadMesh.CreateIndexBuffer(device);
        _instances = new DynamicVertexBuffer(device, RtsInstanceData.VertexDeclaration, Capacity, BufferUsage.WriteOnly);
        _scratch = new RtsInstanceData[Capacity];
        _bindings = [
            new VertexBufferBinding(_quad, 0, 0),
            new VertexBufferBinding(_instances, 0, 1)
        ];
        _slices = TextureArrayBuilder.CreateWhitePlaceholder(device, 1);
        _ownsSlices = true;
    }

    public int Capacity { get; }
    public int Count => _count;
    public bool CanDraw => _effect is not null;

    public void SetTextureArray(Texture2D array, bool takeOwnership = false) {
        if (_ownsSlices) {
            _slices.Dispose();
        }

        _slices = array;
        _ownsSlices = takeOwnership;
    }

    /// <summary>
    ///     Copies <paramref name="items"/> into the instance stream. Call from the render thread
    ///     with a snapshot array — never with live Sim objects.
    /// </summary>
    public void Upload(UnitDrawItem[] items, int count) {
        _count = Math.Clamp(count, 0, Math.Min(items.Length, Capacity));
        for (var i = 0; i < _count; i++) {
            ref readonly var item = ref items[i];
            var world = Matrix.CreateScale(item.Width, item.Height, 1f)
                        * Matrix.CreateTranslation(item.Position.X, item.Position.Y, item.Depth);
            _scratch[i] = RtsInstanceData.From(in world, item.Tint.ToVector4(), item.TextureSlice);
        }

        if (_count > 0) {
            _instances.SetData(_scratch, 0, _count, SetDataOptions.Discard);
        }
    }

    public void Draw(in Matrix viewProjection) {
        if (_effect is null || _count <= 0) {
            return;
        }

        _effect.Parameters["ViewProjection"]?.SetValue(viewProjection);
        _effect.Parameters["UnitTextures"]?.SetValue(_slices);

        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _device.SetVertexBuffers(_bindings);
        _device.Indices = _indices;

        foreach (var pass in _effect.CurrentTechnique.Passes) {
            pass.Apply();
            _device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, 2, _count);
        }
    }

    public void Dispose() {
        if (_ownsSlices) {
            _slices.Dispose();
        }

        _instances.Dispose();
        _quad.Dispose();
        _indices.Dispose();
    }
}
