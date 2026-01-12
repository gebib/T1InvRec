using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/// <summary>
///     Stream 0: one static unit quad (two triangles) shared by every instance.
///     Local space is a 1×1 square centered on the origin; the instance world matrix scales it.
/// </summary>
public readonly struct QuadVertex : IVertexType {
    public readonly Vector3 Position;
    public readonly Vector2 TexCoord;

    public QuadVertex(float x, float y, float u, float v) {
        Position = new Vector3(x, y, 0f);
        TexCoord = new Vector2(u, v);
    }

    VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

    public static readonly VertexDeclaration VertexDeclaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));
}

public static class UnitQuadMesh {
    public static readonly QuadVertex[] Vertices = [
        new(-0.5f, 0.5f, 0f, 0f),
        new(0.5f, 0.5f, 1f, 0f),
        new(0.5f, -0.5f, 1f, 1f),
        new(-0.5f, -0.5f, 0f, 1f)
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
