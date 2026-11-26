using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Audio;
using T1InvRec.Client.Core;
using T1InvRec.Client.Debug;
using T1InvRec.Client.Input;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Prefs;
using T1InvRec.Data.World;
using T1InvRec.Render;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Selection;
using T1InvRec.Render.Shaders;
using T1InvRec.Render.Sprites;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;
using T1InvRec.UI.HUD;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Gameplay;

/// <summary>
///     Playable skirmish slice hooked from the menu Launch path. Temporary mechanics;
///     the HUD and world stay in viewport pixels (not the 1920 plate).
/// </summary>
public sealed partial class MatchPlay : IDisposable {
    private readonly CommandBus _commands = new();
    private readonly RtsInputController _input = new();
    private readonly WorldRenderer _world = new();
    private readonly AudioManager _audio = new();
    private readonly RtsCursor _cursor = new();
    private readonly HudOverlay _hud = new();
    private readonly TacticalMarkComposer _marks = new();
    private readonly ClientGameLoop _loop = new();
    private readonly SimSnapshotBridge _hudBridge = new();
    private readonly Dictionary<int, Color> _playerColors = new();
    private GraphicsDevice? _device;
    private SpriteBatch? _batch;
    private Texture2D? _pixel;
    private SpriteFont? _font;
    private DefinitionRegistry? _data;
    private Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
    private IsometricCamera _camera = new();
    private int _localPlayer;
    private FactionId _localFaction = FactionId.NAAF;
    private int _announcedWinner = -1;
    private bool _fog;
    private float _speed = 1f;
    private bool _hudWired;
    private int _debugSimSteps;
    private int _hoverNameId = -1;
    private double _hoverNameSince;
    private double _matchTime;
    private readonly List<(int Id, string Name, Color Color)> _seatInfo = [];

    public bool Running => _loop.Sim is not null;
    public HudOverlay Hud => _hud;
    public TeamColorPass TeamColor => _world.TeamColor;
    public FactionId LocalFaction => _localFaction;

    public void Load(GraphicsDevice device, SpriteBatch batch, Texture2D pixel, SpriteFont font, UiTypeface? typeface, DataPack pack) {
        _device = device;
        _batch = batch;
        _pixel = pixel;
        _font = font;
        _hud.Typeface = typeface;
        _data = pack.Registry;
        DisposeTextures();
        _textures = LoadTextures(device, pack.ContentRoot, pack.Registry);
        _audio.LoadFrom(pack.ContentRoot);
        WireHud();
    }

    public void BindInstancedSprites(Effect? effect) {
        if (_device is not null) {
            _world.BindInstancedSprites(_device, effect);
        }
    }

    public void BindMenuAudio(T1InvRec.UI.Menus.MenuAudioHook hook) {
        hook.PlaySfx = id => _audio.PlayUiSfx(id);
    }

    public void ApplyAudioPrefs(UserPrefs prefs) => _audio.ApplyPrefs(prefs);

    public void PlayMenuMusic() => _audio.PlayMusic("menu");

    public void Start(MatchLaunch launch, int startingCredits) {
        if (_data is null) {
            return;
        }

        var setup = launch.Setup;
        var occupied = MatchSlotRules.OccupiedSlots(setup).Take(8).ToList();
        if (occupied.Count == 0) {
            occupied.Add(new MatchPlayerSlot {
                Kind = MatchSlotKind.Human,
                Faction = FactionId.NAAF,
                Position = 0,
                ColorIndex = SlotPalette.NaafIndex
            });
        }

        var players = new List<SimPlayerSlot>();
        _playerColors.Clear();
        _seatInfo.Clear();
        _world.TeamColor.ClearCameos();
        var humanIndex = occupied.FindIndex(s => s.Kind == MatchSlotKind.Human);
        _localPlayer = humanIndex < 0 ? 0 : humanIndex;
        _localFaction = occupied[_localPlayer].Faction == FactionId.None ? FactionId.NAAF : occupied[_localPlayer].Faction;
        for (var i = 0; i < occupied.Count; i++) {
            var slot = occupied[i];
            var colorIndex = Math.Clamp(slot.ColorIndex, 0, SlotPalette.Count - 1);
            var (r, g, b) = SlotPalette.Hex[colorIndex];
            _playerColors[i] = new Color(r, g, b);
            _seatInfo.Add((i, SlotLabel(slot, i), _playerColors[i]));
            players.Add(new SimPlayerSlot {
                PlayerId = i,
                Faction = slot.Faction == FactionId.None ? FactionId.NAAF : slot.Faction,
                IsHuman = slot.Kind == MatchSlotKind.Human,
                SpawnSlot = slot.Position >= 0 ? slot.Position : i,
                Team = slot.Team,
                Difficulty = slot.Difficulty
            });
        }

        _fog = setup.FogOfWar;
        _speed = Math.Clamp(setup.GameSpeed > 0f ? setup.GameSpeed : 1f, 0.05f, 20f);
        _announcedWinner = -1;
        _input.Selected.Clear();
        _input.PlaceDefId = null;
        _input.RepairMode = false;
        _input.SellMode = false;
        _input.DiplomacyOpen = false;
        _input.Beacons.Clear();
        _marks.Close();
        _hud.RepairMode = false;
        _hud.SellMode = false;
        _hud.Tab = Ra2Tab.Buildings;
        _loop.StartOffline(_data, setup.MapId, seed: 7, new SimulationSettings {
            Seed = 7,
            EnableAi = occupied.Any(s => s.Kind == MatchSlotKind.Ai),
            HumanPlayerCount = occupied.Count(s => s.Kind == MatchSlotKind.Human),
            StartingCredits = startingCredits,
            Players = players
        });
        if (_loop.Sim is { } sim) {
            for (var i = 0; i < occupied.Count; i++) {
                for (var j = i + 1; j < occupied.Count; j++) {
                    if (occupied[i].Team >= 1 && occupied[i].Team == occupied[j].Team) {
                        sim.SetAlly(i, j, true);
                    }
                }
            }
        }
        _commands.Bind(_loop.Session);
        FocusLocalHq(resetZoom: true);
        _audio.PlayMusic("skirmish");
        _audio.PlayBark("battle_control_online");
    }

    public void Stop() {
        _loop.Stop();
        _commands.Bind(null);
        _input.Selected.Clear();
        _audio.PlayMusic("menu");
    }

