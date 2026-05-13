using T1InvRec.Data.Replays;

namespace T1InvRec.Tests.Data;

public sealed class ReplayStoreTests {
    [Fact]
    public void DisplayName_UsesLocalDateAndTime_WithoutBrackets() {
        var replay = new ReplayRecord {
            RecordedUtc = new DateTimeOffset(2025, 10, 25, 18, 30, 0, TimeSpan.Zero),
            Kept = false,
            MapId = "Sk_2v2_ridge"
        };
        var name = ReplayCatalog.DisplayName(replay);
        Assert.Equal(ReplayCatalog.DateText(replay.RecordedUtc) + " " + ReplayCatalog.TimeText(replay.RecordedUtc), name);
        Assert.DoesNotContain("[", name, StringComparison.Ordinal);
        Assert.Equal("", ReplayCatalog.SuffixOf(name));
        replay.TitleSuffix = "Night Raid";
        Assert.EndsWith("Night Raid", ReplayCatalog.DisplayName(replay), StringComparison.Ordinal);
        Assert.Equal("Night Raid", ReplayCatalog.SuffixOf(ReplayCatalog.DisplayName(replay)));
        Assert.Equal("2v2 Team Tactic", ReplayCatalog.MapTitle("Sk_2v2_ridge"));
        Assert.Equal("Crimson Basin", ReplayCatalog.PlaceName("Sk_2v2_ridge"));
        Assert.Equal("4v4 All or Nothing", ReplayCatalog.MapTitle("hilo_bay"));
        Assert.Equal("My Custom Arena", ReplayCatalog.PlaceName("My Custom Arena"));
    }

    [Fact]
    public void Rename_LocksTheStamp_AndMarksKept() {
        var replay = new ReplayRecord {
            RecordedUtc = DateTimeOffset.UtcNow,
            Kept = false,
            TitleSuffix = ""
        };
        ReplayCatalog.ApplySuffix(replay, "[nope] Night Raid");
        Assert.True(replay.Kept);
        Assert.Equal("nope Night Raid", replay.TitleSuffix);
        Assert.Equal("nope Night Raid", ReplayCatalog.SuffixOf(ReplayCatalog.DisplayName(replay)));
    }

    [Fact]
    public void SampleSet_TeamGamesShareOneColor_FfaKeepsUniqueColors() {
        foreach (var replay in ReplayStore.SampleSet(DateTimeOffset.UtcNow)) {
            var teams = replay.Players.GroupBy(p => p.Team).ToList();
            var ffa = teams.Count == replay.Players.Count && replay.Players.Count > 2;
            if (ffa) {
                Assert.Equal(replay.Players.Count, replay.Players.Select(p => p.ColorIndex).Distinct().Count());
                continue;
            }

            foreach (var team in teams) {
                Assert.Single(team.Select(p => p.ColorIndex).Distinct());
            }

            if (teams.Count >= 2) {
                Assert.NotEqual(teams[0].First().ColorIndex, teams[1].First().ColorIndex);
            }
        }
    }

    [Fact]
    public void SeatCells_KeepsTeammatesTogether() {
        var players = new List<ReplayPlayer> {
            new() { Name = "A", Team = 1, ColorIndex = 7 },
            new() { Name = "B", Team = 2, ColorIndex = 6 },
            new() { Name = "C", Team = 1, ColorIndex = 7 },
            new() { Name = "D", Team = 2, ColorIndex = 6 }
        };
        var cells = ReplayCatalog.SeatCells(players, 4);
        Assert.Equal(new int?[] { 0, 2, 1, 3 }, cells);
    }

    [Fact]
    public void SeatCells_OmitsUnusedMapSlots() {
        var players = new List<ReplayPlayer> {
            new() { Name = "A", Team = 1, ColorIndex = 7 },
            new() { Name = "B", Team = 2, ColorIndex = 6 }
        };
        var cells = ReplayCatalog.SeatCells(players, 8);
        Assert.Equal(2, cells.Count);
        Assert.DoesNotContain(cells, cell => cell is null);
        Assert.Equal(2, ReplayCatalog.PlayerCount(new ReplayRecord {
            OccupiedSlots = 8,
            MaxSlots = 8,
            Players = players
        }));
    }

