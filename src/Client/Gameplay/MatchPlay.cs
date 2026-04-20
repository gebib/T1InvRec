using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Audio;
using T1InvRec.Client.Core;
using T1InvRec.Client.Input;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Render;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.UI.HUD;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.Client.Gameplay;

/// <summary>
///     Playable skirmish slice hooked from the menu Launch path. Temporary mechanics;
///     the HUD and world stay in viewport pixels (not the 1920 plate).
/// </summary>
public sealed class MatchPlay : IDisposable {
    private readonly CommandBus _commands = new();
    private readonly RtsInputController _input = new();
    private readonly WorldRenderer _world = new();
    private readonly AudioManager _audio = new();
    private readonly RtsCursor _cursor = new();
    private readonly HudOverlay _hud = new();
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
    private string? _lastReady;
    private bool _fog;
    private float _speed = 1f;
    private bool _hudWired;

    public bool Running => _loop.Sim is not null;
    public HudOverlay Hud => _hud;

    public void Load(GraphicsDevice device, SpriteBatch batch, Texture2D pixel, SpriteFont font, DataPack pack) {
        _device = device;
        _batch = batch;
        _pixel = pixel;
        _font = font;
        _data = pack.Registry;
        DisposeTextures();
        _textures = LoadTextures(device, pack.ContentRoot, pack.Registry);
        _audio.LoadFrom(pack.ContentRoot);
        WireHud();
    }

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
        var humanIndex = occupied.FindIndex(s => s.Kind == MatchSlotKind.Human);
        _localPlayer = humanIndex < 0 ? 0 : humanIndex;
        _localFaction = occupied[_localPlayer].Faction == FactionId.None ? FactionId.NAAF : occupied[_localPlayer].Faction;
        for (var i = 0; i < occupied.Count; i++) {
            var slot = occupied[i];
            var colorIndex = Math.Clamp(slot.ColorIndex, 0, SlotPalette.Count - 1);
            var (r, g, b) = SlotPalette.Hex[colorIndex];
            _playerColors[i] = new Color(r, g, b);
            players.Add(new SimPlayerSlot {
                PlayerId = i,
                Faction = slot.Faction == FactionId.None ? FactionId.NAAF : slot.Faction,
                IsHuman = slot.Kind == MatchSlotKind.Human,
                SpawnSlot = slot.Position >= 0 ? slot.Position : i
            });
        }

