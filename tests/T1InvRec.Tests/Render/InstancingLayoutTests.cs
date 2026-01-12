using T1InvRec.Render.Instancing;

namespace T1InvRec.Tests.Render;

public sealed class InstancingLayoutTests {
    [Fact]
    public void InstanceStride_Is96BytesAndMatchesDeclaration() {
        Assert.Equal(96, RtsInstanceData.VertexDeclaration.VertexStride);
        Assert.Equal(6, RtsInstanceData.VertexDeclaration.GetVertexElements().Length);
    }

    [Fact]
    public void QuadStride_Is20Bytes() {
        Assert.Equal(20, QuadVertex.VertexDeclaration.VertexStride);
        Assert.Equal(4, UnitQuadMesh.Vertices.Length);
        Assert.Equal(6, UnitQuadMesh.Indices.Length);
    }
}
