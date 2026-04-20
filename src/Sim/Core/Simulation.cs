using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.AI;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.FogOfWar;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Production;
using T1InvRec.Sim.Replay;
using T1InvRec.Sim.Snapshots;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/Simulation.cs
 *
 * Headless RTS match: applies commands, moves, harvests, fights, produces, AI.
 * - No MonoGame/UI. Client submits GameCommands and reads SimSnapshot.
 */

/// <summary>Headless RTS simulation entry point and tick coordinator.</summary>
public sealed class Simulation {
    private readonly DefinitionRegistry _data;
    private readonly MapDef _map;
    private readonly CommandValidator _validator = new();
    private readonly PathfindingSystem _path = new();
    private readonly ProductionSystem _production = new();
    private readonly CombatSystem _combat = new();
    private readonly AiSystem _ai = new();
    private readonly FogOfWarSystem _fog = new();
    private readonly SnapshotBuilder _snapshots = new();
    private readonly DeterministicRng _rng;
    private readonly SimulationSettings _settings;

    public Simulation(DefinitionRegistry data, MapDef map, int seed = 1)
        : this(data, map, new SimulationSettings { Seed = seed, EnableAi = true, HumanPlayerCount = 1 }) {
    }

    public Simulation(DefinitionRegistry data, MapDef map, SimulationSettings settings) {
        _data = data;
        _map = map;
        _settings = settings;
        _rng = new DeterministicRng(settings.Seed);
        PathGrid = new PathGrid(map);
        Fog = new FogGrid(map.Width, map.Height);
        Economy.LoadFromMap(map.Ore);
        var credits = settings.StartingCredits >= 0 ? settings.StartingCredits : data.Balance.StartingCredits;
        for (var p = 0; p < 8; p++) {
            Economy.SetCredits(p, credits);
        }

        SpawnPlayers();
    }

    public int Tick { get; private set; }
    public string MapId => _map.Id;
    public MapDef Map => _map;
    public UnitStore Units { get; } = new();
    public BuildingStore Buildings { get; } = new();
    public EconomySystem Economy { get; } = new();
    public CommandQueue Queue { get; } = new();
    public PathGrid PathGrid { get; }
    public FogGrid Fog { get; }
    public ReplayLog Replay { get; } = new();
    public int WinnerPlayerId { get; private set; } = -1;
    public IReadOnlyList<CombatEvent> LastCombatEvents => _combat.Events;
    public List<(string Kind, FixedVector2 Position)> LastWorldEvents { get; } = [];
    public string?[] ReadyToPlace { get; } = new string?[8];

    public void Enqueue(GameCommand command) => Queue.Enqueue(command);

    public void Step() {
        LastWorldEvents.Clear();
        if (WinnerPlayerId >= 0) {
            return;
        }

        if (Tick > 80 && _settings.EnableAi) {
            foreach (var slot in ActivePlayers()) {
                if (!slot.IsHuman) {
                    _ai.Tick(slot.PlayerId, Tick, _data, Units, Buildings, Economy, Queue);
                }
            }
        }

        foreach (var command in Queue.Dequeue(Tick)) {
            Replay.Record(command);
            Apply(command);
        }

        MoveUnits();
        Harvest();
        _combat.Tick(_data, Units, Buildings);
        _production.Tick(_data, Buildings, Units, PathGrid);
        foreach (var finished in _production.FinishedBuildings) {
            ReadyToPlace[finished.PlayerId] = finished.DefId;
            LastWorldEvents.Add(("construction_complete", FixedVector2.FromTile(0, 0)));
        }

        foreach (var finished in _production.FinishedUnits) {
            LastWorldEvents.Add(("unit_ready", finished.Position));
        }

        foreach (var ev in _combat.Events) {
            LastWorldEvents.Add((ev.Kind, ev.Position));
        }

        _fog.Tick(Fog, _data, Units, Buildings);
        EvaluateVictory();
        Tick++;
    }

    public SimSnapshot Snapshot() {
        return _snapshots.Build(Tick, _map.Id, WinnerPlayerId, _data, Units, Buildings, Economy, ReadyToPlace, Fog);
    }

    public StateChecksum Checksum() {
        return StateChecksum.Compute(Tick, WinnerPlayerId, _rng.State, Units, Buildings, Economy);
    }

