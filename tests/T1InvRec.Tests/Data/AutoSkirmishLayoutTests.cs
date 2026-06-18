using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Tests;

namespace T1InvRec.Tests.Data;

public sealed class AutoSkirmishLayoutTests {
    [Fact]
    public void Split_IsTwoTeamsEvenWhenCountIsOdd() {
        Assert.Equal((1, 1), AutoSkirmishLayout.Split(2));
        Assert.Equal((2, 1), AutoSkirmishLayout.Split(3));
        Assert.Equal((4, 4), AutoSkirmishLayout.Split(8));
        Assert.Equal((1, 1), AutoSkirmishLayout.Split(1));
        Assert.Equal((4, 4), AutoSkirmishLayout.Split(99));
    }

    [Fact]
    public void Apply_OccupiesTwoAlliancesOnFarthestPads() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var setup = MatchSetup.DefaultSkirmish();
        AutoSkirmishLayout.Apply(setup, 8, map, AiDifficulty.Dangerous);
        var occupied = MatchSlotRules.OccupiedSlots(setup).ToList();
        Assert.Equal(8, occupied.Count);
        Assert.Equal(2, occupied.Select(s => s.Team).Distinct().Count());
        Assert.Equal(4, occupied.Count(s => s.Team == 1));
        Assert.Equal(4, occupied.Count(s => s.Team == 2));
        Assert.Equal(MatchSlotKind.Human, occupied[0].Kind);
        Assert.All(occupied.Skip(1), slot => Assert.Equal(MatchSlotKind.Ai, slot.Kind));
        Assert.All(occupied.Where(s => s.Team == 1), slot => Assert.Equal(T1InvRec.Data.Enums.FactionId.NAAF, slot.Faction));
        Assert.All(occupied.Where(s => s.Team == 2), slot => Assert.Equal(T1InvRec.Data.Enums.FactionId.ACF, slot.Faction));
        Assert.Equal(occupied.Count, occupied.Select(s => s.Position).Distinct().Count());

        var byTeam = occupied.ToLookup(s => s.Team, s => map.Spawns.First(p => p.Slot == s.Position));
        var c1 = Centroid(byTeam[1]);
        var c2 = Centroid(byTeam[2]);
        Assert.True(Math.Abs(c1.X - c2.X) + Math.Abs(c1.Y - c2.Y) >= 80);
    }

    [Fact]
    public void Apply_TwoPlayers_UsesFarthestPair() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var setup = MatchSetup.DefaultSkirmish();
        AutoSkirmishLayout.Apply(setup, 2, map, AiDifficulty.Competent);
        var occupied = MatchSlotRules.OccupiedSlots(setup).ToList();
        Assert.Equal(2, occupied.Count);
        var a = map.Spawns.First(s => s.Slot == occupied[0].Position);
        var b = map.Spawns.First(s => s.Slot == occupied[1].Position);
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        Assert.True(dx * dx + dy * dy >= 100 * 100);
    }

    private static (float X, float Y) Centroid(IEnumerable<T1InvRec.Data.Definitions.MapSpawnDef> pads) {
        var list = pads.ToList();
        return (list.Average(p => (float)p.X), list.Average(p => (float)p.Y));
    }
}
