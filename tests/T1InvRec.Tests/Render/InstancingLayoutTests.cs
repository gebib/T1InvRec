using T1InvRec.Render.Instancing;

namespace T1InvRec.Tests.Render;

public sealed class InstancingLayoutTests {
    [Fact]
    public void InstanceStride_Is96BytesAndMatchesDeclaration() {
        Assert.Equal(96, RtsInstanceData.VertexDeclaration.VertexStride);
        Assert.Equal(6, RtsInstanceData.VertexDeclaration.GetVertexElements().Length);
    }

    [Fact]
    public void AtlasInstanceStride_Is64Bytes() {
        Assert.Equal(InstanceData.Stride, InstanceData.VertexDeclaration.VertexStride);
        Assert.Equal(4, InstanceData.VertexDeclaration.GetVertexElements().Length);
    }

    [Fact]
    public void SpriteQuad_IsUnitSquare() {
        Assert.Equal(20, QuadVertex.VertexDeclaration.VertexStride);
        Assert.Equal(4, InstancedSpriteMesh.Vertices.Length);
        Assert.Equal(6, InstancedSpriteMesh.Indices.Length);
        Assert.Equal(0f, InstancedSpriteMesh.Vertices[0].Position.X);
        Assert.Equal(1f, InstancedSpriteMesh.Vertices[2].Position.X);
    }

    [Fact]
    public void ViewCull_RejectsOffscreenFeet() {
        Assert.True(ViewCull.OnScreen(new Microsoft.Xna.Framework.Vector2(100, 100), 32, 32, 1920, 1080));
        Assert.False(ViewCull.OnScreen(new Microsoft.Xna.Framework.Vector2(-400, 100), 32, 32, 1920, 1080));
        Assert.False(ViewCull.OnScreen(new Microsoft.Xna.Framework.Vector2(100, 4000), 32, 32, 1920, 1080));
        Assert.True(ViewCull.OnScreen(new Microsoft.Xna.Framework.Vector2(-10, -10), 32, 32, 1920, 1080));
    }

    [Fact]
    public void InstancePack_MapsSourceRectToUv() {
        var packed = InstanceData.Pack(
            new Microsoft.Xna.Framework.Vector2(50, 80),
            0f,
            new Microsoft.Xna.Framework.Vector2(2f, 2f),
            new Microsoft.Xna.Framework.Rectangle(96, 80, 96, 80),
            3072,
            160,
            Microsoft.Xna.Framework.Color.White,
            new Microsoft.Xna.Framework.Vector2(48, 70),
            flipX: false,
            layer: InstancedSpriteRenderer.LayerBody);
        Assert.Equal(96 / 3072f, packed.SourceRect.X, 5);
        Assert.Equal(80 / 160f, packed.SourceRect.Y, 5);
        Assert.Equal(96 / 3072f, packed.SourceRect.Z, 5);
        Assert.Equal(80 / 160f, packed.SourceRect.W, 5);
        Assert.Equal(192f, packed.SizeOrigin.X);
        Assert.Equal(InstancedSpriteRenderer.LayerBody, packed.Transform.W);
    }

    [Fact]
    public void QuadStride_Is20Bytes() {
        Assert.Equal(20, QuadVertex.VertexDeclaration.VertexStride);
        Assert.Equal(4, UnitQuadMesh.Vertices.Length);
        Assert.Equal(6, UnitQuadMesh.Indices.Length);
    }
}
