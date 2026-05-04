using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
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
using T1InvRec.Sim.Tech;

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
    private readonly ProductionBook _orders = new();
    private readonly CombatSystem _combat = new();
    private readonly AiSystem _ai = new();
    private readonly HashSet<long> _claimedSlots = [];
    private int[] _occupancy = [];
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
            Economy.SetOre(p, data.Balance.StartingOre);
            Economy.SetWater(p, data.Balance.StartingWater);
        }

        _combat.IsAllied = Allied;
        SpawnPlayers();
    }

    public int Tick { get; private set; }
    public string MapId => _map.Id;
    public MapDef Map => _map;
    public UnitStore Units { get; } = new();
    public BuildingStore Buildings { get; } = new();
    public EconomySystem Economy { get; } = new();
    public PowerSystem Power { get; } = new();
    public TechTreeSystem Tech { get; } = new();
    public CommandQueue Queue { get; } = new();
    public PathGrid PathGrid { get; }
    public FogGrid Fog { get; }
    public ReplayLog Replay { get; } = new();
    public int WinnerPlayerId { get; private set; } = -1;
    public IReadOnlyList<CombatEvent> LastCombatEvents => _combat.Events;
    public List<(string Kind, FixedVector2 Position, int PlayerId)> LastWorldEvents { get; } = [];
    public string?[] ReadyToPlace { get; } = new string?[8];
    public ProductionBook Production => _orders;
    public IReadOnlyList<SimPlayerSlot> Players => ActivePlayers();
    private readonly bool[,] _allies = new bool[8, 8];

    public bool Allied(int a, int b) {
        if ((uint)a > 7 || (uint)b > 7) {
            return a == b;
        }

        return a == b || _allies[a, b];
    }

    public void SetAlly(int a, int b, bool allied) {
        if (a == b || (uint)a > 7 || (uint)b > 7) {
            return;
        }

        _allies[a, b] = allied;
        _allies[b, a] = allied;
    }

    public void ToggleAlly(int a, int b) => SetAlly(a, b, !Allied(a, b));

    public void Enqueue(GameCommand command) {
        Queue.Enqueue(command.TargetTick == 0 ? command with { TargetTick = Tick } : command);
    }

    public void Step() {
        LastWorldEvents.Clear();
        if (WinnerPlayerId >= 0) {
            return;
        }

        if (_settings.EnableAi) {
            foreach (var slot in ActivePlayers()) {
                if (!slot.IsHuman) {
                    _ai.Tick(slot.PlayerId, Tick, slot.Difficulty, _data, Units, Buildings, Economy, Queue, this);
                }
            }
        }

        EnsureOccupancy();
        FillOccupancy();
        foreach (var command in Queue.Dequeue(Tick)) {
            Replay.Record(command);
            Apply(command);
        }

        MoveUnits();
        Harvest();
        Power.Refresh(_data, Buildings);
        _combat.Tick(_data, Units, Buildings);
        _production.Tick(Buildings, playerId => Power.LowPower(playerId));
        AdvanceQueues();

        foreach (var ev in _combat.Events) {
            LastWorldEvents.Add((ev.Kind, ev.Position, ev.PlayerId));
        }

        _fog.Tick(Fog, _data, Units, Buildings);
        EvaluateVictory();
        Tick++;
    }

    public SimSnapshot Snapshot() {
        return _snapshots.Build(Tick, _map.Id, WinnerPlayerId, _data, Units, Buildings, Economy, Power, ReadyToPlace, Fog, _orders);
    }

    public StateChecksum Checksum() {
        return StateChecksum.Compute(Tick, WinnerPlayerId, _rng.State, Units, Buildings, Economy, _orders);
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
            case CommandType.HoldCancel:
                TryHoldCancel(command);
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
            case CommandType.Deploy:
                TryDeploy(command);
                break;
        }
    }

    private void IssueMove(EntityId id, FixedVector2 dest, UnitOrder order) {
        var unit = Units.Get(id);
        if (unit is null) {
            return;
        }

        unit.Order = order;
        unit.Target = EntityId.None;
        SetPath(unit, dest);
    }

    private void SetPath(UnitState unit, FixedVector2 dest, bool avoidUnits = true) {
        RefreshClaimedSlots(except: unit.Id.Value);
        var slot = GoalSlots.NextFree(PathGrid, _claimedSlots, dest.TileX, dest.TileY);
        unit.Goal = slot;
        unit.PathIndex = 0;
        unit.StuckTicks = 0;
        EnsureOccupancy();
        var self = unit.Id.Value;
        unit.Path = avoidUnits
            ? _path.FindPath(PathGrid, unit.Position.TileX, unit.Position.TileY, slot.TileX, slot.TileY,
                (x, y) => OccupiedByOther(x, y, self))
            : [];
        if (unit.Path.Count == 0) {
            unit.Path = _path.FindPath(PathGrid, unit.Position.TileX, unit.Position.TileY, slot.TileX, slot.TileY);
        }
    }

    private void RefreshClaimedSlots(int except) {
        _claimedSlots.Clear();
        foreach (var other in Units.Alive) {
            if (other.Id.Value == except || other.Order == UnitOrder.Idle) {
                continue;
            }

            _claimedSlots.Add(GoalSlots.Pack(other.Goal.TileX, other.Goal.TileY));
        }
    }

    private void TryProduce(GameCommand command) {
        if (command.DefId is null) {
            return;
        }

        if (_orders.TryResume(command.PlayerId, command.DefId)) {
            SyncReady(command.PlayerId);
            return;
        }

        var building = command.Source.IsNone ? FindProducer(command.PlayerId, command.DefId) : Buildings.Get(command.Source);
        if (building is null || !building.IsComplete) {
            return;
        }

        if (_data.HasUnit(command.DefId)) {
            var def = _data.Unit(command.DefId);
            if (!_data.Building(building.DefId).ProducesUnitIds.Contains(def.Id)) {
                building = FindProducer(command.PlayerId, def.Id);
                if (building is null || !_data.Building(building.DefId).ProducesUnitIds.Contains(def.Id)) {
                    return;
                }
            }

            var faction = PlayerFaction(command.PlayerId);
            if (!Tech.IsUnlocked(_data, faction, Tech.CompletedBuildings(Buildings, command.PlayerId), def.Id)) {
                return;
            }

            if (!Economy.TrySpend(command.PlayerId, def.Cost, faction)) {
                LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
                return;
            }

            _orders.Enqueue(command.PlayerId, def.Id, isBuilding: false, def.BuildTicks);
            LastWorldEvents.Add(("training", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
            SyncReady(command.PlayerId);
            return;
        }

        if (_data.HasBuilding(command.DefId)) {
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

            var faction = PlayerFaction(command.PlayerId);
            if (!Tech.IsUnlocked(_data, faction, Tech.CompletedBuildings(Buildings, command.PlayerId), def.Id)) {
                return;
            }

            if (!Economy.TrySpend(command.PlayerId, def.Cost, faction)) {
                LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
                return;
            }

            _orders.Enqueue(command.PlayerId, def.Id, isBuilding: true, def.BuildTicks);
            SyncReady(command.PlayerId);
        }
    }

    private void TryHoldCancel(GameCommand command) {
        if (command.DefId is null) {
            return;
        }

        if (!_orders.HoldCancel(command.PlayerId, command.DefId, _data, Economy, PlayerFaction(command.PlayerId))) {
            return;
        }

        SyncReady(command.PlayerId);
    }

    private void AdvanceQueues() {
        for (var playerId = 0; playerId < 8; playerId++) {
            var finished = _orders.Advance(playerId, Power.LowPower(playerId));
            if (finished is null) {
                SyncReady(playerId);
                continue;
            }

            if (finished.IsBuilding) {
                LastWorldEvents.Add(("construction_complete", FixedVector2.FromTile(0, 0), playerId));
            } else if (_data.HasUnit(finished.DefId)) {
                var def = _data.Unit(finished.DefId);
                var spawn = ProductionSystem.SpawnBeside(PathGrid, Buildings, playerId, def.Id, _data);
                Units.Create(playerId, def.Id, spawn, def.MaxHp);
                LastWorldEvents.Add(("unit_ready", spawn, playerId));
            }

            SyncReady(playerId);
        }
    }

    private void SyncReady(int playerId) {
        if ((uint)playerId < 8u) {
            ReadyToPlace[playerId] = _orders.ReadyId(playerId);
        }

        SyncProducerMirror(playerId);
    }

    private void SyncProducerMirror(int playerId) {
        foreach (var building in Buildings.Alive) {
            if (building.PlayerId != playerId) {
                continue;
            }

            building.ProductionDefId = null;
            building.ProductionRemaining = 0;
        }

        var front = _orders.Front(playerId);
        if (front is null || front.Ready || front.Standby) {
            return;
        }

        var producer = FindProducer(playerId, front.DefId);
        if (producer is null) {
            return;
        }

        producer.ProductionDefId = front.DefId;
        producer.ProductionRemaining = front.Remaining;
    }

    private FactionId PlayerFaction(int playerId) {
        foreach (var slot in ActivePlayers()) {
            if (slot.PlayerId == playerId) {
                return slot.Faction;
            }
        }

        var hq = Buildings.FindHq(playerId);
        return hq is not null && _data.TryGetBuilding(hq.DefId, out var def) ? def.Faction : FactionId.NAAF;
    }

    private BuildingState? FindProducer(int playerId, string defId) {
        foreach (var building in Buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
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
        if (!CanPlaceBuilding(command.PlayerId, tx, ty, def.WidthTiles, def.HeightTiles)) {
            return;
        }

        var faction = PlayerFaction(command.PlayerId);
        if (!Tech.IsUnlocked(_data, faction, Tech.CompletedBuildings(Buildings, command.PlayerId), def.Id)) {
            return;
        }

        if (!prepaid && !Economy.TrySpend(command.PlayerId, def.Cost, faction)) {
            LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(tx, ty), command.PlayerId));
            return;
        }

        if (prepaid) {
            ReadyToPlace[command.PlayerId] = null;
            _orders.CompleteReady(command.PlayerId, def.Id);
            SyncReady(command.PlayerId);
        }

        Buildings.Create(command.PlayerId, def.Id, tx, ty, def.MaxHp, prepaid ? 0 : def.BuildTicks, def.WidthTiles, def.HeightTiles);
        PathGrid.SetBlocked(tx, ty, def.WidthTiles, def.HeightTiles, true);
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty), command.PlayerId));
    }

    private void TryRepair(GameCommand command) {
        var building = Buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || building.Hp >= _data.Building(building.DefId).MaxHp) {
            return;
        }

        var missing = _data.Building(building.DefId).MaxHp - building.Hp;
        var cost = Math.Max(1, missing / 4);
        if (!Economy.TrySpend(command.PlayerId, cost)) {
            LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
            return;
        }

        building.Hp = _data.Building(building.DefId).MaxHp;
        LastWorldEvents.Add(("repair", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
    }

    private void TrySell(GameCommand command) {
        var building = Buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || SkirmishKit.IsHq(building.DefId)) {
            return;
        }

        var def = _data.Building(building.DefId);
        Economy.Add(command.PlayerId, def.CostCredits / 2);
        PathGrid.SetBlocked(building.TileX, building.TileY, building.FootprintW, building.FootprintH, false);
        Buildings.Kill(building);
        LastWorldEvents.Add(("sell", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
    }

    private void TryDeploy(GameCommand command) {
        var unit = Units.Get(command.Source);
        if (unit is null || !_data.Unit(unit.DefId).CanDeploy) {
            return;
        }

        var hq = SkirmishKit.HqOf(_data, PlayerFaction(command.PlayerId)) ?? _data.Building("naaf_hq");
        var tx = unit.Position.TileX;
        var ty = unit.Position.TileY;
        if (!PlacementRules.CanPlace(PathGrid, Buildings, Units, Economy, command.PlayerId, tx, ty, hq.WidthTiles, hq.HeightTiles, requireRadius: false, ignoreUnitId: unit.Id.Value)) {
            return;
        }

        Units.Kill(unit);
        Buildings.Create(command.PlayerId, hq.Id, tx, ty, hq.MaxHp, 0, hq.WidthTiles, hq.HeightTiles);
        PathGrid.SetBlocked(tx, ty, hq.WidthTiles, hq.HeightTiles, true);
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty), command.PlayerId));
    }

    public bool CanPlace(int tx, int ty, int footprint) {
        return CanPlace(tx, ty, footprint, footprint);
    }

    public bool CanPlace(int tx, int ty, int width, int height) {
        return PlacementRules.CanPlace(PathGrid, Buildings, Units, Economy, 0, tx, ty, width, height, requireRadius: false);
    }

    public bool CanPlaceBuilding(int playerId, int tx, int ty, int footprint) {
        return CanPlaceBuilding(playerId, tx, ty, footprint, footprint);
    }

    public bool CanPlaceBuilding(int playerId, int tx, int ty, int width, int height) {
        return PlacementRules.CanPlace(PathGrid, Buildings, Units, Economy, playerId, tx, ty, width, height, requireRadius: true);
    }

    public PlacementTile[] QueryPlacement(int playerId, int tx, int ty, int footprint) {
        return QueryPlacement(playerId, tx, ty, footprint, footprint);
    }

    public PlacementTile[] QueryPlacement(int playerId, int tx, int ty, int width, int height) {
        return PlacementRules.Query(PathGrid, Buildings, Units, Economy, playerId, tx, ty, width, height);
    }

    private void MoveUnits() {
        EnsureOccupancy();
        FillOccupancy();
        foreach (var unit in Units.Alive) {
            if (unit.Order is UnitOrder.Idle) {
                unit.Moving = false;
                unit.StuckTicks = 0;
                continue;
            }

            var arrived = (unit.Position - unit.Goal).LengthSquared < 96 * 96;
            if (arrived && unit.Order == UnitOrder.Move) {
                unit.Order = UnitOrder.Idle;
                unit.Moving = false;
                unit.StuckTicks = 0;
                unit.Path.Clear();
                continue;
            }

            var waypoint = Steer(unit);
            var speed = _data.Unit(unit.DefId).MoveSpeed;
            var before = unit.Position;
            var proposed = unit.Position.MoveTowards(waypoint, speed);
            if (!AcceptMove(unit, proposed)) {
                TryGiveWay(unit, proposed);
            }

            if (!AcceptMove(unit, proposed)) {
                proposed = LocalAvoidance.Detour(
                    PathGrid,
                    unit.Position,
                    waypoint,
                    unit.Goal,
                    speed,
                    (x, y) => OccupiedByOther(x, y, unit.Id.Value));
            }

            if (!AcceptMove(unit, proposed)) {
                unit.Moving = false;
                NoteStuck(unit);
                continue;
            }

            ClearOccupancy(before.TileX, before.TileY, unit.Id.Value);
            unit.Position = proposed;
            MarkOccupancy(proposed.TileX, proposed.TileY, unit.Id.Value);
            var dx = proposed.X - before.X;
            var dy = proposed.Y - before.Y;
            unit.Moving = dx != 0 || dy != 0;
            if (unit.Moving) {
                unit.StuckTicks = 0;
                unit.Facing = Math.Abs(dx) >= Math.Abs(dy) ? (dx >= 0 ? 0 : 2) : (dy >= 0 ? 1 : 3);
            } else {
                NoteStuck(unit);
            }
        }

        SeparateUnits();
    }

    private void NoteStuck(UnitState unit) {
        unit.StuckTicks++;
        if (unit.StuckTicks < 3) {
            return;
        }

        unit.StuckTicks = 0;
        unit.PathIndex = 0;
        var self = unit.Id.Value;
        unit.Path = _path.FindPath(
            PathGrid,
            unit.Position.TileX,
            unit.Position.TileY,
            unit.Goal.TileX,
            unit.Goal.TileY,
            (x, y) => OccupiedByOther(x, y, self));
        if (unit.Path.Count == 0) {
            unit.Path = _path.FindPath(
                PathGrid,
                unit.Position.TileX,
                unit.Position.TileY,
                unit.Goal.TileX,
                unit.Goal.TileY);
        }
    }

    private FixedVector2 Steer(UnitState unit) {
        while (unit.PathIndex < unit.Path.Count) {
            var wp = unit.Path[unit.PathIndex];
            var close = (unit.Position - wp).LengthSquared < 64 * 64;
            var occupied = OccupiedByOther(wp.TileX, wp.TileY, unit.Id.Value);
            if (close || occupied) {
                unit.PathIndex++;
                continue;
            }

            return wp;
        }

        return unit.Goal;
    }

    private bool AcceptMove(UnitState unit, FixedVector2 proposed) {
        var tx = proposed.TileX;
        var ty = proposed.TileY;
        if (tx == unit.Position.TileX && ty == unit.Position.TileY) {
            return true;
        }

        return PathGrid.IsWalkable(tx, ty) && !OccupiedByOther(tx, ty, unit.Id.Value);
    }

    private bool TryGiveWay(UnitState mover, FixedVector2 proposed) {
        var tx = proposed.TileX;
        var ty = proposed.TileY;
        var id = OccupantId(tx, ty);
        if (id == 0 || id == mover.Id.Value) {
            return false;
        }

        var blocker = Units.Get(new EntityId(id));
        if (blocker is null || blocker.Order != UnitOrder.Idle) {
            return false;
        }

        var bx = blocker.Position.TileX;
        var by = blocker.Position.TileY;
        var mx = mover.Position.TileX;
        var my = mover.Position.TileY;
        foreach (var (dx, dy) in LocalAvoidance.GiveWayOrder(bx, by, mx, my)) {
            var nx = bx + dx;
            var ny = by + dy;
            if (nx == mx && ny == my) {
                continue;
            }

            if (!PathGrid.IsWalkable(nx, ny) || OccupiedByOther(nx, ny, blocker.Id.Value)) {
                continue;
            }

            ClearOccupancy(bx, by, blocker.Id.Value);
            blocker.Position = FixedVector2.FromTile(nx, ny);
            MarkOccupancy(nx, ny, blocker.Id.Value);
            return true;
        }

        return false;
    }

    private void SeparateUnits() {
        const int minDist = 420;
        var minSq = (long)minDist * minDist;
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var a = alive[i];
            for (var j = i + 1; j < alive.Count; j++) {
                var b = alive[j];
                var delta = a.Position - b.Position;
                if (delta.LengthSquared == 0 || delta.LengthSquared >= minSq) {
                    if (delta.LengthSquared == 0) {
                        var bump = new FixedVector2(a.Id.Value > b.Id.Value ? 80 : -80, 0);
                        var pushed = a.Position + bump;
                        if (AcceptMove(a, pushed)) {
                            a.Position = pushed;
                        }
                    }

                    continue;
                }

                var dist = FixedVector2.IntegerSqrt(delta.LengthSquared);
                var push = (minDist - dist) / 2;
                if (push <= 0) {
                    continue;
                }

                var nx = delta.X * push / dist;
                var ny = delta.Y * push / dist;
                var pa = new FixedVector2(a.Position.X + nx, a.Position.Y + ny);
                var pb = new FixedVector2(b.Position.X - nx, b.Position.Y - ny);
                if (AcceptMove(a, pa)) {
                    a.Position = pa;
                }

                if (AcceptMove(b, pb)) {
                    b.Position = pb;
                }
            }
        }
    }

    private void EnsureOccupancy() {
        var n = PathGrid.Width * PathGrid.Height;
        if (_occupancy.Length != n) {
            _occupancy = new int[n];
        }
    }

    private void FillOccupancy() {
        Array.Clear(_occupancy);
        foreach (var unit in Units.Alive) {
            MarkOccupancy(unit.Position.TileX, unit.Position.TileY, unit.Id.Value);
        }
    }

    private void MarkOccupancy(int x, int y, int id) {
        if ((uint)x < (uint)PathGrid.Width && (uint)y < (uint)PathGrid.Height) {
            _occupancy[y * PathGrid.Width + x] = id;
        }
    }

    private void ClearOccupancy(int x, int y, int id) {
        if ((uint)x < (uint)PathGrid.Width && (uint)y < (uint)PathGrid.Height) {
            var i = y * PathGrid.Width + x;
            if (_occupancy[i] == id) {
                _occupancy[i] = 0;
            }
        }
    }

    private int OccupantId(int x, int y) {
        if (_occupancy.Length == 0
            || (uint)x >= (uint)PathGrid.Width
            || (uint)y >= (uint)PathGrid.Height) {
            return 0;
        }

        return _occupancy[y * PathGrid.Width + x];
    }

    private bool OccupiedByOther(int x, int y, int selfId) {
        if ((uint)x >= (uint)PathGrid.Width || (uint)y >= (uint)PathGrid.Height) {
            return true;
        }

        if (_occupancy.Length == 0) {
            return false;
        }

        var id = _occupancy[y * PathGrid.Width + x];
        return id != 0 && id != selfId;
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
                    if (unit.Path.Count == 0) {
                        SetPath(unit, FixedVector2.FromTile(node.TileX, node.TileY));
                    }

                    continue;
                }

                var take = Math.Min(rate, Math.Min(node.Remaining, cap - unit.Cargo));
                node.Remaining -= take;
                unit.Cargo += take;
                unit.CargoKind = node.Kind;
                LastWorldEvents.Add(("harvest", unit.Position, unit.PlayerId));
                if (unit.Cargo >= cap) {
                    ReturnToHq(unit);
                }
            } else if (unit.Order == UnitOrder.ReturnOre) {
                var drop = FindDropoff(unit.PlayerId);
                if (drop is null) {
                    unit.Order = UnitOrder.Idle;
                    continue;
                }

                var dist = Math.Abs(drop.TileX - unit.Position.TileX) + Math.Abs(drop.TileY - unit.Position.TileY);
                if (dist > 2) {
                    if (unit.Path.Count == 0) {
                        SetPath(unit, FixedVector2.FromTile(drop.TileX, drop.TileY));
                    }

                    continue;
                }

                Economy.Deposit(unit.PlayerId, unit.CargoKind, unit.Cargo, PlayerFaction(unit.PlayerId));
                LastWorldEvents.Add(("deposit", unit.Position, unit.PlayerId));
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
        var drop = FindDropoff(unit.PlayerId);
        if (drop is null) {
            unit.Order = UnitOrder.Idle;
            return;
        }

        unit.Order = UnitOrder.ReturnOre;
        SetPath(unit, FixedVector2.FromTile(drop.TileX, drop.TileY));
    }

    private BuildingState? FindDropoff(int playerId) {
        foreach (var building in Buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
                continue;
            }

            if (_data.TryGetBuilding(building.DefId, out var def) && def.Role == "economy") {
                return building;
            }
        }

        return Buildings.FindHq(playerId);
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
            var building = Buildings.Create(slot.PlayerId, hq.Id, sx, sy, hq.MaxHp, 0, hq.WidthTiles, hq.HeightTiles);
            PathGrid.SetBlocked(building.TileX, building.TileY, hq.WidthTiles, hq.HeightTiles, true);
            SeedOreNear(sx, sy);

            var infantry = SkirmishKit.FirstOf(_data, slot.Faction, "infantry")
                           ?? _data.Unit("naaf_ranger_squad");
            var harvester = SkirmishKit.FirstOf(_data, slot.Faction, "harvester")
                            ?? _data.Unit("naaf_extractor");
            Units.Create(slot.PlayerId, infantry.Id, WalkableBeside(sx, sy, hq.WidthTiles, hq.HeightTiles, 0), infantry.MaxHp);
            Units.Create(slot.PlayerId, harvester.Id, WalkableBeside(sx, sy, hq.WidthTiles, hq.HeightTiles, 1), harvester.MaxHp);
            if (!slot.IsHuman) {
                Economy.Add(slot.PlayerId, (int)slot.Difficulty * 350);
                var extras = (int)slot.Difficulty >= (int)AiDifficulty.Dangerous ? 2 : (int)slot.Difficulty >= (int)AiDifficulty.Competent ? 1 : 0;
                for (var i = 0; i < extras; i++) {
                    Units.Create(slot.PlayerId, infantry.Id, WalkableBeside(sx, sy, hq.WidthTiles, hq.HeightTiles, 2 + i), infantry.MaxHp);
                }
            }
        }
    }

    private FixedVector2 WalkableBeside(int sx, int sy, int width, int height, int slot) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        var spots = new (int X, int Y)[] {
            (sx + w, sy + slot),
            (sx + slot, sy + h),
            (sx + w, sy + h),
            (sx + w + 1, sy),
            (sx, sy + h + 1)
        };
        foreach (var (x, y) in spots) {
            var (lx, ly) = _map.LandCell(x, y);
            if (PathGrid.IsWalkable(lx, ly)) {
                return FixedVector2.FromTile(lx, ly);
            }
        }

        return FixedVector2.FromTile(sx + w, sy + slot);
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

        var spots = new (int X, int Y, string Kind)[] {
            (sx + 6, sy + 2, "ore"), (sx + 7, sy + 3, "ore"), (sx + 5, sy + 4, "ore"),
            (sx + 8, sy + 1, "oil"), (sx + 4, sy + 6, "oil"),
            (sx + 3, sy + 7, "water"), (sx + 9, sy + 5, "geo")
        };
        foreach (var (x, y, kind) in spots) {
            var (lx, ly) = _map.LandCell(x, y);
            Economy.Ore.Add(new OreNodeState { TileX = lx, TileY = ly, Remaining = 2500, Kind = kind });
        }
    }
}