    private void Apply(GameCommand command) {
        if (!_validator.IsLegal(command, Units, Buildings)) {
            return;
        }

        switch (command.Type) {
            case CommandType.Move:
                IssueMove(command.Source, command.Destination, UnitOrder.Move);
                break;
            case CommandType.Attack:
                var unit = Units.Get(command.Source);
                if (unit is null) {
                    return;
                }

                unit.Target = command.Target;
                unit.Order = UnitOrder.AttackMove;
                unit.Goal = command.Destination;
                SetPath(unit, command.Destination);
                break;
            case CommandType.Stop:
                if (Units.Get(command.Source) is { } stop) {
                    stop.Order = UnitOrder.Idle;
                    stop.Path.Clear();
                    stop.Target = EntityId.None;
                }

                break;
            case CommandType.Harvest:
                if (Units.Get(command.Source) is { } harv && _data.Unit(harv.DefId).CanHarvest) {
                    harv.Order = UnitOrder.Harvest;
                    harv.Goal = command.Destination;
                    SetPath(harv, command.Destination);
                }

                break;
            case CommandType.Produce:
                TryProduce(command);
                break;
            case CommandType.PlaceBuilding:
                TryPlace(command);
                break;
            case CommandType.Repair:
                TryRepair(command);
                break;
            case CommandType.Sell:
                TrySell(command);
                break;
        }
    }

    private void IssueMove(EntityId id, FixedVector2 dest, UnitOrder order) {
        var unit = Units.Get(id);
        if (unit is null) {
            return;
        }

        unit.Order = order;
        unit.Goal = dest;
        unit.Target = EntityId.None;
        SetPath(unit, dest);
    }

    private void SetPath(UnitState unit, FixedVector2 dest) {
        unit.Path = _path.FindPath(PathGrid, unit.Position.TileX, unit.Position.TileY, dest.TileX, dest.TileY);
        unit.PathIndex = 0;
    }

