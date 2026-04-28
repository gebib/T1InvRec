using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Client.Core;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;
using T1InvRec.UI.Core;
using T1InvRec.UI.HUD;

namespace T1InvRec.Client.Input;

/*
 * File: src/Client/Input/RtsInputController.cs
 *
 * In-match orders from the GDD §9 action map (DefaultInputLayout / InputMap).
 * LMB select / box / command. RMB hold-drag pans. Arrows pan. QWER tabs.
 */

/// <summary>In-match RTS input driven by the GDD action map.</summary>
public sealed class RtsInputController {
    private Point? _boxStart;
    private bool _boxDrag;
    private bool _lmbConsumed;
    private Point? _panOrigin;
    private int? _followId;
    private bool _waypointHeld;
    private readonly List<FixedVector2> _waypoints = [];
    private readonly Dictionary<int, List<int>> _groups = [];
    private readonly Vector2?[] _bookmarks = new Vector2?[12];
    private FixedVector2? _lastAction;
    private bool _clickClosed;
    private bool _rmbWasDown;
    private Point? _rmbOrigin;
    private bool _rmbDragged;

    public bool RepairMode { get; set; }
    public bool SellMode { get; set; }
    public bool DiplomacyOpen { get; set; }
    public string? PlaceDefId { get; set; }

    public HashSet<int> Selected { get; } = [];
    public List<FixedVector2> Beacons { get; } = [];
    public RtsCursorKind Cursor { get; private set; } = RtsCursorKind.Default;
    public (int X, int Y) HoverTile { get; private set; }
    public int HoveredId { get; private set; } = -1;
    public bool PlacingBuilding => PlaceDefId is not null;

    public event Action? UnitSelectedBark;
    public event Action? MoveBark;
    public event Action? AttackBark;
    public event Action? CheerBark;
    public event Action<Ra2Tab>? TabRequested;
    public event Action? HomeCamera;
    public event Action<int>? HudWheel;
    public bool PointerOverBuildGrid { get; set; }

    public void BeginPlace(string buildingDefId) => PlaceDefId = buildingDefId;

    public void NoteAction(FixedVector2 position) => _lastAction = position;

