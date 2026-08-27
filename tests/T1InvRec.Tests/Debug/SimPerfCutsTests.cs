using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Debug;

[Collection("RtsProfilerStatic")]
public sealed class SimPerfCutsTests : IDisposable {
    public SimPerfCutsTests() {
        SimPerfCuts.Reset();
    }

    public void Dispose() {
        SimPerfCuts.Reset();
    }

    [Fact]
    public void Defaults_AllSystemsOn() {
        Assert.False(SimPerfCuts.TurnOffAi);
        Assert.False(SimPerfCuts.TurnOffPathFinding);
        Assert.False(SimPerfCuts.TurnOffCollision);
        Assert.False(SimPerfCuts.TurnOffSpatialQueries);
        Assert.False(SimPerfCuts.TurnOffCombat);
        Assert.False(SimPerfCuts.TurnOffMovement);
    }

    [Fact]
    public void Step_EveryCutOn_DoesNotThrow() {
        var sim = OpenMatch(enableAi: true);
        var a = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(8, 8), 80);
        var b = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(8, 9), 80);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = a.Id,
            Destination = FixedVector2.FromTile(20, 8)
        });
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = b.Id,
            Destination = FixedVector2.FromTile(20, 9)
        });

        SimPerfCuts.TurnOffAi = true;
        SimPerfCuts.TurnOffPathFinding = true;
        SimPerfCuts.TurnOffCollision = true;
        SimPerfCuts.TurnOffSpatialQueries = true;

        for (var i = 0; i < 24; i++) {
            sim.Step();
        }

        Assert.True(a.Alive);
        Assert.True(b.Alive);
    }

    [Fact]
    public void SpatialOff_CollisionOn_DoesNotThrow() {
        var sim = OpenMatch(enableAi: false);
        var a = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(10, 10), 80);
        var b = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(10, 10), 80);
        SimPerfCuts.TurnOffSpatialQueries = true;
        SimPerfCuts.TurnOffCollision = false;
        for (var i = 0; i < 8; i++) {
            sim.Step();
        }

        Assert.True(a.Alive);
        Assert.True(b.Alive);
    }

    [Fact]
    public void PathfindingOff_UnitsStillWalkTowardGoal() {
        var sim = OpenMatch(enableAi: false);
        var unit = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(6, 6), 80);
        var dest = FixedVector2.FromTile(18, 6);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = unit.Id,
            Destination = dest
        });
        SimPerfCuts.TurnOffPathFinding = true;
        sim.Step();
        var startX = unit.Position.X;
        for (var i = 0; i < 40; i++) {
            sim.Step();
        }

        Assert.True(unit.Position.X > startX, $"unit stayed at {unit.Position.X} from {startX}");
        Assert.True(unit.Path.Count == 0);
    }

    private static Simulation OpenMatch(bool enableAi) {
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
}
