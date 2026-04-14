using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiCoverageTests {
    [Fact]
    public void StrokePixels_AreATent_TransparentAtEdges() {
        var pixels = UiCoverage.StrokePixels();
        Assert.Equal(UiCoverage.StrokeHeight, pixels.Length);
        Assert.True(pixels[0].A < 40);
        Assert.True(pixels[^1].A < 40);
        var mid = pixels[pixels.Length / 2];
        Assert.True(mid.A > 200);
        Assert.Equal(mid.R, mid.A);
    }

    [Fact]
    public void DiscPixels_AreRound_CornersStayClear() {
        var size = 16;
        var pixels = UiCoverage.DiscPixels(size);
        Assert.Equal(0, pixels[0].A);
        Assert.Equal(0, pixels[size - 1].A);
        Assert.Equal(0, pixels[(size - 1) * size].A);
        var mid = pixels[(size / 2) * size + size / 2];
        Assert.Equal(byte.MaxValue, mid.A);
    }

    [Fact]
    public void DownsampleArea_AveragesACheckerboard() {
        var src = new Color[] {
            new(255, 255, 255, 255), new(0, 0, 0, 0),
            new(0, 0, 0, 0), new(255, 255, 255, 255)
        };
        var dest = UiMippedTexture.DownsampleArea(src, 2, 2, 1, 1);
        Assert.Single(dest);
        Assert.Equal(127, dest[0].R);
        Assert.Equal(127, dest[0].A);
    }
}