    public void Update(
        Simulation sim,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        CommandBus bus,
        int localPlayer,
        int worldVw,
        int viewportWidth,
        int viewportHeight,
        Rectangle sidebar,
        Rectangle minimap,
        int mapWidth,
        int mapHeight,
        IReadOnlyList<InputEvent> events) {
        if (!InputListen.WindowActive) {
            ResetPointer();
            HoveredId = -1;
            return;
        }

        var mouse = DeviceInput.Mouse();
        var overMinimap = minimap.Width > 0 && minimap.Contains(mouse.X, mouse.Y);
        var overDiplomacy = DiplomacyOpen && mouse.X < sidebar.X && mouse.X >= sidebar.X - 300 && mouse.Y >= 70 && mouse.Y <= 420;
        var overHud = overDiplomacy || (sidebar.Contains(mouse.X, mouse.Y) && !overMinimap);
        const int band = 8;
        const float pan = 16f;
        var onRim = InputListen.WindowActive
                    && mouse.X >= 0 && mouse.Y >= 0
                    && mouse.X < viewportWidth && mouse.Y < viewportHeight;
        if (onRim && !overHud && mouse.X < band) {
            camera.PanBy(new Vector2(-pan, 0));
        }

        if (onRim && !overHud && mouse.X >= viewportWidth - band) {
            camera.PanBy(new Vector2(pan, 0));
        }

        if (onRim && mouse.Y < band) {
            camera.PanBy(new Vector2(0, -pan));
        }

        if (onRim && mouse.Y >= viewportHeight - band) {
            camera.PanBy(new Vector2(0, pan));
        }

        int tx;
        int ty;
        if (overMinimap) {
            var u = (mouse.X - minimap.X) / (float)minimap.Width;
            var v = (mouse.Y - minimap.Y) / (float)minimap.Height;
            (tx, ty) = MinimapPick.TileAt(u, v, mapWidth, mapHeight);
        } else {
            (tx, ty) = camera.ScreenToTile(mouse.X, mouse.Y, worldVw, viewportHeight);
        }

        HoverTile = (tx, ty);
        var dest = FixedVector2.FromTile(tx, ty);
        bool Friendly(int id) => id == localPlayer || sim.Allied(localPlayer, id);
        var hoverEnemy = overMinimap
            ? EntityAtTile(snapshot, tx, ty, own: false, Friendly)
            : HoverEnemy(snapshot, camera, mouse.X, mouse.Y, worldVw, viewportHeight, Friendly);
        var hoverOre = snapshot.Ore.Any(o => o.TileX == tx && o.TileY == ty);
        var hoverOwn = overMinimap
            ? EntityAtTile(snapshot, tx, ty, own: true, Friendly)
            : HoverOwn(snapshot, camera, mouse.X, mouse.Y, worldVw, viewportHeight, Friendly);
        HoveredId = overHud || overMinimap
            ? -1
            : hoverOwn >= 0 ? hoverOwn : hoverEnemy;
        var selectedCombat = Selected.Any(id => snapshot.Units.Any(u => u.Id.Value == id && !data.Unit(u.DefId).CanHarvest));
        var selectedHarvester = Selected.Any(id => snapshot.Units.Any(u => u.Id.Value == id && data.Unit(u.DefId).CanHarvest));

        if (PlaceDefId is not null) {
            Cursor = sim.CanPlaceBuilding(localPlayer, tx, ty, data.Building(PlaceDefId).Footprint) ? RtsCursorKind.Place : RtsCursorKind.No;
        } else if (RepairMode) {
            Cursor = RtsCursorKind.Repair;
        } else if (SellMode) {
            Cursor = RtsCursorKind.Sell;
        } else if ((!overHud || overMinimap) && hoverEnemy >= 0 && selectedCombat) {
            Cursor = RtsCursorKind.Attack;
        } else if ((!overHud || overMinimap) && hoverOre && selectedHarvester) {
            Cursor = RtsCursorKind.Harvest;
        } else if ((!overHud || overMinimap) && Selected.Count > 0 && hoverOwn < 0) {
            Cursor = RtsCursorKind.Move;
        } else if (!overHud && hoverOwn >= 0) {
            Cursor = RtsCursorKind.Select;
        } else {
            Cursor = RtsCursorKind.Default;
        }

        HandleRightClickTap(mouse);

        var waypointNow = false;
        var panning = false;
        _clickClosed = false;
        _lmbConsumed = false;
        foreach (var evt in events) {
            if (evt.Action == InputAction.WaypointMode && evt.Kind == InputEventKind.Held) {
                waypointNow = true;
            }

            if (evt.Action == InputAction.Pan && evt.Kind == InputEventKind.Held) {
                panning = true;
                _panOrigin ??= new Point(mouse.X, mouse.Y);
                var offset = new Vector2(mouse.X - _panOrigin.Value.X, mouse.Y - _panOrigin.Value.Y);
                camera.PanBy(offset * 0.08f);
                _followId = null;
            }

            if (evt.Action == InputAction.CameraPanLeft && evt.Kind == InputEventKind.Held) {
                camera.PanBy(new Vector2(-pan, 0));
                _followId = null;
            }

            if (evt.Action == InputAction.CameraPanRight && evt.Kind == InputEventKind.Held) {
                camera.PanBy(new Vector2(pan, 0));
                _followId = null;
            }

            if (evt.Action == InputAction.CameraPanUp && evt.Kind == InputEventKind.Held) {
                camera.PanBy(new Vector2(0, -pan));
                _followId = null;
            }

            if (evt.Action == InputAction.CameraPanDown && evt.Kind == InputEventKind.Held) {
                camera.PanBy(new Vector2(0, pan));
                _followId = null;
            }

            if (evt.Action == InputAction.Zoom) {
                if (PointerOverBuildGrid) {
                    HudWheel?.Invoke(evt.Slot);
                } else {
                    var dir = evt.Slot != 0 ? Math.Sign(evt.Slot) : evt.Kind == InputEventKind.Pressed ? 1 : -1;
                    camera.Zoom = Math.Clamp(camera.Zoom + dir * 0.1f, 0.45f, 2.2f);
                }
            }

            if (evt.Kind == InputEventKind.Pressed) {
                HandlePressed(
                    evt, sim, data, snapshot, camera, bus, localPlayer, dest, hoverEnemy, hoverOwn,
                    overHud, overMinimap, mouse, worldVw, viewportHeight);
            }

            if (evt.Kind == InputEventKind.Released && evt.Action is InputAction.Select or InputAction.Command or InputAction.DeployConfirm) {
                if (!_clickClosed) {
                    FinishLeftClick(data, snapshot, camera, bus, localPlayer, dest, hoverEnemy, hoverOwn, overHud, overMinimap, mouse, worldVw, viewportHeight, Friendly);
                    _clickClosed = true;
                }
            }

            if (evt.Action == InputAction.BoxSelect && evt.Kind == InputEventKind.Held && _boxStart is { } start) {
                if (Math.Abs(mouse.X - start.X) >= 8 || Math.Abs(mouse.Y - start.Y) >= 8) {
                    _boxDrag = true;
                }
            }
        }

        if (!panning) {
            _panOrigin = null;
        }

        if (_waypointHeld && !waypointNow) {
            if (_waypoints.Count > 0 && Selected.Count > 0) {
                IssueOrder(data, snapshot, bus, localPlayer, _waypoints[^1], -1, OrderMode.Auto);
                MoveBark?.Invoke();
            }

            _waypoints.Clear();
        }

        _waypointHeld = waypointNow;

        if (_followId is { } follow && snapshot.Units.Any(u => u.Id.Value == follow)) {
            var unit = snapshot.Units.First(u => u.Id.Value == follow);
            camera.LookAtTile(unit.X / 1024, unit.Y / 1024);
        }

        _ = sim;
    }

