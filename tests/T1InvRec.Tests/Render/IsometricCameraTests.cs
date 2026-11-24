using Microsoft.Xna.Framework;
using T1InvRec.Data.Definitions;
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
    public void SnapSprite_LandsOnIntegerPixels() {
        var snapped = IsometricCamera.SnapSprite(new Vector2(100.4f, 50.6f));
        Assert.Equal(100f, snapped.X);
        Assert.Equal(51f, snapped.Y);
        var unit = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f, Pan = new Vector2(0.3f, 0.7f) };
        var view = unit.UnitToView(16, 32, 1280, 720);
        Assert.Equal(MathF.Round(view.X), view.X);
        Assert.Equal(MathF.Round(view.Y), view.Y);
    }

    [Fact]
    public void SquareGrid_PacksAsRectangularField() {
        var origin = IsometricCamera.TileCenterScreen(0, 0);
        var east = IsometricCamera.TileCenterScreen(1, 0);
        var south = IsometricCamera.TileCenterScreen(0, 1);
        Assert.Equal(32f, origin.X, 3);
        Assert.Equal(16f, origin.Y, 3);
        Assert.Equal(origin.X + 64f, east.X, 3);
        Assert.Equal(origin.Y, east.Y, 3);
        Assert.Equal(origin.X, south.X, 3);
        Assert.Equal(origin.Y + 32f, south.Y, 3);
    }

    [Fact]
    public void SquareMap_ScreenAabbIsTwoToOneRectangle() {
        var (min, max) = IsometricCamera.MapScreenBounds(128, 128);
        var size = max - min;
        Assert.Equal(2f, size.X / size.Y, 3);
        Assert.Equal(8256f, size.X, 3);
        Assert.Equal(4128f, size.Y, 3);
    }

    [Fact]
    public void SquareMap_LandRectMatchesAabbCorners() {
        var (min, max) = IsometricCamera.MapScreenBounds(8, 8);
        var r = IsometricCamera.MapLandRect(8, 8);
        Assert.Equal(min.X, r[0].X, 3);
        Assert.Equal(min.Y, r[0].Y, 3);
        Assert.Equal(max.X, r[1].X, 3);
        Assert.Equal(min.Y, r[1].Y, 3);
        Assert.Equal(max.X, r[2].X, 3);
        Assert.Equal(max.Y, r[2].Y, 3);
        Assert.Equal(min.X, r[3].X, 3);
        Assert.Equal(max.Y, r[3].Y, 3);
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
    public void VisibleTileQuad_IsRectangleInTileSpace() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.LookAtTile(32, 32);
        var q = camera.VisibleTileQuad(0, 0, 1280, 720, 1280, 720);
        Assert.Equal(q[0].Y, q[1].Y, 3);
        Assert.Equal(q[0].X, q[3].X, 3);
        Assert.True(q[1].X > q[0].X);
        Assert.True(q[2].Y > q[1].Y);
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
    public void PlayableLandRect_UsesCornerTileCenters() {
        var d = IsometricCamera.PlayableLandRect(0, 0, 4, 4);
        Assert.Equal(IsometricCamera.TileCenterScreen(0, 0).X, d[0].X, 3);
        Assert.Equal(IsometricCamera.TileCenterScreen(0, 0).Y, d[0].Y, 3);
        Assert.Equal(IsometricCamera.TileCenterScreen(3, 3).X, d[2].X, 3);
        Assert.Equal(IsometricCamera.TileCenterScreen(3, 3).Y, d[2].Y, 3);
        var (min, max) = IsometricCamera.PlayableScreenBounds(0, 0, 4, 4);
        var (outerMin, outerMax) = IsometricCamera.MapScreenBounds(4, 4);
        Assert.True(min.X > outerMin.X);
        Assert.True(min.Y > outerMin.Y);
        Assert.True(max.X < outerMax.X);
        Assert.True(max.Y < outerMax.Y);
    }

    [Fact]
    public void WorldBoundsView_IsAxisAlignedRectangle() {
        var camera = new IsometricCamera { Zoom = 1f, ResolutionScale = 1f };
        camera.Pan = Vector2.Zero;
        var bounds = WorldBounds.FromTiles(0, 0, 8, 8);
        var view = camera.WorldBoundsView(bounds, 1280, 720);
        Assert.Equal(view[0].Y, view[1].Y, 2);
        Assert.Equal(view[2].Y, view[3].Y, 2);
        Assert.Equal(view[0].X, view[3].X, 2);
        Assert.Equal(view[1].X, view[2].X, 2);
        Assert.True(view[1].X > view[0].X);
        Assert.True(view[3].Y > view[0].Y);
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
    public void TileQuadOnMinimap_ProjectsSquareAsRectangle() {
        var dest = new Rectangle(100, 50, 200, 200);
        var tiles = new[] { new Vector2(0.5f, 0.5f), new Vector2(99.5f, 0.5f), new Vector2(99.5f, 99.5f), new Vector2(0.5f, 99.5f) };
        var q = MinimapRenderer.TileQuadOnMinimap(dest, 100, 100, tiles);
        Assert.Equal(q[0].Y, q[1].Y, 1);
        Assert.Equal(q[0].X, q[3].X, 1);
        Assert.True(q[1].X > q[0].X);
        Assert.True(q[2].Y > q[1].Y);
        Assert.True(MathF.Abs(q[1].X - q[0].X) > MathF.Abs(q[2].Y - q[1].Y));
    }

    [Fact]
    public void ScrollScreenBounds_RunsThroughEdgeTileCenters() {
        var (innerMin, innerMax) = IsometricCamera.ScrollScreenBounds(64, 64);
        Assert.Equal(IsometricCamera.TileCenterScreen(0, 0), innerMin);
        Assert.Equal(IsometricCamera.TileCenterScreen(63, 63), innerMax);
        var (outerMin, outerMax) = IsometricCamera.MapScreenBounds(64, 64);
        Assert.True(innerMin.X > outerMin.X);
        Assert.True(innerMin.Y > outerMin.Y);
        Assert.True(innerMax.X < outerMax.X);
        Assert.True(innerMax.Y < outerMax.Y);
    }

    [Fact]
    public void MinimapSpace_DefaultFitsScrollLimit() {
        var dest = new Rectangle(0, 0, 200, 200);
        var bound = MinimapSpace.From(dest, 64, 64, panUnbound: false);
        var unbound = MinimapSpace.From(dest, 64, 64, panUnbound: true);
        var (scrollMin, _) = IsometricCamera.ScrollScreenBounds(64, 64);
        var (outerMin, _) = IsometricCamera.MapScreenBounds(64, 64);
        Assert.Equal(scrollMin.X, bound.MapMin.X, 3);
        Assert.Equal(outerMin.X, unbound.MapMin.X, 3);
        Assert.True(bound.MapMin.X > unbound.MapMin.X);
    }

    [Fact]
    public void ClampToMap_KeepsWindowInsideScrollLimit() {
        var camera = new IsometricCamera { Zoom = 0.2f, ResolutionScale = 1f };
        camera.LookAtTile(0, 0);
        camera.ClampToMap(64, 64, 1280, 720);
        var (pmin, pmax) = IsometricCamera.ScrollScreenBounds(64, 64);
        var (vmin, vmax) = camera.VisibleMapScreenRect(0, 0, 1280, 720, 1280, 720);
        Assert.True(vmin.X >= pmin.X - 0.5f);
        Assert.True(vmin.Y >= pmin.Y - 0.5f);
        Assert.True(vmax.X <= pmax.X + 0.5f);
        Assert.True(vmax.Y <= pmax.Y + 0.5f);
        Assert.True(camera.Zoom > 0.2f);
        Assert.Equal(pmin.X, vmin.X, 1);
        Assert.Equal(pmin.Y, vmin.Y, 1);
    }

    [Fact]
    public void ClampToMap_UsesScrollLimitNotAuthoredPlayable() {
        var map = new MapDef { Width = 48, Height = 48, PlayableX = 2, PlayableY = 2, PlayableW = 44, PlayableH = 44 };
        var camera = new IsometricCamera { Zoom = 0.2f, ResolutionScale = 1f };
        camera.LookAtTile(0, 0);
        camera.ClampToMap(map, 1280, 720);
        var (pmin, pmax) = IsometricCamera.ScrollScreenBounds(48, 48);
        var (vmin, vmax) = camera.VisibleMapScreenRect(0, 0, 1280, 720, 1280, 720);
        Assert.True(vmin.X >= pmin.X - 0.5f);
        Assert.True(vmax.X <= pmax.X + 0.5f);
        Assert.True(vmin.Y >= pmin.Y - 0.5f);
        Assert.True(vmax.Y <= pmax.Y + 0.5f);
    }

    [Fact]
    public void ClampToMap_PanUnbound_UsesOuterLandRect() {
        var map = new MapDef { Width = 64, Height = 64, PlayableX = 4, PlayableY = 4, PlayableW = 56, PlayableH = 56 };
        var camera = new IsometricCamera { Zoom = 1.5f, ResolutionScale = 1f };
        camera.LookAtTile(0, 0);
        camera.ClampToMap(map, 1280, 720, panUnbound: true);
        var (outerMin, outerMax) = IsometricCamera.MapScreenBounds(64, 64);
        var (scrollMin, _) = IsometricCamera.ScrollScreenBounds(64, 64);
        var (vmin, vmax) = camera.VisibleMapScreenRect(0, 0, 1280, 720, 1280, 720);
        Assert.Equal(outerMin.X, vmin.X, 1);
        Assert.Equal(outerMin.Y, vmin.Y, 1);
        Assert.True(vmin.X < scrollMin.X);
        Assert.True(vmax.X <= outerMax.X + 0.5f);
        Assert.True(vmax.Y <= outerMax.Y + 0.5f);
    }

    [Fact]
    public void ClampToMap_FullWindowTouchesEdgeTileCentersAtFarCorner() {
        var map = new MapDef { Width = 96, Height = 96 };
        var camera = new IsometricCamera { Zoom = 1.5f, ResolutionScale = 1f };
        camera.LookAtTile(95, 95);
        camera.ClampToMap(map, 1280, 720);
        var (_, pmax) = IsometricCamera.ScrollScreenBounds(96, 96);
        var (_, vmax) = camera.VisibleMapScreenRect(0, 0, 1280, 720, 1280, 720);
        Assert.Equal(pmax.X, vmax.X, 1);
        Assert.Equal(pmax.Y, vmax.Y, 1);
    }

    private static float QuadArea(Vector2[] q) {
        var ab = q[1] - q[0];
        var ad = q[3] - q[0];
        return MathF.Abs(ab.X * ad.Y - ab.Y * ad.X);
    }
}
