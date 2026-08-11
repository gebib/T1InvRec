using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/*
 * File: src/Render/Instancing/InstancedSpriteMesh.cs
 *
 * Stream 0: one 0–1 quad (two triangles) shared by every instance.
 * Local (0,0) is top-left, (1,1) is bottom-right, matching SpriteBatch UV.
 * Instance SizeOrigin / origin then place that quad in screen pixels.
 *
 * Distinct from UnitQuadMesh (−0.5..0.5 + world matrix) used by the unused
 * Texture2DArray path. Do not mix the two layouts.
 */

/// <summary>Static geometry buffer for <see cref="InstancedSpriteRenderer"/>.</summary>
public static class InstancedSpriteMesh {
    public static readonly QuadVertex[] Vertices = [
        new(0f, 0f, 0f, 0f),
        new(1f, 0f, 1f, 0f),
        new(1f, 1f, 1f, 1f),
        new(0f, 1f, 0f, 1f)
    ];

    public static readonly short[] Indices = [0, 1, 2, 0, 2, 3];

    public static VertexBuffer CreateVertexBuffer(GraphicsDevice device) {
        var buffer = new VertexBuffer(device, QuadVertex.VertexDeclaration, Vertices.Length, BufferUsage.WriteOnly);
        buffer.SetData(Vertices);
        return buffer;
    }

    public static IndexBuffer CreateIndexBuffer(GraphicsDevice device) {
        var buffer = new IndexBuffer(device, IndexElementSize.SixteenBits, Indices.Length, BufferUsage.WriteOnly);
        buffer.SetData(Indices);
        return buffer;
    }
}