    public void ResetPointer() {
        _boxStart = null;
        _boxDrag = false;
        _panOrigin = null;
        _rmbWasDown = false;
        _rmbOrigin = null;
        _rmbDragged = false;
        _clickClosed = true;
        _lmbConsumed = false;
    }

    public Rectangle? CurrentBox(int mx, int my) {
        if (_boxStart is not { } start || !_boxDrag) {
            return null;
        }

        return Normalize(start, new Point(mx, my));
    }

    private void HandlePressed(
        InputEvent evt,
        Simulation sim,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        int hoverEnemy,
        int hoverOwn,
        bool overHud,
        bool overMinimap,
        MouseState mouse,
        int worldVw,
        int vh) {
        var worldClick = !overHud || overMinimap;
        switch (evt.Action) {
            case InputAction.Select:
            case InputAction.Command:
            case InputAction.DeployConfirm:
                BeginLeft(sim, data, snapshot, camera, bus, localPlayer, dest, overHud, overMinimap, mouse);
                break;
            case InputAction.AttackMove:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, hoverEnemy, OrderMode.AttackMove);
                    AttackBark?.Invoke();
                    _lmbConsumed = true;
                    if (overMinimap) {
                        camera.LookAtTile(dest.TileX, dest.TileY);
                        _followId = null;
                    }
                }