    [Fact]
    public void RosterOrder_PutsYouThenYourTeamThenOthers() {
        var players = new List<ReplayPlayer> {
            new() { Name = "B", Team = 2, ColorIndex = 6 },
            new() { Name = "A", Team = 1, ColorIndex = 7 },
            new() { Name = "C", Team = 1, ColorIndex = 7 },
            new() { Name = "D", Team = 2, ColorIndex = 6 }
        };
        Assert.Equal(new[] { 1, 2, 0, 3 }, ReplayCatalog.RosterOrder(players, "A"));
        Assert.Equal("VeryLongNickna…", ReplayCatalog.NickLabel("VeryLongNicknameHere"));
        Assert.Equal("Short", ReplayCatalog.NickLabel("Short"));
        Assert.True(ReplayCatalog.NickLabel("0123456789ABCDE").Length <= ReplayCatalog.MaxNickChars);
    }

    [Fact]
    public void PlayerAndSpectatorCounts_ComeFromTheRecord() {
        var replay = new ReplayRecord {
            OccupiedSlots = 3,
            Spectators = 2,
            Players = [
                new ReplayPlayer { Name = "A" },
                new ReplayPlayer { Name = "B" },
                new ReplayPlayer { Name = "C" }
            ]
        };
        Assert.Equal(3, ReplayCatalog.PlayerCount(replay));
        Assert.Equal(2, ReplayCatalog.SpectatorCount(replay));
        Assert.Equal(ReplayCensus.MaxSpectators, ReplayCatalog.SpectatorCount(new ReplayRecord { Spectators = 99 }));
        Assert.Equal(0, ReplayCatalog.SpectatorCount(new ReplayRecord { Spectators = -4 }));
        Assert.Equal(1, ReplayCatalog.StartPosition(new ReplayPlayer { Position = 0 }, 0));
        Assert.Equal(4, ReplayCatalog.StartPosition(new ReplayPlayer { Position = 4 }, 0));
    }

    [Fact]
    public void DeployColor_UsesTheFiringPlayersSlotColor() {
        var replay = new ReplayRecord {
            Players = [
                new ReplayPlayer { Name = "A", Faction = "NAAF", Team = 1, ColorIndex = 7 },
                new ReplayPlayer { Name = "B", Faction = "ACF", Team = 2, ColorIndex = 6 }
            ],
            SuperWeaponEvents = [
                new ReplaySwEvent { TimeSeconds = 10, WeaponId = "naaf_tempest" },
                new ReplaySwEvent { TimeSeconds = 20, WeaponId = "acf_tsar" }
            ]
        };
        Assert.Equal(7, ReplayCatalog.DeployColorIndex(replay, replay.SuperWeaponEvents[0]));
        Assert.Equal(6, ReplayCatalog.DeployColorIndex(replay, replay.SuperWeaponEvents[1]));
        replay.SuperWeaponEvents[0].ColorIndex = 3;
        Assert.Equal(3, ReplayCatalog.DeployColorIndex(replay, replay.SuperWeaponEvents[0]));
    }

