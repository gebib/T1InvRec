using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Client.Core;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Input;
using T1InvRec.Data.World;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Selection;
using T1InvRec.Render.Sprites;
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
 * LMB select / box / command. Empty (or 1-unit) LMB-drag is the axis-aligned
 * box; 2+ selected LMB-drag paints a formation line. MMB-drag paints a freehand
 * lasso (open lime dashes; the loop closes on release). Marquees resolve on
 * mouse-up, never on click.
 */

/// <summary>In-match RTS input driven by the GDD action map.</summary>
public sealed class RtsInputController {
    private Point? _boxStart;
    private bool _boxDrag;
    private bool _lmbConsumed;
    private bool _formDrawing;
    private bool _formStroke;
    private Point? _formOrigin;
    private readonly List<FormationLine.Point> _formWorld = [];
    private readonly List<FormStroke> _formGhosts = [];
    private readonly List<int> _boxHits = [];
    private readonly List<FormationLine.Ghost> _formPaint = [];
    private readonly List<FormationLine.Stamp> _formLiveDots = [];
    private bool _lassoDrawing;
    private bool _lassoStroke;
    private Point? _lassoOrigin;
    private readonly List<FormationLine.Point> _lassoWorld = [];
    private readonly List<FormationLine.Ghost> _lassoPaint = [];
    private int _lassoTipX;
    private int _lassoTipY;
    private readonly HashSet<long> _formCells = [];
    private readonly List<int> _formSquad = [];
    private readonly Dictionary<int, FormStroke?> _formHome = [];
    private readonly Dictionary<int, FormationLine.Slot> _formGoal = [];
    private readonly HashSet<int> _formLocked = [];
    private int _formTipX;
    private int _formTipY;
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
    private readonly SpriteHitCache _spriteHit = new();
    private IReadOnlyDictionary<string, Texture2D> _worldSprites = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

    public bool RepairMode { get; set; }
    public bool SellMode { get; set; }
    public bool DiplomacyOpen { get; set; }
    public string? PlaceDefId { get; set; }
    private string? _placeCursorDef;
    private int _placeCursorX;
    private int _placeCursorY;

    public HashSet<int> Selected { get; } = [];
    public List<FixedVector2> Beacons { get; } = [];
    public RtsCursorKind Cursor { get; private set; } = RtsCursorKind.Default;
    public (int X, int Y) HoverTile { get; private set; }
    public int HoveredId { get; private set; } = -1;
    public bool PlacingBuilding => PlaceDefId is not null;
    public IReadOnlyList<FormationLine.Ghost> FormationGhosts => _formPaint;
    public IReadOnlyList<FormationLine.Ghost> LassoGhosts => _lassoPaint;

    public event Action<IReadOnlyList<string>>? UnitSelectedBark;
    public event Action<IReadOnlyList<string>>? MoveBark;
    public event Action<IReadOnlyList<string>>? AttackBark;
    public event Action<IReadOnlyList<string>>? CheerBark;
    public event Action<Ra2Tab>? TabRequested;
    public event Action? HomeCamera;
    public event Action<int>? HudWheel;
    public event Action<FixedVector2, Point>? TacticalMarkRequested;
    public bool PointerOverBuildGrid { get; set; }
    /// <summary>When true, enemy marks in unrevealed tiles are not hovered.</summary>
    public bool FogOverlay { get; set; } = true;
    /// <summary>Keyboard and screen-edge pan (1–10). Mouse-wheel zoom and drag-pan are not scaled.</summary>
    public int PanSpeed { get; set; } = 1;

    public void BeginPlace(string buildingDefId) => PlaceDefId = buildingDefId;

