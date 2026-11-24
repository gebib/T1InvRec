using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render.Instancing;

/*
 * File: src/Render/Instancing/InstanceData.cs
 *
 * Vertex stream 1 — one GPU instance. Must stay byte-identical to InstancedSprite.fx.
 * 64 bytes, 16-byte aligned. No object references: the draw thread copies a packed
 * array from SimSnapshot fields without touching UnitState.
 */

/// <summary>Per-instance hardware stream: transform, atlas UV, tint, dest size/origin.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct InstanceData : IVertexType {
    /// <summary>xy = screen pixels, z = rotation radians, w = layer (0 shadow, 1 body).</summary>
    public Vector4 Transform;

    /// <summary>xy = UV min, zw = UV size (atlas-normalized, not pixels).</summary>
    public Vector4 SourceRect;

    /// <summary>RGBA 0–1. Magenta key in the shader reads RGB as team paint.</summary>
    public Vector4 Color;

    /// <summary>xy = dest size in pixels (source × scale), zw = SpriteBatch-style origin in pixels.</summary>
    public Vector4 SizeOrigin;

    VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

    public const int Stride = 64;

    public static readonly VertexDeclaration VertexDeclaration = new(
        new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
        new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
        new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4));

    /// <summary>Packs a SpriteBatch-equivalent sprite into one instance record. No heap traffic.</summary>
    public static InstanceData Pack(
        Vector2 position,
        float rotation,
        Vector2 scale,
        Rectangle source,
        int atlasWidth,
        int atlasHeight,
        Color color,
        Vector2 origin,
        bool flipX,
        float layer) {
        var aw = Math.Max(1, atlasWidth);
        var ah = Math.Max(1, atlasHeight);
        var w = source.Width * scale.X;
        var h = source.Height * scale.Y;
        if (flipX) {
            w = -w;
        }

        return new InstanceData {
            Transform = new Vector4(MathF.Round(position.X), MathF.Round(position.Y), rotation, layer),
            SourceRect = new Vector4(
                source.X / (float)aw,
                source.Y / (float)ah,
                source.Width / (float)aw,
                source.Height / (float)ah),
            Color = color.ToVector4(),
            SizeOrigin = new Vector4(w, h, origin.X, origin.Y)
        };
    }
}
