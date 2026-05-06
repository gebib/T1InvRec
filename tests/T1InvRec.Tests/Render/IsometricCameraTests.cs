using Microsoft.Xna.Framework;
using T1InvRec.Data.World;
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
    public void SquareGrid_ProjectsAsTwoToOneDimetric() {
        var origin = IsometricCamera.TileCenterScreen(0, 0);
        var east = IsometricCamera.TileCenterScreen(1, 0);
        var south = IsometricCamera.TileCenterScreen(0, 1);
        Assert.Equal(0f, origin.X, 3);
        Assert.Equal(32f, origin.Y, 3);
        Assert.Equal(origin.X + 64f, east.X, 3);
        Assert.Equal(origin.Y + 32f, east.Y, 3);
        Assert.Equal(origin.X - 64f, south.X, 3);
        Assert.Equal(origin.Y + 32f, south.Y, 3);
    }

    [Fact]
    public void SquareMap_ScreenAabbIsTwoToOne() {
        var (min, max) = IsometricCamera.MapScreenBounds(128, 128);
        var size = max - min;
        Assert.Equal(0f, min.Y, 3);
        Assert.Equal(2f, size.X / size.Y, 3);
        Assert.Equal(16384f, size.X, 3);
        Assert.Equal(8192f, size.Y, 3);
    }

    [Fact]
    public void SquareMap_LandDiamondTouchesAabbSides() {
        var (min, max) = IsometricCamera.MapScreenBounds(8, 8);
        var d = IsometricCamera.MapLandDiamond(8, 8);
        var midX = (min.X + max.X) * 0.5f;
        var midY = (min.Y + max.Y) * 0.5f;
        Assert.Equal(midX, d[0].X, 3);
        Assert.Equal(min.Y, d[0].Y, 3);
        Assert.Equal(max.X, d[1].X, 3);
        Assert.Equal(midY, d[1].Y, 3);
        Assert.Equal(midX, d[2].X, 3);
        Assert.Equal(max.Y, d[2].Y, 3);
        Assert.Equal(min.X, d[3].X, 3);
        Assert.Equal(midY, d[3].Y, 3);
    }

    [Fact]
    public void ScreenToTile_RoundTripsTileCenters() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(7, 9);
        var (tx, ty) = camera.ScreenToTile(640, 360, 1280, 720);
        Assert.Equal(7, tx);
        Assert.Equal(9, ty);
    }

    [Fact]
    public void WorldToScreen_MatchesTileCenter() {
        var c = IsometricCamera.TileCenterScreen(3, 4);
        var w = IsometricCamera.WorldToScreen(3 * 1024 + 512, 4 * 1024 + 512);
        Assert.Equal(c.X, w.X, 3);
        Assert.Equal(c.Y, w.Y, 3);
    }

    [Fact]
    public void ScreenPointToTileF_InvertsTileSpaceToScreen() {
        var screen = IsometricCamera.TileSpaceToScreen(12.25f, 8.75f);
        var tile = IsometricCamera.ScreenPointToTileF(screen.X, screen.Y);
        Assert.Equal(12.25f, tile.X, 3);
        Assert.Equal(8.75f, tile.Y, 3);
    }

    [Fact]
    public void VisibleTileQuad_IsRhombusInTileSpace() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var q = camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720);
        Assert.NotEqual(q[0].Y, q[1].Y);
        Assert.NotEqual(q[0].X, q[1].X);
        Assert.True(QuadArea(q) > 1f);
    }

    [Fact]
    public void VisibleTileQuad_GrowsWithLargerGameScreen() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var small = QuadArea(camera.VisibleTileQuad(0, 0, 640, 360, 640, 360));
        var large = QuadArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        Assert.True(large > small);
    }

    [Fact]
    public void VisibleTileQuad_ShrinksWhenZoomedIn() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var wide = QuadArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        camera.Zoom = 2f;
        var zoomed = QuadArea(camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720));
        Assert.True(zoomed < wide);
    }

    [Fact]
    public void PlayableLandDiamond_UsesCornerTileCenters() {
        var d = IsometricCamera.PlayableLandDiamond(0, 0, 4, 4);
        Assert.Equal(IsometricCamera.TileCenterScreen(0, 0), d[0]);
        Assert.Equal(IsometricCamera.TileCenterScreen(3, 0), d[1]);
        Assert.Equal(IsometricCamera.TileCenterScreen(3, 3), d[2]);
        Assert.Equal(IsometricCamera.TileCenterScreen(0, 3), d[3]);
        var (min, max) = IsometricCamera.PlayableScreenBounds(0, 0, 4, 4);
        var (outerMin, outerMax) = IsometricCamera.MapScreenBounds(4, 4);
        Assert.True(min.X > outerMin.X);
        Assert.True(min.Y > outerMin.Y);
        Assert.True(max.X < outerMax.X);
        Assert.True(max.Y < outerMax.Y);
    }

    [Fact]
    public void WorldBoundsView_MatchesMapLandDiamondForFullMap() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.Pan = Vector2.Zero;
        var bounds = WorldBounds.FromTiles(0, 0, 8, 8);
        var view = camera.WorldBoundsView(bounds, 1280, 720);
        var diamond = IsometricCamera.MapLandDiamond(8, 8);
        for (var i = 0; i < 4; i++) {
            var expected = camera.ScreenToView(diamond[i], 1280, 720);
            Assert.Equal(expected.X, view[i].X, 2);
            Assert.Equal(expected.Y, view[i].Y, 2);
        }
    }

    [Fact]
    public void ScreenToWorld_RoundTripsTileCenter() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(7, 9);
        var (wx, wy) = camera.ScreenToWorld(640, 360, 1280, 720);
        Assert.Equal(WorldCoords.TileCenterFixed(7), wx);
        Assert.Equal(WorldCoords.TileCenterFixed(9), wy);
    }

    [Fact]
    public void VisibleMapScreenRect_KeepsGameWindowAspectWhilePanning() {
        var camera = new IsometricCamera { Zoom = 3.45f, ResolutionScale = 1f };
        camera.LookAtTile(63, 67);
        var (min, max) = camera.VisibleMapScreenRect(0, 0, 1584, 1080, 1584, 1080);
        Assert.Equal(1584f / 1080f, (max.X - min.X) / (max.Y - min.Y), 4);
        var w = max.X - min.X;
        var h = max.Y - min.Y;
        camera.PanBy(new Vector2(220, -80));
        var (min2, max2) = camera.VisibleMapScreenRect(0, 0, 1584, 1080, 1584, 1080);
        Assert.Equal(w, max2.X - min2.X, 3);
        Assert.Equal(h, max2.Y - min2.Y, 3);
    }

    [Fact]
    public void MinimapSpace_ViewportMatchesViewAspect() {
        var dest = new Rectangle(10, 20, 200, 200);
        var space = MinimapSpace.From(dest, 128, 128);
        Assert.True(space.Fitted.Width > space.Fitted.Height);
        var camera = new IsometricCamera { Zoom = 2f, ResolutionScale = 1f };
        camera.LookAtTile(40, 40);
        var (min, max) = camera.VisibleMapScreenRect(0, 0, 1584, 1080, 1584, 1080);
        var a = space.ToMinimap(min);
        var b = space.ToMinimap(max);
        Assert.Equal(1584f / 1080f, MathF.Abs(b.X - a.X) / MathF.Abs(b.Y - a.Y), 2);
    }

    [Fact]
    public void TileQuadOnMinimap_ProjectsSquareAsDiamond() {
        var dest = new Rectangle(100, 50, 200, 200);
        var tiles = new[] { new Vector2(0.5f, 0.5f), new Vector2(99.5f, 0.5f), new Vector2(99.5f, 99.5f), new Vector2(0.5f, 99.5f) };
        var q = MinimapRenderer.TileQuadOnMinimap(dest, 100, 100, tiles);
        Assert.True(q[0].Y < q[1].Y);
        Assert.True(q[0].Y < q[3].Y);
        Assert.True(q[1].X > q[0].X);
        Assert.True(q[3].X < q[0].X);
        Assert.Equal(q[0].X, q[2].X, 1);
        Assert.Equal(q[1].Y, q[3].Y, 1);
    }

    private static float QuadArea(Vector2[] q) {
        var ab = q[1] - q[0];
        var ad = q[3] - q[0];
        return MathF.Abs(ab.X * ad.Y - ab.Y * ad.X);
    }
}