    private void TryProduce(GameCommand command) {
        if (command.DefId is null) {
            return;
        }

        var building = command.Source.IsNone ? FindProducer(command.PlayerId, command.DefId) : Buildings.Get(command.Source);
        if (building is null || !building.IsComplete || building.ProductionDefId is not null) {
            return;
        }

        if (_data.HasUnit(command.DefId)) {
            var def = _data.Unit(command.DefId);
            if (!_data.Building(building.DefId).ProducesUnitIds.Contains(def.Id)) {
                return;
            }

            if (!Economy.TrySpend(command.PlayerId, def.CostCredits)) {
                LastWorldEvents.Add(("not_enough_resources", building.Id.IsNone ? default : FixedVector2.FromTile(building.TileX, building.TileY)));
                return;
            }

            building.ProductionDefId = def.Id;
            building.ProductionRemaining = def.BuildTicks;
            LastWorldEvents.Add(("training", FixedVector2.FromTile(building.TileX, building.TileY)));
            return;
        }

        if (_data.HasBuilding(command.DefId)) {
            if (ReadyToPlace[command.PlayerId] is not null) {
                return;
            }

            var def = _data.Building(command.DefId);
            var producer = _data.Building(building.DefId);
            var sameFaction = def.Faction == producer.Faction || def.Faction == FactionId.Common;
            var hqCanPlace = producer.CanPlaceBuildings && sameFaction && def.Id != producer.Id && def.Role is not "hq" and not "wall";
            if (!producer.PlaceableBuildingIds.Contains(def.Id) && def.SidebarTab != "defense" && !hqCanPlace) {
                return;
            }

            if (def.SidebarTab == "defense" && !producer.CanPlaceBuildings && producer.Role != "barracks") {
                var hq = Buildings.FindHq(command.PlayerId);
                if (hq is null) {
                    return;
                }

                building = hq;
            }

            if (!Economy.TrySpend(command.PlayerId, def.CostCredits)) {
                LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY)));
                return;
            }

            building.ProductionDefId = def.Id;
            building.ProductionRemaining = def.BuildTicks;
        }
    }

    private BuildingState? FindProducer(int playerId, string defId) {
        foreach (var building in Buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete || building.ProductionDefId is not null) {
                continue;
            }

            var def = _data.Building(building.DefId);
            var unitId = _data.HasUnit(defId) ? _data.Unit(defId).Id : defId;
            var buildingId = _data.HasBuilding(defId) ? _data.Building(defId).Id : defId;
            if (def.ProducesUnitIds.Contains(unitId) || def.PlaceableBuildingIds.Contains(buildingId) || def.CanPlaceBuildings) {
                if (_data.HasBuilding(defId) && def.CanPlaceBuildings) {
                    return building;
                }

                if (def.ProducesUnitIds.Contains(unitId)) {
                    return building;
                }
            }
        }

        return Buildings.FindHq(playerId);
    }

    private void TryPlace(GameCommand command) {
        if (command.DefId is null) {
            return;
        }

        var def = _data.Building(command.DefId);
        var tx = command.Destination.TileX;
        var ty = command.Destination.TileY;
        var prepaid = string.Equals(ReadyToPlace[command.PlayerId], def.Id, StringComparison.Ordinal);
        if (!CanPlace(tx, ty, def.Footprint)) {
            return;
        }

        if (!prepaid && !Economy.TrySpend(command.PlayerId, def.CostCredits)) {
            LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(tx, ty)));
            return;
        }

        if (prepaid) {
            ReadyToPlace[command.PlayerId] = null;
        }

        Buildings.Create(command.PlayerId, def.Id, tx, ty, def.MaxHp, prepaid ? 0 : def.BuildTicks, def.Footprint);
        PathGrid.SetBlocked(tx, ty, def.Footprint, true);
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty)));
    }

    private void TryRepair(GameCommand command) {
        var building = Buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || building.Hp >= _data.Building(building.DefId).MaxHp) {
            return;
        }

        var missing = _data.Building(building.DefId).MaxHp - building.Hp;
        var cost = Math.Max(1, missing / 4);
        if (!Economy.TrySpend(command.PlayerId, cost)) {
            LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY)));
            return;
        }

        building.Hp = _data.Building(building.DefId).MaxHp;
        LastWorldEvents.Add(("repair", FixedVector2.FromTile(building.TileX, building.TileY)));
    }

    private void TrySell(GameCommand command) {
        var building = Buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || SkirmishKit.IsHq(building.DefId)) {
            return;
        }

        var def = _data.Building(building.DefId);
        Economy.Add(command.PlayerId, def.CostCredits / 2);
        PathGrid.SetBlocked(building.TileX, building.TileY, def.Footprint, false);
        Buildings.Kill(building);
        LastWorldEvents.Add(("sell", FixedVector2.FromTile(building.TileX, building.TileY)));
    }

    public bool CanPlace(int tx, int ty, int footprint) {
        for (var dy = 0; dy < footprint; dy++) {
            for (var dx = 0; dx < footprint; dx++) {
                var x = tx + dx;
                var y = ty + dy;
                if (!PathGrid.IsWalkable(x, y) || Buildings.Occupies(x, y, 1)) {
                    return false;
                }
            }
        }

        return true;
    }

    private void MoveUnits() {
        foreach (var unit in Units.Alive) {
            if (unit.Order is UnitOrder.Idle) {
                unit.Moving = false;
                continue;
            }

            if (unit.PathIndex >= unit.Path.Count) {
                if (unit.Order == UnitOrder.Move) {
                    unit.Order = UnitOrder.Idle;
                } else if (unit.Order is UnitOrder.Attack or UnitOrder.AttackMove) {
                    SetPath(unit, unit.Goal);
                }

                continue;
            }

            var speed = _data.Unit(unit.DefId).MoveSpeed;
            var waypoint = unit.Path[unit.PathIndex];
            var before = unit.Position;
            unit.Position = unit.Position.MoveTowards(waypoint, speed);
            var dx = unit.Position.X - before.X;
            var dy = unit.Position.Y - before.Y;
            unit.Moving = dx != 0 || dy != 0;
            if (unit.Moving) {
                unit.Facing = Math.Abs(dx) >= Math.Abs(dy) ? (dx >= 0 ? 0 : 2) : (dy >= 0 ? 1 : 3);
            }

            if ((unit.Position - waypoint).LengthSquared < 16 * 16) {
                unit.PathIndex++;
            }
        }
    }

    private void Harvest() {
        var rate = _data.Balance.HarvestPerTick;
        var cargoMaxDefault = 200;
        foreach (var unit in Units.Alive) {
            var def = _data.Unit(unit.DefId);
            if (!def.CanHarvest) {
                continue;
            }

            var cap = def.CargoCapacity > 0 ? def.CargoCapacity : cargoMaxDefault;

            if (unit.Order == UnitOrder.Harvest) {
                if (unit.Cargo >= cap) {
                    ReturnToHq(unit);
                    continue;
                }

                var node = Economy.NearestOre(unit.Position.TileX, unit.Position.TileY);
                if (node is null) {
                    unit.Order = UnitOrder.Idle;
                    continue;
                }

                var dist = Math.Abs(node.TileX - unit.Position.TileX) + Math.Abs(node.TileY - unit.Position.TileY);
                if (dist > 1) {
                    if (unit.PathIndex >= unit.Path.Count) {
                        SetPath(unit, FixedVector2.FromTile(node.TileX, node.TileY));
                    }

                    continue;
                }

                var take = Math.Min(rate, Math.Min(node.Remaining, cap - unit.Cargo));
                node.Remaining -= take;
                unit.Cargo += take;
                LastWorldEvents.Add(("harvest", unit.Position));
                if (unit.Cargo >= cap) {
                    ReturnToHq(unit);
                }
            } else if (unit.Order == UnitOrder.ReturnOre) {
                var hq = Buildings.FindHq(unit.PlayerId);
                if (hq is null) {
                    unit.Order = UnitOrder.Idle;
                    continue;
                }

                var dist = Math.Abs(hq.TileX - unit.Position.TileX) + Math.Abs(hq.TileY - unit.Position.TileY);
                if (dist > 2) {
                    if (unit.PathIndex >= unit.Path.Count) {
                        SetPath(unit, FixedVector2.FromTile(hq.TileX, hq.TileY));
                    }

                    continue;
                }

                Economy.Add(unit.PlayerId, unit.Cargo);
                LastWorldEvents.Add(("deposit", unit.Position));
                unit.Cargo = 0;
                var ore = Economy.NearestOre(unit.Position.TileX, unit.Position.TileY);
                if (ore is not null) {
                    unit.Order = UnitOrder.Harvest;
                    SetPath(unit, FixedVector2.FromTile(ore.TileX, ore.TileY));
                } else {
                    unit.Order = UnitOrder.Idle;
                }
            } else if (unit.Order == UnitOrder.Idle && unit.Cargo == 0) {
                var ore = Economy.NearestOre(unit.Position.TileX, unit.Position.TileY);
                if (ore is not null) {
                    unit.Order = UnitOrder.Harvest;
                    SetPath(unit, FixedVector2.FromTile(ore.TileX, ore.TileY));
                }
            }
        }
    }

    private void ReturnToHq(UnitState unit) {
        var hq = Buildings.FindHq(unit.PlayerId);
        if (hq is null) {
            unit.Order = UnitOrder.Idle;
            return;
        }

        unit.Order = UnitOrder.ReturnOre;
        SetPath(unit, FixedVector2.FromTile(hq.TileX, hq.TileY));
    }

    private void EvaluateVictory() {
        var players = ActivePlayers().Select(p => p.PlayerId).Distinct().ToArray();
        if (players.Length < 2) {
            return;
        }

        var alive = players.Where(p => Units.CountFor(p) > 0 || Buildings.CountFor(p) > 0).ToArray();
        if (alive.Length == 1) {
            WinnerPlayerId = alive[0];
        }
    }

    private IReadOnlyList<SimPlayerSlot> ActivePlayers() {
        if (_settings.Players.Count > 0) {
            return _settings.Players;
        }

        return [
            new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
            new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
        ];
    }

    private void SpawnPlayers() {
        var players = ActivePlayers();
        foreach (var slot in players) {
            var spawn = SpawnFor(slot.SpawnSlot, slot.PlayerId);
            var (sx, sy) = _map.LandCell(spawn.X, spawn.Y);
            var hq = SkirmishKit.HqOf(_data, slot.Faction)
                     ?? _data.Building("naaf_hq");
            var building = Buildings.Create(slot.PlayerId, hq.Id, sx, sy, hq.MaxHp, 0, hq.Footprint);
            PathGrid.SetBlocked(building.TileX, building.TileY, hq.Footprint, true);
            SeedOreNear(sx, sy);

            var infantry = SkirmishKit.FirstOf(_data, slot.Faction, "infantry")
                           ?? _data.Unit("naaf_ranger_squad");
            Units.Create(slot.PlayerId, infantry.Id, FixedVector2.FromTile(sx + 2, sy), infantry.MaxHp);
            var harvester = SkirmishKit.FirstOf(_data, slot.Faction, "harvester")
                            ?? _data.Unit("naaf_extractor");
            Units.Create(slot.PlayerId, harvester.Id, FixedVector2.FromTile(sx + 2, sy + 1), harvester.MaxHp);
        }
    }

    private MapSpawnDef SpawnFor(int spawnSlot, int playerId) {
        foreach (var spawn in _map.Spawns) {
            if (spawn.Slot == spawnSlot) {
                return spawn;
            }
        }

        if (playerId >= 0 && playerId < _map.Spawns.Count) {
            return _map.Spawns[playerId];
        }

        return _map.Spawns.Count > 0
            ? _map.Spawns[0]
            : new MapSpawnDef { Slot = spawnSlot, X = 8, Y = 8 };
    }

    private void SeedOreNear(int sx, int sy) {
        var nearest = Economy.NearestOre(sx, sy);
        var far = nearest is null
                  || Math.Abs(nearest.TileX - sx) + Math.Abs(nearest.TileY - sy) > 18;
        if (!far) {
            return;
        }

        var spots = new (int X, int Y)[] { (sx + 6, sy + 2), (sx + 7, sy + 3), (sx + 5, sy + 4), (sx + 8, sy + 1) };
        foreach (var (x, y) in spots) {
            var (lx, ly) = _map.LandCell(x, y);
            Economy.Ore.Add(new OreNodeState { TileX = lx, TileY = ly, Remaining = 2500 });
        }
    }
}
