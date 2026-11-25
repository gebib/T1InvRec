using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Sim;

[Collection("RtsProfilerStatic")]
public sealed class TacticalMarkTests : IDisposable {
    public TacticalMarkTests() {
        SimPerfCuts.Reset();
    }

    public void Dispose() {
        SimPerfCuts.Reset();
    }

    [Fact]
    public void Codec_PacksKindAndSanitizesNote() {
        var packed = TacticalMarkCodec.Pack(TacticalMarkKind.Attack, " hold|west\nline ");
        Assert.True(TacticalMarkCodec.TryParse(packed, out var kind, out var note));
        Assert.Equal(TacticalMarkKind.Attack, kind);
        Assert.Equal("holdwestline", note);
        Assert.Equal("", TacticalMarkCodec.Sanitize(null));
        Assert.Equal(TacticalMarkRules.MaxNoteChars, TacticalMarkCodec.Sanitize(new string('a', 80)).Length);
        Assert.True(TacticalMarkCodec.TryParse("danger", out var bare, out var empty));
        Assert.Equal(TacticalMarkKind.Danger, bare);
        Assert.Equal("", empty);
    }

    [Fact]
    public void HoverLine_AlliesSeeNote_EnemiesSeeFactionCover_UntilDecode() {
        const string cover = "{0} Mark!";
        Assert.Equal(
            "hold west",
            TacticalMarkRules.HoverLine(true, false, TacticalMarkKind.Danger, "hold west", FactionId.NAAF, cover));
        Assert.Equal(
            "DANGER",
            TacticalMarkRules.HoverLine(true, false, TacticalMarkKind.Danger, "", FactionId.NAAF, cover));
        Assert.Equal(
            "NAAF Mark!",
            TacticalMarkRules.HoverLine(false, false, TacticalMarkKind.Attack, "secret", FactionId.NAAF, cover));
        Assert.Equal(
            "secret",
            TacticalMarkRules.HoverLine(false, true, TacticalMarkKind.Attack, "secret", FactionId.NAAF, cover));
        Assert.Equal(
            "ACF Mark!",
            TacticalMarkRules.HoverLine(false, false, TacticalMarkKind.Defend, "x", FactionId.ACF, cover));
        Assert.Equal(
            "UFO Mark!",
            TacticalMarkRules.HoverLine(false, false, TacticalMarkKind.Build, "x", FactionId.UFO_Kethrani, cover));
    }

    [Fact]
    public void Plant_RevealedTile_Succeeds() {
        var sim = OpenMatch();
        var (tx, ty) = FindPlantable(sim, 0);
        sim.Fog.SetVisible(0, tx, ty);
        Assert.True(Plant(sim, 0, tx, ty, TacticalMarkKind.Danger, "ridge"));
        Assert.Equal(1, sim.Marks.CountFor(0));
        var mark = sim.Marks.At(tx, ty);
        Assert.NotNull(mark);
        Assert.Equal("ridge", mark!.Note);
        Assert.Equal(TacticalMarkKind.Danger, mark.Kind);
        Assert.Equal(TacticalMarkRules.LifeTicks, mark.Remaining);
    }

    [Fact]
    public void Plant_UnrevealedWhenFogEnforced_Rejects() {
        var sim = OpenMatch();
        var (tx, ty) = FindPlantable(sim, 0);
        Assert.False(sim.Fog.IsVisible(0, tx, ty));
        Assert.False(Plant(sim, 0, tx, ty, TacticalMarkKind.Attack, "no"));
        Assert.Equal(0, sim.Marks.CountFor(0));
    }

    [Fact]
    public void Plant_InsideEnemyHqKeepout_Rejects() {
        var sim = OpenMatch();
        var enemyHq = sim.Buildings.FindHq(1);
        Assert.NotNull(enemyHq);
        var tx = enemyHq!.TileX + Math.Max(1, enemyHq.FootprintW) / 2;
        var ty = enemyHq.TileY + Math.Max(1, enemyHq.FootprintH) / 2;
        sim.Fog.SetVisible(0, tx, ty);
        Assert.True(TacticalMarkRules.InHqKeepout(tx, ty, enemyHq.TileX, enemyHq.TileY, enemyHq.FootprintW, enemyHq.FootprintH));
        Assert.False(Plant(sim, 0, tx, ty, TacticalMarkKind.Attack, "hq"));
    }

