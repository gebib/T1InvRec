using T1InvRec.Render.Camera;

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
}