    public void Update(
        GameTime gameTime,
        bool playable,
        IReadOnlyList<InputEvent>? events = null,
        bool acceptInput = true) {
        if (_loop.Sim is null || _data is null || _device is null) {
            return;
        }

        using var matchScope = RtsProfiler.Scope("Match");

        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        // World sprites stay 1:1. HUD scale is separate and also capped at 1 (no 4K chrome blow-up).
        _camera.ResolutionScale = 1f;
        _hud.Time = (float)gameTime.TotalGameTime.TotalSeconds;
        var worldVw = Math.Max(64, vw);
        _audio.SetWorldView(worldVw, vh, _camera.ViewScale);
        var runSim = playable && !FreezeGame;
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        ApplyClock(elapsed, DayNightCycle.ScaledStep(1f, DayNightSpeed, hold: !runSim));
        _world.Vfx.Tick(elapsed);
        _matchTime = gameTime.TotalGameTime.TotalSeconds;

        var mouse = DeviceInput.Mouse();
        _loop.Sim.DisableCooldowns = DisableCooldowns;
        _loop.Sim.AiCanBookmark = AiCanBookmark;
        _loop.Sim.FogEnforced = _fog;
        var tick0 = _loop.Sim.Tick;
        if (runSim) {
            _loop.Pump(gameTime.ElapsedGameTime.TotalSeconds * _speed, (kind, x, y, playerId) => {
                if (kind.StartsWith("sw_detected_", StringComparison.Ordinal)) {
                    _audio.PlayBark(AudioManager.DetectedClip(kind, _localFaction, id => _audio.Sfx.Contains(id)));
                    return;
                }

                if (AudioManager.IsBaseControl(kind) && !HearEnemyBaseControl && !IsFriendly(playerId)) {
                    return;
                }

                var screen = _camera.WorldToView(x, y, worldVw, vh);
                _audio.PlayWorld(kind, x, y, screen, worldVw, vh, _camera.ViewScale);
                if (kind is "explode" or "burn"
                    || (kind.StartsWith("sw_", StringComparison.Ordinal)
                        && kind != "sw_tempest_alarm"
                        && kind != "sw_tempest_quake"
                        && !kind.StartsWith("sw_detected_", StringComparison.Ordinal))) {
                    _world.Vfx.Push(kind.StartsWith("sw_hit", StringComparison.Ordinal) || kind.StartsWith("sw_fire", StringComparison.Ordinal) ? "sw_fire" : kind, x, y);
                }

                if (kind.StartsWith("shot", StringComparison.Ordinal) || kind is "explode" or "place" || kind.StartsWith("sw_", StringComparison.Ordinal)) {
                    _input.NoteAction(FixedVector2.FromTile(WorldCoords.FixedToTile(x), WorldCoords.FixedToTile(y)));
                }
            });
            _commands.Bind(_loop.Session);
            if (_loop.Snapshot is { } hudSnap) {
                using (RtsProfiler.Scope("Hud")) {
                    _hudBridge.ApplyHud(_hud, hudSnap, _data, _localPlayer, _localFaction);
                }

                FillSuperweaponClocks(hudSnap);
            }
        }

        _debugSimSteps = runSim ? _loop.Sim.Tick - tick0 : 0;

        _hud.Layout(vw, vh, UiScale);

        if (_loop.View is { } ghosts) {
            _input.AgeFormationGhosts(ghosts);
        }

        if (runSim) {
            if (_loop.View is { } live) {
                if (!acceptInput) {
                    _cursor.Kind = RtsCursorKind.Default;
                } else if (!InputListen.WindowActive) {
                    _input.ResetPointer();
                    _hud.ResetPointer();
                } else {
                    _input.FogOverlay = _fog;
                    if (_marks.Open) {
                        _input.ResetPointer();
                        _cursor.Kind = RtsCursorKind.Default;
                    } else {
                        _input.PointerOverBuildGrid = _hud.WantsWheel(new Point(mouse.X, mouse.Y));
                        using (RtsProfiler.Scope("Input")) {
                            _input.Update(
                                _loop.Sim, _data, live, _camera, _commands, _localPlayer, worldVw, vw, vh,
                                _hud.Sidebar, RadarMinimapBounds(), _loop.Sim.Map.Width, _loop.Sim.Map.Height, events ?? [],
                                (float)gameTime.ElapsedGameTime.TotalSeconds, PanUnbound, _textures, ChatBlock);
                        }

                        _hud.RepairMode = _input.RepairMode;
                        _hud.SellMode = _input.SellMode;
                        _hud.DiplomacyOpen = _input.DiplomacyOpen;
                        _hud.DiplomacyRows = _seatInfo
                            .Where(s => s.Id != _localPlayer)
                            .Select(s => new HudOverlay.DiplomacyRow(s.Id, s.Name, _loop.Sim.Allied(_localPlayer, s.Id), s.Color))
                            .ToList();
                        _cursor.Kind = _input.Cursor;
                        _cursor.PlaceSpriteKey = PlaceSpriteKey;
                        _hud.Update(new Point(mouse.X, mouse.Y), mouse.LeftButton == ButtonState.Pressed, mouse.RightButton == ButtonState.Pressed);
                    }
                }

                if (_loop.Sim is null) {
                    RtsProfiler.NoteMeta(_input.Selected.Count, live.Units.Count, _debugSimSteps);
                    return;
                }

                if (_input.HoveredId != _hoverNameId) {
                    _hoverNameId = _input.HoveredId;
                    _hoverNameSince = _matchTime;
                }

                _camera.ClampToMap(_loop.Sim.Map, worldVw, vh, PanUnbound);
                if (live.WinnerPlayerId >= 0 && _announcedWinner != live.WinnerPlayerId) {
                    _announcedWinner = live.WinnerPlayerId;
                    _audio.PlayBark(live.WinnerPlayerId == _localPlayer ? "you_are_victorious" : "you_have_lost");
                }
            }

            var look = _camera.ScreenToTile(worldVw / 2, vh / 2, worldVw, vh);
            _audio.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            _audio.UpdateListener(WorldCoords.TileToFixed(look.tileX), WorldCoords.TileToFixed(look.tileY), _camera.ViewScale);
        } else {
            _cursor.Kind = RtsCursorKind.Default;
        }

        var units = (_loop.View ?? _loop.Snapshot)?.Units.Count ?? 0;
        RtsProfiler.NoteMeta(_input.Selected.Count, units, _debugSimSteps);
    }

