using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;

namespace T1InvRec.Tests.Data;

public sealed class MapDefTests {
    [Fact]
    public void TileAt_StampsDirtWaterAndTrees() {
        var map = new MapDef {
            Width = 16,
            Height = 16,
            DirtRects = [new MapRectDef { X = 2, Y = 2, W = 4, H = 3 }],
            WaterRects = [new MapRectDef { X = 0, Y = 12, W = 16, H = 4 }],
            BlockedTiles = [new MapCellDef { X = 8, Y = 8 }, new MapCellDef { X = 1, Y = 13 }]
        };

        Assert.Equal('G', map.TileAt(0, 0));
        Assert.Equal('D', map.TileAt(3, 3));
        Assert.Equal('T', map.TileAt(8, 8));
        Assert.Equal('W', map.TileAt(1, 13));
    }

    [Fact]
    public void LandCell_TreatsDirtAsWalkableGround() {
        var map = new MapDef {
            Width = 8,
            Height = 8,
            DirtRects = [new MapRectDef { X = 1, Y = 1, W = 2, H = 2 }],
            WaterRects = [new MapRectDef { X = 0, Y = 6, W = 8, H = 2 }]
        };

        Assert.Equal((1, 1), map.LandCell(1, 1));
        var (lx, ly) = map.LandCell(2, 7);
        Assert.NotEqual('W', map.TileAt(lx, ly));
        Assert.NotEqual('T', map.TileAt(lx, ly));
    }

    [Fact]
    public void HiloBay_HasGrassDirtWaterAndTrees() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var tiles = new HashSet<char>();
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                tiles.Add(map.TileAt(x, y));
            }
        }

        Assert.Contains('G', tiles);
        Assert.Contains('D', tiles);
        Assert.Contains('W', tiles);
        Assert.Contains('T', tiles);
        Assert.Contains('B', tiles);
        Assert.Equal(128, map.Width);
        Assert.Equal(128, map.Height);
        Assert.True(map.Spawns.Count >= 8);
        var spawn = map.Spawns.First(s => s.Slot == 0);
        Assert.Equal('G', map.TileAt(spawn.X, spawn.Y));
        Assert.True(map.HasPlayableRect);
        Assert.True(map.InPlayable(spawn.X, spawn.Y));
        Assert.False(map.InPlayable(-1, 0));
    }

    [Fact]
    public void HiloBay_CentralLakeOpenPadsAndRoads() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        Assert.Equal('W', map.TileAt(64, 64));
        Assert.Equal('W', map.TileAt(60, 64));
        Assert.Equal('W', map.TileAt(64, 70));
        Assert.Equal('B', map.TileAt(64, 63));

        var ringTrees = 0;
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                if (map.TileAt(x, y) != 'T') {
                    continue;
                }

                var dx = x + 0.5f - 64f;
                var dy = y + 0.5f - 64f;
                var d = MathF.Sqrt(dx * dx + dy * dy);
                if (d is >= 17f and <= 27f) {
                    ringTrees++;
                }
            }
        }

        Assert.True(ringTrees >= 80, "lake should be ringed with trees");

        foreach (var spawn in map.Spawns) {
            Assert.Equal('G', map.TileAt(spawn.X, spawn.Y));
            var trees = 0;
            for (var dy = -4; dy <= 4; dy++) {
                for (var dx = -4; dx <= 4; dx++) {
                    if (map.TileAt(spawn.X + dx, spawn.Y + dy) == 'T') {
                        trees++;
                    }
                }
            }

            Assert.Equal(0, trees);
        }

        var toward = map.TileAt(22, 22);
        Assert.True(toward is 'D' or 'G', "road from the NW pad toward the lake");
    }

    [Fact]
    public void WaterAndDirtCells_StampIrregularShapes() {
        var map = new MapDef {
            Width = 12,
            Height = 12,
            DirtCells = [new MapCellDef { X = 3, Y = 3 }, new MapCellDef { X = 4, Y = 4 }],
            WaterCells = [new MapCellDef { X = 8, Y = 8 }, new MapCellDef { X = 9, Y = 7 }]
        };
        Assert.Equal('D', map.TileAt(3, 3));
        Assert.Equal('D', map.TileAt(4, 4));
        Assert.Equal('W', map.TileAt(8, 8));
        Assert.Equal('G', map.TileAt(0, 0));
    }

    [Fact]
    public void PlayableRect_BlocksPathingOutsideInnerLimit() {
        var map = new MapDef {
            Width = 16,
            Height = 16,
            PlayableX = 2,
            PlayableY = 2,
            PlayableW = 10,
            PlayableH = 10
        };
        var grid = new T1InvRec.Sim.Pathfinding.PathGrid(map);
        Assert.False(grid.IsWalkable(0, 0));
        Assert.False(grid.IsWalkable(1, 5));
        Assert.True(grid.IsWalkable(2, 2));
        Assert.True(grid.IsWalkable(11, 11));
        Assert.False(grid.IsWalkable(12, 12));
    }
}
