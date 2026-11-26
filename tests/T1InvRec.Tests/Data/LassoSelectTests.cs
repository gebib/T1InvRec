using T1InvRec.Data.Gameplay;

namespace T1InvRec.Tests.Data;

public sealed class LassoSelectTests {
    [Fact]
    public void Closed_AddsStraightChordOnOpenStroke() {
        var open = new List<FormationLine.Point> {
            new(0, 0),
            new(100, 0),
            new(100, 80)
        };
        var closed = LassoSelect.Closed(open);
        Assert.Equal(4, closed.Count);
        Assert.Equal(open[0].X, closed[^1].X);
        Assert.Equal(open[0].Y, closed[^1].Y);
    }

    [Fact]
    public void Closed_DoesNotDuplicateWhenAlreadyClosed() {
        var square = new List<FormationLine.Point> {
            new(0, 0),
            new(10, 0),
            new(10, 10),
            new(0, 10),
            new(0, 0)
        };
        var closed = LassoSelect.Closed(square);
        Assert.Equal(square.Count, closed.Count);
    }

    [Fact]
    public void Contains_HalfCircleChordSelectsInterior() {
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(50, -80),
            new(100, 0)
        };
        Assert.True(LassoSelect.CanSelect(poly));
        Assert.True(LassoSelect.Contains(poly, 50, -20));
        Assert.False(LassoSelect.Contains(poly, 50, 40));
        Assert.False(LassoSelect.Contains(poly, 200, 0));
    }

    [Fact]
    public void Contains_SquarePicksInsideNotOutside() {
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(200, 0),
            new(200, 200),
            new(0, 200)
        };
        Assert.True(LassoSelect.Contains(poly, 100, 100));
        Assert.False(LassoSelect.Contains(poly, -10, 100));
        Assert.False(LassoSelect.Contains(poly, 100, 300));
    }
}