    public void Draw() {
        if (_loop.Sim is null || _loop.Snapshot is null || _data is null || _device is null || _batch is null || _pixel is null || _font is null) {
            return;
        }

        var snapshot = _loop.View ?? _loop.Snapshot;
        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        _hud.Layout(vw, vh, UiScale);
        var worldVw = Math.Max(64, vw);
        _world.Draw(
            _device, _batch, _loop.Sim.Map, _data, snapshot, _camera,
            _textures, _pixel, _playerColors, _input.Selected, FriendlyPlayers(), worldVw, vh, _fog, _localPlayer, ShowTileGrid, _input.HoveredId, PanUnbound, ShowCollisionBox,
            afterGround: batch => {
                DrawFormationLine(batch, worldVw, vh);
            });
        DrawBatch.Begin(_batch);
        DrawTacticalMarks(snapshot, worldVw, vh);
        var box = _input.CurrentBox(DeviceInput.Mouse().X, DeviceInput.Mouse().Y);
        if (box is { } r) {
            _batch.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 1), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.X, r.Bottom, r.Width, 1), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.X, r.Y, 1, r.Height), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.Right, r.Y, 1, r.Height), Color.Lime);
        }

        DrawLassoLine(worldVw, vh);

        var placeOk = DrawPlacementTiles(worldVw, vh);
        _batch.End();
        DrawPlacementGhost(worldVw, vh, placeOk);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UiBatch.Sampler);
        DrawHoverNames(snapshot, worldVw, vh);
        _hud.ClockText = _world.DayNight.ClockText;
        _hud.CameoTeam = _playerColors.GetValueOrDefault(_localPlayer, Color.White);
        _hud.RecolorCameo = _device is { } device
            ? (tex, team) => _world.TeamColor.Recolor(device, tex, team)
            : null;
        var emblemKey = CampaignLocks.EmblemAssetStem(_localFaction);
        if (_textures.TryGetValue(emblemKey, out var emblem)) {
            _textures["faction_emblem"] = emblem;
        }

        _hud.Draw(_batch, _pixel, _font, _textures);
        _batch.End();
        DrawBatch.Begin(_batch);
        var worldView = new Rectangle(0, 0, worldVw, vh);
        if (_hud.HasRadar && !_hud.LowPower) {
            _world.Minimap.Draw(
                _batch, _pixel, _loop.Sim.Map, snapshot, _playerColors, _hud.MinimapBounds, _fog, _localPlayer,
                _camera, worldVw, vh, worldView, PanUnbound);
            DrawBeacons(_loop.Sim.Map, _hud.MinimapBounds);
            DrawMarkMinimap(_loop.Sim.Map, snapshot, _hud.MinimapBounds);
        }
        if (ShowCursor) {
            DrawCursor(_batch);
        }

        _batch.End();
    }

    public bool ShowTileGrid { get; set; }
    public bool ShowCollisionBox { get; set; }
    public bool ShowDebugInfo { get; set; }
    /// <summary>When true, pan is limited by the outer red map edge instead of the blue playable rect.</summary>
    public bool PanUnbound { get; set; }
    public bool HearEnemyBaseControl { get; set; }
    public bool AutoSkirmish { get; set; }
    public int AutoSkirmishDifficulty { get; set; } = 2;
    public string AutoSkirmishMapLabel { get; set; } = "";
    public float UiScale { get; set; } = 1f;
    /// <summary>Keyboard / edge pan multiplier (1–10). Does not affect mouse-wheel zoom.</summary>
    public int ScrollSpeed {
        get => _input.PanSpeed;
        set => _input.PanSpeed = GameplayOptions.ClampScrollSpeed(value);
    }
    public Rectangle ChatBlock { get; set; }
    public TacticalMarkComposer MarkComposer => _marks;
    public bool MarkComposerOpen => _marks.Open;

    /// <summary>
    ///     World pane clipped to the on-screen blue scroll limit. Chat sits in this rect
    ///     so it never draws in the letterbox outside the map.
    /// </summary>
    public Rectangle ChatSafeArea() {
        var vw = _device?.Viewport.Width ?? 1920;
        var vh = _device?.Viewport.Height ?? 1080;
        var sidebar = Hud.SidebarWidth > 0
            ? Hud.SidebarWidth
            : Math.Max(1, (int)MathF.Round(336 * Math.Max(0.5f, UiScale)));
        if (_loop.Sim is null) {
            return ChatHudPlace.WorldPane(vw, vh, sidebar);
        }

        var worldVw = Math.Max(64, vw);
        var corners = _camera.MapScrollLimitView(_loop.Sim.Map.Width, _loop.Sim.Map.Height, worldVw, vh);
        return ChatHudPlace.SafePane(vw, vh, sidebar, ChatHudPlace.ViewAabb(corners));
    }
    public bool FogOfWar {
        get => _fog;
        set => _fog = value;
    }
    public bool AiCanBookmark { get; set; }
    public bool ShowCursor { get; set; } = true;
    public RtsCursorKind CursorKind => _input.Cursor;
    public string? PlaceSpriteKey {
        get {
            if (_input.PlaceDefId is null || _data is null || !_data.HasBuilding(_input.PlaceDefId)) {
                return null;
            }

            return _data.Building(_input.PlaceDefId).Sprite;
        }
    }

    public void DrawCursor(SpriteBatch batch) {
        _cursor.Kind = _input.Cursor;
        _cursor.PlaceSpriteKey = PlaceSpriteKey;
        _cursor.Scale = UiScale;
        _cursor.Draw(batch, _textures);
    }

    public bool FreezeGame { get; set; }
    public bool DisableCooldowns { get; set; }
    public float TimeOfDay => _world.DayNight.TimeOfDay;
    public bool ClockFrozen => _world.DayNight.Frozen;
    public void SetTimeOfDay(float timeOfDay) => _world.DayNight.SetTime(timeOfDay);

    /// <summary>
    ///     Debug clock: a jump plus freeze holds time and lighting there; freeze alone
    ///     holds the current moment; no freeze lets the day/night cycle run again.
    /// </summary>
    public void SyncDayClock(bool freeze, float? jump = null) {
        if (jump is { } time) {
            if (freeze) {
                _world.DayNight.FreezeAt(time);
            } else {
                _world.DayNight.SetTime(time);
            }

            return;
        }

        if (freeze) {
            if (!_world.DayNight.Frozen) {
                _world.DayNight.FreezeAt(_world.DayNight.TimeOfDay);
            }

            return;
        }

        _world.DayNight.Unfreeze();
    }

    public float GameSpeed {
        get => _speed;
        set => _speed = Math.Clamp(value, 0f, 20f);
    }
    public float DayNightSpeed { get; set; } = 1f;

    public MatchDebugInfo CaptureDebug() {
        if (_loop.Sim is null || _device is null) {
            return new MatchDebugInfo();
        }

        var snap = _loop.Snapshot;
        var p = _localPlayer;
        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        var worldVw = Math.Max(64, vw);
        var look = _camera.ScreenToTile(worldVw / 2, vh / 2, worldVw, vh);
        var unitsMine = 0;
        var infantryAll = 0;
        var vehiclesAll = 0;
        var bldMine = 0;
        var credits = 0;
        var ore = 0;
        var powerIn = 0;
        var powerOut = 0;
        var queueCount = 0;
        string? frontJob = null;
        var frontReady = false;
        var frontStandby = false;
        var winner = -1;
        var mapId = _loop.Sim.Map.Id;
        if (snap is not null) {
            winner = snap.WinnerPlayerId;
            mapId = snap.MapId;
            if ((uint)p < (uint)snap.Credits.Count) {
                credits = snap.Credits[p];
            }

            if ((uint)p < (uint)snap.OreStock.Count) {
                ore = snap.OreStock[p];
            }

            if ((uint)p < (uint)snap.PowerProvided.Count) {
                powerIn = snap.PowerProvided[p];
            }

            if ((uint)p < (uint)snap.PowerRequired.Count) {
                powerOut = snap.PowerRequired[p];
            }

            foreach (var unit in snap.Units) {
                if (unit.PlayerId == p) {
                    unitsMine++;
                }

                if (_data is not null && _data.TryGetUnit(unit.DefId, out var def) && def.SidebarTab == "infantry") {
                    infantryAll++;
                } else {
                    vehiclesAll++;
                }
            }

            foreach (var building in snap.Buildings) {
                if (building.PlayerId == p) {
                    bldMine++;
                }
            }

            foreach (var job in snap.Production) {
                if (job.PlayerId != p) {
                    continue;
                }

                if (queueCount == 0) {
                    frontJob = job.DefId;
                    frontReady = job.Ready;
                    frontStandby = job.Standby;
                }

                queueCount++;
            }
        }

        var aiSlot = _loop.Sim.Players.FirstOrDefault(slot => !slot.IsHuman);
        var matchAi = aiSlot is null ? -1 : (int)aiSlot.Difficulty;

        var team1 = 0;
        var team2 = 0;
        foreach (var slot in _loop.Sim.Players) {
            if (slot.Team == 2) {
                team2++;
            } else if (slot.Team == 1) {
                team1++;
            }
        }

        return new MatchDebugInfo {
            Tick = _loop.Sim.Tick,
            SimSteps = _debugSimSteps,
            TickRateHz = _data?.Balance.TicksPerSecond ?? 10,
            GameSpeed = _speed,
            Zoom = _camera.Zoom,
            UiScale = UiScale,
            LookX = look.tileX,
            LookY = look.tileY,
            HoverX = _input.HoverTile.X,
            HoverY = _input.HoverTile.Y,
            ViewportW = vw,
            ViewportH = vh,
            WorldViewW = Math.Max(1, vw - _hud.SidebarWidth),
            LocalPlayer = p,
            Faction = _localFaction.ToString(),
            Credits = credits,
            Ore = ore,
            PowerIn = powerIn,
            PowerOut = powerOut,
            LowPower = powerIn < powerOut,
            UnitsMine = unitsMine,
            UnitsAll = snap?.Units.Count ?? 0,
            InfantryAll = infantryAll,
            VehiclesAll = vehiclesAll,
            BuildingsMine = bldMine,
            BuildingsAll = snap?.Buildings.Count ?? 0,
            Selection = _input.Selected.Count,
            HoveredId = _input.HoveredId,
            QueueCount = queueCount,
            FrontJob = frontJob,
            FrontReady = frontReady,
            FrontStandby = frontStandby,
            MapId = mapId,
            MapW = _loop.Sim.Map.Width,
            MapH = _loop.Sim.Map.Height,
            Fog = _fog,
            Clock = _world.DayNight.ClockText,
            DayNightSpeed = DayNightSpeed,
            GameFrozen = FreezeGame,
            ClockFrozen = _world.DayNight.Frozen,
            Winner = winner,
            LocalWon = winner == p,
            PlaceMode = _input.PlaceDefId,
            Repair = _input.RepairMode,
            Sell = _input.SellMode,
            MatchAiDifficulty = matchAi,
            AutoSkirmish = AutoSkirmish,
            AutoSkirmishDifficulty = AutoSkirmishDifficulty,
            AutoSkirmishMapLabel = AutoSkirmishMapLabel,
            Team1Count = team1,
            Team2Count = team2
        };
    }

    /// <summary>
    ///     Advances the in-game clock and lighting together. Pass 0 speed to hold
    ///     (<c>freeze_the_game</c>). Skips while <see cref="DayNightCycle.Frozen"/>
    ///     so <c>time_of_day</c> can pin the hour without pausing the match.
    /// </summary>
    public void ApplyClock(float dt = 0f, float dayNightSpeed = 1f) {
        if (_world.DayNight.Frozen) {
            return;
        }

        if (dt > 0f) {
            _world.DayNight.Update(dt, dayNightSpeed);
        }
    }

    public void Dispose() {
        Stop();
        DisposeTextures();
        _world.Dispose();
    }

    private void FocusLocalHq() => FocusLocalHq(resetZoom: false);

    private void FocusLocalHq(bool resetZoom) {
        if (_loop.Sim is null) {
            return;
        }

        if (resetZoom) {
            _camera.Zoom = 1f;
        }

        var hq = _loop.Sim.Buildings.FindHq(_localPlayer);
        if (hq is not null) {
            _camera.LookAtTile(hq.TileX, hq.TileY);
        } else if (resetZoom) {
            _camera.FitMap(_loop.Sim.Map.Width, _loop.Sim.Map.Height, 1280, 720);
        }

        _camera.ClampToMap(_loop.Sim.Map, 1280, 720, PanUnbound);
    }

    private void WireHud() {
        if (_hudWired) {
            return;
        }

        _hudWired = true;
        _hud.ActionPicked += OnHudAction;
        _hud.HoldCancelPicked += OnHudHoldCancel;
        _hud.TabPicked += tab => _hud.Tab = tab;
        _hud.RepairToggled += () => {
            _hud.RepairMode = !_hud.RepairMode;
            _hud.SellMode = false;
            _input.RepairMode = _hud.RepairMode;
            _input.SellMode = false;
        };
        _hud.SellToggled += () => {
            _hud.SellMode = !_hud.SellMode;
            _hud.RepairMode = false;
            _input.SellMode = _hud.SellMode;
            _input.RepairMode = false;
        };
        _hud.MinimapClicked += (u, v) => {
            if (_loop.Sim is null) {
                return;
            }

            var (tx, ty) = MinimapSpace.From(_hud.MinimapBounds, _loop.Sim.Map.Width, _loop.Sim.Map.Height, PanUnbound).TileAt(u, v);
            _camera.LookAtTile(
                Math.Clamp(tx, 0, Math.Max(0, _loop.Sim.Map.Width - 1)),
                Math.Clamp(ty, 0, Math.Max(0, _loop.Sim.Map.Height - 1)));
            if (_device is not null) {
                var vw = Math.Max(64, _device.Viewport.Width);
                var vh = _device.Viewport.Height;
                _hud.Layout(vw, vh, UiScale);
                _camera.ClampToMap(_loop.Sim.Map, vw, vh, PanUnbound);
            }
        };
        _hud.DiplomacyAllyToggled += id => _loop.Sim?.ToggleAlly(_localPlayer, id);
        _input.UnitSelectedBark += defs => PlaySelectionBarks(defs, "select");
        _input.MoveBark += defs => PlaySelectionBarks(defs, "move");
        _input.AttackBark += defs => PlaySelectionBarks(defs, "attack");
        _input.CheerBark += defs => PlaySelectionBarks(defs, "cheer");
        _input.TabRequested += tab => {
            if (tab == Ra2Tab.Buildings && _hud.BuildingsUnlocked
                || tab == Ra2Tab.Defense && _hud.DefenseUnlocked
                || tab == Ra2Tab.Infantry && _hud.InfantryUnlocked
                || tab == Ra2Tab.Vehicles && _hud.VehiclesUnlocked
                || tab == Ra2Tab.Superweapons && _hud.SuperweaponsUnlocked) {
                _hud.Tab = tab;
            }
        };
        _input.HomeCamera += FocusLocalHq;
        _input.HudWheel += delta => _hud.ScrollBy(delta);
        _input.TacticalMarkRequested += OnTacticalMarkRequested;
        _marks.Placed += OnMarkPlaced;
        _hud.ReturnToMenu += () => ReturnedToMenu?.Invoke();
    }

    public event Action? ReturnedToMenu;

    private void PlaySelectionBarks(IReadOnlyList<string> defs, string action) {
        if (_data is null || defs.Count == 0 || _device is null || _loop.Snapshot is not { } snap) {
            return;
        }

        var vw = Math.Max(64, _device.Viewport.Width);
        var vh = _device.Viewport.Height;
        var infantry = new List<WorldSoundSpot>(8);
        var all = new List<WorldSoundSpot>(8);
        var n = 0;
        foreach (var unit in snap.Units) {
            if (!_input.Selected.Contains(unit.Id.Value)) {
                continue;
            }

            var screen = _camera.UnitToView(unit.X, unit.Y, vw, vh);
            var spot = new WorldSoundSpot(unit.DefId, unit.X, unit.Y, screen);
            if (all.Count < 8) {
                all.Add(spot);
            }

            if (_data.TryGetUnit(unit.DefId, out var def) && def.SidebarTab == "infantry" && infantry.Count < 8) {
                infantry.Add(spot);
            }

            n++;
            if (n >= 8 && infantry.Count >= 2) {
                break;
            }
        }

        var spots = infantry.Count >= 2 ? infantry : all;
        if (spots.Count == 0) {
            return;
        }

        _audio.PlayUnitBarks(spots, action, infantry.Count);
    }

    private void OnHudAction(string action) {
        if (_loop.Sim is null || _data is null) {
            return;
        }

        if (action.StartsWith("sw:", StringComparison.Ordinal) && int.TryParse(action.AsSpan(3), out var swId)) {
            _input.Selected.Clear();
            _input.Selected.Add(swId);
            _audio.PlayUiSfx("click");
            return;
        }

        if (!action.StartsWith("produce:", StringComparison.Ordinal)) {
            return;
        }

        var defId = action["produce:".Length..];
        if (_data.HasBuilding(defId) && string.Equals(_loop.Sim.ReadyToPlace[_localPlayer], defId, StringComparison.Ordinal)) {
            _input.BeginPlace(defId);
            _audio.PlayUiSfx("pickup");
            return;
        }

        _commands.Submit(new GameCommand {
            Type = CommandType.Produce,
            PlayerId = _localPlayer,
            DefId = defId
        });
    }

    private void OnHudHoldCancel(string action) {
        if (_loop.Sim is null || _data is null) {
            return;
        }

        if (action.StartsWith("sw:", StringComparison.Ordinal) && int.TryParse(action.AsSpan(3), out var swId)) {
            _input.Selected.Remove(swId);
            _audio.PlayUiSfx("click");
            return;
        }

        if (!action.StartsWith("produce:", StringComparison.Ordinal)) {
            return;
        }

        var defId = action["produce:".Length..];
        if (string.Equals(_input.PlaceDefId, defId, StringComparison.Ordinal)) {
            _input.PlaceDefId = null;
        }

        _commands.Submit(new GameCommand {
            Type = CommandType.HoldCancel,
            PlayerId = _localPlayer,
            DefId = defId
        });
    }

    private Rectangle RadarMinimapBounds() {
        return _hud.HasRadar && !_hud.LowPower ? _hud.MinimapBounds : Rectangle.Empty;
    }

    private void FillSuperweaponClocks(Sim.Snapshots.SimSnapshot snapshot) {
        if (_data is null) {
            _hud.SuperweaponClocks = [];
            return;
        }

        var hz = Math.Max(1, _data.Balance.TicksPerSecond);
        var rows = new List<HudOverlay.SwClockRow>();
        foreach (var building in snapshot.Buildings) {
            if (building.BuildRemaining > 0 || !_data.TryGetBuilding(building.DefId, out var def) || !def.IsSuperweapon) {
                continue;
            }

            var ready = building.Cooldown <= 0;
            var sec = building.Cooldown / hz;
            var time = (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
            var name = UiLocalizationBridge.Get(def.DisplayNameKey);
            var color = _playerColors.GetValueOrDefault(building.PlayerId, Color.White);
            rows.Add(new HudOverlay.SwClockRow(name, color, time, ready));
        }

        rows.Sort((a, b) => {
            if (a.Ready != b.Ready) {
                return a.Ready ? -1 : 1;
            }

            return string.CompareOrdinal(a.Time, b.Time);
        });
        if (rows.Count > 8) {
            rows.RemoveRange(8, rows.Count - 8);
        }

        _hud.SuperweaponClocks = rows;
    }

    private static Dictionary<string, Texture2D> LoadTextures(GraphicsDevice device, string contentRoot, DefinitionRegistry data) {
        var loaded = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        Texture2D FromPng(string path, bool mip) {
            using var stream = File.OpenRead(path);
            var raw = Texture2D.FromStream(device, stream);
            if (!mip) {
                return raw;
            }

            var built = UiMippedTexture.Build(device, raw, minSizeForMips: 24);
            if (!ReferenceEquals(built, raw)) {
                raw.Dispose();
            }

            return built;
        }

        void Add(string key, string rel, bool mip = true) {
            var path = Path.Combine(contentRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path) || loaded.ContainsKey(key)) {
                return;
            }

            loaded[key] = FromPng(path, mip);
        }

        void AddPrefer(string key, params string[] rels) {
            AddPreferMip(key, mip: true, rels);
        }

        void AddPreferMip(string key, bool mip, params string[] rels) {
            foreach (var rel in rels) {
                var path = Path.Combine(contentRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path)) {
                    continue;
                }

                loaded[key] = FromPng(path, mip);
                return;
            }
        }

        AddPreferMip("grass", false, "_disposable/terrain/grass_disposable.png");
        AddPreferMip("dirt", false, "_disposable/terrain/dirt_disposable.png");
        AddPreferMip("water", false, "_disposable/terrain/water_disposable.png");
        AddPrefer("tree", "_disposable/terrain/tree_disposable.png");
        for (var i = 1; i < 24; i++) {
            AddPrefer("tree" + i, $"_disposable/terrain/tree{i}_disposable.png");
        }
        AddPrefer("ore", "_disposable/terrain/ore_disposable.png");
        AddPrefer("oil", "_disposable/terrain/oil_disposable.png");
        AddPrefer("waternode", "_disposable/terrain/waternode_disposable.png");
        AddPrefer("geo", "_disposable/terrain/geo_disposable.png");
        foreach (var icon in new[] {
            "hq", "power", "refinery", "barracks", "factory", "radar", "airfield", "naval",
            "tech", "repair", "superweapon", "infantry", "harvester", "tank", "heavytank", "aircraft", "boat"
        }) {
            AddPrefer("icon_" + icon, $"_disposable/hud/icon_{icon}_disposable.png");
        }

        AddPrefer("hud_metal", "_disposable/hud/metal_strip_disposable.png");
        AddPreferMip("tab_buildings", false, "_disposable/hud/icon_hq_disposable.png", "_disposable/hud/tab_buildings_disposable.png", "UI/HUD/tab_buildings.png");
        AddPreferMip("tab_defense", false, "_disposable/hud/icon_radar_disposable.png", "_disposable/hud/tab_defense_disposable.png", "UI/HUD/tab_defense.png");
        AddPreferMip("tab_infantry", false, "_disposable/hud/icon_infantry_disposable.png", "_disposable/hud/tab_infantry_disposable.png", "UI/HUD/tab_infantry.png");
        AddPreferMip("tab_vehicles", false, "_disposable/hud/icon_tank_disposable.png", "_disposable/hud/tab_vehicles_disposable.png", "UI/HUD/tab_vehicles.png");
        AddPreferMip("tab_superweapons", false, "_disposable/hud/icon_superweapon_disposable.png", "UI/HUD/tab_superweapons.png");
        AddPrefer("btn_repair", "UI/HUD/btn_repair.png", "_disposable/hud/btn_repair_disposable.png");
        AddPrefer("btn_sell", "UI/HUD/btn_sell.png", "_disposable/hud/btn_sell_disposable.png");
        foreach (var cursor in RtsCursor.TextureStems) {
            AddPrefer("cursor_" + cursor, $"_disposable/cursors/{cursor}_disposable.png");
        }

        foreach (var unit in data.Units.Values) {
            Add(unit.Sprite, unit.Sprite);
            var stem = unit.Sprite.Replace('\\', '/');
            if (stem.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
                stem = stem[..^4];
            }

            for (var i = 0; i < 4; i++) {
                Add(stem + "_" + i, stem + "_" + i + ".png");
            }

            foreach (var anim in new[] { "idle", "walk", "attack" }) {
                Add(stem + "_" + anim + "_32", stem + "_" + anim + "_32.png");
            }
        }

        foreach (var fx in new[] { "smallarms", "cannon", "beam", "missile" }) {
            AddPrefer("fx_muzzle_" + fx, "_disposable/sprites/fx_muzzle_" + fx + "_disposable.png");
        }

        foreach (var building in data.Buildings.Values) {
            Add(building.Sprite, building.Sprite);
        }

        var swDir = Path.Combine(contentRoot, "UI", "Superweapons");
        if (Directory.Exists(swDir)) {
            foreach (var file in Directory.EnumerateFiles(swDir, "*.png")) {
                loaded[Path.GetFileNameWithoutExtension(file)] = FromPng(file, mip: true);
            }
        }

        var menuDir = Path.Combine(contentRoot, "UI", "Menus");
        AddPrefer("T_Emblem_NAAF", Path.Combine("UI", "Menus", "T_Emblem_NAAF.png"), Path.Combine("UI", "Menus", "NAAFemblem.png"));
        AddPrefer("T_Emblem_ACF", Path.Combine("UI", "Menus", "T_Emblem_ACF.png"), Path.Combine("UI", "Menus", "ACFemblem_gray.png"));
        AddPrefer("T_Emblem_UFO", Path.Combine("UI", "Menus", "T_Emblem_UFO.png"), Path.Combine("UI", "Menus", "KethraneEmblem.png"));
        _ = menuDir;

        return loaded;
    }

    private const double HoverNameDelaySeconds = 1;
    private const int NameTagGap = 4;

    private void DrawHoverNames(Sim.Snapshots.SimSnapshot snapshot, int worldVw, int vh) {
        if (_font is null || _batch is null || _data is null || _pixel is null || _input.HoveredId < 0) {
            return;
        }

        if (_input.HoveredId != _hoverNameId || _matchTime - _hoverNameSince < HoverNameDelaySeconds) {
            return;
        }

        var id = _input.HoveredId;
        var friends = FriendlyPlayers();
        foreach (var building in snapshot.Buildings) {
            if (building.Id.Value != id || building.BuildRemaining > 0 || !_data.TryGetBuilding(building.DefId, out var def)) {
                continue;
            }

            var friendly = friends.Contains(building.PlayerId);
            var visible = !_fog || friendly
                || BuildingFootprint.AnyTile(
                    building.TileX, building.TileY, building.FootprintW, building.FootprintH,
                    (x, y) => snapshot.IsFogVisible(_localPlayer, x, y, snapshot.MapWidth));
            if (!visible) {
                return;
            }

            var pos = _camera.WorldToView(
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH), worldVw, vh);
            var below = pos.Y + NameTagGap;
            if (WorldSprite.TryBuilding(_data, _textures, building.DefId, out _, out var source, out var origin)) {
                below = SpriteHitCache.DestRect(pos, origin, source.Width, source.Height, _camera.ViewScale).Bottom + NameTagGap;
            }

            DrawNameTag(UiLocalizationBridge.Get(def.DisplayNameKey), pos, below, worldVw, vh);
            return;
        }

        foreach (var unit in snapshot.Units) {
            if (unit.Id.Value != id || !_data.TryGetUnit(unit.DefId, out var def)) {
                continue;
            }

            var friendly = friends.Contains(unit.PlayerId);
            var ux = WorldCoords.FixedToTile(unit.X);
            var uy = WorldCoords.FixedToTile(unit.Y);
            var visible = !_fog || friendly || snapshot.IsFogVisible(_localPlayer, ux, uy, snapshot.MapWidth);
            if (!visible) {
                return;
            }

            var pos = _camera.UnitToView(unit.X, unit.Y, worldVw, vh);
            var below = pos.Y + NameTagGap;
            var lod = UnitSpriteSheets.LodDirs(_camera.Zoom, snapshot.Units.Count);
            if (WorldSprite.TryUnit(_data, _textures, unit, snapshot.Tick, lod, out _, out var source, out var origin, out _)) {
                below = SpriteHitCache.DestRect(pos, origin, source.Width, source.Height, _camera.ViewScale).Bottom + NameTagGap;
            }

            DrawNameTag(UiLocalizationBridge.Get(def.DisplayNameKey), pos, below, worldVw, vh);
            return;
        }

        foreach (var mark in snapshot.Marks) {
            if (mark.Id.Value != id) {
                continue;
            }

            var friendly = friends.Contains(mark.PlayerId);
            var visible = !_fog || friendly || snapshot.IsFogVisible(_localPlayer, mark.TileX, mark.TileY, snapshot.MapWidth);
            if (!visible) {
                return;
            }

            var pos = _camera.WorldToView(
                WorldCoords.TileCenterFixed(mark.TileX),
                WorldCoords.TileCenterFixed(mark.TileY), worldVw, vh);
            var below = pos.Y + 8;
            var decoding = !friendly && EngineerDecoding(snapshot, mark.TileX, mark.TileY);
            var cover = UiLocalizationBridge.Get("ui.mark.enemy_cover");
            var line = TacticalMarkRules.HoverLine(friendly, decoding, mark.Kind, mark.Note, mark.Faction, cover);
            DrawNameTag(line, pos, below, worldVw, vh);
            return;
        }
    }

    private bool EngineerDecoding(SimSnapshot snapshot, int tileX, int tileY) {
        if (_data is null) {
            return false;
        }

        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId != _localPlayer || !_data.TryGetUnit(unit.DefId, out var def) || !def.IsEngineer) {
                continue;
            }

            if (TacticalMarkRules.Beside(WorldCoords.FixedToTile(unit.X), WorldCoords.FixedToTile(unit.Y), tileX, tileY)) {
                return true;
            }
        }

        return false;
    }

    private void DrawNameTag(string name, Vector2 pos, float belowY, int viewW, int viewH) {
        if (_font is null || _batch is null || _pixel is null) {
            return;
        }

        var size = _hud.Typeface is not null
            ? _hud.Typeface.Measure(name, UiType.Caption)
            : SpriteFontText.Measure(_font, name, UiType.Caption, UiTypeface.TrackingPixels(UiType.Caption));
        var w = (int)MathF.Round(size.X) + 10;
        var h = (int)MathF.Round(size.Y) + 6;
        var x = (int)MathF.Round(pos.X - w / 2f);
        var y = (int)MathF.Round(belowY);
        x = Math.Clamp(x, 0, Math.Max(0, viewW - w));
        y = Math.Clamp(y, 0, Math.Max(0, viewH - h));
        var box = new Rectangle(x, y, w, h);
        _batch.Draw(_pixel, box, new Color(0, 0, 0, 210));
        if (_hud.Typeface is not null) {
            _hud.Typeface.Draw(_batch, name, new Vector2(box.X + 5, box.Y + 2), Color.White, UiType.Caption);
        } else {
            SpriteFontText.Draw(_batch, _font, name, new Vector2(box.X + 5, box.Y + 2), Color.White, UiType.Caption);
        }
    }

    private bool IsFriendly(int playerId) {
        return FriendlyPlayers().Contains(playerId);
    }

    private HashSet<int> FriendlyPlayers() {
        var set = new HashSet<int> { _localPlayer };
        if (_loop.Sim is null) {
            return set;
        }

        foreach (var seat in _seatInfo) {
            if (seat.Id != _localPlayer && _loop.Sim.Allied(_localPlayer, seat.Id)) {
                set.Add(seat.Id);
            }
        }

        return set;
    }

    private static string SlotLabel(MatchPlayerSlot slot, int index) {
        var name = string.IsNullOrWhiteSpace(slot.Name) ? "P" + (index + 1) : slot.Name;
        var kind = slot.Kind == MatchSlotKind.Ai ? "AI" : "Human";
        return name + " · " + slot.Faction + " · " + kind;
    }

    private void OnTacticalMarkRequested(FixedVector2 dest, Point screen) {
        if (_loop.Sim is null || _device is null) {
            return;
        }

        var tx = dest.TileX;
        var ty = dest.TileY;
        var live = _loop.View ?? _loop.Snapshot;
        if (live is null) {
            return;
        }

        if (_loop.Sim.Marks.CountFor(_localPlayer) >= TacticalMarkRules.MaxPerPlayer) {
            return;
        }

        if (_loop.Sim.Marks.At(tx, ty) is not null) {
            return;
        }

        if (_fog && !live.IsFogVisible(_localPlayer, tx, ty, live.MapWidth)) {
            return;
        }

        foreach (var building in _loop.Sim.Buildings.Alive) {
            if (!building.IsComplete
                || _loop.Sim.Allied(_localPlayer, building.PlayerId)
                || !SkirmishKit.IsHq(building.DefId)) {
                continue;
            }

            if (TacticalMarkRules.InHqKeepout(tx, ty, building.TileX, building.TileY, building.FootprintW, building.FootprintH)) {
                return;
            }
        }

        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        _marks.OpenAt(tx, ty, screen.X, screen.Y, vw, vh);
    }

    private void OnMarkPlaced(int tileX, int tileY, TacticalMarkKind kind, string note) {
        _commands.Submit(new GameCommand {
            Type = CommandType.PlantMark,
            PlayerId = _localPlayer,
            Destination = FixedVector2.FromTile(tileX, tileY),
            DefId = TacticalMarkCodec.Pack(kind, note)
        });
        _input.NoteAction(FixedVector2.FromTile(tileX, tileY));
    }

    private void DrawTacticalMarks(SimSnapshot snapshot, int worldVw, int vh) {
        if (_batch is null || _pixel is null) {
            return;
        }

        var friends = FriendlyPlayers();
        foreach (var mark in snapshot.Marks) {
            var friendly = friends.Contains(mark.PlayerId);
            if (_fog && !friendly && !snapshot.IsFogVisible(_localPlayer, mark.TileX, mark.TileY, snapshot.MapWidth)) {
                continue;
            }

            var pos = _camera.WorldToView(
                WorldCoords.TileCenterFixed(mark.TileX),
                WorldCoords.TileCenterFixed(mark.TileY), worldVw, vh);
            pos = IsometricCamera.SnapSprite(pos);
            var z = _camera.ViewScale;
            var team = _playerColors.GetValueOrDefault(mark.PlayerId, Color.White);
            var type = TacticalMarkRules.TypeRgb(mark.Kind);
            var typeColor = new Color(type.R, type.G, type.B);
            var poleW = Math.Max(2, (int)MathF.Round(3 * z));
            var poleH = Math.Max(16, (int)MathF.Round(36 * z));
            var pole = new Rectangle((int)MathF.Round(pos.X - poleW / 2f), (int)MathF.Round(pos.Y - poleH), poleW, poleH);
            _batch.Draw(_pixel, pole, new Color(48, 48, 52));
            var clothW = Math.Max(10, (int)MathF.Round(18 * z));
            var clothH = Math.Max(7, (int)MathF.Round(12 * z));
            var cloth = new Rectangle(pole.Right, pole.Y + 2, clothW, clothH);
            _batch.Draw(_pixel, cloth, team);
            var icon = new Rectangle(cloth.X + cloth.Width / 2 - 3, cloth.Y + cloth.Height / 2 - 3, 7, 7);
            _batch.Draw(_pixel, icon, typeColor);
            var pct = mark.Hp / (float)Math.Max(1, mark.MaxHp);
            var barW = Math.Max(12, (int)MathF.Round(22 * z));
            var bar = new Rectangle((int)MathF.Round(pos.X - barW / 2f), pole.Y - 6, barW, 3);
            _batch.Draw(_pixel, bar, Color.Black);
            _batch.Draw(_pixel, new Rectangle(bar.X, bar.Y, (int)MathF.Round(barW * Math.Clamp(pct, 0, 1)), 3),
                pct > 0.5f ? Color.LimeGreen : pct > 0.25f ? Color.Gold : Color.OrangeRed);
        }
    }

    private void DrawMarkMinimap(T1InvRec.Data.Definitions.MapDef map, SimSnapshot snapshot, Rectangle minimap) {
        if (_batch is null || _pixel is null || minimap.Width <= 0) {
            return;
        }

        var friends = FriendlyPlayers();
        var space = MinimapSpace.From(minimap, map.Width, map.Height, PanUnbound);
        foreach (var mark in snapshot.Marks) {
            var friendly = friends.Contains(mark.PlayerId);
            if (_fog && !friendly && !snapshot.IsFogVisible(_localPlayer, mark.TileX, mark.TileY, snapshot.MapWidth)) {
                continue;
            }

            var pos = space.ToMinimap(IsometricCamera.TileCenterScreen(mark.TileX, mark.TileY));
            var rgb = TacticalMarkRules.TypeRgb(mark.Kind);
            var x = (int)MathF.Round(pos.X) - 2;
            var y = (int)MathF.Round(pos.Y) - 2;
            _batch.Draw(_pixel, new Rectangle(x, y, 5, 5), new Color(rgb.R, rgb.G, rgb.B));
        }
    }

    private void DrawBeacons(T1InvRec.Data.Definitions.MapDef map, Rectangle minimap) {
        if (_batch is null || _pixel is null || minimap.Width <= 0) {
            return;
        }

        var space = MinimapSpace.From(minimap, map.Width, map.Height, PanUnbound);
        foreach (var beacon in _input.Beacons) {
            var pos = space.ToMinimap(IsometricCamera.TileCenterScreen(beacon.TileX, beacon.TileY));
            var x = (int)MathF.Round(pos.X) - 2;
            var y = (int)MathF.Round(pos.Y) - 2;
            _batch.Draw(_pixel, new Rectangle(x, y, 5, 5), new Color(40, 220, 255));
        }
    }

    private bool DrawPlacementTiles(int worldVw, int vh) {
        if (_batch is null || _pixel is null || _data is null || _loop.Sim is null || _input.PlaceDefId is null) {
            return false;
        }

        if (!_data.TryGetBuilding(_input.PlaceDefId, out var def)) {
            return false;
        }

        var (ox, oy) = _input.HoverTile;
        var tiles = _loop.Sim.QueryPlacement(_localPlayer, ox, oy, def.WidthTiles, def.HeightTiles, def.RequiresShore);
        var allOk = true;
        foreach (var tile in tiles) {
            if (!tile.Ok) {
                allOk = false;
            }

            var color = tile.Ok ? new Color(48, 220, 90, 120) : new Color(230, 36, 36, 150);
            DrawIsoDiamond(tile.TileX, tile.TileY, worldVw, vh, color);
        }

        return allOk;
    }

    private void DrawPlacementGhost(int worldVw, int vh, bool ok) {
        if (_batch is null || _data is null || _input.PlaceDefId is null) {
            return;
        }

        if (!_data.TryGetBuilding(_input.PlaceDefId, out var def)) {
            return;
        }

        if (!_textures.TryGetValue(def.Sprite, out var tex)) {
            return;
        }

        var (ox, oy) = _input.HoverTile;
        var pos = _camera.WorldToView(
            BuildingFootprint.WorldX(ox, def.WidthTiles),
            BuildingFootprint.WorldY(oy, def.HeightTiles),
            worldVw, vh);
        var origin = new Vector2(tex.Width * 0.5f, tex.Height - 8f);
        var team = _playerColors.GetValueOrDefault(_localPlayer, Color.White);
        var lightScale = ok ? new Vector3(0.75f, 1.05f, 0.75f) : new Vector3(1.1f, 0.4f, 0.4f);
        _world.TeamColor.BeginOwned(_batch, _world.DayNight.Ambient, lightScale);
        _batch.Draw(tex, pos, null, _world.TeamColor.Paint(team, ok ? (byte)210 : (byte)190), 0f, origin, _camera.ViewScale, SpriteEffects.None, 0f);
        _batch.End();
    }

    private void DrawIsoDiamond(int tileX, int tileY, int worldVw, int vh, Color color) {
        if (_batch is null || _pixel is null) {
            return;
        }

        var pos = _camera.WorldToView(WorldCoords.TileCenterFixed(tileX), WorldCoords.TileCenterFixed(tileY), worldVw, vh);
        var hw = IsometricCamera.TileWidth * _camera.ViewScale * 0.5f;
        var hh = IsometricCamera.TileHeight * _camera.ViewScale * 0.5f;
        var n = pos + new Vector2(0, -hh);
        var e = pos + new Vector2(hw, 0);
        var s = pos + new Vector2(0, hh);
        var w = pos + new Vector2(-hw, 0);
        FillIsoDiamond(n, e, s, w, color);
        DrawLine(n, e, color);
        DrawLine(e, s, color);
        DrawLine(s, w, color);
        DrawLine(w, n, color);
    }

    private void FillIsoDiamond(Vector2 n, Vector2 e, Vector2 s, Vector2 w, Color color) {
        if (_batch is null || _pixel is null) {
            return;
        }

        var top = (int)MathF.Floor(n.Y);
        var bottom = (int)MathF.Ceiling(s.Y);
        for (var y = top; y <= bottom; y++) {
            var t = (y - n.Y) / Math.Max(1f, s.Y - n.Y);
            Vector2 left;
            Vector2 right;
            if (t < 0.5f) {
                var u = t * 2f;
                left = Vector2.Lerp(n, w, u);
                right = Vector2.Lerp(n, e, u);
            } else {
                var u = (t - 0.5f) * 2f;
                left = Vector2.Lerp(w, s, u);
                right = Vector2.Lerp(e, s, u);
            }

            var x0 = (int)MathF.Floor(Math.Min(left.X, right.X));
            var x1 = (int)MathF.Ceiling(Math.Max(left.X, right.X));
            if (x1 > x0) {
                _batch.Draw(_pixel, new Rectangle(x0, y, x1 - x0, 1), color);
            }
        }
    }

    private void DrawLine(Vector2 a, Vector2 b, Color color) {
        DrawFatLine(a, b, 2f, color);
    }

    private void DrawFormationLine(SpriteBatch batch, int worldVw, int vh) {
        if (_pixel is null) {
            return;
        }

        var tiles = FormationLine.StampRadius * 2f / IsometricCamera.WorldPerTile;
        var size = new Vector2(
            IsometricCamera.TileWidth * tiles,
            IsometricCamera.TileHeight * tiles) * _camera.ViewScale;
        var origin = new Vector2(0.5f, 0.5f);
        foreach (var stroke in _input.FormationGhosts) {
            if (stroke.Dots.Count == 0 || stroke.Alpha <= 0f) {
                continue;
            }

            var team = _playerColors.GetValueOrDefault(_localPlayer, Color.White);
            var ink = (byte)Math.Clamp((int)(255 * stroke.Alpha), 0, 255);
            var fill = new Color(team.R, team.G, team.B, ink);
            foreach (var dot in stroke.Dots) {
                batch.Draw(
                    _pixel,
                    _camera.WorldToView(dot.X, dot.Y, worldVw, vh),
                    null,
                    fill,
                    0f,
                    origin,
                    size,
                    SpriteEffects.None,
                    0f);
            }
        }
    }

    private void DrawLassoLine(int worldVw, int vh) {
        if (_batch is null || _pixel is null) {
            return;
        }

        foreach (var stroke in _input.LassoGhosts) {
            if (stroke.Points.Count < 2 || stroke.Alpha <= 0f) {
                continue;
            }

            var ink = (byte)Math.Clamp((int)(255 * stroke.Alpha), 0, 255);
            var color = new Color((byte)Color.Lime.R, (byte)Color.Lime.G, (byte)Color.Lime.B, ink);
            var phase = 0f;
            for (var i = 1; i < stroke.Points.Count; i++) {
                var a = stroke.Points[i - 1];
                var b = stroke.Points[i];
                phase = DrawDashedSegment(
                    _camera.WorldToView(a.X, a.Y, worldVw, vh),
                    _camera.WorldToView(b.X, b.Y, worldVw, vh),
                    color,
                    phase);
            }
        }
    }

    /// <summary>Tight lime dashes (same 1px stroke as the box). Phase carries across vertices.</summary>
    private float DrawDashedSegment(Vector2 a, Vector2 b, Color color, float phase) {
        const float dash = 5f;
        const float gap = 2f;
        const float period = dash + gap;
        var d = b - a;
        var len = d.Length();
        if (len < 0.5f) {
            return phase;
        }

        var dir = d / len;
        var t = 0f;
        while (t < len) {
            var on = phase < dash;
            var remain = on ? dash - phase : period - phase;
            var step = Math.Min(remain, len - t);
            if (on && step > 0.4f) {
                DrawFatLine(_batch!, a + dir * t, a + dir * (t + step), 1f, color);
            }

            t += step;
            phase += step;
            if (phase >= period) {
                phase -= period;
            }
        }

        return phase;
    }

    private void DrawFatLine(Vector2 a, Vector2 b, float width, Color color) {
        if (_batch is null) {
            return;
        }

        DrawFatLine(_batch, a, b, width, color);
    }

    private void DrawFatLine(SpriteBatch batch, Vector2 a, Vector2 b, float width, Color color) {
        if (_pixel is null) {
            return;
        }

        var d = b - a;
        var len = d.Length();
        if (len < 0.5f) {
            return;
        }

        batch.Draw(
            _pixel,
            a,
            null,
            color,
            MathF.Atan2(d.Y, d.X),
            new Vector2(0f, 0.5f),
            new Vector2(len, width),
            SpriteEffects.None,
            0f);
    }

    private void DisposeTextures() {
        _world.TeamColor.ClearCameos();
        foreach (var tex in _textures.Values) {
            tex.Dispose();
        }

        _textures.Clear();
    }
}
