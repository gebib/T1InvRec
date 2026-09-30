using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Render.Sprites;

namespace T1InvRec.Render.Instancing;

/*
 * File: src/Render/Instancing/InstancedSpriteRenderer.cs
 *
 * Live 8k/10k unit path (ADR 0004). One static quad (stream 0) + a discard-mapped DynamicVertexBuffer
 * of InstanceData (stream 1). GraphicsDevice.DrawInstancedPrimitives — no SpriteBatch.
 *
 * DrawSprite writes the next slot by index. Flush:
 *   1. Shadows (layer 0) grouped by atlas — sit under everything.
 *   2. Bodies (layer 1) sorted by screen Y, then consecutive atlas runs.
 *
 * Multiple atlases = multiple instanced draw calls (dozens), not one SpriteBatch per unit
 * sprites. Texture2DArray is the unused experiment in InstancedUnitRenderer;
 * DesktopGL ps_3_0 cannot sample arrays, so atlas UV slicing is the product path.
 */

/// <summary>Allocation-free hardware-instanced 2D sprite pipeline.</summary>
public sealed class InstancedSpriteRenderer : IDisposable {
    public const int DefaultCapacity = 22_000;
    public const string EffectContentName = "Shaders/InstancedSprite";
    public const float LayerShadow = 0f;
    public const float LayerBody = 1f;

    private readonly GraphicsDevice _device;
    private readonly Effect? _effect;
    private readonly VertexBuffer _quad;
    private readonly IndexBuffer _indices;
    private readonly DynamicVertexBuffer _instanceBuffer;
    private readonly InstanceData[] _written;
    private readonly Texture2D[] _atlases;
    private readonly int[] _order;
    private readonly InstanceData[] _packed;
    private readonly VertexBufferBinding[] _bindings;
    private readonly ByScreenY _byY = new();
    private int _count;

    public InstancedSpriteRenderer(GraphicsDevice device, Effect? effect, int capacity = DefaultCapacity) {
        _device = device;
        _effect = effect;
        Capacity = Math.Max(1, capacity);
        _quad = InstancedSpriteMesh.CreateVertexBuffer(device);
        _indices = InstancedSpriteMesh.CreateIndexBuffer(device);
        _instanceBuffer = new DynamicVertexBuffer(device, InstanceData.VertexDeclaration, Capacity, BufferUsage.WriteOnly);
        _written = new InstanceData[Capacity];
        _atlases = new Texture2D[Capacity];
        _order = new int[Capacity];
        _packed = new InstanceData[Capacity];
        _bindings = [
            new VertexBufferBinding(_quad, 0, 0),
            new VertexBufferBinding(_instanceBuffer, 0, 1)
        ];
        _byY.Data = _written;
    }

    public int Capacity { get; }
    public int Count => _count;
    public bool CanDraw => _effect is not null;
    public bool HasRoom(int extra) => extra > 0 && _count + extra <= Capacity;

    /// <summary>Start a new frame. Does not touch the GPU.</summary>
    public void Begin() {
        _count = 0;
    }

    /// <summary>
    /// Append one sprite. Origin defaults to the unit-sheet foot
    /// (<see cref="WorldSprite.CellOrigin"/>). No lists, no heap.
    /// </summary>
    public void DrawSprite(
        Texture2D atlas,
        Vector2 position,
        float rotation,
        Vector2 scale,
        Rectangle sourceRect,
        Color color) {
        DrawSprite(
            atlas,
            position,
            rotation,
            scale,
            sourceRect,
            color,
            WorldSprite.CellOrigin(sourceRect.Width, sourceRect.Height),
            flipX: false,
            LayerBody);
    }

    /// <summary>Full SpriteBatch-equivalent write, including origin, flip, and shadow/body layer.</summary>
    public void DrawSprite(
        Texture2D atlas,
        Vector2 position,
        float rotation,
        Vector2 scale,
        Rectangle sourceRect,
        Color color,
        Vector2 origin,
        bool flipX,
        float layer) {
        if (_count >= Capacity || atlas is null || atlas.IsDisposed) {
            return;
        }

        var i = _count;
        _atlases[i] = atlas;
        _written[i] = InstanceData.Pack(
            position, rotation, scale, sourceRect, atlas.Width, atlas.Height, color, origin, flipX, layer);
        _count = i + 1;
    }

    /// <summary>
    /// Stream packed instances with SetDataOptions.Discard and issue one
    /// DrawInstancedPrimitives per consecutive atlas run.
    /// </summary>
    public void Flush(in Matrix viewProjection, Vector3 ambient) {
        if (_effect is null || _count <= 0) {
            _count = 0;
            return;
        }

        _effect.Parameters["ViewProjection"]?.SetValue(viewProjection);
        _effect.Parameters["Ambient"]?.SetValue(ambient);

        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _device.SetVertexBuffers(_bindings);
        _device.Indices = _indices;

        DrawLayer(LayerShadow, sortByY: false);
        DrawLayer(LayerBody, sortByY: true);
        _count = 0;
    }

    private void DrawLayer(float layer, bool sortByY) {
        var n = CollectLayer(layer);
        if (n <= 0) {
            return;
        }

        if (sortByY) {
            _byY.Data = _written;
            Array.Sort(_order, 0, n, _byY);
        }

        var runAt = 0;
        var runTex = _atlases[_order[0]];
        for (var i = 1; i <= n; i++) {
            var same = i < n && ReferenceEquals(_atlases[_order[i]], runTex);
            if (same) {
                continue;
            }

            EmitRun(runAt, i - runAt, runTex);
            if (i < n) {
                runAt = i;
                runTex = _atlases[_order[i]];
            }
        }
    }

    private int CollectLayer(float layer) {
        var n = 0;
        for (var i = 0; i < _count; i++) {
            if (Math.Abs(_written[i].Transform.W - layer) > 0.5f) {
                continue;
            }

            _order[n++] = i;
        }

        return n;
    }

    private void EmitRun(int orderStart, int runLength, Texture2D atlas) {
        if (runLength <= 0 || atlas is null || atlas.IsDisposed) {
            return;
        }

        for (var i = 0; i < runLength; i++) {
            _packed[i] = _written[_order[orderStart + i]];
        }

        _instanceBuffer.SetData(_packed, 0, runLength, SetDataOptions.Discard);
        _effect!.Parameters["SpriteTexture"]?.SetValue(atlas);
        foreach (var pass in _effect.CurrentTechnique.Passes) {
            pass.Apply();
            _device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, 2, runLength);
        }
    }

    public void Dispose() {
        _instanceBuffer.Dispose();
        _quad.Dispose();
        _indices.Dispose();
    }

    private sealed class ByScreenY : IComparer<int> {
        public InstanceData[] Data = [];

        public int Compare(int a, int b) {
            return Data[a].Transform.Y.CompareTo(Data[b].Transform.Y);
        }
    }
}