                break;
            case InputAction.ForceAttack:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, hoverEnemy >= 0 ? hoverEnemy : hoverOwn, OrderMode.ForceAttack);
                    AttackBark?.Invoke();
                    _lmbConsumed = true;
                    if (overMinimap) {
                        camera.LookAtTile(dest.TileX, dest.TileY);
                        _followId = null;
                    }
                }

                break;
            case InputAction.Crush:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, -1, OrderMode.Crush);
                    MoveBark?.Invoke();
                    _lmbConsumed = true;
                }

                break;
            case InputAction.Defend:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, hoverOwn, OrderMode.Defend);
                    _lmbConsumed = true;
                }

                break;
            case InputAction.CameraHomeBase:
                HomeCamera?.Invoke();
                _followId = null;
                break;
            case InputAction.CameraFollow:
                _followId = Selected.Count > 0 ? Selected.First() : null;
                break;
            case InputAction.CameraGoToAction:
                if (_lastAction is { } action) {
                    camera.LookAtTile(action.TileX, action.TileY);
                } else if (Beacons.Count > 0) {
                    var beacon = Beacons[^1];
                    camera.LookAtTile(beacon.TileX, beacon.TileY);
                }

                break;
            case InputAction.CameraBookmark:
                var slot = Math.Clamp(evt.Slot - 1, 0, 11);
                var keys = DeviceInput.Keyboard();
                var ctrl = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
                if (ctrl) {
                    _bookmarks[slot] = camera.Pan;
                } else if (_bookmarks[slot] is { } saved) {
                    camera.Pan = saved;
                    _followId = null;
                }

                break;
            case InputAction.SelectType:
                SelectType(snapshot, camera, localPlayer, worldVw, vh, mapWide: false);
                break;
            case InputAction.SelectTypeAll:
                SelectType(snapshot, camera, localPlayer, worldVw, vh, mapWide: true);
                break;
            case InputAction.SelectAllOnScreen:
                SelectAll(snapshot, camera, localPlayer, worldVw, vh, mapWide: false);
                break;
            case InputAction.SelectAllMap:
                SelectAll(snapshot, camera, localPlayer, worldVw, vh, mapWide: true);
                break;
            case InputAction.SelectNext:
                Cycle(snapshot, localPlayer, +1);
                break;
            case InputAction.SelectPrevious:
                Cycle(snapshot, localPlayer, -1);
                break;
            case InputAction.ControlGroupAssign:
                _groups[evt.Slot] = Selected.ToList();
                break;
            case InputAction.ControlGroupSelect:
                if (_groups.TryGetValue(evt.Slot, out var group)) {
                    Selected.Clear();
                    foreach (var id in group.Where(id => snapshot.Units.Any(u => u.Id.Value == id && u.PlayerId == localPlayer))) {
                        Selected.Add(id);
                    }

                    if (Selected.Count > 0) {
                        UnitSelectedBark?.Invoke();
                    }
                }

                break;
            case InputAction.Stop:
                foreach (var id in Selected) {
                    bus.Submit(new GameCommand { Type = CommandType.Stop, PlayerId = localPlayer, Source = new EntityId(id) });
                }

                break;
            case InputAction.Guard:
                if (Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, -1, OrderMode.Defend);
                }

                break;
            case InputAction.Scatter:
                Scatter(data, snapshot, bus, localPlayer, dest);
                break;
            case InputAction.RepairMode:
                RepairMode = !RepairMode;
                SellMode = false;
                break;
            case InputAction.SellMode:
                SellMode = !SellMode;
                RepairMode = false;
                break;
            case InputAction.TabStructure:
                TabRequested?.Invoke(Ra2Tab.Buildings);
                break;
            case InputAction.TabArmory:
                TabRequested?.Invoke(Ra2Tab.Defense);
                break;
            case InputAction.TabInfantry:
                TabRequested?.Invoke(Ra2Tab.Infantry);
                break;
            case InputAction.TabUnits:
                TabRequested?.Invoke(Ra2Tab.Vehicles);
                break;
            case InputAction.Cheer:
                CheerBark?.Invoke();
                break;
            case InputAction.Ally:
                if (hoverEnemy >= 0) {
                    var other = PlayerOf(snapshot, hoverEnemy);
                    if (other >= 0 && other != localPlayer) {
                        sim.ToggleAlly(localPlayer, other);
                    }
                }

                break;
            case InputAction.Diplomacy:
                DiplomacyOpen = !DiplomacyOpen;
                break;
            case InputAction.Beacon:
                Beacons.Add(dest);
                _lastAction = dest;
                break;
            case InputAction.Deploy:
                foreach (var id in Selected) {
                    bus.Submit(new GameCommand { Type = CommandType.Deploy, PlayerId = localPlayer, Source = new EntityId(id) });
                }

                break;
            case InputAction.SelectElite:
                SelectRank(snapshot, camera, localPlayer, worldVw, vh, minRank: 2, maxRank: 3);
                break;
            case InputAction.SelectVeteran:
                SelectRank(snapshot, camera, localPlayer, worldVw, vh, minRank: 1, maxRank: 1);
                break;
            case InputAction.SelectRegular:
                SelectRank(snapshot, camera, localPlayer, worldVw, vh, minRank: 0, maxRank: 0);
                break;
        }
    }

    private void BeginLeft(
        Simulation sim,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        bool overHud,
        bool overMinimap,
        MouseState mouse) {
        if (_lmbConsumed) {
            return;
        }

        _boxDrag = false;
        _boxStart = null;
        if (overHud) {
            _lmbConsumed = true;
            return;
        }

        if (PlaceDefId is not null) {
            var footprint = data.Building(PlaceDefId).Footprint;
            if (sim.CanPlaceBuilding(localPlayer, dest.TileX, dest.TileY, footprint)) {
                var hq = snapshot.Buildings.FirstOrDefault(b => b.PlayerId == localPlayer && T1InvRec.Data.Gameplay.SkirmishKit.IsHq(b.DefId));
                bus.Submit(new GameCommand {
                    Type = CommandType.PlaceBuilding,
                    PlayerId = localPlayer,
                    Source = hq.Id,
                    DefId = PlaceDefId,
                    Destination = dest
                });
                PlaceDefId = null;
            }

            _lmbConsumed = true;
            return;
        }

        if (RepairMode) {
            var b = NearestOwnBuilding(snapshot, dest, localPlayer);
            if (b >= 0) {
                bus.Submit(new GameCommand { Type = CommandType.Repair, PlayerId = localPlayer, Source = new EntityId(b) });
            }

            RepairMode = false;
            _lmbConsumed = true;
            return;
        }

        if (SellMode) {
            var b = NearestOwnBuilding(snapshot, dest, localPlayer);
            if (b >= 0) {
                bus.Submit(new GameCommand { Type = CommandType.Sell, PlayerId = localPlayer, Source = new EntityId(b) });
            }

            SellMode = false;
            _lmbConsumed = true;
            return;
        }

        if (_waypointHeld) {
            _waypoints.Add(dest);
            _lmbConsumed = true;
            return;
        }

        if (overMinimap) {
            camera.LookAtTile(dest.TileX, dest.TileY);
            _followId = null;
            if (Selected.Count == 0) {
                _lmbConsumed = true;
            }

            return;
        }

        _boxStart = new Point(mouse.X, mouse.Y);
    }

    private void FinishLeftClick(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        int hoverEnemy,
        int hoverOwn,
        bool overHud,
        bool overMinimap,
        MouseState mouse,
        int worldVw,
        int vh,
        Func<int, bool> friendly) {
        if (_lmbConsumed) {
            _boxStart = null;
            _boxDrag = false;
            return;
        }

        if (overHud) {
            _boxStart = null;
            _boxDrag = false;
            return;
        }

        if (_boxDrag && _boxStart is { } start) {
            Selected.Clear();
            var rect = Normalize(start, new Point(mouse.X, mouse.Y));
            foreach (var unit in snapshot.Units) {
                if (!friendly(unit.PlayerId)) {
                    continue;
                }

                var p = camera.WorldToView(unit.X, unit.Y, worldVw, vh);
                if (rect.Contains(p.ToPoint())) {
                    Selected.Add(unit.Id.Value);
                }
            }

            if (Selected.Count > 0) {
                UnitSelectedBark?.Invoke();
            }

            _boxStart = null;
            _boxDrag = false;
            return;
        }

        _boxStart = null;
        _boxDrag = false;

        // GDD: with a selection, LMB on the world issues the order. LMB on an owned unit/building selects.
        if (Selected.Count > 0 && hoverOwn < 0) {
            var attacked = IssueOrder(data, snapshot, bus, localPlayer, dest, hoverEnemy, OrderMode.Auto);
            if (attacked) {
                AttackBark?.Invoke();
            } else {
                MoveBark?.Invoke();
            }

            return;
        }

        Selected.Clear();
        Pick(snapshot, camera, mouse.X, mouse.Y, worldVw, vh, friendly);
        if (Selected.Count > 0) {
            UnitSelectedBark?.Invoke();
        }
    }

    private void HandleRightClickTap(MouseState mouse) {
        var down = mouse.RightButton == ButtonState.Pressed;
        if (down && !_rmbWasDown) {
            _rmbOrigin = new Point(mouse.X, mouse.Y);
            _rmbDragged = false;
        }

        if (down && _rmbOrigin is { } origin) {
            if (Math.Abs(mouse.X - origin.X) >= 8 || Math.Abs(mouse.Y - origin.Y) >= 8) {
                _rmbDragged = true;
            }
        }

        if (!down && _rmbWasDown && !_rmbDragged) {
            CancelOrDeselect();
        }

        if (!down) {
            _rmbOrigin = null;
            _rmbDragged = false;
        }

        _rmbWasDown = down;
    }

    private void CancelOrDeselect() {
        if (PlaceDefId is not null) {
            PlaceDefId = null;
            return;
        }

        if (RepairMode || SellMode) {
            RepairMode = false;
            SellMode = false;
            return;
        }

        if (DiplomacyOpen) {
            DiplomacyOpen = false;
            return;
        }

        Selected.Clear();
        _followId = null;
        _waypoints.Clear();
    }

    private void SelectRank(SimSnapshot snapshot, IsometricCamera camera, int localPlayer, int vw, int vh, int minRank, int maxRank) {
        Selected.Clear();
        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId != localPlayer || unit.Rank < minRank || unit.Rank > maxRank) {
                continue;
            }

            if (!OnScreen(camera, unit.X, unit.Y, vw, vh)) {
                continue;
            }

            Selected.Add(unit.Id.Value);
        }

        if (Selected.Count > 0) {
            UnitSelectedBark?.Invoke();
        }
    }

    private void SelectType(SimSnapshot snapshot, IsometricCamera camera, int localPlayer, int vw, int vh, bool mapWide) {
        var seed = Selected.Select(id => snapshot.Units.FirstOrDefault(u => u.Id.Value == id).DefId)
            .FirstOrDefault(id => !string.IsNullOrEmpty(id));
        if (string.IsNullOrEmpty(seed)) {
            return;
        }

        Selected.Clear();
        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId != localPlayer || unit.DefId != seed) {
                continue;
            }

            if (!mapWide && !OnScreen(camera, unit.X, unit.Y, vw, vh)) {
                continue;
            }

            Selected.Add(unit.Id.Value);
        }
    }

    private void SelectAll(SimSnapshot snapshot, IsometricCamera camera, int localPlayer, int vw, int vh, bool mapWide) {
        Selected.Clear();
        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId != localPlayer) {
                continue;
            }

            if (!mapWide && !OnScreen(camera, unit.X, unit.Y, vw, vh)) {
                continue;
            }

            Selected.Add(unit.Id.Value);
        }

        if (Selected.Count > 0) {
            UnitSelectedBark?.Invoke();
        }
    }

    private void Cycle(SimSnapshot snapshot, int localPlayer, int step) {
        var mine = snapshot.Units.Where(u => u.PlayerId == localPlayer).Select(u => u.Id.Value).ToList();
        if (mine.Count == 0) {
            return;
        }

        var current = Selected.Count > 0 ? mine.IndexOf(Selected.First()) : -1;
        var next = mine[(current + step + mine.Count) % mine.Count];
        Selected.Clear();
        Selected.Add(next);
        UnitSelectedBark?.Invoke();
    }

    private void Scatter(DefinitionRegistry data, SimSnapshot snapshot, CommandBus bus, int localPlayer, FixedVector2 dest) {
        var i = 0;
        foreach (var id in Selected) {
            var unit = snapshot.Units.FirstOrDefault(u => u.Id.Value == id);
            if (unit.Id.IsNone || data.Unit(unit.DefId).CanHarvest) {
                continue;
            }

            var offset = FixedVector2.FromTile(dest.TileX + (i % 3) - 1, dest.TileY + (i / 3) - 1);
            bus.Submit(new GameCommand { Type = CommandType.Move, PlayerId = localPlayer, Source = unit.Id, Destination = offset });
            i++;
        }
    }

    private void Pick(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int vw, int vh, Func<int, bool> friendly) {
        var best = HoverOwn(snapshot, camera, mx, my, vw, vh, friendly);
        if (best >= 0) {
            Selected.Add(best);
        }
    }

    private static bool OnScreen(IsometricCamera camera, int x, int y, int vw, int vh) {
        var p = camera.WorldToView(x, y, vw, vh);
        return p.X >= 0 && p.Y >= 0 && p.X <= vw && p.Y <= vh;
    }

    private static int HoverOwn(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int vw, int vh, Func<int, bool> friendly) {
        var best = -1;
        var bestD = 48f * 48f;
        foreach (var unit in snapshot.Units) {
            if (!friendly(unit.PlayerId)) {
                continue;
            }

            var p = camera.WorldToView(unit.X, unit.Y, vw, vh);
            var d = Vector2.DistanceSquared(p, new Vector2(mx, my));
            if (d < bestD) {
                bestD = d;
                best = unit.Id.Value;
            }
        }

        if (best >= 0) {
            return best;
        }

        return PickBuilding(snapshot, camera, mx, my, vw, vh, friendly);
    }

    private static int HoverEnemy(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int vw, int vh, Func<int, bool> friendly) {
        var best = -1;
        var bestD = 40f * 40f;
        foreach (var unit in snapshot.Units) {
            if (friendly(unit.PlayerId)) {
                continue;
            }

            var p = camera.WorldToView(unit.X, unit.Y, vw, vh);
            var d = Vector2.DistanceSquared(p, new Vector2(mx, my));
            if (d < bestD) {
                bestD = d;
                best = unit.Id.Value;
            }
        }

        if (best >= 0) {
            return best;
        }

        foreach (var b in snapshot.Buildings) {
            if (friendly(b.PlayerId)) {
                continue;
            }

            var p = camera.WorldToView(b.TileX * 1024 + 512, b.TileY * 1024 + 512, vw, vh);
            if (Vector2.DistanceSquared(p, new Vector2(mx, my)) < 60 * 60) {
                return b.Id.Value;
            }
        }

        return -1;
    }

    private static int NearestOwnBuilding(SimSnapshot snapshot, FixedVector2 dest, int localPlayer) {
        var best = -1;
        var bestD = 6;
        foreach (var b in snapshot.Buildings) {
            if (b.PlayerId != localPlayer) {
                continue;
            }

            var d = Math.Abs(b.TileX - dest.TileX) + Math.Abs(b.TileY - dest.TileY);
            if (d < bestD) {
                bestD = d;
                best = b.Id.Value;
            }
        }

        return best;
    }

    private static int EntityAtTile(SimSnapshot snapshot, int tx, int ty, bool own, Func<int, bool> friendly) {
        foreach (var unit in snapshot.Units) {
            if (friendly(unit.PlayerId) != own) {
                continue;
            }

            if (unit.X / 1024 == tx && unit.Y / 1024 == ty) {
                return unit.Id.Value;
            }
        }

        foreach (var b in snapshot.Buildings) {
            if (friendly(b.PlayerId) != own) {
                continue;
            }

            if (Math.Abs(b.TileX - tx) <= 1 && Math.Abs(b.TileY - ty) <= 1) {
                return b.Id.Value;
            }
        }

        return -1;
    }

    private static int PlayerOf(SimSnapshot snapshot, int entityId) {
        foreach (var unit in snapshot.Units) {
            if (unit.Id.Value == entityId) {
                return unit.PlayerId;
            }
        }

        foreach (var b in snapshot.Buildings) {
            if (b.Id.Value == entityId) {
                return b.PlayerId;
            }
        }

        return -1;
    }

    private static int PickBuilding(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int vw, int vh, Func<int, bool> friendly) {
        foreach (var b in snapshot.Buildings) {
            if (!friendly(b.PlayerId)) {
                continue;
            }

            var p = camera.WorldToView(b.TileX * 1024 + 512, b.TileY * 1024 + 512, vw, vh);
            if (Vector2.DistanceSquared(p, new Vector2(mx, my)) < 70 * 70) {
                return b.Id.Value;
            }
        }

        return -1;
    }

    private bool IssueOrder(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        int hoverEnemy,
        OrderMode mode) {
        EntityId enemy = hoverEnemy >= 0 ? new EntityId(hoverEnemy) : EntityId.None;
        var ore = snapshot.Ore.Any(o => o.TileX == dest.TileX && o.TileY == dest.TileY);
        var attacked = false;
        foreach (var id in Selected) {
            var unit = snapshot.Units.FirstOrDefault(u => u.Id.Value == id);
            if (unit.Id.IsNone) {
                continue;
            }

            var def = data.Unit(unit.DefId);
            if (mode == OrderMode.AttackMove || mode == OrderMode.ForceAttack) {
                bus.Submit(new GameCommand {
                    Type = CommandType.Attack,
                    PlayerId = localPlayer,
                    Source = unit.Id,
                    Target = enemy,
                    Destination = dest
                });
                attacked = true;
                continue;
            }

            if (mode == OrderMode.Crush || mode == OrderMode.Defend) {
                bus.Submit(new GameCommand { Type = CommandType.Move, PlayerId = localPlayer, Source = unit.Id, Destination = dest });
                continue;
            }

            if (def.CanHarvest && (ore || enemy.IsNone)) {
                bus.Submit(new GameCommand { Type = CommandType.Harvest, PlayerId = localPlayer, Source = unit.Id, Destination = dest });
            } else if (!enemy.IsNone && !def.CanHarvest) {
                bus.Submit(new GameCommand { Type = CommandType.Attack, PlayerId = localPlayer, Source = unit.Id, Target = enemy, Destination = dest });
                attacked = true;
            } else {
                bus.Submit(new GameCommand { Type = CommandType.Move, PlayerId = localPlayer, Source = unit.Id, Destination = dest });
            }
        }

        return attacked;
    }

    private static Rectangle Normalize(Point a, Point b) {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        return new Rectangle(x, y, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    private enum OrderMode {
        Auto,
        AttackMove,
        ForceAttack,
        Crush,
        Defend
    }
}