    [Fact]
    public void Plant_FourthFlagRejected_UntilExpireFreesSlot() {
        var sim = OpenMatch();
        var spots = FindPlantableMany(sim, 0, 4);
        foreach (var (tx, ty) in spots.Take(3)) {
            sim.Fog.SetVisible(0, tx, ty);
            Assert.True(Plant(sim, 0, tx, ty, TacticalMarkKind.Build, "cap"));
        }

        var extra = spots[3];
        sim.Fog.SetVisible(0, extra.X, extra.Y);
        Assert.False(Plant(sim, 0, extra.X, extra.Y, TacticalMarkKind.Build, "over"));
        Assert.Equal(3, sim.Marks.CountFor(0));

        var first = sim.Marks.Alive[0];
        first.Remaining = 1;
        sim.Step();
        Assert.Equal(2, sim.Marks.CountFor(0));
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "explode");
        Assert.True(Plant(sim, 0, extra.X, extra.Y, TacticalMarkKind.Build, "again"));
        Assert.Equal(3, sim.Marks.CountFor(0));
    }

    [Fact]
    public void Expire_ExplodesAndKillsDecodingEnemyEngineer_NotAllied() {
        var sim = OpenMatch();
        var (tx, ty) = FindPlantable(sim, 0);
        sim.Fog.SetVisible(0, tx, ty);
        Assert.True(Plant(sim, 0, tx, ty, TacticalMarkKind.Danger, "boom"));
        var enemy = sim.Units.Create(1, "acf_field_engineer", FixedVector2.FromTile(tx + 1, ty), 100);
        var ally = sim.Units.Create(0, "naaf_combat_engineer", FixedVector2.FromTile(tx, ty + 1), 100);
        SimPerfCuts.TurnOffCombat = true;
        sim.Marks.Alive[0].Remaining = 1;
        sim.Step();
        Assert.Equal(0, sim.Marks.CountFor(0));
        Assert.Null(sim.Units.Get(enemy.Id));
        Assert.NotNull(sim.Units.Get(ally.Id));
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "explode");
    }

    [Fact]
    public void AiCanBookmark_DefaultOff_AndPlantsNearHumanHqWhenEnabled() {
        var off = OpenMatch(enableAi: true);
        Assert.False(off.AiCanBookmark);
        for (var i = 0; i < 220; i++) {
            off.Step();
        }

        Assert.Equal(0, off.Marks.CountFor(1));

        var on = OpenMatch(enableAi: true);
        on.AiCanBookmark = true;
        var planted = false;
        for (var i = 0; i < 400 && !planted; i++) {
            on.Step();
            planted = on.Marks.CountFor(1) > 0;
        }

        Assert.True(planted);
        var mark = on.Marks.Alive.First(m => m.PlayerId == 1);
        var hq = on.Buildings.FindHq(0);
        Assert.NotNull(hq);
        Assert.False(TacticalMarkRules.InHqKeepout(mark.TileX, mark.TileY, hq!.TileX, hq.TileY, hq.FootprintW, hq.FootprintH));
    }

    [Fact]
    public void Defaults_BindBeaconToB() {
        var layout = DefaultInputLayout.Create();
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Beacon && b.Key == "B");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.Beacon && !string.IsNullOrEmpty(b.Mouse));
    }

    private static bool Plant(Simulation sim, int player, int tx, int ty, TacticalMarkKind kind, string note) {
        return sim.TryPlantMark(new GameCommand {
            Type = CommandType.PlantMark,
            PlayerId = player,
            Destination = FixedVector2.FromTile(tx, ty),
            DefId = TacticalMarkCodec.Pack(kind, note)
        });
    }

    private static Simulation OpenMatch(bool enableAi = false) {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = enableAi,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
    }

    private static (int X, int Y) FindPlantable(Simulation sim, int planter) {
        return FindPlantableMany(sim, planter, 1)[0];
    }

    private static List<(int X, int Y)> FindPlantableMany(Simulation sim, int planter, int need) {
        var found = new List<(int X, int Y)>();
        for (var y = 2; y < sim.Map.Height - 2 && found.Count < need; y++) {
            for (var x = 2; x < sim.Map.Width - 2 && found.Count < need; x++) {
                if (Keepout(sim, planter, x, y)) {
                    continue;
                }

                found.Add((x, y));
            }
        }

        Assert.True(found.Count >= need, "not enough plantable tiles");
        return found;
    }

    private static bool Keepout(Simulation sim, int planter, int tileX, int tileY) {
        foreach (var building in sim.Buildings.Alive) {
            if (!building.IsComplete || sim.Allied(planter, building.PlayerId) || !SkirmishKit.IsHq(building.DefId)) {
                continue;
            }

            if (TacticalMarkRules.InHqKeepout(tileX, tileY, building.TileX, building.TileY, building.FootprintW, building.FootprintH)) {
                return true;
            }
        }

        return false;
    }
}
