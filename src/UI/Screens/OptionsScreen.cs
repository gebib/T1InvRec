using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.Data.Prefs;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class OptionsScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiCycleField _display = new();
    private readonly UiButton _game = new();
    private readonly UiButton _general = new();
    private readonly UiButton _controls = new();
    private readonly UiButton _menu = new();
    private readonly MenuHost _host;
    private readonly UiCycleField _resolution = new();
    private readonly UiSlider _master = new();
    private readonly UiSlider _music = new();
    private readonly UiSlider _sfx = new();
    private readonly UiSlider _voice = new();
    private readonly UiCycleField _fog = new();
    private readonly UiCheckbox _invertScrollV = new();
    private readonly UiCheckbox _invertScrollH = new();
    private readonly UiButton _resetAll = new();
    private readonly UiButton _saveBinds = new();
    private readonly UiButton _exportBinds = new();
    private readonly UiButton _loadBinds = new();
    private readonly UiButton _resetBinds = new();
    private readonly UiButton _confirmYes = new();
    private readonly UiButton _confirmNo = new();
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _bindSpots = Enumerable.Range(0, 16).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot _menuListSpot = new();
    public event Action? Closed;
    private int _tab;
    private int _bindScroll;
    private int _captureIndex = -1;
    private bool _confirmReset;
    private bool _wired;
    private KeyboardState _prevKeys;

    public OptionsScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _general.Bounds = new Rectangle(48, 170, 180, 40);
        _game.Bounds = new Rectangle(236, 170, 180, 40);
        _controls.Bounds = new Rectangle(424, 170, 220, 40);
        _menu.Bounds = new Rectangle(652, 170, 220, 40);
        _back.Bounds = MenuLayout.CenterColumn(980);
        _resetAll.Bounds = new Rectangle(80, 860, 360, 44);
        _resolution.Bounds = new Rectangle(80, 280, 720, 40);
        _display.Bounds = new Rectangle(80, 330, 720, 40);
        _fog.Bounds = new Rectangle(80, 380, 720, 40);
        _master.Bounds = new Rectangle(1000, 280, 700, 50);
        _music.Bounds = new Rectangle(1000, 350, 700, 50);
        _sfx.Bounds = new Rectangle(1000, 420, 700, 50);
        _voice.Bounds = new Rectangle(1000, 490, 700, 50);
        _invertScrollV.Bounds = new Rectangle(80, 300, 800, 40);
        _invertScrollH.Bounds = new Rectangle(80, 350, 800, 40);
        _saveBinds.Bounds = new Rectangle(80, 900, 200, 40);
        _exportBinds.Bounds = new Rectangle(300, 900, 200, 40);
        _loadBinds.Bounds = new Rectangle(520, 900, 200, 40);
        _resetBinds.Bounds = new Rectangle(740, 900, 200, 40);
        _confirmYes.Bounds = new Rectangle(700, 520, 220, 48);
        _confirmNo.Bounds = new Rectangle(960, 520, 220, 48);
        _resolution.Options = ["1920x1080", "2560x1440", "3840x2160"];
        _display.Options = ["Windowed", "Fullscreen"];
        _fog.Options = [_host.T("ui.common.on"), _host.T("ui.common.off")];
        _resolution.Index = Math.Max(0, _resolution.Options.ToList().IndexOf(_host.Prefs.Resolution));
        _display.Index = _host.Prefs.IsFullscreen ? 1 : 0;
        _fog.Index = _host.Prefs.FogOfWar ? 0 : 1;
        _master.Value = _host.Prefs.MasterVolume;
        _music.Value = _host.Prefs.MusicVolume;
        _sfx.Value = _host.Prefs.SfxVolume;
        _voice.Value = _host.Prefs.VoiceVolume;
        _invertScrollV.Checked = _host.Prefs.InvertScrollVertical;
        _invertScrollH.Checked = _host.Prefs.InvertScrollHorizontal;
        if (!_wired) {
            _back.Clicked += Close;
            _general.Clicked += () => { _tab = 0; _bindScroll = 0; _captureIndex = -1; };
            _game.Clicked += () => { _tab = 1; _bindScroll = 0; _captureIndex = -1; };
            _controls.Clicked += () => { _tab = 2; _bindScroll = 0; _captureIndex = -1; };
            _menu.Clicked += () => { _tab = 3; _bindScroll = 0; _captureIndex = -1; };
            _resetAll.Clicked += () => _confirmReset = true;
            _confirmYes.Clicked += ResetAll;
            _confirmNo.Clicked += () => _confirmReset = false;
            _saveBinds.Clicked += SaveCurrentBinds;
            _exportBinds.Clicked += ExportBinds;
            _loadBinds.Clicked += LoadBinds;
            _resetBinds.Clicked += ResetCurrentBinds;
            for (var i = 0; i < _bindSpots.Length; i++) {
                var row = i;
                _bindSpots[i].Clicked += () => _captureIndex = row + _bindScroll;
            }

            _master.Changed += v => _host.Prefs.MasterVolume = v;
            _music.Changed += v => _host.Prefs.MusicVolume = v;
            _sfx.Changed += v => _host.Prefs.SfxVolume = v;
            _voice.Changed += v => _host.Prefs.VoiceVolume = v;
            _invertScrollV.Changed += v => _host.Prefs.InvertScrollVertical = v;
            _invertScrollH.Changed += v => _host.Prefs.InvertScrollHorizontal = v;
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _general.Text = _host.T("ui.options.tab.general");
        _game.Text = _host.T("ui.options.tab.game");
        _controls.Text = _host.T("ui.options.tab.controls");
        _menu.Text = _host.T("ui.options.tab.menu");
        _resetAll.Text = _host.T("ui.options.reset_all");
        _saveBinds.Text = _host.T("ui.common.save");
        _exportBinds.Text = _host.T("ui.options.export");
        _loadBinds.Text = _host.T("ui.common.load");
        _resetBinds.Text = _host.T("ui.options.reset_binds");
        _confirmYes.Text = _host.T("ui.common.confirm");
        _confirmNo.Text = _host.T("ui.common.cancel");
        _general.Selected = _tab == 0;
        _game.Selected = _tab == 1;
        _controls.Selected = _tab == 2;
        _menu.Selected = _tab == 3;
        _resolution.Label = _host.T("ui.options.resolution");
        _display.Label = _host.T("ui.options.display_mode");
        _fog.Label = _host.T("ui.options.fog");
        _master.Label = _host.T("ui.options.volume_master");
        _music.Label = _host.T("ui.options.volume_music");
        _sfx.Label = _host.T("ui.options.volume_sfx");
        _voice.Label = _host.T("ui.options.volume_voice");
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);

        if (_confirmReset) {
            _focus.Set(_confirmYes, _confirmNo);
            _focus.Update(input, previousInput);
            _confirmYes.Update(context, input, previousInput);
            _confirmNo.Update(context, input, previousInput);
            return;
        }

        if (_captureIndex >= 0) {
            if (_tab == 2) {
                CaptureGameKey(UniqueActions());
            }

            return;
        }

        var targets = new List<IUiFocusTarget> { _general, _game, _controls, _menu, _back };
        _menuListSpot.Visible = false;
        if (_tab == 0) {
            targets.AddRange([_resolution, _display, _fog, _master, _music, _sfx, _voice, _resetAll]);
        } else if (_tab == 1) {
            targets.AddRange([_invertScrollV, _invertScrollH]);
        } else if (_tab == 2) {
            targets.AddRange([_saveBinds, _exportBinds, _loadBinds, _resetBinds]);
            var count = UniqueActions().Count;
            var focusedVisible = -1;
            for (var i = 0; i < _bindSpots.Length; i++) {
                if (_bindSpots[i].Focused) {
                    focusedVisible = i;
                }
            }

            var keySteps = UiNav.ArrowVerticalSteps(input, previousInput);
            var wheelSteps = -UiNav.Notches(input.WheelDelta);
            if (wheelSteps == 0) {
                wheelSteps = UiNav.Notches(input.HorizontalWheelDelta);
            }

            var stayInList = false;
            var nextIndex = 0;
            var nextScroll = _bindScroll;
            if (focusedVisible >= 0 && keySteps != 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _bindScroll,
                    _bindSpots.Length,
                    count,
                    keySteps,
                    out nextIndex,
                    out nextScroll,
                    wrap: false);
            } else if (focusedVisible >= 0 && wheelSteps != 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _bindScroll,
                    _bindSpots.Length,
                    count,
                    wheelSteps,
                    out nextIndex,
                    out nextScroll);
            }

            if (stayInList) {
                _bindScroll = nextScroll;
            }

            for (var i = 0; i < _bindSpots.Length; i++) {
                var index = i + _bindScroll;
                _bindSpots[i].Bounds = BindRow(i);
                _bindSpots[i].WheelScope = _bindSpots;
                _bindSpots[i].Visible = index < count;
                _bindSpots[i].CaptureVerticalArrows = stayInList;
                if (_bindSpots[i].Visible) {
                    targets.Add(_bindSpots[i]);
                }
            }

            _focus.Set(_host, [.. targets]);
            if (stayInList) {
                var vis = nextIndex - _bindScroll;
                if (vis >= 0 && vis < _bindSpots.Length) {
                    _focus.Focus(_bindSpots[vis]);
                }
            }
        } else if (_tab == 3) {
            var rows = ConventionRows();
            var max = Math.Max(0, rows.Count - 16);
            _menuListSpot.Bounds = new Rectangle(
                BindRow(0).X,
                BindRow(0).Y,
                BindRow(0).Width,
                BindRow(15).Bottom - BindRow(0).Y);
            _menuListSpot.WheelScope = _menuListSpot;
            _menuListSpot.Visible = true;
            var steps = UiNav.VerticalSteps(input, previousInput);
            var stayInList = false;
            if (_menuListSpot.Focused && steps != 0) {
                var pages = max + 1;
                var next = UiNav.WrapIndex(_bindScroll, pages, steps);
                if (next != _bindScroll) {
                    _bindScroll = next;
                    stayInList = true;
                }
            }

            _menuListSpot.CaptureVerticalArrows = stayInList;
            targets.Add(_menuListSpot);
            _focus.Set(_host, [.. targets]);
            if (stayInList) {
                _focus.Focus(_menuListSpot);
            }
        }

        if (_tab != 2 && _tab != 3) {
            _focus.Set(_host, [.. targets]);
        }

        _focus.Update(input, previousInput);

        foreach (var button in new[] { _general, _game, _controls, _menu, _back }) {
            button.Update(context, input, previousInput);
        }

        if (_tab == 0) {
            _resolution.Update(context, input, previousInput);
            _display.Update(context, input, previousInput);
            _fog.Update(context, input, previousInput);
            _master.Update(context, input, previousInput);
            _music.Update(context, input, previousInput);
            _sfx.Update(context, input, previousInput);
            _voice.Update(context, input, previousInput);
            _resetAll.Update(context, input, previousInput);
        } else if (_tab == 1) {
            _invertScrollV.Label = _host.T("ui.options.invert_scroll_vertical");
            _invertScrollH.Label = _host.T("ui.options.invert_scroll_horizontal");
            _invertScrollV.Update(context, input, previousInput);
            _invertScrollH.Update(context, input, previousInput);
        } else if (_tab == 2) {
            _saveBinds.Update(context, input, previousInput);
            _exportBinds.Update(context, input, previousInput);
            _loadBinds.Update(context, input, previousInput);
            _resetBinds.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.options.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        _general.Draw(context);
        _game.Draw(context);
        _controls.Draw(context);
        _menu.Draw(context);
        if (_tab == 0) {
            UiDraw.Text(context, _host.T("ui.options.graphics"), new Vector2(80, 236), UiTheme.Orange, UiType.Callout);
            UiDraw.Text(context, _host.T("ui.options.audio"), new Vector2(1000, 236), UiTheme.Orange, UiType.Callout);
            _resolution.Draw(context);
            _display.Draw(context);
            _fog.Draw(context);
            _master.Draw(context);
            _music.Draw(context);
            _sfx.Draw(context);
            _voice.Draw(context);
            _resetAll.Draw(context);
        } else if (_tab == 1) {
            UiDraw.Text(context, _host.T("ui.options.tab.game"), new Vector2(80, 250), UiTheme.Orange, UiType.Callout);
            _invertScrollV.Draw(context);
            _invertScrollH.Draw(context);
            UiDraw.Text(context, _host.T("ui.options.invert_scroll_hint"), new Vector2(80, 410), UiTheme.TextMuted, UiType.Body);
            UiDraw.Text(context, _host.T("ui.options.fog") + ": " + _fog.Value, new Vector2(80, 460), UiTheme.Text, UiType.Body);
            UiDraw.Text(context, _host.T("ui.options.game_hint"), new Vector2(80, 500), UiTheme.TextMuted, UiType.Body);
        } else if (_tab == 2) {
            DrawBindRows(context, UniqueActions().Select(a => (a.ToString(), Chord(FirstBinding(a)))).ToList());
        } else {
            DrawFixedRows(context, ConventionRows());
            UiDraw.Text(context, _host.T("ui.options.menu_hint"), new Vector2(80, 870), UiTheme.TextMuted, UiType.Caption);
        }

        if (_confirmReset) {
            UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), UiTheme.Overlay);
            var panel = new Rectangle(620, 360, 680, 260);
            UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Red);
            UiDraw.TextCentered(context, _host.T("ui.options.reset_confirm"), new Rectangle(panel.X, panel.Y + 40, panel.Width, 40), UiTheme.Text, UiType.Callout);
            _confirmYes.Draw(context);
            _confirmNo.Draw(context);
        }

        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.options.title"), _host.T("ui.settings.language") + ": " + _host.Prefs.Locale);
    }

    public override void OnExit() {
        Apply();
        _host.SavePrefs();
    }

    private void Close() {
        Apply();
        _host.SavePrefs();
        if (Closed is not null) {
            Closed.Invoke();
        } else {
            _host.TryBack();
        }
    }

    private void Apply() {
        _host.Prefs.Resolution = _resolution.Value;
        _host.Prefs.DisplayMode = _display.Index == 1 ? "Fullscreen" : "Windowed";
        _host.Prefs.FogOfWar = _fog.Index == 0;
        _host.Prefs.MasterVolume = _master.Value;
        _host.Prefs.MusicVolume = _music.Value;
        _host.Prefs.SfxVolume = _sfx.Value;
        _host.Prefs.VoiceVolume = _voice.Value;
        _host.Prefs.InvertScrollVertical = _invertScrollV.Checked;
        _host.Prefs.InvertScrollHorizontal = _invertScrollH.Checked;
    }

    private void ResetAll() {
        _host.Prefs = new UserPrefs { Locale = _host.Prefs.Locale };
        _host.InputLayout = DefaultInputLayout.Create();
        _host.MenuKeys = DefaultMenuLayout.Create();
        _host.SavePrefs();
        _host.SaveInputLayout();
        _host.SaveMenuLayout();
        _confirmReset = false;
        OnEnter();
    }

    private void SaveCurrentBinds() {
        _host.SaveInputLayout();
    }

    private void ResetCurrentBinds() {
        _host.InputLayout = DefaultInputLayout.Create();
        _host.SaveInputLayout();
    }

    private List<(string Name, string Chord)> ConventionRows() {
        var rows = UniqueMenuActions()
            .Select(action => ("Menu · " + action, Chord(FirstMenuBinding(action))))
            .ToList();
        foreach (var binding in TextEditMap.Bindings) {
            rows.Add(("Text · " + binding.Action, TextEditMap.Format(binding)));
        }

        return rows;
    }

    private List<InputAction> UniqueActions() {
        return _host.InputLayout.Bindings.Select(b => b.Action).Distinct().ToList();
    }

    private List<MenuAction> UniqueMenuActions() {
        return _host.MenuKeys.Bindings.Select(b => b.Action).Distinct().ToList();
    }

    private InputBinding FirstBinding(InputAction action) {
        return _host.InputLayout.Bindings.First(b => b.Action == action);
    }

    private MenuBinding FirstMenuBinding(MenuAction action) {
        return _host.MenuKeys.Bindings.First(b => b.Action == action);
    }

    private void TryBeginCapture(UiInputSnapshot input, UiInputSnapshot previousInput, int count) {
        for (var i = 0; i < 16; i++) {
            var index = i + _bindScroll;
            if (index >= count) {
                break;
            }

            if (BindRow(i).Contains(input.DesignPosition) && input.PrimaryPressed(previousInput)) {
                _captureIndex = index;
            }
        }
    }

    private void CaptureGameKey(List<InputAction> actions) {
        if (!TryReadChord(out var key, out var ctrl, out var shift, out var alt)) {
            return;
        }

        var binding = FirstBinding(actions[_captureIndex]);
        if (BindingClash.KeyboardTaken(_host.InputLayout, _host.MenuKeys, key, ctrl, shift, alt, editingGame: binding)) {
            _host.FooterHint = _host.T("ui.options.bind_taken");
            _captureIndex = -1;
            return;
        }

        binding.Key = key;
        binding.Mouse = "";
        binding.Ctrl = ctrl;
        binding.Shift = shift;
        binding.Alt = alt;
        _captureIndex = -1;
    }

    private bool TryReadChord(out string key, out bool ctrl, out bool shift, out bool alt) {
        key = "";
        var keys = DeviceInput.Keyboard();
        ctrl = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
        shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
        foreach (Keys pressed in Enum.GetValues<Keys>()) {
            if (pressed is Keys.None or Keys.Escape || IsModifier(pressed)) {
                continue;
            }

            if (keys.IsKeyDown(pressed) && _prevKeys.IsKeyUp(pressed)) {
                key = pressed.ToString();
                _prevKeys = keys;
                return true;
            }
        }

        _prevKeys = keys;
        return false;
    }

    private static bool IsModifier(Keys key) {
        return key is Keys.LeftShift or Keys.RightShift or Keys.LeftControl or Keys.RightControl
            or Keys.LeftAlt or Keys.RightAlt or Keys.LeftWindows or Keys.RightWindows;
    }

    private void DrawFixedRows(UiContext context, List<(string Name, string Chord)> rows) {
        for (var i = 0; i < 16; i++) {
            var index = i + _bindScroll;
            if (index >= rows.Count) {
                break;
            }

            var row = BindRow(i);
            UiDraw.Fill(context, row, UiTheme.BgRaised);
            UiDraw.Border(context, row, UiTheme.Border);
            UiDraw.Text(context, rows[index].Name, new Vector2(row.X + 12, row.Y + 8), UiTheme.Text, UiType.Caption);
            UiDraw.TextRight(context, rows[index].Chord, new Vector2(row.Right - 12, row.Y + 8), UiTheme.TextMuted, UiType.Caption);
        }
    }

    private void DrawBindRows(UiContext context, List<(string Name, string Chord)> rows) {
        for (var i = 0; i < 16; i++) {
            var index = i + _bindScroll;
            if (index >= rows.Count) {
                break;
            }

            var row = BindRow(i);
            var hover = (context.PointerLive && row.Contains(context.Pointer)) || index == _captureIndex || _bindSpots[i].Focused;
            UiDraw.Fill(context, row, UiTheme.BgRaised);
            if (hover) {
                UiDraw.OrangeEdge(context, row);
            } else {
                UiDraw.Border(context, row, UiTheme.Border);
            }

            var label = index == _captureIndex ? _host.T("ui.options.press_key") : rows[index].Chord;
            UiDraw.Text(context, rows[index].Name, new Vector2(row.X + 12, row.Y + 8), UiTheme.Text, UiType.Caption);
            UiDraw.TextRight(context, label, new Vector2(row.Right - 12, row.Y + 8), UiTheme.Orange, UiType.Caption);
        }

        _saveBinds.Draw(context);
        _exportBinds.Draw(context);
        _loadBinds.Draw(context);
        _resetBinds.Draw(context);
    }

    private static string Chord(InputBinding binding) {
        return FormatChord(binding.Key, binding.Mouse, binding.Ctrl, binding.Shift, binding.Alt);
    }

    private static string Chord(MenuBinding binding) {
        return FormatChord(binding.Key, "", binding.Ctrl, binding.Shift, binding.Alt);
    }

    private static string FormatChord(string key, string mouse, bool ctrl, bool shift, bool alt) {
        var chord = string.IsNullOrEmpty(key) ? mouse : PrettyKey(key);
        if (ctrl) {
            chord = "Ctrl+" + chord;
        }

        if (shift) {
            chord = "Shift+" + chord;
        }

        if (alt) {
            chord = "Alt+" + chord;
        }

        return chord;
    }

    private static string PrettyKey(string key) {
        return key switch {
            "OemTilde" => "`",
            _ => key
        };
    }

    private static Rectangle BindRow(int visible) {
        return new Rectangle(80, 230 + visible * 40, 1760, 36);
    }

    private void ExportBinds() {
        var path = Path.Combine(AppContext.BaseDirectory, "config", "platform", "input_layout.export.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, InputLayoutStore.ToJson(_host.InputLayout));
    }

    private void LoadBinds() {
        var path = Path.Combine(AppContext.BaseDirectory, "config", "platform", "input_layout.export.json");
        if (!File.Exists(path)) {
            return;
        }

        var loaded = System.Text.Json.JsonSerializer.Deserialize<InputLayout>(File.ReadAllText(path), new System.Text.Json.JsonSerializerOptions {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        if (loaded is { Bindings.Count: > 0 }) {
            _host.InputLayout = loaded;
            _host.SaveInputLayout();
        }
    }
}
