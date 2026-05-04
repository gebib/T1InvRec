using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Debug;

/// <summary>
///     Debug-only unit spawning. Not a gameplay system — keep call sites in
///     <c>Data/Debug</c> and <c>Client/Debug</c>.
/// </summary>
public static class DebugUnitSpawner {
    public const int MaxCount = 64;

    public static string SpawnSidebar(Simulation sim, DefinitionRegistry data, int playerId, string tab, int count) {
        if (count < 1 || count > MaxCount) {
            return "spawn: count must be 1.." + MaxCount;
        }

        var faction = FactionOf(sim, playerId);
        var def = data.UnitsFor(faction).FirstOrDefault(u => SkirmishKit.SidebarUnit(u, tab));
        if (def is null) {
            return "spawn: no units on the " + tab + " tab for " + faction;
        }

        var hq = sim.Buildings.FindHq(playerId);
        if (hq is null) {
            return "spawn: no HQ for local player";
        }

        var enemy = EnemyHq(sim, playerId) ?? hq;
        var spots = FrontSpots(sim, hq, enemy, count);
        var spawned = 0;
        foreach (var (x, y) in spots) {
            sim.Units.Create(playerId, def.Id, FixedVector2.FromTile(x, y), def.MaxHp);
            spawned++;
        }

        return spawned == 0
            ? "spawn: no walkable tiles toward the enemy"
            : "spawn: " + spawned + "× " + def.Id + " (" + tab + " slot 1)";
    }

    private static FactionId FactionOf(Simulation sim, int playerId) {
        foreach (var slot in sim.Players) {
            if (slot.PlayerId == playerId) {
                return slot.Faction;
            }
        }

        return FactionId.NAAF;
    }

    private static BuildingState? EnemyHq(Simulation sim, int playerId) {
        BuildingState? best = null;
        var bestD = int.MaxValue;
        var origin = sim.Buildings.FindHq(playerId);
        var ox = origin?.TileX ?? 0;
        var oy = origin?.TileY ?? 0;
        foreach (var building in sim.Buildings.Alive) {
            if (building.PlayerId == playerId || !SkirmishKit.IsHq(building.DefId)) {
                continue;
            }

            var d = Math.Abs(building.TileX - ox) + Math.Abs(building.TileY - oy);
            if (d < bestD) {
                bestD = d;
                best = building;
            }
        }

        return best;
    }

    private static List<(int X, int Y)> FrontSpots(Simulation sim, BuildingState hq, BuildingState enemy, int count) {
        var taken = new HashSet<long>();
        foreach (var unit in sim.Units.Alive) {
            taken.Add(Pack(unit.Position.TileX, unit.Position.TileY));
        }

        var enemyX = enemy.TileX + Math.Max(1, enemy.FootprintW) / 2;
        var enemyY = enemy.TileY + Math.Max(1, enemy.FootprintH) / 2;
        var ranked = new List<(int X, int Y, int Ring, int ToEnemy)>();
        for (var r = 1; r <= 16; r++) {
            foreach (var (x, y) in RingAroundFootprint(hq, r)) {
                if (!sim.PathGrid.IsWalkable(x, y) || taken.Contains(Pack(x, y))) {
                    continue;
                }

                ranked.Add((x, y, r, Math.Abs(x - enemyX) + Math.Abs(y - enemyY)));
            }
        }

        ranked.Sort((a, b) => {
            var ring = a.Ring.CompareTo(b.Ring);
            return ring != 0 ? ring : a.ToEnemy.CompareTo(b.ToEnemy);
        });

        var spots = new List<(int X, int Y)>(count);
        foreach (var tile in ranked) {
            if (spots.Count >= count) {
                break;
            }

            var key = Pack(tile.X, tile.Y);
            if (taken.Contains(key)) {
                continue;
            }

            spots.Add((tile.X, tile.Y));
            taken.Add(key);
        }

        return spots;
    }

    private static IEnumerable<(int X, int Y)> RingAroundFootprint(BuildingState hq, int r) {
        var x0 = hq.TileX - r;
        var y0 = hq.TileY - r;
        var x1 = hq.TileX + Math.Max(1, hq.FootprintW) - 1 + r;
        var y1 = hq.TileY + Math.Max(1, hq.FootprintH) - 1 + r;
        for (var x = x0; x <= x1; x++) {
            yield return (x, y0);
            yield return (x, y1);
        }

        for (var y = y0 + 1; y < y1; y++) {
            yield return (x0, y);
            yield return (x1, y);
        }
    }

    private static long Pack(int x, int y) => ((long)x << 32) ^ (uint)y;
}