    [Fact]
    public void Purge_DropsAutosOlderThan30Days_KeepsEdited() {
        var folder = Path.Combine(Path.GetTempPath(), "t1-replays-" + Guid.NewGuid().ToString("N"));
        try {
            var store = ReplayStore.Open(folder);
            var now = DateTimeOffset.UtcNow;
            store.Save(new ReplayRecord {
                Id = "fresh-auto",
                RecordedUtc = now.AddDays(-2),
                Kept = false,
                MapId = "sk_1v1_hilo"
            });
            store.Save(new ReplayRecord {
                Id = "old-auto",
                RecordedUtc = now.AddDays(-31),
                Kept = false,
                MapId = "sk_1v1_hilo"
            });
            store.Save(new ReplayRecord {
                Id = "old-kept",
                RecordedUtc = now.AddDays(-40),
                Kept = true,
                TitleSuffix = "keeper",
                MapId = "sk_1v1_hilo"
            });
            store.PurgeExpired(now);
            var ids = store.List().Select(r => r.Id).OrderBy(id => id).ToArray();
            Assert.Equal(["fresh-auto", "old-kept"], ids);
        } finally {
            if (Directory.Exists(folder)) {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Fact]
    public void Export_MarksKept_AndWritesSidecar() {
        var folder = Path.Combine(Path.GetTempPath(), "t1-replays-" + Guid.NewGuid().ToString("N"));
        try {
            var store = ReplayStore.Open(folder);
            var replay = new ReplayRecord {
                Id = "exp1",
                RecordedUtc = DateTimeOffset.UtcNow,
                Kept = false,
                MapId = "sk_2v2_ridge"
            };
            store.Save(replay);
            var path = store.Export(replay);
            Assert.True(File.Exists(path));
            Assert.True(replay.Kept);
            Assert.Contains(store.List(), r => r.Id == "exp1" && r.Kept);
        } finally {
            if (Directory.Exists(folder)) {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Fact]
    public void Census_TwoTeams_TwoSeries_FfaIsPerPlayer() {
        var teams = ReplayCensus.For(new ReplayRecord {
            Id = "t",
            HostName = "A",
            LengthSeconds = 400,
            Players = [
                new ReplayPlayer { Name = "A", Team = 1, ColorIndex = 7 },
                new ReplayPlayer { Name = "B", Team = 1, ColorIndex = 1 },
                new ReplayPlayer { Name = "C", Team = 2, ColorIndex = 6 },
                new ReplayPlayer { Name = "D", Team = 2, ColorIndex = 4 }
            ]
        });
        Assert.Equal(2, teams.Count);
        Assert.Equal(2, teams[0].PlayerIndexes.Length);
        Assert.Equal(2, teams[1].PlayerIndexes.Length);
        Assert.True(teams[0].Yours);
        Assert.False(teams[1].Yours);
        Assert.True(teams[0].Infantry[0] < 8f);
        Assert.True(teams[0].Vehicles[0] < 4f);
        Assert.True(teams[0].Buildings[0] < 8f);
        Assert.True(teams[0].Infantry.Max() > teams[0].Infantry[0] * 8);
        Assert.True(teams[0].Vehicles.Max() > 800);
        Assert.True(teams[0].Buildings.Max() > 800);

        var ffa = ReplayCensus.For(new ReplayRecord {
            Id = "f",
            HostName = "P1",
            LengthSeconds = 400,
            Players = Enumerable.Range(1, 8).Select(i => new ReplayPlayer {
                Name = "P" + i,
                Team = i,
                ColorIndex = (i - 1) % 8
            }).ToList()
        });
        Assert.Equal(8, ffa.Count);
        Assert.All(ffa, row => Assert.Single(row.PlayerIndexes));
        Assert.True(ffa[0].Yours);
        Assert.True(ReplayCensus.MaxValue(teams) > 1000);
        Assert.True(ReplayCensus.MaxValue(teams) <= ReplayCensus.MaxAxis);
        var onlyA = ReplayCensus.MaxValue([teams[0]]);
        var onlyB = ReplayCensus.MaxValue([teams[1]]);
        Assert.Equal(Math.Max(onlyA, onlyB), ReplayCensus.MaxValue(teams));
        Assert.True(onlyA <= ReplayCensus.MaxValue(teams));
        Assert.True(Math.Abs(onlyA - onlyB) > 80f);
        Assert.All(teams, row => {
            Assert.True(row.Infantry.Max() <= ReplayCensus.MaxAxis);
            Assert.True(row.Vehicles.Max() <= ReplayCensus.MaxAxis);
            Assert.True(row.Buildings.Max() <= ReplayCensus.MaxAxis);
        });
        Assert.True(
            Math.Abs(teams[0].Infantry.Max() - teams[1].Infantry.Max()) > 40f
            || Math.Abs(teams[0].Vehicles.Max() - teams[1].Vehicles.Max()) > 40f
            || Math.Abs(teams[0].Buildings.Max() - teams[1].Buildings.Max()) > 20f);
        Assert.True(teams.Max(row => row.Vehicles.Max()) > 800);
        Assert.True(teams.Max(row => row.Buildings.Max()) > 800);
    }

    [Fact]
    public void Census_SuperweaponHitsOnlyTheTargetedTeam() {
        var rows = ReplayCensus.For(new ReplayRecord {
            Id = "nuke-one-base",
            HostName = "A",
            LengthSeconds = 800,
            Players = [
                new ReplayPlayer { Name = "A", Team = 1, Faction = "NAAF", ColorIndex = 7 },
                new ReplayPlayer { Name = "B", Team = 2, Faction = "ACF", ColorIndex = 6 }
            ],
            SuperWeaponEvents = [
                new ReplaySwEvent { TimeSeconds = 520, WeaponId = "acf_tsar", ColorIndex = 6 }
            ]
        });
        var firer = rows.First(row => row.ColorIndex == 6);
        var victim = rows.First(row => row.ColorIndex == 7);
        var hit = Array.FindIndex(victim.Times, t => Math.Abs(t - 520f) < 0.05f);
        Assert.True(hit > 0);
        Assert.True(victim.Buildings[hit] < victim.Buildings[hit - 1] * 0.55f);
        Assert.True(firer.Buildings[hit] > firer.Buildings[hit - 1] * 0.90f);
        Assert.True(rows[0].Buildings[rows[0].Times.Length / 2] > rows[0].Buildings[0] * 8);
        Assert.True(rows[0].Vehicles.Max() > 400);
        Assert.True(rows[0].Infantry.Max() > 400);
    }

    [Fact]
    public void Census_AlwaysTwoToEightTeams() {
        var one = ReplayCensus.For(new ReplayRecord {
            Id = "one",
            HostName = "A",
            LengthSeconds = 400,
            Players = [new ReplayPlayer { Name = "A", Team = 1, ColorIndex = 7 }]
        });
        Assert.Equal(2, one.Count);
        Assert.True(one[0].Yours);
        Assert.False(one[1].Yours);

        var empty = ReplayCensus.For(new ReplayRecord { Id = "n", LengthSeconds = 120 });
        Assert.Equal(2, empty.Count);

        var many = ReplayCensus.For(new ReplayRecord {
            Id = "m",
            HostName = "P1",
            LengthSeconds = 400,
            Players = Enumerable.Range(1, 10).Select(i => new ReplayPlayer {
                Name = "P" + i,
                Team = i,
                ColorIndex = (i - 1) % 8
            }).ToList()
        });
        Assert.Equal(8, many.Count);
    }

    [Fact]
    public void Census_AxisUsesKAfter1000_AndCapsAt50k() {
        Assert.Equal("0", ReplayCensus.FormatAxis(0));
        Assert.Equal("500", ReplayCensus.FormatAxis(500));
        Assert.Equal("1000", ReplayCensus.FormatAxis(1000));
        Assert.Equal("1.5K", ReplayCensus.FormatAxis(1500));
        Assert.Equal("10K", ReplayCensus.FormatAxis(10_000));
        Assert.Equal("12.5K", ReplayCensus.FormatAxis(12_500));
        Assert.Equal("50K", ReplayCensus.FormatAxis(50_000));
        Assert.Equal("50K", ReplayCensus.FormatAxis(80_000));

        var packed = ReplayCensus.For(new ReplayRecord {
            Id = "axis-cap",
            HostName = "P1",
            LengthSeconds = 900,
            Players = Enumerable.Range(1, 8).Select(i => new ReplayPlayer {
                Name = "P" + i,
                Team = 1 + (i - 1) / 4,
                ColorIndex = (i - 1) % 8
            }).ToList()
        });
        Assert.True(ReplayCensus.MaxValue(packed) > 1000);
        Assert.True(ReplayCensus.MaxValue(packed) <= ReplayCensus.MaxAxis);
        Assert.All(packed, row => {
            Assert.True(row.Infantry.Max() <= ReplayCensus.MaxAxis);
            Assert.True(row.Vehicles.Max() <= ReplayCensus.MaxAxis);
            Assert.True(row.Buildings.Max() <= ReplayCensus.MaxAxis);
        });
    }

    [Fact]
    public void FormatLength_UsesHoursWhenTheMatchCrossesOneHour() {
        Assert.Equal("07:20", ReplayCatalog.FormatLength(440));
        Assert.Equal("59:59", ReplayCatalog.FormatLength(3599));
        Assert.Equal("01:00:00", ReplayCatalog.FormatLength(3600));
        Assert.Equal("03:04:07", ReplayCatalog.FormatLength(11047));
        Assert.Equal("25:00:00", ReplayCatalog.FormatLength(25 * 3600));
        Assert.Equal("00:07:20", ReplayCatalog.FormatLength(440, 11047));
        var marks = ReplayCatalog.TimelineMarks(11047);
        Assert.Contains(0, marks);
        Assert.Contains(3600, marks);
        Assert.Contains(7200, marks);
        Assert.Contains(10800, marks);
        Assert.Contains(11047, marks);
        Assert.True(ReplayCatalog.IsHourMark(3600));
        Assert.False(ReplayCatalog.IsHourMark(1800));
        Assert.Contains(ReplayStore.SampleSet(DateTimeOffset.UtcNow), r => r.Id == "sample-21" && r.LengthSeconds >= 3 * 3600);
        var widths = marks.Select(_ => 56).ToArray();
        var shown = ReplayCatalog.TimelineLabelMask(marks, 11047, 1664, widths);
        Assert.True(shown[Array.IndexOf(marks, 0)]);
        Assert.True(shown[Array.IndexOf(marks, 11047)]);
        Assert.False(shown[Array.IndexOf(marks, 10800)] && shown[Array.IndexOf(marks, 11047)]);
        var boxes = new List<(int Left, int Right)>();
        for (var i = 0; i < marks.Length; i++) {
            if (!shown[i]) {
                continue;
            }

            var box = ReplayCatalog.TimelineLabelBox(marks[i], 11047, 1664, widths[i]);
            Assert.DoesNotContain(boxes, other => box.Left < other.Right + 10 && box.Right + 10 > other.Left);
            boxes.Add(box);
        }
    }

    [Fact]
    public void Bookmarks_PersistUntilCleared() {
        var replay = new ReplayRecord { Id = "marks", LengthSeconds = 400 };
        Assert.True(ReplayCatalog.AddBookmark(replay, 80, replay.LengthSeconds));
        Assert.True(ReplayCatalog.AddBookmark(replay, 200, replay.LengthSeconds));
        Assert.False(ReplayCatalog.AddBookmark(replay, 80.2f, replay.LengthSeconds));
        Assert.Equal(new[] { 80f, 200f }, ReplayCatalog.BookmarkTimes(replay));
        Assert.True(ReplayCatalog.ClearBookmarks(replay));
        Assert.Empty(ReplayCatalog.BookmarkTimes(replay));
        Assert.False(ReplayCatalog.ClearBookmarks(replay));
    }

    [Fact]
    public void SuperweaponIcons_AreShipped() {
        foreach (var (_, stem) in ReplayCatalog.Superweapons) {
            var path = Path.Combine(TestPaths.ContentRoot, "UI", "Superweapons", stem + ".png");
            Assert.True(File.Exists(path), path);
            Assert.True(new FileInfo(path).Length > 1000);
        }
    }
}
