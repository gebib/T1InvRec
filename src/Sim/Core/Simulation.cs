using T1InvRec.Data.Debug;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Data.World;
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
    private readonly RegionGraph _regions = new();
    private readonly TiledFlowFields _flows = new();
    private bool _navDirty;
    private readonly ProductionSystem _production = new();
    private readonly ProductionBook _orders = new();
    private readonly CombatSystem _combat = new();
    private readonly AiSystem _ai = new();
    private readonly HashSet<long> _claimedSlots = [];
    private readonly List<UnitState> _slotBatch = [];
    private FixedVector2 _slotBatchDest;
    private int _slotBatchPlayer = -1;
    private readonly HashSet<int> _slotBatchIds = [];
    private readonly bool[] _placeOn = new bool[8];
    private readonly int[] _placeX = new int[8];
    private readonly int[] _placeY = new int[8];
    private readonly int[] _placeW = new int[8];
    private readonly int[] _placeH = new int[8];
    private readonly FogOfWarSystem _fog = new();
    private readonly SnapshotBuilder _snapshots = new();
    private readonly DeterministicRng _rng;
    private readonly SimulationSettings _settings;
    private readonly SpatialGrid _space;
    private readonly List<UnitState> _nearby = new(64);
    private readonly List<UnitState> _active = new(256);
    private readonly List<UnitState> _wreckKill = [];
    private readonly HashSet<int> _exceptOne = [];
    private readonly List<UnitState> _slotOrder = [];
    private readonly Func<UnitState, UnitState, bool> _separatePair;
    private bool _movedThisTick;
    private readonly Comparison<UnitState> _slotFarther;
    private long _slotCx;
    private long _slotCy;
    private static readonly Comparison<UnitState> NearbyById =
        static (a, b) => a.Id.Value.CompareTo(b.Id.Value);

    public Simulation(DefinitionRegistry data, MapDef map, int seed = 1)
        : this(data, map, new SimulationSettings { Seed = seed, EnableAi = true, HumanPlayerCount = 1 }) {
    }

    public Simulation(DefinitionRegistry data, MapDef map, SimulationSettings settings) {
        _data = data;
        _map = map;
        _settings = settings;
        _rng = new DeterministicRng(settings.Seed);
        Units.Bind(data);
        Units.EnsureCapacity(UnitStore.DefaultCapacity);
        PathGrid = new PathGrid(map);
        _space = new SpatialGrid(map.Width, map.Height);
        _space.EnsureCapacity(UnitStore.DefaultCapacity);
        _separatePair = SeparateOverlapping;
        _slotFarther = (a, b) => {
            var da = Dist2(a.Position.X - (int)_slotCx, a.Position.Y - (int)_slotCy);
            var db = Dist2(b.Position.X - (int)_slotCx, b.Position.Y - (int)_slotCy);
            return db.CompareTo(da);
        };
        Fog = new FogGrid(map.Width, map.Height);
        Economy.LoadFromMap(map.Ore);
        var credits = settings.StartingCredits >= 0 ? settings.StartingCredits : data.Balance.StartingCredits;
        for (var p = 0; p < 8; p++) {
            Economy.SetCredits(p, credits);
            Economy.SetOre(p, data.Balance.StartingOre);
            Economy.SetWater(p, data.Balance.StartingWater);
        }

        _combat.IsAllied = Allied;
        _combat.BeforeUnitKilled = DropContainerWreck;
        Bridges.Load(map, PathGrid);
        SeedContainers();
        SpawnPlayers();
        _regions.Build(PathGrid);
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
    public ContainerStore Containers { get; } = new();
    public BridgeStore Bridges { get; } = new();
    public SuperweaponWorld Superweapons { get; } = new();
    public TacticalMarkStore Marks { get; } = new();
    /// <summary>Debug: skip weapon and superweapon recharge waits.</summary>
    public bool DisableCooldowns { get; set; }
    /// <summary>Studio-only: AI may plant tactical marks (including under fog). Off by default.</summary>
    public bool AiCanBookmark { get; set; }
    /// <summary>When true, PlantMark requires the tile to be revealed for the planter (unless AI bookmark is on).</summary>
    public bool FogEnforced { get; set; } = true;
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
        using var simScope = RtsProfiler.Scope("Simulation");
        LastWorldEvents.Clear();
        if (WinnerPlayerId >= 0) {
            return;
        }

        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        using (RtsProfiler.Scope("AI")) {
            if (_settings.EnableAi && !SimPerfCuts.TurnOffAi) {
                foreach (var slot in ActivePlayers()) {
                    if (!slot.IsHuman) {
                        _ai.Tick(slot.PlayerId, Tick, slot.Difficulty, _data, Units, Buildings, Economy, Queue, this);
                    }
                }
            }
        }

        RtsProfiler.AddAllocKb(AllocKb(alloc0), 0, 0, 0);

        foreach (var command in Queue.Dequeue(Tick)) {
            Replay.Record(command);
            Apply(command);
        }

        FlushSlotBatch();

        if (!SimPerfCuts.TurnOffMovement) {
            MoveUnits();
        } else if (!SimPerfCuts.TurnOffSpatialQueries) {
            _space.Rebuild(Units.Alive);
        }

        using (RtsProfiler.Scope("Harvest")) {
            Harvest();
        }

        Power.Refresh(_data, Buildings);
        _combat.DisableCooldowns = DisableCooldowns;
        using (RtsProfiler.Scope("Combat")) {
            if (!SimPerfCuts.TurnOffCombat) {
                _combat.Tick(_data, Units, Buildings, _rng, Bridges, PathGrid, _space, Tick);
            }
        }
        if (_combat.GeometryDirty) {
            _navDirty = true;
        }
        TickWrecks();
        TickMarks();
        SuperweaponSystem.TickCharge(_data, Buildings, Power, LastWorldEvents, DisableCooldowns);
        SuperweaponSystem.TickWorld(
            _data, Buildings, Units, Bridges, PathGrid, Superweapons, _rng, _map.Width, _map.Height,
            LastWorldEvents, DropContainerWreck);
        ClaimContainers();
        HookLiftContainers();
        _production.Tick(
            Buildings,
            playerId => Power.LowPower(playerId),
            defId => _data.HasBuilding(defId) && _data.Building(defId).Role == "power",
            Tick);
        foreach (var building in _production.CompletedThisTick) {
            var def = _data.Building(building.DefId);
            if (!def.IsSuperweapon) {
                continue;
            }

            LastWorldEvents.Add((
                "sw_detected_" + SuperweaponSystem.SwKind(building.DefId),
                CombatSystem.BuildingCenter(building),
                building.PlayerId));
        }

        AdvanceQueues();

        foreach (var ev in _combat.Events) {
            LastWorldEvents.Add((ev.Kind, ev.Position, ev.PlayerId));
        }

        using (RtsProfiler.Scope("Fog")) {
            _fog.Tick(Fog, _data, Units, Buildings, Tick);
        }

        EvaluateVictory();
        Tick++;
    }

    public SimSnapshot Snapshot() {
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        using var snapScope = RtsProfiler.Scope("Snapshot");
        var snap = _snapshots.Build(Tick, _map.Id, WinnerPlayerId, _data, Units, Buildings, Economy, Power, ReadyToPlace, Fog, _orders, Containers, Bridges, Superweapons, Marks);
        RtsProfiler.AddAllocKb(0, 0, 0, AllocKb(alloc0));
        return snap;
    }

    public StateChecksum Checksum() {
        return StateChecksum.Compute(Tick, WinnerPlayerId, _rng.State, Units, Buildings, Economy, _orders, Containers, Bridges, Superweapons, Marks);
    }

    private void Apply(GameCommand command) {
        if (!_validator.IsLegal(command, Units, Buildings)) {
            return;
        }

        if (command.Type is not CommandType.Move and not CommandType.Attack) {
            FlushSlotBatch();
        }

        switch (command.Type) {
            case CommandType.Move:
                QueueGroupPath(command.Source, command.Destination, UnitOrder.Move);
                break;
            case CommandType.FormUp:
                IssueMove(command.Source, command.Destination, UnitOrder.Move, exact: true);
                break;
            case CommandType.Attack:
                var unit = Units.Get(command.Source);
                if (unit is null) {
                    return;
                }

                unit.Target = command.Target;
                QueueGroupPath(unit, command.Destination, UnitOrder.AttackMove);
                break;
            case CommandType.ForceAttack:
                if (Units.Get(command.Source) is { } force) {
                    force.Target = EntityId.None;
                    force.Order = UnitOrder.ForceAttack;
                    SetPath(force, command.Destination, exact: true);
                }

                break;
            case CommandType.Stop:
                if (Units.Get(command.Source) is { } stop) {
                    stop.Order = UnitOrder.Idle;
                    stop.Path.Clear();
                    stop.RegionPath.Clear();
                    stop.FormationOffset = default;
                    stop.NavAnchor = default;
                    stop.Peeling = false;
                    stop.Target = EntityId.None;
                }

                break;
            case CommandType.Harvest:
                if (Units.Get(command.Source) is { } harv && harv.CanHarvest) {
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
            case CommandType.PlaceCursor:
                SetPlaceCursor(command);
                break;
            case CommandType.Repair:
                TryRepair(command);
                break;
            case CommandType.FireSuperweapon:
                SuperweaponSystem.TryFire(_data, Buildings, Units, Bridges, PathGrid, Superweapons, command, LastWorldEvents, DropContainerWreck);
                break;
            case CommandType.Sell:
                TrySell(command);
                break;
            case CommandType.Deploy:
                TryDeploy(command);
                break;
            case CommandType.PlantMark:
                TryPlantMark(command);
                break;
        }
    }

    private void IssueMove(EntityId id, FixedVector2 dest, UnitOrder order, bool exact = false) {
        var unit = Units.Get(id);
        if (unit is null) {
            return;
        }

        unit.Order = order;
        unit.Target = EntityId.None;
        if (exact) {
            SetPath(unit, dest, exact: true);
            return;
        }

        QueueGroupPath(unit, dest, order);
    }

    private void QueueGroupPath(EntityId id, FixedVector2 dest, UnitOrder order) {
        var unit = Units.Get(id);
        if (unit is null) {
            return;
        }

        unit.Order = order;
        unit.Target = EntityId.None;
        QueueGroupPath(unit, dest, order);
    }

    private void QueueGroupPath(UnitState unit, FixedVector2 dest, UnitOrder order) {
        unit.Order = order;
        if (_slotBatch.Count > 0
            && (unit.PlayerId != _slotBatchPlayer
                || dest.TileX != _slotBatchDest.TileX
                || dest.TileY != _slotBatchDest.TileY)) {
            FlushSlotBatch();
        }

        if (_slotBatch.Count == 0) {
            _slotBatchDest = dest;
            _slotBatchPlayer = unit.PlayerId;
        }

        if (_slotBatchIds.Add(unit.Id.Value)) {
            _slotBatch.Add(unit);
        }
    }

    private void FlushSlotBatch() {
        if (_slotBatch.Count == 0) {
            return;
        }

        EnsureNav();
        _slotBatchIds.Clear();
        foreach (var unit in _slotBatch) {
            _slotBatchIds.Add(unit.Id.Value);
        }

        RefreshClaimedSlots(_slotBatchIds);
        var dest = _slotBatchDest;
        long cx = 0;
        long cy = 0;
        foreach (var unit in _slotBatch) {
            cx += unit.Position.X;
            cy += unit.Position.Y;
        }

        cx /= _slotBatch.Count;
        cy /= _slotBatch.Count;
        _slotCx = cx;
        _slotCy = cy;
        _slotOrder.Clear();
        if (_slotOrder.Capacity < _slotBatch.Count) {
            _slotOrder.Capacity = _slotBatch.Count;
        }

        for (var i = 0; i < _slotBatch.Count; i++) {
            _slotOrder.Add(_slotBatch[i]);
        }

        _slotOrder.Sort(_slotFarther);
        foreach (var unit in _slotOrder) {
            var preferred = new FixedVector2(
                dest.X + unit.Position.X - (int)cx,
                dest.Y + unit.Position.Y - (int)cy);
            var slot = IsNaval(unit)
                ? dest
                : GoalSlots.Near(
                PathGrid,
                _claimedSlots,
                preferred.TileX,
                preferred.TileY,
                dest.TileX,
                dest.TileY);
            ApplyPath(unit, dest, slot);
        }

        _slotBatch.Clear();
        _slotBatchIds.Clear();
        _slotBatchPlayer = -1;
    }

    private static long Dist2(int dx, int dy) => (long)dx * dx + (long)dy * dy;

    private static float AllocKb(long start) {
        return (GC.GetAllocatedBytesForCurrentThread() - start) / 1024f;
    }

    private void SetPath(UnitState unit, FixedVector2 dest, bool exact = false) {
        EnsureNav();
        RefreshClaimedSlots(except: unit.Id.Value);
        var slot = exact || IsNaval(unit)
            ? dest
            : GoalSlots.Near(PathGrid, _claimedSlots, dest.TileX, dest.TileY, dest.TileX, dest.TileY);
        ApplyPath(unit, dest, slot);
    }

    private void ApplyPath(UnitState unit, FixedVector2 dest, FixedVector2 slot) {
        unit.Goal = slot;
        unit.NavAnchor = dest;
        unit.FormationOffset = new FixedVector2(slot.X - dest.X, slot.Y - dest.Y);
        unit.Peeling = false;
        unit.PathIndex = 0;
        unit.StuckTicks = 0;
        unit.NoProgressTicks = 0;
        unit.ClosestGoalSq = long.MaxValue;
        unit.LastStepX = 0;
        unit.LastStepY = 0;
        unit.ReverseTicks = 0;
        if (SimPerfCuts.TurnOffPathFinding) {
            unit.RegionPath.Clear();
            unit.Path.Clear();
            return;
        }

        if (IsNaval(unit)) {
            unit.RegionPath.Clear();
            _path.FindPath(PathGrid, unit.Position.TileX, unit.Position.TileY, slot.TileX, slot.TileY, unit.Path, naval: true);
            return;
        }

        _regions.FindPath(unit.Position.TileX, unit.Position.TileY, dest.TileX, dest.TileY, unit.RegionPath);
        unit.Path.Clear();
        if (unit.RegionPath.Count == 0) {
            _path.FindPath(PathGrid, unit.Position.TileX, unit.Position.TileY, slot.TileX, slot.TileY, unit.Path);
        }
    }

    private void RefreshClaimedSlots(int except) {
        _exceptOne.Clear();
        _exceptOne.Add(except);
        RefreshClaimedSlots(_exceptOne);
    }

    private void RefreshClaimedSlots(HashSet<int>? except) {
        _claimedSlots.Clear();
        foreach (var other in Units.Alive) {
            if (except is not null && except.Contains(other.Id.Value)) {
                continue;
            }

            if (other.Order == UnitOrder.Idle) {
                _claimedSlots.Add(GoalSlots.Pack(other.Position.TileX, other.Position.TileY));
                continue;
            }

            _claimedSlots.Add(GoalSlots.Pack(other.Goal.TileX, other.Goal.TileY));
        }
    }

    private void TryProduce(GameCommand command) {
        if (command.DefId is null) {
            return;
        }

        if (_data.HasBuilding(command.DefId)) {
            var unique = _data.Building(command.DefId);
            if (unique.IsSuperweapon
                && SuperweaponSystem.PlayerHolds(unique.Id, command.PlayerId, Buildings, queued: 0)) {
                return;
            }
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

            if (def.IsSuperweapon
                && SuperweaponSystem.PlayerHolds(def.Id, command.PlayerId, Buildings, _orders.CountOf(command.PlayerId, def.Id))) {
                return;
            }

            if (!Economy.TrySpend(command.PlayerId, def.Cost, faction)) {
                LastWorldEvents.Add(("not_enough_resources", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
                return;
            }

            _orders.Enqueue(command.PlayerId, def.Id, isBuilding: true, def.BuildTicks);
            LastWorldEvents.Add(("training", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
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
            var finished = _orders.Advance(
                playerId,
                Power.LowPower(playerId),
                defId => _data.HasBuilding(defId) && _data.Building(defId).Role == "power",
                Tick);
            if (finished is null) {
                SyncReady(playerId);
                continue;
            }

            if (finished.IsBuilding) {
                LastWorldEvents.Add(("construction_complete", FixedVector2.FromTile(0, 0), playerId));
            } else if (_data.HasUnit(finished.DefId)) {
                var def = _data.Unit(finished.DefId);
                if (ProductionSystem.TrySpawnBeside(PathGrid, Buildings, Units, playerId, def.Id, _data, out var spawn)) {
                    var spawned = Units.TryCreate(playerId, def.Id, spawn, def.MaxHp);
                    if (spawned is not null) {
                        if (def.CanCarryContainer) {
                            spawned.Cargo = 0;
                        }

                        LastWorldEvents.Add(("unit_ready", spawn, playerId));
                    }
                }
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
        if (!CanPlaceBuilding(command.PlayerId, tx, ty, def.WidthTiles, def.HeightTiles, def.RequiresShore)) {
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

        var placed = Buildings.Create(command.PlayerId, def.Id, tx, ty, def.MaxHp, prepaid ? 0 : def.BuildTicks, def.WidthTiles, def.HeightTiles);
        SuperweaponSystem.Arm(_data, placed);
        BlockNav(tx, ty, def.WidthTiles, def.HeightTiles, true);
        ClearPlaceCursor(command.PlayerId);
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty), command.PlayerId));
    }

    private void TryRepair(GameCommand command) {
        var engineer = Units.Get(command.Source);
        if (engineer is { Alive: true } && _data.Unit(engineer.DefId).IsEngineer) {
            TryEngineerRepair(engineer, command);
            return;
        }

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

    private void TryEngineerRepair(UnitState engineer, GameCommand command) {
        if (engineer.WreckTicks > 0) {
            return;
        }

        var building = Buildings.Get(command.Target);
        if (building is { Alive: true } && building.PlayerId == command.PlayerId) {
            var max = _data.Building(building.DefId).MaxHp;
            if (building.Hp >= max) {
                return;
            }

            if (BuildingFootprint.Chebyshev(
                    engineer.Position.TileX, engineer.Position.TileY, 1, 1,
                    building.TileX, building.TileY, building.FootprintW, building.FootprintH) > 1) {
                return;
            }

            building.Hp = max;
            LastWorldEvents.Add(("repair", FixedVector2.FromTile(building.TileX, building.TileY), command.PlayerId));
            return;
        }

        var tx = command.Destination.TileX;
        var ty = command.Destination.TileY;
        var bridge = Bridges.At(tx, ty);
        if (bridge is null || bridge.Hp >= bridge.MaxHp) {
            return;
        }

        if (Math.Max(Math.Abs(engineer.Position.TileX - tx), Math.Abs(engineer.Position.TileY - ty)) > 1) {
            return;
        }

        Bridges.Repair(PathGrid, tx, ty);
        _navDirty = true;
        LastWorldEvents.Add(("repair", FixedVector2.FromTile(tx, ty), command.PlayerId));
    }

    private void TrySell(GameCommand command) {
        var building = Buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || SkirmishKit.IsHq(building.DefId)) {
            return;
        }

        var def = _data.Building(building.DefId);
        Economy.Add(command.PlayerId, def.CostCredits / 2);
        PathGrid.SetBlocked(building.TileX, building.TileY, building.FootprintW, building.FootprintH, false);
        _navDirty = true;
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
        _navDirty = true;
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty), command.PlayerId));
    }

    public bool TryPlantMark(GameCommand command) {
        var tx = command.Destination.TileX;
        var ty = command.Destination.TileY;
        if ((uint)tx >= (uint)_map.Width || (uint)ty >= (uint)_map.Height) {
            return false;
        }

        if (Marks.CountFor(command.PlayerId) >= TacticalMarkRules.MaxPerPlayer) {
            return false;
        }

        if (Marks.At(tx, ty) is not null) {
            return false;
        }

        if (InsideEnemyHq(command.PlayerId, tx, ty)) {
            return false;
        }

        var planterIsAi = !IsHuman(command.PlayerId);
        var skipFog = planterIsAi && AiCanBookmark;
        if (FogEnforced && !skipFog && !Fog.IsVisible(command.PlayerId, tx, ty)) {
            return false;
        }

        if (!TacticalMarkCodec.TryParse(command.DefId, out var kind, out var note)) {
            kind = TacticalMarkKind.Danger;
            note = TacticalMarkCodec.Sanitize(command.DefId);
        }

        Marks.Spawn(command.PlayerId, PlayerFaction(command.PlayerId), tx, ty, kind, note);
        LastWorldEvents.Add(("place", FixedVector2.FromTile(tx, ty), command.PlayerId));
        return true;
    }

    private bool IsHuman(int playerId) {
        foreach (var slot in ActivePlayers()) {
            if (slot.PlayerId == playerId) {
                return slot.IsHuman;
            }
        }

        return playerId == 0;
    }

    private bool InsideEnemyHq(int planter, int tileX, int tileY) {
        foreach (var building in Buildings.Alive) {
            if (!building.IsComplete || Allied(planter, building.PlayerId) || !SkirmishKit.IsHq(building.DefId)) {
                continue;
            }

            if (TacticalMarkRules.InHqKeepout(tileX, tileY, building.TileX, building.TileY, building.FootprintW, building.FootprintH)) {
                return true;
            }
        }

        return false;
    }

    private void TickMarks() {
        for (var i = Marks.Alive.Count - 1; i >= 0; i--) {
            var mark = Marks.Alive[i];
            mark.Remaining--;
            if (mark.Remaining > 0) {
                continue;
            }

            var pos = FixedVector2.FromTile(mark.TileX, mark.TileY);
            LastWorldEvents.Add(("explode", pos, mark.PlayerId));
            KillDecodingEngineers(mark);
            Marks.Remove(mark);
        }
    }

    private void KillDecodingEngineers(TacticalMarkState mark) {
        _wreckKill.Clear();
        foreach (var unit in Units.Alive) {
            if (unit.WreckTicks > 0 || Allied(mark.PlayerId, unit.PlayerId)) {
                continue;
            }

            if (!_data.Unit(unit.DefId).IsEngineer) {
                continue;
            }

            if (!TacticalMarkRules.Beside(unit.Position.TileX, unit.Position.TileY, mark.TileX, mark.TileY)) {
                continue;
            }

            _wreckKill.Add(unit);
        }

        for (var i = 0; i < _wreckKill.Count; i++) {
            var unit = _wreckKill[i];
            LastWorldEvents.Add(("explode", unit.Position, unit.PlayerId));
            Units.Kill(unit);
        }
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
        return CanPlaceBuilding(playerId, tx, ty, width, height, requireShore: false);
    }

    public bool CanPlaceBuilding(int playerId, int tx, int ty, int width, int height, bool requireShore) {
        if (!PlacementRules.CanPlace(PathGrid, Buildings, Units, Economy, playerId, tx, ty, width, height, requireRadius: true)) {
            return false;
        }

        return !requireShore || PathGrid.AdjacentWater(tx, ty, width, height);
    }

    public PlacementTile[] QueryPlacement(int playerId, int tx, int ty, int footprint) {
        return QueryPlacement(playerId, tx, ty, footprint, footprint);
    }

    public PlacementTile[] QueryPlacement(int playerId, int tx, int ty, int width, int height) {
        return QueryPlacement(playerId, tx, ty, width, height, requireShore: false);
    }

    public PlacementTile[] QueryPlacement(int playerId, int tx, int ty, int width, int height, bool requireShore) {
        var tiles = PlacementRules.Query(PathGrid, Buildings, Units, Economy, playerId, tx, ty, width, height);
        if (!requireShore || PathGrid.AdjacentWater(tx, ty, width, height)) {
            return tiles;
        }

        for (var i = 0; i < tiles.Length; i++) {
            if (tiles[i].Ok) {
                tiles[i] = new PlacementTile(tiles[i].TileX, tiles[i].TileY, PlacementBlock.Terrain);
            }
        }

        return tiles;
    }

    private void SetPlaceCursor(GameCommand command) {
        var p = command.PlayerId;
        if ((uint)p > 7) {
            return;
        }

        if (command.DefId is null || !_data.TryGetBuilding(command.DefId, out var def)) {
            ClearPlaceCursor(p);
            return;
        }

        _placeOn[p] = true;
        _placeX[p] = command.Destination.TileX;
        _placeY[p] = command.Destination.TileY;
        _placeW[p] = def.WidthTiles;
        _placeH[p] = def.HeightTiles;
    }

    private void ClearPlaceCursor(int playerId) {
        if ((uint)playerId > 7) {
            return;
        }

        _placeOn[playerId] = false;
    }

    private void VacatePlaceSites() {
        for (var p = 0; p < 8; p++) {
            if (!_placeOn[p]) {
                continue;
            }

            VacateRect(p, _placeX[p], _placeY[p], _placeW[p], _placeH[p]);
        }
    }

    private void VacateRect(int playerId, int ox, int oy, int w, int h) {
        var cx = BuildingFootprint.WorldX(ox, w);
        var cy = BuildingFootprint.WorldY(oy, h);
        foreach (var unit in Units.Alive) {
            if (!Allied(playerId, unit.PlayerId) || !OverlapsLot(unit, ox, oy, w, h)) {
                continue;
            }

            var onCell = BuildingFootprint.Contains(ox, oy, w, h, unit.Position.TileX, unit.Position.TileY);
            var steal = unit.Order == UnitOrder.Idle;
            if (onCell && steal) {
                var dest = FindVacateGoal(unit, ox, oy, w, h);
                if (dest is { } goal) {
                    unit.Order = UnitOrder.Move;
                    unit.Target = EntityId.None;
                    SetPath(unit, goal);
                    continue;
                }
            }

            var dx = unit.Position.X - cx;
            var dy = unit.Position.Y - cy;
            if (dx == 0 && dy == 0) {
                var (oxu, oyu) = LocalAvoidance.UnstickOffset(unit.Id.Value, playerId + 1, WorldMetrics.HalfTileUnits);
                TryShift(unit, oxu, oyu, animate: true);
                continue;
            }

            var dist = FixedVector2.IntegerSqrt((long)dx * dx + (long)dy * dy);
            var step = Math.Max(64, WorldMetrics.HalfTileUnits / 2);
            TryShift(unit, dx * step / dist, dy * step / dist, animate: true);
        }
    }

    private bool OverlapsLot(UnitState unit, int ox, int oy, int w, int h) {
        if (BuildingFootprint.Contains(ox, oy, w, h, unit.Position.TileX, unit.Position.TileY)) {
            return true;
        }

        var x0 = WorldCoords.TileToFixed(ox);
        var y0 = WorldCoords.TileToFixed(oy);
        var x1 = WorldCoords.TileToFixed(ox + Math.Max(1, w));
        var y1 = WorldCoords.TileToFixed(oy + Math.Max(1, h));
        var px = Math.Clamp(unit.Position.X, x0, x1);
        var py = Math.Clamp(unit.Position.Y, y0, y1);
        var r = unit.CollisionRadius;
        var dx = unit.Position.X - px;
        var dy = unit.Position.Y - py;
        return (long)dx * dx + (long)dy * dy < (long)r * r;
    }

    private FixedVector2? FindVacateGoal(UnitState unit, int ox, int oy, int w, int h) {
        RefreshClaimedSlots(except: unit.Id.Value);
        var ux = unit.Position.TileX;
        var uy = unit.Position.TileY;
        for (var r = 1; r < 12; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) {
                        continue;
                    }

                    var x = ux + dx;
                    var y = uy + dy;
                    if (BuildingFootprint.Contains(ox, oy, w, h, x, y) || !PathGrid.IsWalkable(x, y)) {
                        continue;
                    }

                    var key = GoalSlots.Pack(x, y);
                    if (_claimedSlots.Contains(key)) {
                        continue;
                    }

                    _claimedSlots.Add(key);
                    return FixedVector2.FromTile(x, y);
                }
            }
        }

        return null;
    }

    private const int ShiftAnimMin = 32;

    private void BlockNav(int x, int y, int w, int h, bool blocked) {
        PathGrid.SetBlocked(x, y, w, h, blocked);
        _navDirty = true;
    }

    private void EnsureNav() {
        if (!_navDirty && _regions.Count > 0) {
            return;
        }

        _regions.Build(PathGrid);
        _flows.Clear();
        _navDirty = false;
    }

    private void RefreshRegionPath(UnitState unit) {
        EnsureNav();
        var cur = _regions.IdOf(unit.Position.TileX, unit.Position.TileY);
        for (var i = 0; i < unit.RegionPath.Count; i++) {
            if (unit.RegionPath[i] == cur) {
                return;
            }
        }

        _regions.FindPath(
            unit.Position.TileX, unit.Position.TileY, unit.NavAnchor.TileX, unit.NavAnchor.TileY, unit.RegionPath);
    }

    private void MoveUnits() {
        EnsureNav();
        Units.CollectActive(_active);
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var unit = alive[i];
            if (unit.WreckTicks > 0 || unit.Order is UnitOrder.Idle) {
                unit.Moving = false;
                unit.StuckTicks = 0;
            }
        }

        VacatePlaceSites();
        var col0 = GC.GetAllocatedBytesForCurrentThread();
        using (RtsProfiler.Scope("Collision")) {
            SeparateUnits(rebuild: true);
        }

        RtsProfiler.AddAllocKb(0, AllocKb(col0), 0, 0);
        _movedThisTick = false;
        var path0 = GC.GetAllocatedBytesForCurrentThread();
        using (RtsProfiler.Scope("Pathfinding")) {
        for (var i = 0; i < _active.Count; i++) {
            var unit = _active[i];
            if (!unit.Alive || unit.WreckTicks > 0 || unit.Order is UnitOrder.Idle) {
                continue;
            }

            NoteGoalProgress(unit);
            if (ShouldRestMove(unit)) {
                IdleFromMove(unit);
                continue;
            }

            if (unit.Order == UnitOrder.ForceAttack) {
                var weapon = _data.Weapon(unit.WeaponId);
                if (weapon is not null && CombatSystem.InWeaponRange(unit, weapon, unit.Goal)) {
                    unit.Moving = false;
                    continue;
                }
            }

            var waypoint = Steer(unit);
            var speed = unit.MoveSpeed;
            var before = unit.Position;
            var look = CollisionBody.Separation(unit.CollisionRadius, CollisionBody.McvRadius);
            var crowded = SimPerfCuts.TurnOffCollision
                || SimPerfCuts.TurnOffSpatialQueries
                || _space.CountNearby(unit.Position.X, unit.Position.Y, look, 2) > 1;
            if (crowded) {
                MakeWay(unit, waypoint, speed);
            }

            var proposed = unit.Position.MoveTowards(waypoint, speed);
            if (crowded) {
                proposed = SidestepUnits(unit, proposed);
            }

            if (!AcceptMove(unit, proposed)) {
                if (!unit.IsNaval && !SimPerfCuts.TurnOffPathFinding) {
                    proposed = LocalAvoidance.Detour(
                        PathGrid,
                        unit.Position,
                        waypoint,
                        unit.Goal,
                        speed,
                        LocalAvoidance.NeverBlocked);
                    if (crowded) {
                        proposed = SidestepUnits(unit, proposed);
                    }
                }
            }

            if (!AcceptMove(unit, proposed)) {
                unit.Moving = false;
                NoteStuck(unit);
                continue;
            }

            unit.Position = proposed;
            RelocateIfSpatial(unit);
            var dx = proposed.X - before.X;
            var dy = proposed.Y - before.Y;
            unit.Moving = dx != 0 || dy != 0;
            if (unit.Moving) {
                _movedThisTick = true;
                unit.StuckTicks = 0;
                if (FormationMotion.ReversedStep(dx, dy, unit.LastStepX, unit.LastStepY)) {
                    unit.ReverseTicks++;
                } else {
                    unit.ReverseTicks = 0;
                    unit.Facing = UnitFacing.FromDelta(dx, dy);
                }

                unit.LastStepX = dx;
                unit.LastStepY = dy;
            } else {
                unit.LastStepX = 0;
                unit.LastStepY = 0;
                NoteStuck(unit);
            }
        }
        }

        RtsProfiler.AddAllocKb(0, 0, AllocKb(path0), 0);
        if (_movedThisTick) {
            var col1 = GC.GetAllocatedBytesForCurrentThread();
            using (RtsProfiler.Scope("Collision")) {
                SeparateUnits(rebuild: false);
            }

            RtsProfiler.AddAllocKb(0, AllocKb(col1), 0, 0);
        }
    }

    private void NoteGoalProgress(UnitState unit) {
        if (unit.Order is not (UnitOrder.Move or UnitOrder.AttackMove)) {
            return;
        }

        if (!FormationMotion.NearStand(unit)) {
            unit.ClosestGoalSq = long.MaxValue;
            unit.NoProgressTicks = 0;
            return;
        }

        var d = (unit.Position - unit.Goal).LengthSquared;
        if (d < unit.ClosestGoalSq) {
            unit.ClosestGoalSq = d;
            unit.NoProgressTicks = 0;
            return;
        }

        unit.NoProgressTicks++;
    }

    private bool ShouldRestMove(UnitState unit) {
        if (!FormationMotion.ShouldRest(unit, unit.CollisionRadius)) {
            return false;
        }

        return unit.Order == UnitOrder.Move
            || (unit.Order == UnitOrder.AttackMove && unit.Target.IsNone);
    }

    private static void IdleFromMove(UnitState unit) {
        unit.Order = UnitOrder.Idle;
        unit.Moving = false;
        unit.StuckTicks = 0;
        unit.NoProgressTicks = 0;
        unit.ClosestGoalSq = long.MaxValue;
        unit.LastStepX = 0;
        unit.LastStepY = 0;
        unit.ReverseTicks = 0;
        unit.Path.Clear();
        unit.RegionPath.Clear();
        unit.Peeling = false;
    }

    private void NoteStuck(UnitState unit) {
        unit.StuckTicks++;
        if (unit.StuckTicks < 3) {
            return;
        }

        unit.StuckTicks = 0;
        unit.PathIndex = 0;
        if (SimPerfCuts.TurnOffPathFinding) {
            return;
        }

        var destX = unit.Peeling ? unit.Goal.TileX : unit.NavAnchor.TileX;
        var destY = unit.Peeling ? unit.Goal.TileY : unit.NavAnchor.TileY;
        if (IsNaval(unit)) {
            unit.RegionPath.Clear();
            _path.FindPath(
                PathGrid,
                unit.Position.TileX,
                unit.Position.TileY,
                unit.Goal.TileX,
                unit.Goal.TileY,
                unit.Path,
                naval: true);
            return;
        }

        _regions.FindPath(
            unit.Position.TileX,
            unit.Position.TileY,
            destX,
            destY,
            unit.RegionPath);
        unit.Path.Clear();
        if (unit.RegionPath.Count == 0) {
            _path.FindPath(
                PathGrid,
                unit.Position.TileX,
                unit.Position.TileY,
                unit.Goal.TileX,
                unit.Goal.TileY,
                unit.Path);
        }
    }

    private FixedVector2 Steer(UnitState unit) {
        if (SimPerfCuts.TurnOffPathFinding) {
            return unit.Goal;
        }

        if (IsNaval(unit)) {
            while (unit.PathIndex < unit.Path.Count) {
                var nwp = unit.Path[unit.PathIndex];
                if ((unit.Position - nwp).LengthSquared < 64 * 64) {
                    unit.PathIndex++;
                    continue;
                }

                return nwp;
            }

            return unit.Goal;
        }

        if (FormationMotion.ShouldPeel(unit)) {
            unit.Peeling = true;
            return unit.Goal;
        }

        if (FormationMotion.NextStepOpen(PathGrid, unit)) {
            return unit.Goal;
        }

        RefreshRegionPath(unit);
        var sample = FormationMotion.Sample(unit);
        if (!PathGrid.IsWalkable(sample.TileX, sample.TileY)) {
            sample = unit.Position;
        }
        var field = _flows.For(
            PathGrid,
            _regions,
            unit.RegionPath,
            sample.TileX,
            sample.TileY,
            unit.NavAnchor.TileX,
            unit.NavAnchor.TileY);
        if (field.TryNext(PathGrid, sample.TileX, sample.TileY, null, out var nx, out var ny)) {
            var next = FixedVector2.FromTile(nx, ny);
            var steered = FormationMotion.Follow(unit, next);
            if (PathGrid.IsWalkable(steered.TileX, steered.TileY)) {
                return steered;
            }

            return next;
        }

        if (field.Ready
            && (unit.Position.TileX != unit.Goal.TileX || unit.Position.TileY != unit.Goal.TileY)
            && PathGrid.IsWalkable(field.GoalX, field.GoalY)) {
            return FormationMotion.Follow(unit, FixedVector2.FromTile(field.GoalX, field.GoalY));
        }

        while (unit.PathIndex < unit.Path.Count) {
            var wp = unit.Path[unit.PathIndex];
            var close = (unit.Position - wp).LengthSquared < 64 * 64;
            if (close) {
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

        return PathGrid.Passable(tx, ty, IsNaval(unit));
    }

    private void MakeWay(UnitState mover, FixedVector2 headingTarget, int speed) {
        if (SimPerfCuts.TurnOffCollision) {
            return;
        }

        var hx = headingTarget.X - mover.Position.X;
        var hy = headingTarget.Y - mover.Position.Y;
        var headingLen = FixedVector2.IntegerSqrt((long)hx * hx + (long)hy * hy);
        if (headingLen <= 0) {
            return;
        }

        var step = LocalAvoidance.YieldSpeed(speed);
        var ra = mover.CollisionRadius;
        var moverGoing = mover.Order != UnitOrder.Idle && (mover.Moving || mover.StuckTicks == 0);
        FillNearby(mover.Position.X, mover.Position.Y, LocalAvoidance.LookAhead(
            CollisionBody.Separation(ra, CollisionBody.McvRadius)), sort: false);
        var partners = 0;
        for (var n = 0; n < _nearby.Count && partners < CollisionBody.MaxPartnersPerPass; n++) {
            var other = _nearby[n];
            if (other.Id.Value == mover.Id.Value || !BlockerYieldsTo(mover, other)) {
                continue;
            }

            var minDist = CollisionBody.Separation(ra, other.CollisionRadius);
            var look = LocalAvoidance.LookAhead(minDist);
            var fromMover = other.Position - mover.Position;
            var distSq = fromMover.LengthSquared;
            if (distSq > (long)look * look) {
                continue;
            }

            var dist = distSq == 0 ? 0 : FixedVector2.IntegerSqrt(distSq);
            var along = dist == 0
                ? 1
                : (int)((fromMover.X * (long)hx + fromMover.Y * (long)hy) / headingLen);
            var cross = dist == 0
                ? 0
                : (int)((fromMover.X * (long)(-hy) + fromMover.Y * (long)hx) / headingLen);
            var overlapping = distSq < (long)minDist * minDist;
            if (!overlapping && !moverGoing) {
                continue;
            }

            var inLane = Math.Abs(cross) < minDist;
            if (!overlapping) {
                if (along <= 0 || along > look || !inLane) {
                    continue;
                }
            }

            if (dist == 0) {
                var (ux, uy) = LocalAvoidance.UnstickOffset(other.Id.Value, mover.Id.Value, minDist);
                TryShift(other, ux, uy, animate: true);
                continue;
            }

            var clearance = overlapping
                ? minDist - dist
                : minDist - Math.Abs(cross);
            var amount = Math.Min(step, Math.Max(1, clearance));
            var sign = LocalAvoidance.YieldSign(
                cross,
                minDist / 6,
                other.Id.Value > mover.Id.Value ? 1 : -1);
            var before = other.Position;
            var slip = inLane && moverGoing;
            var (yx, yy) = LocalAvoidance.YieldOffset(
                hx, hy, headingLen, fromMover.X, fromMover.Y, dist, amount, sign, slip);
            TryShift(other, yx, yy, animate: true);
            if (other.Position == before) {
                (yx, yy) = LocalAvoidance.YieldOffset(
                    hx, hy, headingLen, fromMover.X, fromMover.Y, dist, amount, -sign, slip);
                TryShift(other, yx, yy, animate: true);
            }

            partners++;
        }
    }

    private bool BlockerYieldsTo(UnitState mover, UnitState blocker) {
        return LocalAvoidance.ShouldYield(
            PassagePriority(blocker),
            PassagePriority(mover),
            Allied(mover.PlayerId, blocker.PlayerId));
    }

    private static int PassagePriority(UnitState unit) {
        return LocalAvoidance.PassagePriority(unit.Order);
    }

    private void FillNearby(int x, int y, int radius, bool sort = true) {
        if (SimPerfCuts.TurnOffSpatialQueries) {
            FillNearbyBrute(x, y, radius, sort);
            return;
        }

        _space.GetNearby(x, y, radius, _nearby, sort, CollisionBody.MaxPartnersPerPass + 1);
    }

    private void FillNearbyBrute(int x, int y, int radius, bool sort) {
        _nearby.Clear();
        if (radius < 0) {
            return;
        }

        var radiusSq = (long)radius * radius;
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var unit = alive[i];
            var dx = (long)unit.Position.X - x;
            var dy = (long)unit.Position.Y - y;
            if (dx * dx + dy * dy <= radiusSq) {
                _nearby.Add(unit);
                if (_nearby.Count >= CollisionBody.MaxPartnersPerPass + 1) {
                    break;
                }
            }
        }

        if (sort && _nearby.Count > 1) {
            _nearby.Sort(NearbyById);
        }
    }

    private void RelocateIfSpatial(UnitState unit) {
        if (SimPerfCuts.TurnOffSpatialQueries) {
            return;
        }

        _space.Relocate(unit);
    }

    private void SeparateUnits(bool rebuild) {
        if (SimPerfCuts.TurnOffCollision) {
            return;
        }

        if (SimPerfCuts.TurnOffSpatialQueries) {
            SeparateUnitsBrute();
            return;
        }

        if (rebuild) {
            using (RtsProfiler.Scope("ColRebuild")) {
                _space.Rebuild(Units.Alive);
            }
        }

        BroadphaseStats stats;
        using (RtsProfiler.Scope("ColPairs")) {
            stats = _space.EachPair(
                CollisionBody.Separation(CollisionBody.McvRadius, CollisionBody.McvRadius),
                CollisionBody.MaxPartnersPerPass,
                _separatePair);
        }

        RtsProfiler.NoteCollision(stats.Units, stats.Candidates, stats.Pairs, stats.MaxNeighbors);
    }

    private void SeparateUnitsBrute() {
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var a = alive[i];
            if (a.WreckTicks > 0) {
                continue;
            }

            var ra = a.CollisionRadius;
            FillNearbyBrute(a.Position.X, a.Position.Y, CollisionBody.Separation(ra, CollisionBody.McvRadius), sort: false);
            var partners = 0;
            for (var n = 0; n < _nearby.Count && partners < CollisionBody.MaxPartnersPerPass; n++) {
                var b = _nearby[n];
                if (b.Id.Value <= a.Id.Value || b.WreckTicks > 0) {
                    continue;
                }

                if (SeparateOverlapping(a, b)) {
                    partners++;
                }
            }
        }
    }

    private bool SeparateOverlapping(UnitState a, UnitState b) {
        if (a.WreckTicks > 0 || b.WreckTicks > 0) {
            return false;
        }

        var minDist = CollisionBody.Separation(a.CollisionRadius, b.CollisionRadius);
        var minSq = (long)minDist * minDist;
        var delta = a.Position - b.Position;
        var distSq = delta.LengthSquared;
        if (distSq == 0) {
            var (ox, oy) = LocalAvoidance.UnstickOffset(a.Id.Value, b.Id.Value, minDist);
            TryShift(a, ox, oy, animate: true);
            TryShift(b, -ox, -oy, animate: true);
            return true;
        }

        if (distSq >= minSq) {
            return false;
        }

        var dist = FixedVector2.IntegerSqrt(distSq);
        var gap = minDist - dist;
        if (gap <= 0) {
            return false;
        }

        var aPri = PassagePriority(a);
        var bPri = PassagePriority(b);
        int aShare;
        if (a.PlayerId == b.PlayerId && aPri != bPri) {
            aShare = aPri < bPri
                ? gap - Math.Max(1, gap / 4)
                : Math.Max(1, gap / 4);
        } else {
            aShare = Math.Max(1, gap / 2);
        }

        var bShare = gap - aShare;
        if (bShare < 0) {
            bShare = 0;
            aShare = gap;
        }

        TryShift(a, delta.X * aShare / dist, delta.Y * aShare / dist, animate: true);
        TryShift(b, -(delta.X * bShare / dist), -(delta.Y * bShare / dist), animate: true);
        return true;
    }

    private void TryShift(UnitState unit, int dx, int dy, bool animate) {
        if (dx == 0 && dy == 0) {
            return;
        }

        var next = new FixedVector2(unit.Position.X + dx, unit.Position.Y + dy);
        if (!AcceptMove(unit, next)) {
            return;
        }

        unit.Position = next;
        RelocateIfSpatial(unit);
        if (!animate || (long)dx * dx + (long)dy * dy < (long)ShiftAnimMin * ShiftAnimMin) {
            return;
        }

        unit.Moving = true;
    }

    private FixedVector2 SidestepUnits(UnitState unit, FixedVector2 proposed) {
        if (SimPerfCuts.TurnOffCollision) {
            return proposed;
        }

        var ra = unit.CollisionRadius;
        FillNearby(proposed.X, proposed.Y, CollisionBody.Separation(ra, CollisionBody.McvRadius), sort: false);
        var partners = 0;
        for (var n = 0; n < _nearby.Count && partners < CollisionBody.MaxPartnersPerPass; n++) {
            var other = _nearby[n];
            if (other.Id.Value == unit.Id.Value
                || LocalAvoidance.ShouldYield(
                    PassagePriority(other),
                    PassagePriority(unit),
                    Allied(other.PlayerId, unit.PlayerId))) {
                continue;
            }

            var minDist = CollisionBody.Separation(ra, other.CollisionRadius);
            var minSq = (long)minDist * minDist;
            var delta = proposed - other.Position;
            if (delta.LengthSquared == 0) {
                var (ox, oy) = LocalAvoidance.UnstickOffset(unit.Id.Value, other.Id.Value, minDist);
                proposed = new FixedVector2(proposed.X + ox, proposed.Y + oy);
                partners++;
                continue;
            }

            if (delta.LengthSquared >= minSq) {
                continue;
            }

            var dist = FixedVector2.IntegerSqrt(delta.LengthSquared);
            var gap = minDist - dist;
            proposed = new FixedVector2(
                proposed.X + delta.X * gap / dist,
                proposed.Y + delta.Y * gap / dist);
            partners++;
        }

        return proposed;
    }

    private void Harvest() {
        var rate = _data.Balance.HarvestPerTick;
        var cargoMaxDefault = 200;
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var unit = alive[i];
            if (!unit.CanHarvest) {
                continue;
            }

            var cap = unit.CargoCapacity > 0 ? unit.CargoCapacity : cargoMaxDefault;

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
                    PathToHarvest(unit, node.TileX, node.TileY);
                    continue;
                }

                var take = Math.Min(rate, Math.Min(node.Remaining, cap - unit.Cargo));
                node.Remaining -= take;
                unit.Cargo += take;
                unit.CargoKind = node.Kind;
                var nodePos = FixedVector2.FromTile(node.TileX, node.TileY);
                unit.Facing = UnitFacing.FromDelta(nodePos.X - unit.Position.X, nodePos.Y - unit.Position.Y);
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
                    PathToHarvest(unit, drop.TileX, drop.TileY);
                    continue;
                }

                Economy.Deposit(unit.PlayerId, unit.CargoKind, unit.Cargo, PlayerFaction(unit.PlayerId));
                LastWorldEvents.Add(("deposit", unit.Position, unit.PlayerId));
                unit.Cargo = 0;
                var ore = Economy.NearestOre(unit.Position.TileX, unit.Position.TileY);
                if (ore is not null) {
                    unit.Order = UnitOrder.Harvest;
                    SetPath(unit, FixedVector2.FromTile(ore.TileX, ore.TileY), exact: true);
                } else {
                    unit.Order = UnitOrder.Idle;
                }
            } else if (unit.Order == UnitOrder.Idle
                       || (unit.Order == UnitOrder.Move
                           && !unit.Moving
                           && unit.Path.Count == 0
                           && unit.RegionPath.Count == 0)) {
                if (unit.Cargo > 0) {
                    ReturnToHq(unit);
                    continue;
                }

                var ore = Economy.NearestOre(unit.Position.TileX, unit.Position.TileY);
                if (ore is not null) {
                    unit.Order = UnitOrder.Harvest;
                    SetPath(unit, FixedVector2.FromTile(ore.TileX, ore.TileY), exact: true);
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
        SetPath(unit, FixedVector2.FromTile(drop.TileX, drop.TileY), exact: true);
    }

    private void PathToHarvest(UnitState unit, int tileX, int tileY) {
        var arrived = unit.RegionPath.Count == 0 && unit.Path.Count == 0;
        var wrongPad = unit.NavAnchor.TileX != tileX || unit.NavAnchor.TileY != tileY;
        if (!wrongPad && !arrived && unit.StuckTicks < 2) {
            return;
        }

        SetPath(unit, FixedVector2.FromTile(tileX, tileY), exact: true);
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
        if (alive.Length == 0) {
            return;
        }

        if (alive.All(p => Allied(alive[0], p))) {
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
            // Same opening for every slot: one infantry + one harvester. AI extra
            // squads and bonus credits were cheat spawns — they train from barracks.
            Units.Create(slot.PlayerId, infantry.Id, WalkableBeside(sx, sy, hq.WidthTiles, hq.HeightTiles, 0), infantry.MaxHp);
            Units.Create(slot.PlayerId, harvester.Id, WalkableBeside(sx, sy, hq.WidthTiles, hq.HeightTiles, 1), harvester.MaxHp);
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

    private void SeedContainers() {
        var spawned = 0;
        foreach (var bridge in Bridges.All) {
            if (spawned >= 3) {
                break;
            }

            foreach (var (dx, dy) in new (int, int)[] { (-1, 0), (1, 0), (0, -1), (0, 1), (-2, 0), (2, 0) }) {
                var x = bridge.TileX + dx;
                var y = bridge.TileY + dy;
                if (!PathGrid.IsWalkable(x, y) || Containers.At(x, y) is not null) {
                    continue;
                }

                Containers.Spawn(x, y);
                spawned++;
                break;
            }
        }
    }

    private static bool IsNaval(UnitState unit) => unit.IsNaval;

    private void DropContainerWreck(UnitState unit) {
        if (unit.WreckTicks > 0 || !unit.CanCarryContainer || unit.Cargo <= 0) {
            return;
        }

        Containers.Spawn(unit.Position.TileX, unit.Position.TileY);
        unit.Cargo = 0;
        unit.WreckTicks = 90;
        unit.Hp = 1;
        unit.Order = UnitOrder.Idle;
        unit.Path.Clear();
        unit.RegionPath.Clear();
        unit.Target = EntityId.None;
        LastWorldEvents.Add(("container_drop", unit.Position, unit.PlayerId));
        LastWorldEvents.Add(("burn", unit.Position, unit.PlayerId));
    }

    private void TickWrecks() {
        _wreckKill.Clear();
        var alive = Units.Alive;
        for (var i = 0; i < alive.Count; i++) {
            var unit = alive[i];
            if (unit.WreckTicks <= 0) {
                continue;
            }

            unit.WreckTicks--;
            unit.Moving = false;
            if (unit.WreckTicks <= 0) {
                _wreckKill.Add(unit);
            }
        }

        for (var i = 0; i < _wreckKill.Count; i++) {
            var unit = _wreckKill[i];
            LastWorldEvents.Add(("explode", unit.Position, unit.PlayerId));
            Units.Kill(unit);
        }
    }

    private void ClaimContainers() {
        foreach (var box in Containers.Alive) {
            if (box.OwnerPlayerId >= 0) {
                continue;
            }

            foreach (var unit in Units.Alive) {
                if (unit.WreckTicks > 0) {
                    continue;
                }

                if (Math.Max(Math.Abs(unit.Position.TileX - box.TileX), Math.Abs(unit.Position.TileY - box.TileY)) > 1) {
                    continue;
                }

                box.OwnerPlayerId = unit.PlayerId;
                LastWorldEvents.Add(("claim", FixedVector2.FromTile(box.TileX, box.TileY), unit.PlayerId));
                break;
            }
        }
    }

    private void HookLiftContainers() {
        foreach (var unit in Units.Alive) {
            if (unit.WreckTicks > 0 || unit.Cargo > 0 || !_data.Unit(unit.DefId).CanCarryContainer) {
                continue;
            }

            ContainerState? take = null;
            foreach (var box in Containers.Alive) {
                if (box.OwnerPlayerId != unit.PlayerId) {
                    continue;
                }

                if (Math.Max(Math.Abs(unit.Position.TileX - box.TileX), Math.Abs(unit.Position.TileY - box.TileY)) > 1) {
                    continue;
                }

                take = box;
                break;
            }

            if (take is null) {
                continue;
            }

            unit.Cargo = 1;
            Containers.Remove(take);
            LastWorldEvents.Add(("pickup", unit.Position, unit.PlayerId));
        }
    }
}
