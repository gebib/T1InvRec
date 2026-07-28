using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class ForceAttackTests {
    [Fact]
    public void ForceAttack_EmptyGround_KeepsFiringUntilNewOrder() {
        var (sim, ranger) = SpawnRanger();
        var aim = ranger.Position + new FixedVector2(2 * FixedVector2.UnitsPerTile, 0);
        sim.DisableCooldowns = true;
        sim.Enqueue(new GameCommand {
            Type = CommandType.ForceAttack,
            PlayerId = 0,
            Source = ranger.Id,
            Destination = aim
        });

        var shots = 0;
        for (var i = 0; i < 12; i++) {
            sim.Step();
            Assert.Equal(UnitOrder.ForceAttack, ranger.Order);
            if (ranger.FireFlash > 0 || sim.LastCombatEvents.Count > 0) {
                shots++;
            }
        }

        Assert.True(shots >= 3, "force-fire on empty ground must keep shooting");

        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = ranger.Id,
            Destination = ranger.Position
        });
        sim.Step();
        Assert.NotEqual(UnitOrder.ForceAttack, ranger.Order);
    }

    [Fact]
    public void ForceAttack_HitsWhateverStandsOnTheClickedTile() {
        var (sim, ranger) = SpawnRanger();
        var aim = ranger.Position + new FixedVector2(2 * FixedVector2.UnitsPerTile, 0);
        var foe = sim.Units.Create(1, "acf_red_guard", aim, 80);
        var hp = foe.Hp;
        sim.DisableCooldowns = true;
        sim.Enqueue(new GameCommand {
            Type = CommandType.ForceAttack,
            PlayerId = 0,
            Source = ranger.Id,
            Destination = aim
        });
        for (var i = 0; i < 8 && foe.Alive; i++) {
            sim.Step();
        }

        Assert.True(!foe.Alive || foe.Hp < hp, "force-fire must damage a unit standing on the clicked space");
        Assert.Equal(UnitOrder.ForceAttack, ranger.Order);
    }

    private static (Simulation Sim, UnitState Ranger) SpawnRanger() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
        var hq = sim.Buildings.FindHq(0);
        var spawn = FixedVector2.FromTile((hq?.TileX ?? 8) + 6, (hq?.TileY ?? 8) + 1);
        var ranger = sim.Units.Create(0, "naaf_ranger_squad", spawn, 120);
        return (sim, ranger);
    }
}
