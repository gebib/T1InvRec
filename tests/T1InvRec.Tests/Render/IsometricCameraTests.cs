using Microsoft.Xna.Framework;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Selection;

namespace T1InvRec.Tests.Render;

public sealed class IsometricCameraTests {
    [Fact]
    public void LookAtTile_PreservesZoom() {
        var camera = new IsometricCamera { Zoom = 1.6f };
        camera.LookAtTile(12, 8);
        Assert.Equal(1.6f, camera.Zoom);
    }

    [Fact]
    public void LookAtTile_PreservesZoomWhenZoomedOut() {
        var camera = new IsometricCamera { Zoom = 0.45f };
        camera.LookAtTile(4, 4);
        Assert.Equal(0.45f, camera.Zoom);
    }

    [Fact]
    public void ViewScale_MultipliesUserZoomByResolutionScale() {
        var camera = new IsometricCamera { Zoom = 1.2f, ResolutionScale = 2f };
        Assert.Equal(2.4f, camera.ViewScale, 5);
    }

    [Fact]
    public void VisibleTileQuad_IsParallelogramNotTrapezoid() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var q = camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720);
        var top = Vector2.Distance(q[0], q[1]);
        var bottom = Vector2.Distance(q[3], q[2]);
        var left = Vector2.Distance(q[0], q[3]);
        var right = Vector2.Distance(q[1], q[2]);
        Assert.Equal(top, bottom, 3);
        Assert.Equal(left, right, 3);
        Assert.NotEqual(q[0].Y, q[1].Y, 3);
    }

    [Fact]
    public void VisibleTileQuad_GrowsWithLargerGameScreen() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var small = ParallelogramArea(camera.VisibleTileQuad(0, 0, 640, 360, 640, 360));
        var large = ParallelogramArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        Assert.True(large > small);
    }

    [Fact]
    public void VisibleTileQuad_ShrinksWhenZoomedIn() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var wide = ParallelogramArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        camera.Zoom = 2f;
        var zoomed = ParallelogramArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        Assert.True(zoomed < wide);
    }

    [Fact]
    public void TileQuadOnMinimap_MapsTileCornersIntoDest() {
        var dest = new Rectangle(100, 50, 200, 200);
        var tiles = new[] { new Vector2(0, 0), new Vector2(50, 0), new Vector2(50, 50), new Vector2(0, 50) };
        var q = MinimapRenderer.TileQuadOnMinimap(dest, 100, 100, tiles);
        Assert.Equal(new Vector2(100, 50), q[0]);
        Assert.Equal(new Vector2(200, 50), q[1]);
        Assert.Equal(new Vector2(200, 150), q[2]);
        Assert.Equal(new Vector2(100, 150), q[3]);
    }

    private static float ParallelogramArea(Vector2[] q) {
        var ab = q[1] - q[0];
        var ad = q[3] - q[0];
        return MathF.Abs(ab.X * ad.Y - ab.Y * ad.X);
    }
}
