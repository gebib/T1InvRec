using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiEngineTests {
    [Fact]
    public void Snap_RoundsToIntegerPixels() {
        var point = UiSnap.Point(new Vector2(10.4f, 11.6f));
        Assert.Equal(new Vector2(10f, 12f), point);
        var rect = UiSnap.Rect(new Rectangle(1, 2, 3, 4));
        Assert.Equal(new Rectangle(1, 2, 3, 4), rect);
    }

    [Fact]
    public void ControlTint_LockedWinsOverHover() {
        var state = UiControlTint.Resolve(locked: true, disabled: false, pressed: false, hover: true);
        Assert.Equal(UiControlState.Locked, state);
        Assert.Equal(UiControlTint.Locked, UiControlTint.For(state));
    }

    [Fact]
    public void TableGrid_LobbyLayout_DoesNotAllocateWhenRowCountChanges() {
        var grid = new UiTableGrid(448, 168, 204, 44, 8, 260, 80, 72, 200, 148);
        grid.SetHeader(0, "Player");
        grid.SetVisibleRows(8);
        _ = grid.Cell(0, 0);
        _ = grid.Row(1);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 2; i <= 8; i++) {
            grid.SetVisibleRows(i);
            _ = grid.Header(0);
            _ = grid.Cell(i - 1, 4);
            _ = grid.Row(i - 1);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated < 64, $"layout allocated {allocated} bytes");
        Assert.Equal(8, grid.VisibleRows);
        Assert.Equal(760, grid.Width);
    }

    [Fact]
    public void TableGrid_CellsSitInParentRelativeColumns() {
        var grid = new UiTableGrid(100, 10, 40, 20, 2, 50, 50);
        var parent = new UiPanel { LocalBounds = new Rectangle(0, 0, 1920, 1080) };
        parent.AddChild(grid);
        Assert.Equal(100, grid.WorldBounds.X);
        Assert.Equal(104, grid.Cell(0, 0).X);
        Assert.Equal(154, grid.Cell(0, 1).X);
    }

    [Fact]
    public void Typeface_PixelSize_IsIntegerAndClamped() {
        Assert.Equal(14, UiTypeface.PixelSize(0.45f));
        Assert.Equal(14, UiTypeface.PixelSize(0.5f));
        Assert.Equal(16, UiTypeface.PixelSize(UiType.Small));
        Assert.Equal(18, UiTypeface.PixelSize(UiType.Body));
        Assert.Equal(20, UiTypeface.PixelSize(UiType.Callout));
        Assert.Equal(24, UiTypeface.PixelSize(UiType.Label));
        Assert.Equal(28, UiTypeface.PixelSize(UiType.Title));
        Assert.Equal(14, UiTypeface.PixelSize(0.1f));
        Assert.Equal(72, UiTypeface.PixelSize(10f));
    }

    [Fact]
    public void Typeface_TrackingAndLineBox_FollowEmKnobs() {
        Assert.Equal((int)UiType.ReferenceSize, UiTypeface.PixelSize(1f));
        Assert.Equal(UiType.SampleSize, UiTypeface.PixelSize(UiType.Caption));
        Assert.Equal(UiType.SampleLineHeight, UiTypeface.LineBox(UiType.Caption), 3);
        Assert.Equal(UiType.SampleSize * UiType.TrackingEm, UiTypeface.TrackingPixels(UiType.Caption), 3);
        Assert.Equal(UiTypeface.PixelSize(1f) * UiType.TrackingEm, UiTypeface.TrackingPixels(1f), 3);
        Assert.Equal(UiTypeface.PixelSize(1f) * UiType.LineHeightEm, UiTypeface.LineBox(1f), 3);
    }

    [Fact]
    public void Typeface_Measure_InsertsTrackingBetweenGlyphs() {
        using var face = UiTypeface.Load();
        const string sample = "WAVE";
        var tight = face.Font(UiType.Caption).MeasureString(sample).X;
        var spaced = face.Measure(sample, UiType.Caption).X;
        var gaps = sample.Length - 1;
        Assert.True(spaced > tight);
        Assert.Equal(tight + gaps * UiTypeface.TrackingPixels(UiType.Caption), spaced, 1);
    }
}