        _fog = setup.FogOfWar;
        _speed = setup.GameSpeed <= 0 ? 1f : setup.GameSpeed;
        _announcedWinner = -1;
        _lastReady = null;
        _input.Selected.Clear();
        _input.PlaceDefId = null;
        _input.RepairMode = false;
        _input.SellMode = false;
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
        _commands.Bind(_loop.Session);
        FocusLocalHq();
        _audio.PlayMusic("skirmish");
        _audio.PlayBark("battle_control_online");
    }

    public void Stop() {
        _loop.Stop();
        _commands.Bind(null);
        _input.Selected.Clear();
        _audio.PlayMusic("menu");
    }

    public void Update(GameTime gameTime, bool playable) {
        if (_loop.Sim is null || _data is null || _device is null) {
            return;
        }

        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        _hud.Layout(vw, vh);
        _hud.Time = (float)gameTime.TotalGameTime.TotalSeconds;
        var worldVw = Math.Max(64, vw - _hud.SidebarWidth);
        _world.DayNight.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

        var mouse = Mouse.GetState();
        if (playable) {
            _loop.Pump(gameTime.ElapsedGameTime.TotalSeconds * _speed, (kind, x, y) => {
                var screen = _camera.WorldToView(x, y, worldVw, vh);
                _audio.PlayWorld(kind, x, y, screen, worldVw, vh, _camera.Zoom);
            });
            _commands.Bind(_loop.Session);
            if (_loop.Snapshot is { } live) {
                _input.Update(_loop.Sim, _data, live, _camera, _commands, _localPlayer, worldVw, vh, _hud.Sidebar.X, gameTime);
                _hud.RepairMode = _input.RepairMode;
                _hud.SellMode = _input.SellMode;
                _cursor.Kind = _input.Cursor;
                _hud.Update(new Point(mouse.X, mouse.Y), mouse.LeftButton == ButtonState.Pressed);
                _hudBridge.ApplyHud(_hud, live, _data, _localPlayer, _localFaction, ref _lastReady, id => _input.BeginPlace(id));
                if (live.WinnerPlayerId >= 0 && _announcedWinner != live.WinnerPlayerId) {
                    _announcedWinner = live.WinnerPlayerId;
                    _audio.PlayBark(live.WinnerPlayerId == _localPlayer ? "you_are_victorious" : "you_have_lost");
                }
            }

            var look = _camera.ScreenToTile(worldVw / 2, vh / 2, worldVw, vh);
            _audio.UpdateListener(look.tileX * 1024, look.tileY * 1024, _camera.Zoom);
        } else {
            _cursor.Kind = RtsCursorKind.Default;
        }
    }

    public void Draw() {
        if (_loop.Sim is null || _loop.Snapshot is null || _data is null || _device is null || _batch is null || _pixel is null || _font is null) {
            return;
        }

        var snapshot = _loop.Snapshot;
        var vw = _device.Viewport.Width;
        var vh = _device.Viewport.Height;
        _hud.Layout(vw, vh);
        var worldVw = Math.Max(64, vw - _hud.SidebarWidth);
        _world.Draw(
            _device, _batch, _loop.Sim.Map, _data, snapshot, _camera,
            _textures, _pixel, _playerColors, _input.Selected, worldVw, vh, _fog, _localPlayer);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        var box = _input.CurrentBox(Mouse.GetState().X, Mouse.GetState().Y);
        if (box is { } r) {
            _batch.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 1), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.X, r.Bottom, r.Width, 1), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.X, r.Y, 1, r.Height), Color.Lime);
            _batch.Draw(_pixel, new Rectangle(r.Right, r.Y, 1, r.Height), Color.Lime);
        }

        _hud.Draw(_batch, _pixel, _font, _textures);
        _world.Minimap.Draw(_batch, _pixel, _loop.Sim.Map, snapshot, _playerColors, _hud.MinimapBounds, _fog, _localPlayer);
        if (ShowCursor) {
            _cursor.Kind = _input.Cursor;
            _cursor.Draw(_batch, _textures);
        }

        _batch.End();
    }

    public bool ShowCursor { get; set; } = true;

    public void Dispose() {
        Stop();
        DisposeTextures();
    }

    private void FocusLocalHq() {
        if (_loop.Sim is null) {
            return;
        }

        var hq = _loop.Sim.Buildings.FindHq(_localPlayer);
        _camera.Zoom = 1f;
        if (hq is not null) {
            _camera.LookAtTile(hq.TileX, hq.TileY);
        } else {
            _camera.FitMap(_loop.Sim.Map.Width, _loop.Sim.Map.Height, 1280, 720);
        }
    }

    private void WireHud() {
        if (_hudWired) {
            return;
        }

        _hudWired = true;
        _hud.ActionPicked += OnHudAction;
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

            _camera.Pan = IsometricCamera.WorldToScreen((int)(u * _loop.Sim.Map.Width * 1024), (int)(v * _loop.Sim.Map.Height * 1024));
        };
        _input.UnitSelectedBark += () => _audio.PlayBark("sir");
        _input.MoveBark += () => _audio.PlayBark("acknowledged");
        _input.AttackBark += () => _audio.PlayBark("yes_sir");
        _hud.ReturnToMenu += () => ReturnedToMenu?.Invoke();
    }

    public event Action? ReturnedToMenu;

    private void OnHudAction(string action) {
        if (_loop.Sim is null || _data is null || !action.StartsWith("produce:", StringComparison.Ordinal)) {
            return;
        }

        var defId = action["produce:".Length..];
        if (_data.HasBuilding(defId) && string.Equals(_loop.Sim.ReadyToPlace[_localPlayer], defId, StringComparison.Ordinal)) {
            _input.BeginPlace(defId);
            return;
        }

        _commands.Submit(new GameCommand {
            Type = CommandType.Produce,
            PlayerId = _localPlayer,
            DefId = defId
        });
    }

    private static Dictionary<string, Texture2D> LoadTextures(GraphicsDevice device, string contentRoot, DefinitionRegistry data) {
        var loaded = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        void Add(string key, string rel) {
            var path = Path.Combine(contentRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path) || loaded.ContainsKey(key)) {
                return;
            }

            using var stream = File.OpenRead(path);
            loaded[key] = Texture2D.FromStream(device, stream);
        }

        void AddPrefer(string key, params string[] rels) {
            foreach (var rel in rels) {
                var path = Path.Combine(contentRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path)) {
                    continue;
                }

                using var stream = File.OpenRead(path);
                loaded[key] = Texture2D.FromStream(device, stream);
                return;
            }
        }

        Add("grass", "Environment/Terrain/grass.png");
        Add("water", "Environment/Terrain/water.png");
        Add("tree", "Environment/Foliage/tree.png");
        Add("ore", "Environment/Props/ore.png");
        AddPrefer("icon_barracks", "UI/HUD/icon_barracks.png");
        AddPrefer("icon_warfactory", "UI/HUD/icon_warfactory_src.png", "UI/HUD/icon_warfactory.png");
        AddPrefer("icon_turret", "UI/HUD/icon_turret_src.png", "UI/HUD/icon_turret.png");
        AddPrefer("icon_infantry", "UI/HUD/icon_infantry.png");
        AddPrefer("icon_tank", "UI/HUD/icon_tank_src.png", "UI/HUD/icon_tank.png");
        AddPrefer("icon_harvester", "UI/HUD/icon_harvester_src.png", "UI/HUD/icon_harvester.png");
        Add("icon_hq", "UI/HUD/icon_hq.png");
        Add("tab_buildings", "UI/HUD/tab_buildings.png");
        Add("tab_defense", "UI/HUD/tab_defense.png");
        Add("tab_infantry", "UI/HUD/tab_infantry.png");
        Add("tab_vehicles", "UI/HUD/tab_vehicles.png");
        Add("btn_repair", "UI/HUD/btn_repair.png");
        Add("btn_sell", "UI/HUD/btn_sell.png");
        foreach (var cursor in new[] { "default", "select", "move", "attack", "harvest", "no", "place", "repair", "sell" }) {
            Add("cursor_" + cursor, $"UI/Cursors/{cursor}.png");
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
        }

        foreach (var building in data.Buildings.Values) {
            Add(building.Sprite, building.Sprite);
        }

        return loaded;
    }

    private void DisposeTextures() {
        foreach (var tex in _textures.Values) {
            tex.Dispose();
        }

        _textures.Clear();
    }
}
