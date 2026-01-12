using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/// <summary>
///     Per-instance stream (vertex stream 1). Layout must match <c>RtsInstancing.fx</c>:
///     four float4 rows of the world matrix (TEXCOORD1–4), tint (COLOR0), slice index (TEXCOORD5).
///     Pure value type — no references to Sim entities, so the draw thread can copy without locking the sim.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct RtsInstanceData : IVertexType {
    public Vector4 World0;
    public Vector4 World1;
    public Vector4 World2;
    public Vector4 World3;
    public Vector4 Tint;
    public float TextureSlice;
    public float Pad0;
    public float Pad1;
    public float Pad2;

    VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

    /// <summary>96 bytes: 4×16 world + 16 tint + 16 slice/pad. 16-byte aligned for the GPU.</summary>
    public static readonly VertexDeclaration VertexDeclaration = new(
        new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
        new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
        new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4),
        new VertexElement(64, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
        new VertexElement(80, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 5));

    public static RtsInstanceData From(in Matrix world, Vector4 tint, float textureSlice) {
        return new RtsInstanceData {
            World0 = new Vector4(world.M11, world.M12, world.M13, world.M14),
            World1 = new Vector4(world.M21, world.M22, world.M23, world.M24),
            World2 = new Vector4(world.M31, world.M32, world.M33, world.M34),
            World3 = new Vector4(world.M41, world.M42, world.M43, world.M44),
            Tint = tint,
            TextureSlice = textureSlice
        };
    }
}
