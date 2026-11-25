using T1InvRec.Data.Debug.Commands;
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
    public static int MaxCount => DebugSpawnCommands.MaxCount;

    public static string SpawnSidebar(Simulation sim, DefinitionRegistry data, int playerId, string tab, int count) {
        if (count < 0) {
            return DespawnSidebar(sim, data, playerId, tab, -count);
        }

        if (!TryBegin(sim, data, playerId, tab, count, out var work, out var error)) {
            return error;
        }

        while (work.Tick(int.MaxValue)) {
        }

        return work.Result ?? "spawn: done";
    }

    public static string DespawnSidebar(Simulation sim, DefinitionRegistry data, int playerId, string tab, int count) {
        if (!TryBeginDespawn(sim, data, playerId, tab, count, out var work, out var error)) {
            return error;
        }

        while (work.Tick(int.MaxValue)) {
        }

        return work.Result ?? "despawn: done";
    }

    public static bool TryBegin(
        Simulation sim,
        DefinitionRegistry data,
        int playerId,
        string tab,
        int count,
        out DebugSidebarSpawnWork work,
        out string error) {
        work = null!;
        error = "";
        if (count < 0) {
            return TryBeginDespawn(sim, data, playerId, tab, -count, out work, out error);
        }

        if (count > MaxCount) {
            error = "spawn: count must be 0.." + MaxCount + " (hard cap)";
            return false;
        }

        var requested = count;
        var room = sim.Units.SlotsLeft;
        if (count > room) {
            count = room;
        }

        if (count == 0) {
            work = DebugSidebarSpawnWork.Done(
                requested == 0 ? "spawn: 0" : "spawn: hard cap " + UnitStore.HardCap);
            return true;
        }

        var faction = FactionOf(sim, playerId);
        var def = SkirmishKit.DebugSpawnUnit(data, faction, tab);
        if (def is null) {
            error = "spawn: no units on the " + tab + " tab for " + faction;
            return false;
        }

        var hq = sim.Buildings.FindHq(playerId);
        if (hq is null) {
            error = "spawn: no HQ for local player";
            return false;
        }

        var enemy = EnemyHq(sim, playerId) ?? hq;
        var spots = FrontPositions(sim, hq, enemy, count);
        if (spots.Count == 0) {
            error = "spawn: no walkable tiles toward the enemy";
            return false;
        }

        sim.Units.EnsureCapacity(count);
        work = new DebugSidebarSpawnWork(
            sim,
            playerId,
            def.Id,
            def.MaxHp,
            tab,
            spots,
            FixedVector2.FromTile(enemy.TileX, enemy.TileY));
        return true;
    }

    public static bool TryBeginDespawn(
        Simulation sim,
        DefinitionRegistry data,
        int playerId,
        string tab,
        int count,
        out DebugSidebarSpawnWork work,
        out string error) {
        work = null!;
        error = "";
        if (count < 0 || count > MaxCount) {
            error = "spawn: count must be -" + MaxCount + ".." + MaxCount;
            return false;
        }

        if (count == 0) {
            work = DebugSidebarSpawnWork.Done("despawn: 0");
            return true;
        }

        var faction = FactionOf(sim, playerId);
        var def = SkirmishKit.DebugSpawnUnit(data, faction, tab);
        if (def is null) {
            error = "spawn: no units on the " + tab + " tab for " + faction;
            return false;
        }

        var targets = sim.Units.Alive
            .Where(u => u.PlayerId == playerId && u.DefId == def.Id)
            .OrderByDescending(u => u.Id.Value)
            .Take(count)
            .ToList();
        work = DebugSidebarSpawnWork.Despawn(sim, tab, def.Id, targets);
        return true;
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
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId) || !SkirmishKit.IsHq(building.DefId)) {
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

    private static List<FixedVector2> FrontPositions(Simulation sim, BuildingState hq, BuildingState enemy, int count) {
        var tiles = FrontTiles(sim, hq, enemy, count);
        if (tiles.Count == 0) {
            return [];
        }

        var spots = new List<FixedVector2>(count);
        var step = Math.Max(CollisionBody.InfantryRadius * 2, FixedVector2.UnitsPerTile / 4);
        for (var i = 0; i < count; i++) {
            var tile = tiles[i % tiles.Count];
            var stack = i / tiles.Count;
            var pos = FixedVector2.FromTile(tile.X, tile.Y);
            if (stack > 0) {
                var col = stack % 8;
                var row = (stack / 8) % 8;
                pos += new FixedVector2((col - 4) * step, (row - 4) * step);
            }

            spots.Add(pos);
        }

        return spots;
    }

    private static List<(int X, int Y)> FrontTiles(Simulation sim, BuildingState hq, BuildingState enemy, int count) {
        var taken = new HashSet<long>();
        foreach (var unit in sim.Units.Alive) {
            taken.Add(Pack(unit.Position.TileX, unit.Position.TileY));
        }

        var hqX = hq.TileX + Math.Max(1, hq.FootprintW) / 2;
        var hqY = hq.TileY + Math.Max(1, hq.FootprintH) / 2;
        var enemyX = enemy.TileX + Math.Max(1, enemy.FootprintW) / 2;
        var enemyY = enemy.TileY + Math.Max(1, enemy.FootprintH) / 2;
        var hqToEnemy = Math.Abs(hqX - enemyX) + Math.Abs(hqY - enemyY);
        var ranked = new List<(int X, int Y, int Ring, int ToEnemy)>();
        var seen = new HashSet<long>(taken);
        var facing = 0;
        var maxRing = Math.Max(sim.PathGrid.Width, sim.PathGrid.Height);
        for (var r = 1; r <= maxRing && facing < count; r++) {
            foreach (var (x, y) in RingAroundFootprint(hq, r)) {
                var key = Pack(x, y);
                if (!sim.PathGrid.IsWalkable(x, y) || !seen.Add(key)) {
                    continue;
                }

                var toEnemy = Math.Abs(x - enemyX) + Math.Abs(y - enemyY);
                ranked.Add((x, y, r, toEnemy));
                if (toEnemy <= hqToEnemy) {
                    facing++;
                }
            }
        }

        ranked.Sort((a, b) => {
            var fa = a.ToEnemy <= hqToEnemy ? 0 : 1;
            var fb = b.ToEnemy <= hqToEnemy ? 0 : 1;
            var side = fa.CompareTo(fb);
            if (side != 0) {
                return side;
            }

            var dist = a.ToEnemy.CompareTo(b.ToEnemy);
            return dist != 0 ? dist : a.Ring.CompareTo(b.Ring);
        });

        var spots = new List<(int X, int Y)>(Math.Min(count, ranked.Count));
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

        if (spots.Count == 0) {
            foreach (var (x, y) in RingAroundFootprint(hq, 1)) {
                if (sim.PathGrid.IsWalkable(x, y)) {
                    spots.Add((x, y));
                    break;
                }
            }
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

/// <summary>Chunked sidebar spawn so the studio profiler can pump a progress bar.</summary>
public sealed class DebugSidebarSpawnWork {
    public const int Batch = 256;
    private readonly Simulation _sim;
    private readonly int _playerId;
    private readonly string _defId;
    private readonly int _hp;
    private readonly string _tab;
    private readonly List<FixedVector2> _spots;
    private readonly List<UnitState> _kill;
    private readonly bool _despawn;
    private readonly FixedVector2 _enemyPos;
    private int _index;

    public DebugSidebarSpawnWork(
        Simulation sim,
        int playerId,
        string defId,
        int hp,
        string tab,
        List<FixedVector2> spots,
        FixedVector2 enemyPos,
        List<UnitState>? kill = null) {
        _sim = sim;
        _playerId = playerId;
        _defId = defId;
        _hp = hp;
        _tab = tab;
        _spots = spots;
        _kill = kill ?? [];
        _despawn = kill is not null;
        _enemyPos = enemyPos;
    }

    public static DebugSidebarSpawnWork Done(string result) {
        return new DebugSidebarSpawnWork(null!, 0, "", 0, "", [], default) { Result = result };
    }

    public static DebugSidebarSpawnWork Despawn(Simulation sim, string tab, string defId, List<UnitState> targets) {
        return new DebugSidebarSpawnWork(sim, 0, defId, 0, tab, [], default, targets);
    }

    public string Label => (_despawn ? "despawn " : "spawn ") + _tab;
    public int Percent {
        get {
            var total = _despawn ? _kill.Count : _spots.Count;
            return total == 0 ? 100 : (int)(_index * 100L / total);
        }
    }
    public string? Result { get; private set; }

    public bool Tick(int batch) {
        if (Result is not null) {
            return false;
        }

        if (_despawn) {
            return TickDespawn(batch);
        }

        if (_spots.Count == 0) {
            Result = "spawn: 0";
            return false;
        }

        var take = Math.Min(Math.Max(1, batch), _spots.Count - _index);
        for (var n = 0; n < take; n++, _index++) {
            var pos = _spots[_index];
            var unit = _sim.Units.TryCreate(_playerId, _defId, pos, _hp);
            if (unit is null) {
                Result = "spawn: hard cap " + UnitStore.HardCap;
                return false;
            }

            unit.Facing = UnitFacing.FromDelta(_enemyPos.X - pos.X, _enemyPos.Y - pos.Y);
        }

        if (_index < _spots.Count) {
            return true;
        }

        Result = "spawn: " + _spots.Count + "× " + _defId + " (" + _tab + " slot 1)";
        return false;
    }

    private bool TickDespawn(int batch) {
        if (_kill.Count == 0) {
            Result = "despawn: 0";
            return false;
        }

        var take = Math.Min(Math.Max(1, batch), _kill.Count - _index);
        for (var n = 0; n < take; n++, _index++) {
            var unit = _kill[_index];
            if (unit.Alive) {
                _sim.Units.Kill(unit);
            }
        }

        if (_index < _kill.Count) {
            return true;
        }

        Result = "despawn: " + _kill.Count + "× " + _defId + " (" + _tab + ")";
        return false;
    }
}