    private void SyncPlaceCursor(CommandBus bus, DefinitionRegistry data, int localPlayer, int tx, int ty) {
        if (PlaceDefId is not null && data.HasBuilding(PlaceDefId)) {
            if (_placeCursorDef == PlaceDefId && _placeCursorX == tx && _placeCursorY == ty) {
                return;
            }

            bus.Submit(new GameCommand {
                Type = CommandType.PlaceCursor,
                PlayerId = localPlayer,
                DefId = PlaceDefId,
                Destination = FixedVector2.FromTile(tx, ty)
            });
            _placeCursorDef = PlaceDefId;
            _placeCursorX = tx;
            _placeCursorY = ty;
            return;
        }

        if (_placeCursorDef is null) {
            return;
        }

        bus.Submit(new GameCommand { Type = CommandType.PlaceCursor, PlayerId = localPlayer });
        _placeCursorDef = null;
    }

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
        IReadOnlyList<InputEvent> events,
        float dt = 1f / 60f,
        bool panUnbound = false,
        IReadOnlyDictionary<string, Texture2D>? textures = null,
        Rectangle pointerBlock = default) {
        _worldSprites = textures ?? _worldSprites;
        if (!InputListen.WindowActive) {
            ResetPointer();
            HoveredId = -1;
            return;
        }

        var mouse = DeviceInput.Mouse();
        var overMinimap = minimap.Width > 0 && minimap.Contains(mouse.X, mouse.Y);
        var overDiplomacy = DiplomacyOpen && mouse.X < sidebar.X && mouse.X >= sidebar.X - 300 && mouse.Y >= 70 && mouse.Y <= 420;
        var overChat = pointerBlock.Width > 0 && pointerBlock.Contains(mouse.X, mouse.Y);
        var overHud = overDiplomacy || overChat || (sidebar.Contains(mouse.X, mouse.Y) && !overMinimap);
        const int band = 8;
        var frame = 60f * Math.Clamp(dt, 0.001f, 0.05f);
        var pan = 16f * frame * Math.Clamp(PanSpeed, 1, 10);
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

        if (onRim && !overChat && mouse.Y >= viewportHeight - band) {
            camera.PanBy(new Vector2(0, pan));
        }

        int tx;
        int ty;
        if (overMinimap) {
            var u = (mouse.X - minimap.X) / (float)minimap.Width;
            var v = (mouse.Y - minimap.Y) / (float)minimap.Height;
            (tx, ty) = MinimapSpace.From(minimap, mapWidth, mapHeight, panUnbound).TileAt(u, v);
        } else {
            (tx, ty) = camera.ScreenToTile(mouse.X, mouse.Y, worldVw, viewportHeight);
        }

        HoverTile = (tx, ty);
        SyncPlaceCursor(bus, data, localPlayer, tx, ty);
        var dest = FixedVector2.FromTile(tx, ty);
        bool Friendly(int id) => id == localPlayer || sim.Allied(localPlayer, id);
        bool Own(int id) => id == localPlayer;
        bool Ally(int id) => id != localPlayer && sim.Allied(localPlayer, id);
        int hoverEnemy;
        int hoverOwn;
        int hoverSelf;
        int hoverAlly;
        if (overMinimap) {
            hoverEnemy = EntityAtTile(snapshot, tx, ty, own: false, Friendly);
            hoverOwn = EntityAtTile(snapshot, tx, ty, own: true, Friendly);
            hoverSelf = EntityAtTile(snapshot, tx, ty, own: true, Own);
            hoverAlly = EntityAtTile(snapshot, tx, ty, own: true, Ally);
        } else {
            PickHovers(
                data, snapshot, camera, mouse.X, mouse.Y, worldVw, viewportHeight, localPlayer, sim,
                out hoverEnemy, out hoverOwn, out hoverSelf, out hoverAlly);
        }

        var hoverOre = snapshot.Ore.Any(o => o.TileX == tx && o.TileY == ty);
        HoveredId = overHud || overMinimap
            ? -1
            : hoverOwn >= 0 ? hoverOwn : hoverEnemy;
        SelectionScan.Flags selectedFlags;
        using (RtsProfiler.Scope("Selection")) {
            selectedFlags = SelectionScan.Classify(snapshot.Units, Selected, data);
        }

        var selectedCombat = selectedFlags.Combat;
        var selectedHarvester = selectedFlags.Harvester;
        var selectedMobile = selectedCombat || selectedHarvester;
        var selectedDeploy = selectedFlags.Deploy;
        var overWorld = !overHud || overMinimap;
        var ownBuilding = NearestOwnBuilding(snapshot, dest, localPlayer) >= 0;

        if (PlaceDefId is not null) {
            var place = data.Building(PlaceDefId);
            Cursor = sim.CanPlaceBuilding(localPlayer, tx, ty, place.WidthTiles, place.HeightTiles, place.RequiresShore) ? RtsCursorKind.Place : RtsCursorKind.No;
        } else if (RepairMode) {
            Cursor = overHud || ownBuilding || HoverDamagedBridge(sim, dest) ? RtsCursorKind.Repair : RtsCursorKind.No;
        } else if (SelectedSuperweaponReady(data, snapshot, localPlayer) && overWorld && hoverOwn < 0) {
            Cursor = RtsCursorKind.Attack;
        } else if (selectedFlags.Engineer && overWorld && (ownBuilding || HoverDamagedBridge(sim, dest))) {
            Cursor = RtsCursorKind.Repair;
        } else if (SellMode) {
            Cursor = overHud || ownBuilding ? RtsCursorKind.Sell : RtsCursorKind.No;
        } else if (overWorld && selectedCombat && CtrlHeld()) {
            Cursor = RtsCursorKind.Attack;
        } else if (overWorld && hoverEnemy >= 0 && selectedCombat) {
            Cursor = RtsCursorKind.Attack;
        } else if (overWorld && hoverOre && selectedHarvester) {
            Cursor = RtsCursorKind.Harvest;
        } else if (overWorld && selectedDeploy && hoverEnemy < 0 && hoverSelf < 0 && hoverAlly < 0) {
            Cursor = RtsCursorKind.Deploy;
        } else if (overWorld && selectedMobile && hoverOwn < 0) {
            Cursor = RtsCursorKind.Move;
        } else if (!overHud && hoverAlly >= 0) {
            Cursor = RtsCursorKind.Friendly;
        } else if (!overHud && hoverSelf >= 0) {
            Cursor = RtsCursorKind.Select;
        } else {
            Cursor = RtsCursorKind.Default;
        }

        HandleRightClickTap(mouse, overHud);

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
                    FinishLeftClick(sim, data, snapshot, camera, bus, localPlayer, dest, hoverEnemy, hoverOwn, overHud, overMinimap, mouse, worldVw, viewportHeight, Friendly);
                    _clickClosed = true;
                }
            }

            if (evt.Action == InputAction.LassoSelect && evt.Kind == InputEventKind.Held
                && !_formDrawing && _boxStart is null
                && PlaceDefId is null && !RepairMode && !SellMode && !overHud) {
                _lassoOrigin ??= new Point(mouse.X, mouse.Y);
                _lassoDrawing = true;
                if (_lassoOrigin is { } lassoAt
                    && (Math.Abs(mouse.X - lassoAt.X) >= 8 || Math.Abs(mouse.Y - lassoAt.Y) >= 8)) {
                    _lassoStroke = true;
                }
            }

            if (evt.Action == InputAction.BoxSelect && evt.Kind == InputEventKind.Held
                && !_formDrawing && !_lassoDrawing
                && PlaceDefId is null && !RepairMode && !SellMode && !overHud) {
                _boxStart ??= new Point(mouse.X, mouse.Y);
                if (_boxStart is { } start
                    && (Math.Abs(mouse.X - start.X) >= 8 || Math.Abs(mouse.Y - start.Y) >= 8)) {
                    _boxDrag = true;
                }
            }
        }

        if (panning) {
            _panOrigin ??= new Point(mouse.X, mouse.Y);
            var offset = new Vector2(mouse.X - _panOrigin.Value.X, mouse.Y - _panOrigin.Value.Y);
            camera.PanBy(offset * (0.08f * frame));
            Cursor = RtsCursorKind.Pan;
        } else {
            _panOrigin = null;
            if (_boxDrag && PlaceDefId is null && !RepairMode && !SellMode && !_formStroke && !_lassoStroke) {
                Cursor = RtsCursorKind.Box;
            }
        }

        if (_formStroke) {
            Cursor = RtsCursorKind.Move;
        }

        if (_lassoStroke) {
            Cursor = RtsCursorKind.Box;
        }

        if (_waypointHeld && !waypointNow) {
            if (_waypoints.Count > 0 && Selected.Count > 0) {
                IssueOrder(data, snapshot, bus, localPlayer, _waypoints[^1], -1, OrderMode.Auto);
                BarkSelection(snapshot, MoveBark);
            }

            _waypoints.Clear();
        }

        _waypointHeld = waypointNow;

        if (_formDrawing && mouse.LeftButton == ButtonState.Pressed) {
            if (_formOrigin is { } origin
                && !_formStroke
                && (Math.Abs(mouse.X - origin.X) >= 8 || Math.Abs(mouse.Y - origin.Y) >= 8)) {
                _formStroke = true;
            }

            if (_formStroke) {
                SampleForm(camera, mouse, worldVw, viewportHeight);
                NoteSquad(snapshot);
                RefreshFormationPaint();
            }
        } else if (_formDrawing && mouse.LeftButton != ButtonState.Pressed && !_clickClosed) {
            FinishLeftClick(sim, data, snapshot, camera, bus, localPlayer, dest, hoverEnemy, hoverOwn, overHud, overMinimap, mouse, worldVw, viewportHeight, Friendly);
            _clickClosed = true;
        }

        if (_lassoDrawing && mouse.MiddleButton == ButtonState.Pressed) {
            if (_lassoOrigin is { } lassoFrom
                && !_lassoStroke
                && (Math.Abs(mouse.X - lassoFrom.X) >= 8 || Math.Abs(mouse.Y - lassoFrom.Y) >= 8)) {
                _lassoStroke = true;
            }

            if (_lassoStroke) {
                SampleLasso(camera, mouse, worldVw, viewportHeight);
                RefreshLassoPaint();
            }
        } else if (_lassoDrawing && mouse.MiddleButton != ButtonState.Pressed) {
            CommitLasso(data, snapshot, camera, mouse, worldVw, viewportHeight, Friendly);
        }

        if (_boxStart is not null && mouse.LeftButton != ButtonState.Pressed && !_clickClosed && !_formDrawing) {
            FinishLeftClick(sim, data, snapshot, camera, bus, localPlayer, dest, hoverEnemy, hoverOwn, overHud, overMinimap, mouse, worldVw, viewportHeight, Friendly);
            _clickClosed = true;
        }

        AgeFormationGhosts(snapshot);

        if (_followId is { } follow && snapshot.Units.Any(u => u.Id.Value == follow)) {
            var unit = snapshot.Units.First(u => u.Id.Value == follow);
            camera.LookAtTile(WorldCoords.FixedToTile(unit.X), WorldCoords.FixedToTile(unit.Y));
        }

        _ = sim;
    }

    public void ResetPointer() {
        _boxStart = null;
        _boxDrag = false;
        _panOrigin = null;
        _formDrawing = false;
        _formStroke = false;
        _formOrigin = null;
        _formWorld.Clear();
        RefreshFormationPaint();
        CancelLassoStroke();
        _rmbWasDown = false;
        _rmbOrigin = null;
        _rmbDragged = false;
        _clickClosed = true;
        _lmbConsumed = false;
    }

    private void BarkSelection(SimSnapshot snapshot, Action<IReadOnlyList<string>>? bark) {
        if (bark is null) {
            return;
        }

        var defs = SelectedDefs(snapshot);
        if (defs.Count > 0) {
            bark(defs);
        }
    }

    private List<string> SelectedDefs(SimSnapshot snapshot) {
        var defs = new List<string>(Math.Min(8, Selected.Count));
        if (Selected.Count <= 0) {
            return defs;
        }

        foreach (var unit in snapshot.Units) {
            if (!Selected.Contains(unit.Id.Value)) {
                continue;
            }

            defs.Add(unit.DefId);
            if (defs.Count >= 8) {
                break;
            }
        }

        return defs;
    }

    private int SelectedUnitCount(SimSnapshot snapshot) {
        var n = 0;
        foreach (var unit in snapshot.Units) {
            if (Selected.Contains(unit.Id.Value)) {
                n++;
            }
        }

        return n;
    }

    private bool SampleForm(IsometricCamera camera, MouseState mouse, int worldVw, int vh) {
        var world = camera.ScreenToWorld(mouse.X, mouse.Y, worldVw, vh);
        _formTipX = world.WorldX;
        _formTipY = world.WorldY;
        return FormationLine.TryAppend(_formWorld, _formTipX, _formTipY);
    }

    private void CancelFormStroke() {
        _formDrawing = false;
        _formStroke = false;
        _formOrigin = null;
        _formWorld.Clear();
        RefreshFormationPaint();
    }

    private bool SampleLasso(IsometricCamera camera, MouseState mouse, int worldVw, int vh) {
        var world = camera.ScreenToWorld(mouse.X, mouse.Y, worldVw, vh);
        _lassoTipX = world.WorldX;
        _lassoTipY = world.WorldY;
        return FormationLine.TryAppend(_lassoWorld, _lassoTipX, _lassoTipY);
    }

    private List<FormationLine.Point> LiveLasso() {
        return FormationLine.Paint(_lassoWorld, _lassoTipX, _lassoTipY);
    }

    private void CancelLassoStroke() {
        _lassoDrawing = false;
        _lassoStroke = false;
        _lassoOrigin = null;
        _lassoWorld.Clear();
        _lassoPaint.Clear();
    }

    private void CommitLasso(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        MouseState mouse,
        int worldVw,
        int vh,
        Func<int, bool> friendly) {
        SampleLasso(camera, mouse, worldVw, vh);
        var stroke = _lassoStroke;
        var raw = stroke ? LiveLasso() : null;
        CancelLassoStroke();
        if (raw is not null && LassoSelect.CanSelect(raw)) {
            Selected.Clear();
            CollectLasso(data, snapshot, LassoSelect.Closed(raw), friendly);
            if (Selected.Count > 0) {
                BarkSelection(snapshot, UnitSelectedBark);
            }
        }
    }

    private void RefreshLassoPaint() {
        _lassoPaint.Clear();
        if (!_lassoStroke || _lassoWorld.Count == 0) {
            return;
        }

        // Open stroke only — the closing chord is applied on release, not while dragging.
        _lassoPaint.Add(new FormationLine.Ghost(LiveLasso(), 1f, []));
    }

    private void CommitFormation(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer,
        List<FormationLine.Point> poly) {
        NoteSquad(snapshot);
        var members = FormationLine.Followers(SquadMembers(data, snapshot), Selected);
        if (members.Count < 1) {
            return;
        }

        Unlock(members);
        var stroke = new FormStroke { Poly = poly, BornMs = Environment.TickCount64 };
        FormationLine.FillStamps(poly, stroke.Dots, _formCells);
        _formGhosts.Add(stroke);
        FormationLine.CapOldest(_formGhosts, FormationLine.MaxStrokes);
        var live = LivingStrokes();
        var groups = FormationLine.SplitEvenly(members, live.Count);
        for (var i = 0; i < live.Count; i++) {
            PlaceOnLine(live[i], live[i].Poly, groups[i], snapshot, bus, localPlayer);
        }

        RebuildAllStrokeSlots();
        BarkSelection(snapshot, MoveBark);
    }

    private List<FormStroke> LivingStrokes() {
        var live = new List<FormStroke>();
        foreach (var stroke in _formGhosts) {
            if (stroke.Age < FormationLine.GhostSeconds) {
                live.Add(stroke);
            }
        }

        return live;
    }

    private void NoteSquad(SimSnapshot snapshot) {
        foreach (var unit in snapshot.Units) {
            if (Selected.Contains(unit.Id.Value) && !_formSquad.Contains(unit.Id.Value)) {
                _formSquad.Add(unit.Id.Value);
            }
        }
    }

    private List<FormationLine.Member> SquadMembers(DefinitionRegistry data, SimSnapshot snapshot) {
        var members = new List<FormationLine.Member>(_formSquad.Count);
        if (_formSquad.Count == 0) {
            return members;
        }

        var want = new HashSet<int>(_formSquad);
        foreach (var unit in snapshot.Units) {
            if (!want.Contains(unit.Id.Value)) {
                continue;
            }

            var def = data.Unit(unit.DefId);
            members.Add(new FormationLine.Member(unit.Id.Value, FormationLine.Firepower(def, data.Weapon(def.WeaponId))));
            want.Remove(unit.Id.Value);
            if (want.Count == 0) {
                break;
            }
        }

        return members;
    }

    public void AgeFormationGhosts(SimSnapshot? snapshot) {
        if (snapshot is not null) {
            LockArrived(snapshot);
        }

        for (var i = _formGhosts.Count - 1; i >= 0; i--) {
            var stroke = _formGhosts[i];
            if (snapshot is not null) {
                RebuildStrokeSlots(stroke);
                if (!stroke.Seated && StrokeSeated(stroke, snapshot)) {
                    stroke.Seated = true;
                }
            }

            if (stroke.Age >= FormationLine.GhostSeconds || stroke.Alpha <= 0f) {
                ForgetStroke(stroke);
                _formGhosts.RemoveAt(i);
            }
        }

        if (_formGhosts.Count == 0 && !_formDrawing) {
            _formSquad.Clear();
            _formHome.Clear();
            _formGoal.Clear();
            _formLocked.Clear();
        }

        RefreshFormationPaint();
    }

    private void ReleaseFormationSession() {
        foreach (var stroke in _formGhosts) {
            stroke.Seated = true;
        }

        _formSquad.Clear();
        _formHome.Clear();
        _formGoal.Clear();
        _formLocked.Clear();
    }

    private void Unlock(List<FormationLine.Member> members) {
        foreach (var member in members) {
            _formLocked.Remove(member.Id);
        }
    }

    private void ForgetStroke(FormStroke stroke) {
        var drop = new List<int>();
        foreach (var (id, home) in _formHome) {
            if (ReferenceEquals(home, stroke)) {
                drop.Add(id);
            }
        }

        foreach (var id in drop) {
            _formHome.Remove(id);
            _formGoal.Remove(id);
            _formLocked.Remove(id);
        }
    }

    private void RebuildAllStrokeSlots() {
        foreach (var stroke in _formGhosts) {
            RebuildStrokeSlots(stroke);
        }
    }

    private void PlaceOnLine(
        FormStroke? home,
        List<FormationLine.Point> poly,
        List<FormationLine.Member> members,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer) {
        var cx = 0L;
        var cy = 0L;
        var n = 0;
        foreach (var member in members) {
            var (x, y) = UnitPos(snapshot, member.Id);
            cx += x;
            cy += y;
            n++;
            _formHome[member.Id] = home;
        }

        var slots = FormationLine.Place(
            poly,
            members,
            n > 0 ? (int)(cx / n) : 0,
            n > 0 ? (int)(cy / n) : 0);
        foreach (var slot in slots) {
            var jumped = !_formGoal.TryGetValue(slot.Id, out var prev)
                || DistSq(prev.X, prev.Y, slot.X, slot.Y) > 96L * 96;
            _formGoal[slot.Id] = slot;
            if (!jumped) {
                continue;
            }

            bus.Submit(new GameCommand {
                Type = CommandType.FormUp,
                PlayerId = localPlayer,
                Source = new EntityId(slot.Id),
                Destination = new FixedVector2(slot.X, slot.Y)
            });
        }

        if (home is not null) {
            RebuildStrokeSlots(home);
        }
    }

    private void RebuildStrokeSlots(FormStroke stroke) {
        stroke.Slots.Clear();
        foreach (var (id, home) in _formHome) {
            if (!ReferenceEquals(home, stroke) || !_formGoal.TryGetValue(id, out var slot)) {
                continue;
            }

            stroke.Slots.Add(slot);
        }
    }

    private void LockArrived(SimSnapshot snapshot) {
        foreach (var id in _formSquad) {
            if (_formLocked.Contains(id) || !_formGoal.TryGetValue(id, out var slot)) {
                continue;
            }

            var (x, y) = UnitPos(snapshot, id);
            var dx = x - slot.X;
            var dy = y - slot.Y;
            if ((long)dx * dx + (long)dy * dy <= 512L * 512) {
                _formLocked.Add(id);
            }
        }
    }

    private static long DistSq(int ax, int ay, int bx, int by) {
        var dx = (long)ax - bx;
        var dy = (long)ay - by;
        return dx * dx + dy * dy;
    }

    private static (int X, int Y) UnitPos(SimSnapshot snapshot, int id) {
        foreach (var unit in snapshot.Units) {
            if (unit.Id.Value == id) {
                return (unit.X, unit.Y);
            }
        }

        return (0, 0);
    }

    private static bool StrokeSeated(FormStroke stroke, SimSnapshot snapshot) {
        if (stroke.Slots.Count == 0) {
            return true;
        }

        foreach (var slot in stroke.Slots) {
            var found = false;
            foreach (var unit in snapshot.Units) {
                if (unit.Id.Value != slot.Id) {
                    continue;
                }

                found = true;
                var dx = unit.X - slot.X;
                var dy = unit.Y - slot.Y;
                if ((long)dx * dx + (long)dy * dy > 512L * 512) {
                    return false;
                }

                break;
            }

            if (found) {
                continue;
            }
        }

        return true;
    }

    private void RefreshFormationPaint() {
        _formPaint.Clear();
        foreach (var stroke in _formGhosts) {
            if (stroke.Poly.Count >= 2 && stroke.Age < FormationLine.GhostSeconds && stroke.Alpha > 0f) {
                _formPaint.Add(new FormationLine.Ghost(stroke.Poly, stroke.Alpha, stroke.Dots));
            }
        }

        if (_formStroke && _formWorld.Count > 0) {
            var live = LivePoly();
            FormationLine.FillStamps(live, _formLiveDots, _formCells);
            _formPaint.Add(new FormationLine.Ghost(live, 1f, _formLiveDots));
        }
    }

    private List<FormationLine.Point> LivePoly() {
        return FormationLine.Paint(_formWorld, _formTipX, _formTipY);
    }

    private static bool CtrlHeld() {
        var keys = DeviceInput.Keyboard();
        return keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
    }

    private sealed class FormStroke {
        public List<FormationLine.Point> Poly = [];
        public List<FormationLine.Stamp> Dots = [];
        public List<FormationLine.Slot> Slots = [];
        public long BornMs = Environment.TickCount64;
        public bool Seated;

        public float Age => Math.Max(0f, (Environment.TickCount64 - BornMs) / 1000f);
        public float Alpha => Math.Clamp(1f - Age / FormationLine.GhostSeconds, 0f, 1f);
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
                if (!_formDrawing && !_lassoDrawing) {
                    BeginLeft(sim, data, snapshot, camera, bus, localPlayer, dest, overHud, overMinimap, mouse);
                }

                break;
            case InputAction.AttackMove:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, hoverEnemy, OrderMode.AttackMove);
                    BarkSelection(snapshot, AttackBark);
                    _lmbConsumed = true;
                    if (overMinimap) {
                        camera.LookAtTile(dest.TileX, dest.TileY);
                        _followId = null;
                    }
                }

                break;
            case InputAction.ForceAttack:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, -1, OrderMode.ForceAttack);
                    BarkSelection(snapshot, AttackBark);
                    _lmbConsumed = true;
                    _clickClosed = true;
                    if (overMinimap) {
                        camera.LookAtTile(dest.TileX, dest.TileY);
                        _followId = null;
                    }
                }

                break;
            case InputAction.Crush:
                if (worldClick && Selected.Count > 0) {
                    IssueOrder(data, snapshot, bus, localPlayer, dest, -1, OrderMode.Crush);
                    BarkSelection(snapshot, MoveBark);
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
                        BarkSelection(snapshot, UnitSelectedBark);
                    }
                }

                break;
            case InputAction.Stop:
                ReleaseFormationSession();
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
                ReleaseFormationSession();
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
                BarkSelection(snapshot, CheerBark);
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
                if (!overHud && !overMinimap) {
                    TacticalMarkRequested?.Invoke(dest, new Point(mouse.X, mouse.Y));
                    _lastAction = dest;
                }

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
            var place = data.Building(PlaceDefId);
            if (sim.CanPlaceBuilding(localPlayer, dest.TileX, dest.TileY, place.WidthTiles, place.HeightTiles, place.RequiresShore)) {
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
            if (!TryIssueEngineerRepair(sim, data, snapshot, bus, localPlayer, dest) ) {
                var b = NearestOwnBuilding(snapshot, dest, localPlayer);
                if (b >= 0) {
                    bus.Submit(new GameCommand { Type = CommandType.Repair, PlayerId = localPlayer, Source = new EntityId(b) });
                }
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

        if (SelectedUnitCount(snapshot) >= FormationLine.MinMembers) {
            _formDrawing = true;
            _formStroke = false;
            _formWorld.Clear();
            _formOrigin = new Point(mouse.X, mouse.Y);
            return;
        }

        _boxStart = new Point(mouse.X, mouse.Y);
        _boxDrag = false;
    }

    private void FinishLeftClick(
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
        int vh,
        Func<int, bool> friendly) {
        if (_formDrawing) {
            if (mouse.LeftButton == ButtonState.Pressed) {
                return;
            }

            SampleForm(camera, mouse, worldVw, vh);
            var stroke = _formStroke;
            var poly = stroke ? LivePoly() : null;
            CancelFormStroke();
            if (poly is { Count: >= 2 }) {
                CommitFormation(data, snapshot, bus, localPlayer, poly);
                return;
            }
        }

        if (_boxStart is not null) {
            if (mouse.LeftButton == ButtonState.Pressed) {
                return;
            }

            var drag = _boxDrag;
            var start = _boxStart.Value;
            _boxStart = null;
            _boxDrag = false;
            if (drag) {
                if (!overHud) {
                    Selected.Clear();
                    CollectBox(data, snapshot, camera, Normalize(start, new Point(mouse.X, mouse.Y)), worldVw, vh, friendly);
                    if (Selected.Count > 0) {
                        BarkSelection(snapshot, UnitSelectedBark);
                    }
                }

                return;
            }
        }

        if (_lmbConsumed) {
            return;
        }

        if (overHud) {
            return;
        }

        if (hoverOwn >= 0) {
            Selected.Clear();
            Selected.Add(hoverOwn);
            BarkSelection(snapshot, UnitSelectedBark);
            return;
        }

        if (TryIssueSuperweapon(data, snapshot, bus, localPlayer, dest)) {
            return;
        }

        if (TryIssueEngineerRepair(sim, data, snapshot, bus, localPlayer, dest)) {
            return;
        }

        if (SelectedHasUnit(snapshot)) {
            var attacked = IssueOrder(data, snapshot, bus, localPlayer, dest, hoverEnemy, OrderMode.Auto);
            if (attacked) {
                BarkSelection(snapshot, AttackBark);
            } else {
                BarkSelection(snapshot, MoveBark);
            }
        }
    }

    private void CollectBox(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        Rectangle rect,
        int worldVw,
        int vh,
        Func<int, bool> friendly) {
        var lod = UnitSpriteSheets.LodDirs(camera.Zoom, snapshot.Units.Count);
        var pad = WorldMetrics.UnitsPerTile * 2;
        var a = camera.ScreenToWorld(rect.Left, rect.Top, worldVw, vh);
        var b = camera.ScreenToWorld(rect.Right, rect.Top, worldVw, vh);
        var c = camera.ScreenToWorld(rect.Left, rect.Bottom, worldVw, vh);
        var d = camera.ScreenToWorld(rect.Right, rect.Bottom, worldVw, vh);
        var minX = Math.Min(Math.Min(a.WorldX, b.WorldX), Math.Min(c.WorldX, d.WorldX)) - pad;
        var maxX = Math.Max(Math.Max(a.WorldX, b.WorldX), Math.Max(c.WorldX, d.WorldX)) + pad;
        var minY = Math.Min(Math.Min(a.WorldY, b.WorldY), Math.Min(c.WorldY, d.WorldY)) - pad;
        var maxY = Math.Max(Math.Max(a.WorldY, b.WorldY), Math.Max(c.WorldY, d.WorldY)) + pad;
        SelectionScan.CollectWorldAabb(snapshot.Units, snapshot.Spatial, minX, minY, maxX, maxY, friendly, _boxHits);
        for (var i = 0; i < _boxHits.Count; i++) {
            var unit = snapshot.Units[_boxHits[i]];
            if (!friendly(unit.PlayerId)) {
                continue;
            }

            if (!WorldSprite.TryUnit(data, _worldSprites, unit, snapshot.Tick, lod, out _, out var source, out var origin, out _)) {
                var p = camera.UnitToView(unit.X, unit.Y, worldVw, vh);
                if (rect.Contains((int)p.X, (int)p.Y)) {
                    Selected.Add(unit.Id.Value);
                }

                continue;
            }

            var view = camera.UnitToView(unit.X, unit.Y, worldVw, vh);
            if (rect.Intersects(SpriteHitCache.DestRect(view, origin, source.Width, source.Height, camera.ViewScale))) {
                Selected.Add(unit.Id.Value);
            }
        }

        foreach (var building in snapshot.Buildings) {
            if (!friendly(building.PlayerId)) {
                continue;
            }

            if (!WorldSprite.TryBuilding(data, _worldSprites, building.DefId, out var tex, out var source, out var origin)) {
                continue;
            }

            var pos = camera.WorldToView(
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH),
                worldVw, vh);
            if (rect.Intersects(SpriteHitCache.DestRect(pos, origin, source.Width, source.Height, camera.ViewScale))) {
                Selected.Add(building.Id.Value);
            }
        }
    }

    private void CollectLasso(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        List<FormationLine.Point> poly,
        Func<int, bool> friendly) {
        _ = data;
        LassoSelect.Bounds(poly, out var minX, out var minY, out var maxX, out var maxY);
        var pad = WorldMetrics.UnitsPerTile;
        SelectionScan.CollectWorldAabb(
            snapshot.Units, snapshot.Spatial, minX - pad, minY - pad, maxX + pad, maxY + pad, friendly, _boxHits);
        for (var i = 0; i < _boxHits.Count; i++) {
            var unit = snapshot.Units[_boxHits[i]];
            if (!friendly(unit.PlayerId)) {
                continue;
            }

            if (LassoSelect.Contains(poly, unit.X, unit.Y)) {
                Selected.Add(unit.Id.Value);
            }
        }

        foreach (var building in snapshot.Buildings) {
            if (!friendly(building.PlayerId)) {
                continue;
            }

            var x = BuildingFootprint.WorldX(building.TileX, building.FootprintW);
            var y = BuildingFootprint.WorldY(building.TileY, building.FootprintH);
            if (LassoSelect.Contains(poly, x, y)) {
                Selected.Add(building.Id.Value);
            }
        }
    }

    private bool SelectedHasUnit(SimSnapshot snapshot) {
        foreach (var unit in snapshot.Units) {
            if (Selected.Contains(unit.Id.Value)) {
                return true;
            }
        }

        return false;
    }

    private void HandleRightClickTap(MouseState mouse, bool overHud) {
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

        if (!down && _rmbWasDown && !_rmbDragged && !overHud) {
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

        BarkSelection(snapshot, UnitSelectedBark);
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

        BarkSelection(snapshot, UnitSelectedBark);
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

        BarkSelection(snapshot, UnitSelectedBark);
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
        BarkSelection(snapshot, UnitSelectedBark);
    }

    private void Scatter(DefinitionRegistry data, SimSnapshot snapshot, CommandBus bus, int localPlayer, FixedVector2 dest) {
        var i = 0;
        foreach (var unit in snapshot.Units) {
            if (!Selected.Contains(unit.Id.Value) || data.Unit(unit.DefId).CanHarvest) {
                continue;
            }

            var offset = FixedVector2.FromTile(dest.TileX + (i % 3) - 1, dest.TileY + (i / 3) - 1);
            bus.Submit(new GameCommand { Type = CommandType.Move, PlayerId = localPlayer, Source = unit.Id, Destination = offset });
            i++;
        }
    }

    private static bool OnScreen(IsometricCamera camera, int x, int y, int vw, int vh) {
        var p = camera.WorldToView(x, y, vw, vh);
        return p.X >= 0 && p.Y >= 0 && p.X <= vw && p.Y <= vh;
    }

    private void PickHovers(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        int mx,
        int my,
        int vw,
        int vh,
        int localPlayer,
        Simulation sim,
        out int hoverEnemy,
        out int hoverOwn,
        out int hoverSelf,
        out int hoverAlly) {
        hoverEnemy = -1;
        hoverOwn = -1;
        hoverSelf = -1;
        hoverAlly = -1;
        var enemyY = float.MinValue;
        var ownY = float.MinValue;
        var selfY = float.MinValue;
        var allyY = float.MinValue;
        var lod = UnitSpriteSheets.LodDirs(camera.Zoom, snapshot.Units.Count);
        foreach (var unit in snapshot.Units) {
            if (!WorldSprite.TryUnit(data, _worldSprites, unit, snapshot.Tick, lod, out var tex, out var source, out var origin, out var flip)) {
                continue;
            }

            var pos = camera.UnitToView(unit.X, unit.Y, vw, vh);
            if (!_spriteHit.Hit(tex, source, pos, origin, camera.ViewScale, mx, my, flip)) {
                continue;
            }

            if (unit.PlayerId == localPlayer) {
                if (pos.Y >= selfY) {
                    selfY = pos.Y;
                    hoverSelf = unit.Id.Value;
                }

                if (pos.Y >= ownY) {
                    ownY = pos.Y;
                    hoverOwn = unit.Id.Value;
                }
            } else if (sim.Allied(localPlayer, unit.PlayerId)) {
                if (pos.Y >= allyY) {
                    allyY = pos.Y;
                    hoverAlly = unit.Id.Value;
                }

                if (pos.Y >= ownY) {
                    ownY = pos.Y;
                    hoverOwn = unit.Id.Value;
                }
            } else if (pos.Y >= enemyY) {
                enemyY = pos.Y;
                hoverEnemy = unit.Id.Value;
            }
        }

        foreach (var building in snapshot.Buildings) {
            if (!WorldSprite.TryBuilding(data, _worldSprites, building.DefId, out var tex, out var source, out var origin)) {
                continue;
            }

            var pos = camera.WorldToView(
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH),
                vw, vh);
            if (!_spriteHit.Hit(tex, source, pos, origin, camera.ViewScale, mx, my)) {
                continue;
            }

            if (building.PlayerId == localPlayer) {
                if (pos.Y >= selfY) {
                    selfY = pos.Y;
                    hoverSelf = building.Id.Value;
                }

                if (pos.Y >= ownY) {
                    ownY = pos.Y;
                    hoverOwn = building.Id.Value;
                }
            } else if (sim.Allied(localPlayer, building.PlayerId)) {
                if (pos.Y >= allyY) {
                    allyY = pos.Y;
                    hoverAlly = building.Id.Value;
                }

                if (pos.Y >= ownY) {
                    ownY = pos.Y;
                    hoverOwn = building.Id.Value;
                }
            } else if (pos.Y >= enemyY) {
                enemyY = pos.Y;
                hoverEnemy = building.Id.Value;
            }
        }

        foreach (var mark in snapshot.Marks) {
            var friendly = mark.PlayerId == localPlayer || sim.Allied(localPlayer, mark.PlayerId);
            if (FogOverlay && !friendly && !snapshot.IsFogVisible(localPlayer, mark.TileX, mark.TileY, snapshot.MapWidth)) {
                continue;
            }

            var wx = WorldCoords.TileCenterFixed(mark.TileX);
            var wy = WorldCoords.TileCenterFixed(mark.TileY);
            var pos = camera.WorldToView(wx, wy, vw, vh);
            var scale = camera.ViewScale;
            var hit = new Rectangle(
                (int)MathF.Round(pos.X - 10 * scale),
                (int)MathF.Round(pos.Y - 36 * scale),
                Math.Max(8, (int)MathF.Round(20 * scale)),
                Math.Max(12, (int)MathF.Round(40 * scale)));
            if (!hit.Contains(mx, my)) {
                continue;
            }

            if (friendly) {
                if (pos.Y >= ownY) {
                    ownY = pos.Y;
                    hoverOwn = mark.Id.Value;
                }

                if (mark.PlayerId == localPlayer && pos.Y >= selfY) {
                    selfY = pos.Y;
                    hoverSelf = mark.Id.Value;
                } else if (mark.PlayerId != localPlayer && pos.Y >= allyY) {
                    allyY = pos.Y;
                    hoverAlly = mark.Id.Value;
                }
            } else if (pos.Y >= enemyY) {
                enemyY = pos.Y;
                hoverEnemy = mark.Id.Value;
            }
        }
    }

    private int PickSprite(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        int mx,
        int my,
        int vw,
        int vh,
        bool own,
        Func<int, bool> friendly) {
        var best = -1;
        var bestY = float.MinValue;
        var lod = UnitSpriteSheets.LodDirs(camera.Zoom, snapshot.Units.Count);
        foreach (var unit in snapshot.Units) {
            if (friendly(unit.PlayerId) != own) {
                continue;
            }

            if (!WorldSprite.TryUnit(data, _worldSprites, unit, snapshot.Tick, lod, out var tex, out var source, out var origin, out var flip)) {
                continue;
            }

            var pos = camera.UnitToView(unit.X, unit.Y, vw, vh);
            if (!_spriteHit.Hit(tex, source, pos, origin, camera.ViewScale, mx, my, flip)) {
                continue;
            }

            if (pos.Y >= bestY) {
                bestY = pos.Y;
                best = unit.Id.Value;
            }
        }

        foreach (var building in snapshot.Buildings) {
            if (friendly(building.PlayerId) != own) {
                continue;
            }

            if (!WorldSprite.TryBuilding(data, _worldSprites, building.DefId, out var tex, out var source, out var origin)) {
                continue;
            }

            var pos = camera.WorldToView(
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH),
                vw, vh);
            if (!_spriteHit.Hit(tex, source, pos, origin, camera.ViewScale, mx, my)) {
                continue;
            }

            if (pos.Y >= bestY) {
                bestY = pos.Y;
                best = building.Id.Value;
            }
        }

        return best;
    }

    private static int NearestOwnBuilding(SimSnapshot snapshot, FixedVector2 dest, int localPlayer) {
        var best = -1;
        var bestD = 6;
        foreach (var b in snapshot.Buildings) {
            if (b.PlayerId != localPlayer) {
                continue;
            }

            var d = BuildingFootprint.Chebyshev(
                dest.TileX, dest.TileY, 1, 1, b.TileX, b.TileY, b.FootprintW, b.FootprintH);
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

            if (WorldCoords.FixedToTile(unit.X) == tx && WorldCoords.FixedToTile(unit.Y) == ty) {
                return unit.Id.Value;
            }
        }

        foreach (var b in snapshot.Buildings) {
            if (friendly(b.PlayerId) != own) {
                continue;
            }

            if (BuildingFootprint.Contains(b.TileX, b.TileY, b.FootprintW, b.FootprintH, tx, ty)) {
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

    private bool IssueOrder(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        int hoverEnemy,
        OrderMode mode) {
        ReleaseFormationSession();
        EntityId enemy = hoverEnemy >= 0 ? new EntityId(hoverEnemy) : EntityId.None;
        var ore = snapshot.Ore.Any(o => o.TileX == dest.TileX && o.TileY == dest.TileY);
        var attacked = false;
        foreach (var id in Selected) {
            var unit = snapshot.Units.FirstOrDefault(u => u.Id.Value == id);
            if (unit.Id.IsNone) {
                continue;
            }

            var def = data.Unit(unit.DefId);
            if (mode == OrderMode.ForceAttack) {
                bus.Submit(new GameCommand {
                    Type = CommandType.ForceAttack,
                    PlayerId = localPlayer,
                    Source = unit.Id,
                    Destination = dest
                });
                attacked = true;
                continue;
            }

            if (mode == OrderMode.AttackMove) {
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

    private bool SelectedSuperweaponReady(DefinitionRegistry data, SimSnapshot snapshot, int localPlayer) {
        foreach (var building in snapshot.Buildings) {
            if (!Selected.Contains(building.Id.Value) || building.PlayerId != localPlayer || building.BuildRemaining > 0 || building.Cooldown > 0) {
                continue;
            }

            if (data.Building(building.DefId).IsSuperweapon) {
                return true;
            }
        }

        return false;
    }

    private bool SelectedEngineer(DefinitionRegistry data, SimSnapshot snapshot) {
        foreach (var unit in snapshot.Units) {
            if (Selected.Contains(unit.Id.Value) && data.Unit(unit.DefId).IsEngineer) {
                return true;
            }
        }

        return false;
    }

    private static bool HoverDamagedBridge(Simulation sim, FixedVector2 dest) {
        var bridge = sim.Bridges.At(dest.TileX, dest.TileY);
        return bridge is not null && bridge.Hp < bridge.MaxHp;
    }

    private bool TryIssueSuperweapon(DefinitionRegistry data, SimSnapshot snapshot, CommandBus bus, int localPlayer, FixedVector2 dest) {
        foreach (var building in snapshot.Buildings) {
            if (!Selected.Contains(building.Id.Value) || building.PlayerId != localPlayer || building.BuildRemaining > 0 || building.Cooldown > 0) {
                continue;
            }

            if (!data.Building(building.DefId).IsSuperweapon) {
                continue;
            }

            bus.Submit(new GameCommand {
                Type = CommandType.FireSuperweapon,
                PlayerId = localPlayer,
                Source = building.Id,
                Destination = dest
            });
            return true;
        }

        return false;
    }

    private bool TryIssueEngineerRepair(
        Simulation sim,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest) {
        var engineerId = -1;
        foreach (var unit in snapshot.Units) {
            if (Selected.Contains(unit.Id.Value) && data.Unit(unit.DefId).IsEngineer) {
                engineerId = unit.Id.Value;
                break;
            }
        }

        if (engineerId < 0) {
            return false;
        }

        var buildingId = NearestOwnBuilding(snapshot, dest, localPlayer);
        if (buildingId >= 0) {
            var building = snapshot.Buildings.First(b => b.Id.Value == buildingId);
            if (building.Hp < building.MaxHp) {
                bus.Submit(new GameCommand {
                    Type = CommandType.Repair,
                    PlayerId = localPlayer,
                    Source = new EntityId(engineerId),
                    Target = new EntityId(buildingId)
                });
                return true;
            }
        }

        var bridge = sim.Bridges.At(dest.TileX, dest.TileY);
        if (bridge is null || bridge.Hp >= bridge.MaxHp) {
            return false;
        }

        bus.Submit(new GameCommand {
            Type = CommandType.Repair,
            PlayerId = localPlayer,
            Source = new EntityId(engineerId),
            Destination = dest
        });
        return true;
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
