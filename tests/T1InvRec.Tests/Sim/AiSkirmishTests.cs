using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class AiSkirmishTests {
    [Fact]
    public void Ai_BuildsPastFactoryTowardRadar() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Skirmish(pack, 40000, AiDifficulty.ExtinctionEvent);
        var roles = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < 2200 && !roles.Contains("radar"); i++) {
            sim.Step();
            roles.Clear();
            foreach (var building in sim.Buildings.Alive) {
                if (building.PlayerId == 1 && building.IsComplete) {
                    roles.Add(pack.Registry.Building(building.DefId).Role);
                }
            }
        }

        Assert.Contains("factory", roles);
        Assert.True(
            roles.Contains("radar") || roles.Contains("tech") || roles.Contains("air"),
            $"AI base stopped at [{string.Join(", ", roles.Order())}]");
    }

    [Fact]
    public void Ai_SendsMixedInfantryAndVehicleWave() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Skirmish(pack, 8000, AiDifficulty.ExtinctionEvent);
        var inf = pack.Registry.UnitsFor(FactionId.ACF).First(u => u.Category == "infantry");
        var tank = pack.Registry.UnitsFor(FactionId.ACF).First(u => u.Category == "vehicle");
        var ai = sim.Units.Alive.First(u => u.PlayerId == 1 && pack.Registry.Unit(u.DefId).Category == "infantry");
        var (x, y) = (ai.Position.TileX, ai.Position.TileY);
        sim.Units.Create(1, inf.Id, Offset(sim, x, y, 1, 0), inf.HitPoints).Order = UnitOrder.Idle;
        sim.Units.Create(1, inf.Id, Offset(sim, x, y, 0, 1), inf.HitPoints).Order = UnitOrder.Idle;
        sim.Units.Create(1, tank.Id, Offset(sim, x, y, 1, 1), tank.HitPoints).Order = UnitOrder.Idle;
        sim.Units.Create(1, tank.Id, Offset(sim, x, y, 2, 0), tank.HitPoints).Order = UnitOrder.Idle;
        for (var i = 0; i < 16; i++) {
            sim.Step();
        }

        var attacking = sim.Units.Alive
            .Where(u => u.PlayerId == 1 && u.Order is UnitOrder.Attack or UnitOrder.AttackMove)
            .Select(u => pack.Registry.Unit(u.DefId).Category)
            .ToList();
        Assert.Contains("infantry", attacking);
        Assert.Contains("vehicle", attacking);
    }

    [Fact]
    public void Ai_FiresReadySuperweaponAtEnemyCluster() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Skirmish(pack, 8000, AiDifficulty.ExtinctionEvent);
        var hq = sim.Buildings.FindHq(1);
        Assert.NotNull(hq);
        var sw = sim.Buildings.Create(1, "acf_tsar", hq!.TileX + 4, hq.TileY, 2000, 0, 2, 2);
        sw.Cooldown = 0;
        for (var i = 0; i < 12; i++) {
            sim.Step();
            if (sim.Replay.Commands.Any(c => c.Type == CommandType.FireSuperweapon && c.PlayerId == 1)) {
                break;
            }
        }

        var fire = sim.Replay.Commands.FirstOrDefault(c => c.Type == CommandType.FireSuperweapon && c.PlayerId == 1);
        Assert.Equal(CommandType.FireSuperweapon, fire.Type);
        var humanHq = sim.Buildings.FindHq(0);
        Assert.NotNull(humanHq);
        var aim = fire.Destination;
        var cluster = T1InvRec.Sim.Combat.CombatSystem.BuildingCenter(humanHq!);
        var dist = Math.Abs(aim.TileX - cluster.TileX) + Math.Abs(aim.TileY - cluster.TileY);
        Assert.True(dist < 24, $"superweapon aimed at {aim.TileX},{aim.TileY}, not the enemy cluster");
    }

    private static Simulation Skirmish(DataPack pack, int credits, AiDifficulty difficulty) {
        var map = pack.Registry.Map("hilo_bay");
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = true,
            HumanPlayerCount = 1,
            StartingCredits = credits,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1, Difficulty = difficulty }
            ]
        });
    }

    private static FixedVector2 Offset(Simulation sim, int x, int y, int dx, int dy) {
        for (var i = 0; i < 8; i++) {
            var tx = x + dx * (i + 1);
            var ty = y + dy * (i + 1);
            if (sim.PathGrid.IsWalkable(tx, ty)) {
                return FixedVector2.FromTile(tx, ty);
            }
        }

        return FixedVector2.FromTile(x, y);
    }
}
