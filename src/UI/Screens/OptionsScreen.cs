using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Layout;
using T1InvRec.Data.Input;
using T1InvRec.Data.Menus;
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
    private readonly UiCycleField _graphicsPreset = new();
    private readonly UiCycleField _resolution = new();
    private readonly UiCycleField _vsync = new();
    private readonly UiCycleField _integerScale = new();
    private readonly UiCycleField _spriteQuality = new();
    private readonly UiCycleField _lightLimit = new();
    private readonly UiCycleField _shadowQuality = new();
    private readonly UiCycleField _gi = new();
    private readonly UiCycleField _audioPreset = new();
    private readonly UiSlider _master = new();
    private readonly UiSlider _music = new();
    private readonly UiSlider _sfx = new();
    private readonly UiSlider _voice = new();
    private readonly UiSlider _ambient = new();
    private readonly UiCycleField _channels = new();
    private readonly UiSlider _drc = new();
    private readonly UiSlider _bark = new();
    private readonly UiSlider _gameSpeed = new();
    private readonly UiSlider _scrollSpeed = new();
    private readonly UiCycleField _ccRepair = new();
    private readonly UiCycleField _superWeapons = new();
    private readonly UiCycleField _crates = new();
    private readonly UiCycleField _victory = new();
    private readonly UiCycleField _credits = new();
    private readonly UiCycleField _vehicles = new();
    private readonly UiCycleField _infantry = new();
    private readonly UiCycleField _dayNight = new();
    private readonly UiCycleField _systemRank = new();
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
    private readonly UiHotspot[] _mouseSpots = [new(), new(), new(), new()];
    private readonly UiHotspot[] _legendSpots = Enumerable.Range(0, 5).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot _menuListSpot = new();
    private readonly UiScrollBar _bindBar = new();
    public event Action? Closed;
    private int _tab;
    private int _bindScroll;
    private int _captureIndex = -1;
    private int _mouseLegend = -1;
    private readonly BindCapture _bindCapture = new();
    private string[] _prevCapKeys = [];
    private string[] _prevCapMouse = [];
    private string[] _prevCapPad = [];
    private int _prevCapWheel;
    private bool _confirmReset;
    private bool _wired;
    private bool _syncing;

    public OptionsScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _general.Bounds = new Rectangle(64, 168, 200, 40);
        _game.Bounds = new Rectangle(272, 168, 200, 40);
        _controls.Bounds = new Rectangle(480, 168, 220, 40);
        _menu.Bounds = new Rectangle(708, 168, 220, 40);
        _menu.Visible = ShowMenuKeysTab;
        _back.Bounds = MenuLayout.CenterColumn(MenuLayout.FooterButtonY());
        _resetAll.Bounds = new Rectangle(80, 900, 360, 44);
        LayoutGeneral();
        LayoutGame();
        LayoutControls();
        _confirmYes.Bounds = new Rectangle(700, 520, 220, 48);
        _confirmNo.Bounds = new Rectangle(960, 520, 220, 48);
        _resolution.Options = _host.ResolutionOptions is { Length: > 0 }
            ? _host.ResolutionOptions
            : DisplayResolutions.Ids;
        _resolution.FormatOption = i => {
            if (i < 0 || i >= _resolution.Options.Count) {
                return "";
            }

            var id = _resolution.Options[i];
            return string.Equals(id, _host.RecommendedResolution, StringComparison.OrdinalIgnoreCase)
                ? _host.T("ui.options.resolution_recommended", id)
                : id;
        };
        FillLocalizedOptions();
        SyncGeneralFromPrefs();
        SyncGameFromPrefs();
        _invertScrollV.Checked = _host.Prefs.InvertScrollVertical;
        _invertScrollH.Checked = _host.Prefs.InvertScrollHorizontal;
        if (!_wired) {
            _back.Clicked += Close;
            _general.Clicked += () => SelectTab(0);
            _game.Clicked += () => SelectTab(1);
            _controls.Clicked += () => SelectTab(2);
            _menu.Clicked += () => SelectTab(3);
            _resetAll.Clicked += () => _confirmReset = true;
            _confirmYes.Clicked += ResetAll;
            _confirmNo.Clicked += () => _confirmReset = false;
            _saveBinds.Clicked += SaveCurrentBinds;
            _exportBinds.Clicked += ExportBinds;
            _loadBinds.Clicked += LoadBinds;
            _resetBinds.Clicked += ResetCurrentBinds;
            for (var i = 0; i < _bindSpots.Length; i++) {
                var row = i;
                _bindSpots[i].Clicked += () => {
                    _captureIndex = row + _bindScroll;
                    _bindCapture.Begin();
                };
            }

            for (var i = 0; i < _legendSpots.Length; i++) {
                var row = i;
                _legendSpots[i].Clicked += () => StartLegendCapture(row);
            }

            WireGeneral();
            WireGame();
            _invertScrollV.Changed += v => _host.Prefs.InvertScrollVertical = v;
            _invertScrollH.Changed += v => _host.Prefs.InvertScrollHorizontal = v;
            _wired = true;
        }
    }

    public override bool TryEscape() {
        return _focus.TryLeaveScope();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _general.Text = _host.T("ui.options.tab.general");
        _game.Text = _host.T("ui.options.tab.game");
        _controls.Text = _host.T("ui.options.tab.controls");
        _menu.Text = _host.T("ui.options.tab.menu");
        ApplyMenuKeysTab();
        _resetAll.Text = _host.T("ui.options.reset_all");
        _saveBinds.Text = _host.T("ui.common.save");
        _exportBinds.Text = _host.T("ui.options.export");
        _loadBinds.Text = _host.T("ui.common.load");
        _resetBinds.Text = _host.T("ui.options.reset_binds");
        _confirmYes.Text = _host.T("ui.common.confirm");
        _confirmNo.Text = _host.T("ui.common.cancel");
        UiFit.Apply(
            context,
            _general,
            _game,
            _controls,
            _menu,
            _resetAll,
            _saveBinds,
            _exportBinds,
            _loadBinds,
            _resetBinds,
            _confirmYes,
            _confirmNo,
            _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var cycled = TryCyclePageTab(input, previousInput);
        _general.Selected = _tab == 0;
        _game.Selected = _tab == 1;
        _controls.Selected = _tab == 2;
        _menu.Selected = _tab == 3;
        _resolution.Label = _host.T("ui.options.resolution");
        _display.Label = _host.T("ui.options.display_mode");
        _vsync.Label = _host.T("ui.options.vsync");
        _integerScale.Label = _host.T("ui.options.integer_scaling");
        _spriteQuality.Label = _host.T("ui.options.sprite_quality");
        _lightLimit.Label = _host.T("ui.options.light_limit");
        _shadowQuality.Label = _host.T("ui.options.shadow_quality");
        _gi.Label = _host.T("ui.options.global_illumination");
        _master.Label = _host.T("ui.options.volume_master");
        _sfx.Label = _host.T("ui.options.volume_sfx");
        _voice.Label = _host.T("ui.options.volume_voice");
        _music.Label = _host.T("ui.options.volume_music");
        _ambient.Label = _host.T("ui.options.volume_ambient");
        _channels.Label = _host.T("ui.options.audio_channels");
        _drc.Label = _host.T("ui.options.dynamic_range");
        _bark.Label = _host.T("ui.options.bark_frequency");
        _gameSpeed.Label = _host.T("ui.options.game_speed");
        _scrollSpeed.Label = _host.T("ui.options.scroll_speed");
        _ccRepair.Label = _host.T("ui.options.cc_repair");
        _superWeapons.Label = _host.T("ui.options.super_weapons");
        _crates.Label = _host.T("ui.options.supply_crates");
        _victory.Label = _host.T("ui.options.win_condition");
        _credits.Label = _host.T("ui.options.lump_sum");
        _vehicles.Label = _host.T("ui.options.start_vehicles");
        _infantry.Label = _host.T("ui.options.start_infantry");
        _dayNight.Label = _host.T("ui.options.day_night");
        _systemRank.Label = _host.T("ui.options.system_rank_prefix");

        if (_confirmReset) {
            _focus.Set(_confirmYes, _confirmNo);
            _focus.Update(input, previousInput, context);
            _confirmYes.Update(context, input, previousInput);
            _confirmNo.Update(context, input, previousInput);
            return;
        }

        if (_captureIndex >= 0) {
            if (input.TabPressed(previousInput) || input.FocusPrevPressed(previousInput)) {
                _captureIndex = -1;
                _bindCapture.Begin();
            } else {
                CaptureGameplay(UniqueActions());
                if (_captureIndex >= 0) {
                    return;
                }
            }
        }

        var targets = new List<IUiFocusTarget> { _general, _game, _controls };
        if (ShowMenuKeysTab) {
            targets.Add(_menu);
        }

        targets.Add(_back);
        _menuListSpot.Visible = false;
        if (_tab == 0) {
            FillLocalizedOptions();
            targets.AddRange(GeneralTargets());
        } else if (_tab == 1) {
            FillGameOptions();
            targets.AddRange(GameTargets());
        } else if (_tab == 2) {
            _invertScrollV.Label = _host.T("ui.options.invert_scroll_vertical");
            _invertScrollH.Label = _host.T("ui.options.invert_scroll_horizontal");
            _invertScrollV.SyncHit(context);
            _invertScrollH.SyncHit(context);
            targets.AddRange([_invertScrollV, _invertScrollH, _saveBinds, _exportBinds, _loadBinds, _resetBinds]);
            for (var i = 0; i < _legendSpots.Length; i++) {
                _legendSpots[i].Bounds = MouseLegendRow(i);
                _legendSpots[i].Visible = true;
                targets.Add(_legendSpots[i]);
            }

            for (var i = 0; i < _mouseSpots.Length; i++) {
                _mouseSpots[i].Visible = false;
                _mouseSpots[i].Focused = false;
            }

            var count = UniqueActions().Count;
            ApplyBindScroll(count, input, previousInput);
            var focusedVisible = -1;
            for (var i = 0; i < _bindSpots.Length; i++) {
                if (_bindSpots[i].Focused) {
                    focusedVisible = i;
                }
            }

            var entered = _focus.Entered(_bindSpots);
            var keySteps = entered ? UiNav.ArrowVerticalSteps(input, previousInput) : 0;
            var pointerOnList = false;
            for (var i = 0; i < BindVisible; i++) {
                if (i + _bindScroll < count && BindRow(i).Contains(input.DesignPosition)) {
                    pointerOnList = true;
                    break;
                }
            }

            var wheelSteps = pointerOnList && !_bindBar.Busy ? -UiNav.Notches(input.WheelDelta) : 0;
            if (wheelSteps == 0 && pointerOnList && !_bindBar.Busy) {
                wheelSteps = UiNav.Notches(input.HorizontalWheelDelta);
            }

            var stayInList = false;
            var nextIndex = 0;
            var nextScroll = _bindScroll;
            if (focusedVisible >= 0 && keySteps != 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _bindScroll,
                    BindVisible,
                    count,
                    keySteps,
                    out nextIndex,
                    out nextScroll,
                    wrap: false);
            } else if (pointerOnList && wheelSteps != 0) {
                if (entered && focusedVisible >= 0) {
                    stayInList = UiNav.TryStepVisible(
                        focusedVisible,
                        _bindScroll,
                        BindVisible,
                        count,
                        wheelSteps,
                        out nextIndex,
                        out nextScroll);
                } else {
                    _bindScroll = Math.Clamp(_bindScroll + wheelSteps, 0, Math.Max(0, count - BindVisible));
                }
            }

            if (stayInList) {
                _bindScroll = nextScroll;
            }

            for (var i = 0; i < BindVisible; i++) {
                var index = i + _bindScroll;
                _bindSpots[i].Bounds = BindRow(i);
                _bindSpots[i].WheelScope = _bindSpots;
                _bindSpots[i].GroupBounds = BindPanel;
                _bindSpots[i].Visible = index < count;
                _bindSpots[i].CaptureVerticalArrows = entered && focusedVisible >= 0 && (stayInList || keySteps == 0);
                if (_bindSpots[i].Visible) {
                    targets.Add(_bindSpots[i]);
                }
            }

            for (var i = BindVisible; i < _bindSpots.Length; i++) {
                _bindSpots[i].Visible = false;
            }

            _focus.Set(_host, [.. targets]);
            if (stayInList) {
                var vis = nextIndex - _bindScroll;
                if (vis >= 0 && vis < BindVisible) {
                    _focus.Focus(_bindSpots[vis]);
                }
            }
        } else if (_tab == 3) {
            var rows = ConventionRows();
            ApplyBindScroll(rows.Count, input, previousInput);
            var max = Math.Max(0, rows.Count - 16);
            var table = BindRow(0);
            _menuListSpot.Bounds = new Rectangle(
                table.X,
                table.Y,
                table.Width,
                BindRow(15).Bottom - table.Y);
            _menuListSpot.WheelScope = _menuListSpot;
            _menuListSpot.Visible = true;
            var pointerOnList = _menuListSpot.Bounds.Contains(input.DesignPosition);
            var entered = _focus.Entered(_menuListSpot);
            var wheelSteps = pointerOnList && !_bindBar.Busy ? UiNav.WheelSteps(input) : 0;
            var keySteps = entered ? UiNav.ArrowVerticalSteps(input, previousInput) : 0;
            var stayInList = false;
            if (_menuListSpot.Focused && keySteps != 0) {
                var pages = max + 1;
                var next = UiNav.WrapIndex(_bindScroll, pages, keySteps);
                if (next != _bindScroll) {
                    _bindScroll = next;
                    stayInList = true;
                }
            } else if (pointerOnList && wheelSteps != 0 && !_bindBar.Busy) {
                _bindScroll = Math.Clamp(_bindScroll + wheelSteps, 0, max);
            }

            _menuListSpot.CaptureVerticalArrows = entered && _menuListSpot.Focused && (stayInList || keySteps == 0);
            targets.Add(_menuListSpot);
            targets.Add(_resetAll);
            _focus.Set(_host, [.. targets]);
            if (stayInList) {
                _focus.Focus(_menuListSpot);
            }
        }

        if (_tab != 2 && _tab != 3) {
            _focus.Set(_host, [.. targets]);
        }

        _focus.Update(input, previousInput, context);
        if (_tab == 2) {
            TryFocusLegendFromMouseArt(input, previousInput);
            SyncMouseLegendFromFocus();
        }

        if (cycled) {
            _focus.Focus(TabButton(_tab));
        }

        foreach (var button in new[] { _general, _game, _controls, _menu, _back }) {
            button.Update(context, input, previousInput);
        }

        if (_tab == 0) {
            foreach (var field in GeneralCycleFields()) {
                field.Update(context, input, previousInput);
            }

            foreach (var slider in GeneralSliders()) {
                slider.Update(context, input, previousInput);
            }
        } else if (_tab == 1) {
            FillGameOptions();
            foreach (var field in GameCycleFields()) {
                field.Update(context, input, previousInput);
            }

            _gameSpeed.Update(context, input, previousInput);
            _scrollSpeed.Update(context, input, previousInput);
        } else if (_tab == 2) {
            _invertScrollV.Update(context, input, previousInput);
            _invertScrollH.Update(context, input, previousInput);
            _saveBinds.Update(context, input, previousInput);
            _exportBinds.Update(context, input, previousInput);
            _loadBinds.Update(context, input, previousInput);
            _resetBinds.Update(context, input, previousInput);
        } else if (_tab == 3) {
            _resetAll.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.menu.settings"), new Vector2(64, 88), UiTheme.Text, UiType.Title);
        UiDraw.Text(
            context,
            _host.T(_tab == 1 ? "ui.options.game_subtitle" : _tab == 2 ? "ui.options.controls_subtitle" : "ui.options.subtitle"),
            new Vector2(64, 124),
            UiTheme.TextMuted,
            UiType.Body);
        _general.Draw(context);
        _game.Draw(context);
        _controls.Draw(context);
        if (ShowMenuKeysTab) {
            _menu.Draw(context);
        }
        if (_tab == 0) {
            DrawGeneral(context);
        } else if (_tab == 1) {
            DrawGame(context);
        } else if (_tab == 2) {
            DrawControls(context);
        } else {
            DrawFixedRows(context, ConventionRows());
            UiDraw.Text(context, _host.T("ui.options.menu_hint"), new Vector2(80, 872), UiTheme.TextMuted, UiType.Caption);
            _resetAll.Draw(context);
        }

        if (_confirmReset) {
            UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), UiTheme.Overlay);
            var panel = new Rectangle(620, 360, 680, 260);
            UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Red);
            UiDraw.TextCentered(context, _host.T("ui.options.reset_confirm"), new Rectangle(panel.X, panel.Y + 40, panel.Width, 40), UiTheme.Text, UiType.Callout);
            _confirmYes.Draw(context);
            _confirmNo.Draw(context);
        }

        _focus.DrawComponentChrome(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.menu.settings"), _host.T("ui.settings.language") + ": " + _host.Prefs.Locale);
    }

    public override void OnExit() {
        Apply();
        _host.SavePrefs();
    }

    private const int LeftX = 64;
    private const int LeftW = 860;
    private const int RightX = 992;
    private const int RightW = 864;
    private const int PresetW = 260;
    private const int HeadY = 226;
    private const int Row0 = 276;
    private const int RowH = 40;
    private const int RowStride = 48;
    private static readonly Rectangle BindPanel = new(48, 218, 1188, 656);
    private static readonly Rectangle MousePanel = new(1256, 218, 616, 656);

    private void LayoutGeneral() {
        _graphicsPreset.Bounds = new Rectangle(LeftX + LeftW - PresetW, HeadY, PresetW, RowH);
        _audioPreset.Bounds = new Rectangle(RightX + RightW - PresetW, HeadY, PresetW, RowH);
        PlaceColumn([
            _resolution, _display, _vsync, _integerScale, _spriteQuality, _lightLimit, _shadowQuality, _gi
        ], LeftX, LeftW, Row0);
        PlaceColumn([
            _master, _sfx, _voice, _music, _ambient, _channels, _drc, _bark
        ], RightX, RightW, Row0);
    }

    private void LayoutGame() {
        ConfigureSpeedSlider(_gameSpeed, GameplayOptions.Speeds);
        ConfigureSpeedSlider(_scrollSpeed, GameplayOptions.ScrollSpeeds);
        PlaceColumn([
            _gameSpeed, _scrollSpeed, _ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight, _systemRank
        ], 80, 1760, Row0);
    }

    private static void ConfigureSpeedSlider(UiSlider slider, int[] stops) {
        slider.Stops = stops;
        slider.Min = stops[0];
        slider.Max = stops[^1];
        slider.Step = 1;
        slider.ShowTicks = true;
        slider.ShowPercent = false;
        slider.FormatValue = v => v + "x";
        if (Array.IndexOf(stops, slider.Value) < 0) {
            slider.Value = stops[0];
        }
    }

    private void LayoutControls() {
        _invertScrollV.Bounds = new Rectangle(MousePanel.X + 16, MousePanel.Y + 12, MousePanel.Width - 32, 36);
        _invertScrollH.Bounds = new Rectangle(MousePanel.X + 16, MousePanel.Y + 48, MousePanel.Width - 32, 36);
        _saveBinds.Bounds = new Rectangle(BindPanel.X + 12, 888, 160, 40);
        _exportBinds.Bounds = new Rectangle(BindPanel.X + 184, 888, 160, 40);
        _loadBinds.Bounds = new Rectangle(BindPanel.X + 356, 888, 160, 40);
        _resetBinds.Bounds = new Rectangle(BindPanel.X + 528, 888, 200, 40);
        var art = MouseArt();
        _mouseSpots[0].Bounds = MouseHit(art, 0.18f, 0.08f, 0.34f, 0.28f);
        _mouseSpots[1].Bounds = MouseHit(art, 0.52f, 0.08f, 0.34f, 0.28f);
        _mouseSpots[2].Bounds = MouseHit(art, 0.40f, 0.04f, 0.20f, 0.16f);
        _mouseSpots[3].Bounds = MouseHit(art, 0.40f, 0.16f, 0.20f, 0.14f);
    }

    private static Rectangle MouseHit(Rectangle art, float x, float y, float w, float h) {
        return new Rectangle(
            art.X + (int)(art.Width * x),
            art.Y + (int)(art.Height * y),
            Math.Max(20, (int)(art.Width * w)),
            Math.Max(16, (int)(art.Height * h)));
    }

    private static void PlaceColumn(UiElement[] rows, int x, int width, int y) {
        for (var i = 0; i < rows.Length; i++) {
            var bounds = new Rectangle(x, y + i * RowStride, width, RowH);
            switch (rows[i]) {
                case UiCycleField cycle:
                    cycle.Bounds = bounds;
                    break;
                case UiSlider slider:
                    slider.Bounds = bounds;
                    break;
            }
        }
    }

    private IEnumerable<UiCycleField> GeneralCycleFields() {
        return [
            _graphicsPreset, _resolution, _display, _vsync, _integerScale, _spriteQuality, _lightLimit,
            _shadowQuality, _gi, _audioPreset, _channels
        ];
    }

    private IEnumerable<UiSlider> GeneralSliders() {
        return [_master, _sfx, _voice, _music, _ambient, _drc, _bark];
    }

    private IUiFocusTarget[] GeneralTargets() {
        return [
            _graphicsPreset, _resolution, _display, _vsync, _integerScale, _spriteQuality, _lightLimit,
            _shadowQuality, _gi, _audioPreset, _master, _sfx, _voice, _music, _ambient, _channels, _drc, _bark
        ];
    }

    private IEnumerable<UiCycleField> GameCycleFields() {
        return [_ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight, _systemRank];
    }

    private IUiFocusTarget[] GameTargets() {
        return [
            _gameSpeed, _scrollSpeed, _ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight, _systemRank
        ];
    }

    private bool ShowMenuKeysTab => _host.Prefs.ShowMenuKeys;

    private void ApplyMenuKeysTab() {
        _menu.Visible = ShowMenuKeysTab;
        if (!ShowMenuKeysTab && _tab == 3) {
            SelectTab(0);
        }
    }

    private bool TryCyclePageTab(UiInputSnapshot input, UiInputSnapshot previous) {
        var next = _tab;
        if (!UiPageTabs.TryCycle(ref next, ShowMenuKeysTab ? 4 : 3, input, previous)) {
            return false;
        }

        SelectTab(next);
        return true;
    }

    private void SelectTab(int tab) {
        _tab = tab;
        _bindScroll = 0;
        _captureIndex = -1;
        _mouseLegend = -1;
        _bindCapture.Begin();
        _confirmReset = false;
    }

    private UiButton TabButton(int tab) {
        return tab switch {
            1 => _game,
            2 => _controls,
            3 => _menu,
            _ => _general
        };
    }

    private int BindVisible => _tab == 2 ? 14 : 16;

    private void FillGameOptions() {
        _ccRepair.Options = OffOn();
        _superWeapons.Options = SuperWeaponLabels();
        _crates.Options = OffOn();
        _victory.Options = VictoryLabels();
        _credits.Options = GameplayOptions.StartingCredits.Select(CreditLabel).ToArray();
        _vehicles.Options = GameplayOptions.StartingCounts.Select(n => n.ToString()).ToArray();
        _infantry.Options = GameplayOptions.StartingCounts.Select(n => n.ToString()).ToArray();
        _dayNight.Options = OffOn();
        _systemRank.Options = OffOn();
    }

    private string[] OffOn() {
        return [_host.T("ui.common.off"), _host.T("ui.common.on")];
    }

    private string[] SuperWeaponLabels() {
        return [
            _host.T("ui.common.off"),
            _host.T("ui.options.super_level").Replace("{0}", "1"),
            _host.T("ui.options.super_level").Replace("{0}", "2"),
            _host.T("ui.options.super_level").Replace("{0}", "3")
        ];
    }

    private string[] VictoryLabels() {
        return [
            _host.T("ui.options.victory.destroy_everything"),
            _host.T("ui.skirmish.victory.capture_hq"),
            _host.T("ui.skirmish.victory.destroy_hq")
        ];
    }

    private static string CreditLabel(int amount) {
        return amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " USD";
    }

    private void SyncGameFromPrefs() {
        _syncing = true;
        var prefs = _host.Prefs;
        FillGameOptions();
        _gameSpeed.Value = GameplayOptions.ClampSpeed(prefs.DefaultGameSpeed);
        _scrollSpeed.Value = GameplayOptions.ClampScrollSpeed(prefs.DefaultScrollSpeed);
        _ccRepair.Index = prefs.CommandCenterRepair ? 1 : 0;
        _superWeapons.Index = GameplayOptions.IndexOf(GameplayOptions.SuperWeaponLevels, prefs.SuperWeapons, 3);
        _crates.Index = prefs.SupplyCrates ? 1 : 0;
        _victory.Index = VictoryIndex(prefs.WinCondition);
        _credits.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCredits, prefs.StartingCredits, 1);
        _vehicles.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCounts, prefs.StartingVehicles, 1);
        _infantry.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCounts, prefs.StartingInfantry, 2);
        _dayNight.Index = prefs.DayNightCycle ? 1 : 0;
        _systemRank.Index = prefs.HideSystemRank ? 0 : 1;
        _syncing = false;
    }

    private static int VictoryIndex(string token) {
        if (Enum.TryParse<VictoryCondition>(token, true, out var victory)) {
            var i = Array.IndexOf(GameplayOptions.Victories, victory);
            if (i >= 0) {
                return i;
            }
        }

        return 0;
    }

    private void WriteGameToPrefs() {
        var prefs = _host.Prefs;
        prefs.DefaultGameSpeed = GameplayOptions.ClampSpeed(_gameSpeed.Value);
        prefs.DefaultScrollSpeed = GameplayOptions.ClampScrollSpeed(_scrollSpeed.Value);
        prefs.CommandCenterRepair = _ccRepair.Index == 1;
        prefs.SuperWeapons = GameplayOptions.SuperWeaponLevels[Math.Clamp(_superWeapons.Index, 0, 3)];
        prefs.SupplyCrates = _crates.Index == 1;
        prefs.WinCondition = GameplayOptions.Victories[Math.Clamp(_victory.Index, 0, GameplayOptions.Victories.Length - 1)].ToString();
        prefs.StartingCredits = GameplayOptions.StartingCredits[Math.Clamp(_credits.Index, 0, GameplayOptions.StartingCredits.Length - 1)];
        prefs.StartingVehicles = GameplayOptions.StartingCounts[Math.Clamp(_vehicles.Index, 0, GameplayOptions.StartingCounts.Length - 1)];
        prefs.StartingInfantry = GameplayOptions.StartingCounts[Math.Clamp(_infantry.Index, 0, GameplayOptions.StartingCounts.Length - 1)];
        prefs.DayNightCycle = _dayNight.Index == 1;
        prefs.HideSystemRank = _systemRank.Index == 0;
    }

    private void WireGame() {
        void Changed() {
            if (_syncing) {
                return;
            }

            WriteGameToPrefs();
            _host.PushGameplay();
            if (_host.Studio is { IsConnected: true }) {
                _ = _host.Studio.SetHideSystemRankAsync(_host.Prefs.HideSystemRank);
            }
        }

        _gameSpeed.Changed += _ => Changed();
        _scrollSpeed.Changed += _ => Changed();
        _ccRepair.Changed += _ => Changed();
        _superWeapons.Changed += _ => Changed();
        _crates.Changed += _ => Changed();
        _victory.Changed += _ => Changed();
        _credits.Changed += _ => Changed();
        _vehicles.Changed += _ => Changed();
        _infantry.Changed += _ => Changed();
        _dayNight.Changed += _ => Changed();
        _systemRank.Changed += _ => Changed();
    }

    private void DrawGame(UiContext context) {
        UiDraw.Panel(context, new Rectangle(48, 218, 1824, 590), UiTheme.PanelSolid, UiTheme.Border);
        foreach (var field in GameCycleFields()) {
            field.Draw(context);
        }

        _gameSpeed.Draw(context);
        _scrollSpeed.Draw(context);
    }

    private void DrawControls(UiContext context) {
        UiDraw.Panel(context, BindPanel, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.options.commands"), new Vector2(BindPanel.X + 24, 230), UiTheme.TextAmber, UiType.Caption);
        var keysHead = BindRow(0);
        UiDraw.TextRight(context, _host.T("ui.options.keys"), new Vector2(keysHead.Right - 12, 230), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Fill(context, new Rectangle(keysHead.X + CommandCol, 226, 1, 36), UiTheme.Border);
        DrawBindRows(
            context,
            UniqueActions().Select(a => (CommandLabel(a), ActionChord(a))).ToList());

        UiDraw.Panel(context, MousePanel, UiTheme.PanelSolid, UiTheme.Border);
        _invertScrollV.Draw(context);
        _invertScrollH.Draw(context);
        UiDraw.Text(
            context,
            _host.T("ui.options.invert_scroll_hint"),
            new Vector2(MousePanel.X + 16, MousePanel.Y + 88),
            UiTheme.TextMuted,
            UiType.Caption);
        DrawMouseLegend(context);
        DrawMouseArt(context);
    }

    private void DrawMouseLegend(UiContext context) {
        for (var i = 0; i < _legendSpots.Length; i++) {
            var row = MouseLegendRow(i);
            var selected = _legendSpots[i].Focused;
            UiDraw.Fill(context, row, UiTheme.BgRaised);
            if (selected) {
                UiDraw.OrangeEdge(context, row);
            } else {
                UiDraw.Border(context, row, UiTheme.Border);
            }

            UiDraw.Text(context, _host.T(MouseLegendKey(i)), new Vector2(row.X + 8, row.Y + 4), UiTheme.Text, UiType.Caption);
            UiDraw.TextRight(context, MouseLegendChord(i), new Vector2(row.Right - 8, row.Y + 4), UiTheme.TextAmber, UiType.Caption);
        }
    }

    private void DrawMouseArt(UiContext context) {
        var art = MouseArt();
        if (context.MenuContent?.TryGet("GenericMouse", out var mouse) == true) {
            UiDraw.Texture(context, mouse, art);
        } else {
            UiDraw.Panel(context, art, UiTheme.BgRaised, UiTheme.Border);
        }

        DrawMouseCallout(context, 1, MouseAnchor(art, 0.34f, 0.22f), new Rectangle(MousePanel.X + 12, art.Y + 36, 170, 22), "ui.options.mouse.lmb");
        DrawMouseCallout(context, 4, MouseAnchor(art, 0.50f, 0.22f), new Rectangle(MousePanel.X + 12, art.Y + 8, 170, 22), "ui.options.mouse.mmb");
        DrawMouseCallout(context, 2, MouseAnchor(art, 0.66f, 0.22f), new Rectangle(art.Right + 8, art.Y + 36, 200, 22), "ui.options.mouse.rmb");
        DrawMouseCallout(context, 3, MouseAnchor(art, 0.50f, 0.12f), new Rectangle(art.Right + 8, art.Y - 4, 200, 22), "ui.options.mouse.wheel");
    }

    private void DrawMouseCallout(UiContext context, int part, Point anchor, Rectangle label, string key) {
        var hot = LegendHasFocus() && _mouseLegend >= 0 && MouseLegendPart(_mouseLegend) == part;
        var color = hot ? UiTheme.TextAmber : UiTheme.Cyan;
        var tip = new Point(part == 1 ? label.Right : label.X, label.Y + label.Height / 2);
        UiDraw.Elbow(context, anchor, tip, color);
        UiDraw.Fill(context, new Rectangle(anchor.X - 2, anchor.Y - 2, 5, 5), color);
        UiDraw.Text(context, _host.T(key), new Vector2(label.X, label.Y), hot ? UiTheme.TextAmber : UiTheme.CyanSoft, UiType.Caption);
    }

    private static Point MouseAnchor(Rectangle art, float x, float y) {
        return new Point(art.X + (int)(art.Width * x), art.Y + (int)(art.Height * y));
    }

    private static Rectangle MouseArt() {
        const int width = 188;
            const int height = 318;
        return new Rectangle(
            MousePanel.X + (MousePanel.Width - width) / 2,
            MousePanel.Bottom - height - 16,
            width,
            height);
    }

    private static Rectangle MouseLegendRow(int index) {
        return new Rectangle(MousePanel.X + 16, MousePanel.Y + 118 + index * 24, MousePanel.Width - 32, 22);
    }

    private static int MouseLegendPart(int index) {
        return index switch {
            2 => 4,
            3 => 2,
            4 => 3,
            _ => 1
        };
    }

    private static int MouseSpotLegend(int spot) {
        return spot switch {
            1 => 3,
            2 => 4,
            3 => 2,
            _ => 0
        };
    }

    private void FocusLegend(int index) {
        if (index >= 0 && index < _legendSpots.Length) {
            _focus.Focus(_legendSpots[index]);
            _mouseLegend = index;
        }
    }

    private void TryFocusLegendFromMouseArt(UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!input.PrimaryPressed(previousInput) || _bindBar.Busy) {
            return;
        }

        for (var i = 0; i < _mouseSpots.Length; i++) {
            if (_mouseSpots[i].Bounds.Contains(input.DesignPosition)) {
                FocusLegend(MouseSpotLegend(i));
                return;
            }
        }
    }

    private void SelectMouseLegend(int index) {
        FocusLegend(index);
    }

    private void SyncMouseLegendFromFocus() {
        for (var i = 0; i < _legendSpots.Length; i++) {
            if (_legendSpots[i].Focused) {
                _mouseLegend = i;
                return;
            }
        }

        _mouseLegend = -1;
    }

    private bool LegendHasFocus() {
        for (var i = 0; i < _legendSpots.Length; i++) {
            if (_legendSpots[i].Focused) {
                return true;
            }
        }

        return false;
    }

    private static string MouseLegendKey(int index) {
        return index switch {
            0 => "ui.options.mouse.select",
            1 => "ui.options.mouse.box_select",
            2 => "ui.options.mouse.lasso_select",
            3 => "ui.options.mouse.pan",
            _ => "ui.options.mouse.zoom"
        };
    }

    private string MouseLegendChord(int index) {
        var action = MouseLegendAction(index);
        if (_captureIndex >= 0 && _legendSpots[index].Focused) {
            var list = UniqueActions();
            if (_captureIndex < list.Count && list[_captureIndex] == action) {
                return _host.T("ui.options.press_key");
            }
        }

        var text = ActionChord(action);
        return string.IsNullOrEmpty(text) ? Chord(FirstBinding(action)) : text;
    }

    private InputLabels Labels => new(_host.T);

    private string CommandLabel(InputAction action) {
        return GameplayBinds.DisplayName(action, Labels);
    }

    private string[] OnOff() {
        return [_host.T("ui.common.on"), _host.T("ui.common.off")];
    }

    private string[] OverallLabels() {
        return [
            QualityLabel(QualityPresets.Low),
            QualityLabel(QualityPresets.Medium),
            QualityLabel(QualityPresets.High),
            QualityLabel(QualityPresets.Ultra),
            QualityLabel(QualityPresets.UltraHighest)
        ];
    }

    private string QualityLabel(string token) {
        return token switch {
            QualityPresets.Low => _host.T("ui.options.quality.low"),
            QualityPresets.Medium => _host.T("ui.options.quality.medium"),
            QualityPresets.High => _host.T("ui.options.quality.high"),
            QualityPresets.Ultra => _host.T("ui.options.quality.ultra"),
            QualityPresets.UltraHighest => _host.T("ui.options.quality.ultra_highest"),
            QualityPresets.Off => _host.T("ui.options.quality.off"),
            QualityPresets.Severe => _host.T("ui.options.quality.severe"),
            QualityPresets.Custom => _host.T("ui.options.quality.custom"),
            _ => token
        };
    }

    private string[] TokenLabels(IReadOnlyList<string> tokens) {
        return tokens.Select(QualityLabel).ToArray();
    }

    private string[] ChannelLabels() {
        return QualityPresets.Channels.Select(n => n.ToString()).ToArray();
    }

    private void FillLocalizedOptions() {
        _graphicsPreset.Options = OverallOptions(_host.Prefs.GraphicsQuality);
        _audioPreset.Options = OverallOptions(_host.Prefs.AudioQuality);
        _display.Options = [_host.T("ui.options.display.window"), _host.T("ui.options.display.fullscreen")];
        _vsync.Options = OnOff();
        _integerScale.Options = OnOff();
        _spriteQuality.Options = TokenLabels(QualityPresets.Sprite);
        _lightLimit.Options = TokenLabels(QualityPresets.Lights);
        _shadowQuality.Options = TokenLabels(QualityPresets.Shadows);
        _gi.Options = TokenLabels(QualityPresets.Gi);
        _channels.Options = ChannelLabels();
    }

    private string[] OverallOptions(string token) {
        var labels = OverallLabels();
        return token == QualityPresets.Custom
            ? labels.Concat([QualityLabel(QualityPresets.Custom)]).ToArray()
            : labels;
    }

    private void SyncGeneralFromPrefs() {
        _syncing = true;
        var prefs = _host.Prefs;
        prefs.GraphicsQuality = QualityPresets.MatchGraphics(prefs);
        prefs.AudioQuality = QualityPresets.MatchAudio(prefs);
        _graphicsPreset.Options = OverallOptions(prefs.GraphicsQuality);
        _audioPreset.Options = OverallOptions(prefs.AudioQuality);
        _graphicsPreset.Index = PresetIndex(prefs.GraphicsQuality);
        _audioPreset.Index = PresetIndex(prefs.AudioQuality);
        _resolution.Index = Math.Max(0, _resolution.Options.ToList().IndexOf(prefs.Resolution));
        _display.Index = prefs.IsFullscreen ? 1 : 0;
        _vsync.Index = prefs.VSync ? 0 : 1;
        _integerScale.Index = prefs.IntegerScaling ? 0 : 1;
        _spriteQuality.Index = QualityPresets.IndexOf(QualityPresets.Sprite, prefs.SpriteQuality);
        _lightLimit.Index = QualityPresets.IndexOf(QualityPresets.Lights, prefs.DynamicLightLimit);
        _shadowQuality.Index = QualityPresets.IndexOf(QualityPresets.Shadows, prefs.ShadowQuality);
        _gi.Index = QualityPresets.IndexOf(QualityPresets.Gi, prefs.GlobalIllumination);
        _master.Value = prefs.MasterVolume;
        _sfx.Value = prefs.SfxVolume;
        _voice.Value = prefs.VoiceVolume;
        _music.Value = prefs.MusicVolume;
        _ambient.Value = prefs.AmbientVolume;
        _channels.Index = QualityPresets.IndexOf(QualityPresets.Channels, prefs.MaxAudioChannels, 1);
        _drc.Value = prefs.DynamicRangeCompression;
        _bark.Value = prefs.UnitBarkFrequency;
        _syncing = false;
    }

    private static int PresetIndex(string token) {
        var i = QualityPresets.IndexOf(QualityPresets.Overall, token, -1);
        return i < 0 ? QualityPresets.Overall.Length : i;
    }

    private void WriteGeneralToPrefs() {
        var prefs = _host.Prefs;
        prefs.Resolution = _resolution.Value;
        prefs.DisplayMode = _display.Index == 1 ? "Fullscreen" : "Windowed";
        prefs.VSync = _vsync.Index == 0;
        prefs.IntegerScaling = _integerScale.Index == 0;
        prefs.SpriteQuality = QualityPresets.Sprite[_spriteQuality.Index];
        prefs.DynamicLightLimit = QualityPresets.Lights[_lightLimit.Index];
        prefs.ShadowQuality = QualityPresets.Shadows[_shadowQuality.Index];
        prefs.GlobalIllumination = QualityPresets.Gi[_gi.Index];
        prefs.MasterVolume = _master.Value;
        prefs.SfxVolume = _sfx.Value;
        prefs.VoiceVolume = _voice.Value;
        prefs.MusicVolume = _music.Value;
        prefs.AmbientVolume = _ambient.Value;
        prefs.MaxAudioChannels = QualityPresets.Channels[_channels.Index];
        prefs.DynamicRangeCompression = _drc.Value;
        prefs.UnitBarkFrequency = _bark.Value;
        prefs.GraphicsQuality = QualityPresets.MatchGraphics(prefs);
        prefs.AudioQuality = QualityPresets.MatchAudio(prefs);
    }

    private void WireGeneral() {
        _graphicsPreset.Changed += _ => {
            if (_syncing || _graphicsPreset.Index >= QualityPresets.Overall.Length) {
                return;
            }

            QualityPresets.ApplyGraphics(_host.Prefs, QualityPresets.Overall[_graphicsPreset.Index]);
            SyncGeneralFromPrefs();
            _host.SavePrefs();
        };
        _audioPreset.Changed += _ => {
            if (_syncing || _audioPreset.Index >= QualityPresets.Overall.Length) {
                return;
            }

            QualityPresets.ApplyAudio(_host.Prefs, QualityPresets.Overall[_audioPreset.Index]);
            SyncGeneralFromPrefs();
            _host.PushAudio();
        };
        void KnobsChanged() {
            if (_syncing) {
                return;
            }

            WriteGeneralToPrefs();
            SyncGeneralFromPrefs();
            _host.SavePrefs();
        }

        void AudioKnobsChanged() {
            if (_syncing) {
                return;
            }

            WriteGeneralToPrefs();
            SyncGeneralFromPrefs();
            _host.PushAudio();
        }

        _resolution.Changed += _ => KnobsChanged();
        _display.Changed += _ => KnobsChanged();
        _vsync.Changed += _ => KnobsChanged();
        _integerScale.Changed += _ => KnobsChanged();
        _spriteQuality.Changed += _ => KnobsChanged();
        _lightLimit.Changed += _ => KnobsChanged();
        _shadowQuality.Changed += _ => KnobsChanged();
        _gi.Changed += _ => KnobsChanged();
        _channels.Changed += _ => AudioKnobsChanged();
        _master.Changed += _ => AudioKnobsChanged();
        _sfx.Changed += _ => AudioKnobsChanged();
        _voice.Changed += _ => AudioKnobsChanged();
        _music.Changed += _ => AudioKnobsChanged();
        _ambient.Changed += _ => AudioKnobsChanged();
        _drc.Changed += _ => AudioKnobsChanged();
        _bark.Changed += _ => AudioKnobsChanged();
    }

    private void DrawGeneral(UiContext context) {
        UiDraw.Text(context, _host.T("ui.options.graphics_quality"), new Vector2(LeftX, HeadY + 8), UiTheme.Orange, UiType.Callout);
        UiDraw.Text(context, _host.T("ui.options.audio_quality"), new Vector2(RightX, HeadY + 8), UiTheme.Orange, UiType.Callout);
        foreach (var field in GeneralCycleFields()) {
            field.Draw(context);
        }

        foreach (var slider in GeneralSliders()) {
            slider.Draw(context);
        }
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
        WriteGeneralToPrefs();
        WriteGameToPrefs();
        _host.Prefs.InvertScrollVertical = _invertScrollV.Checked;
        _host.Prefs.InvertScrollHorizontal = _invertScrollH.Checked;
    }

    private void ResetAll() {
        var locale = _host.Prefs.Locale;
        _host.Prefs.CopyFrom(new UserPrefs { Locale = locale });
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
        var labels = Labels;
        var rows = UniqueMenuActions()
            .Select(action => (
                labels.MenuRow(action),
                InputChord.FormatList(_host.MenuKeys.Bindings.Where(b => b.Action == action), labels)))
            .ToList();
        foreach (var action in TextEditMap.UniqueActions()) {
            rows.Add((labels.TextRow(action), TextEditMap.FormatList(action, labels)));
        }

        return rows;
    }

    private List<InputAction> UniqueActions() {
        return GameplayBinds.Unique(_host.InputLayout).ToList();
    }

    private List<MenuAction> UniqueMenuActions() {
        return _host.MenuKeys.Bindings.Select(b => b.Action).Distinct().ToList();
    }

    private InputBinding FirstBinding(InputAction action) {
        return _host.InputLayout.Bindings.First(b => b.Action == action);
    }

    private void StartLegendCapture(int row) {
        SelectMouseLegend(row);
        var action = MouseLegendAction(row);
        var list = UniqueActions();
        var index = list.IndexOf(action);
        if (index < 0) {
            return;
        }

        _captureIndex = index;
        _bindCapture.Begin();
        UiNav.KeepVisible(index, ref _bindScroll, BindVisible, list.Count);
    }

    private static InputAction MouseLegendAction(int index) {
        return index switch {
            0 => InputAction.Select,
            1 => InputAction.BoxSelect,
            2 => InputAction.LassoSelect,
            3 => InputAction.Pan,
            _ => InputAction.Zoom
        };
    }

    private string ActionChord(InputAction action) {
        return InputChord.FormatList(GameplayBinds.For(_host.InputLayout, action), Labels);
    }

    private void CaptureGameplay(List<InputAction> actions) {
        if (_captureIndex < 0 || _captureIndex >= actions.Count) {
            _captureIndex = -1;
            return;
        }

        var keys = DeviceInput.Keyboard().GetPressedKeys().Select(k => k.ToString()).ToArray();
        var mouse = DeviceInput.MouseDown();
        var pad = DeviceInput.PadsDown();
        var wheel = DeviceInput.Mouse().ScrollWheelValue;
        var keyboard = DeviceInput.Keyboard();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var status = _bindCapture.Poll(
            keys,
            _prevCapKeys,
            mouse,
            _prevCapMouse,
            pad,
            _prevCapPad,
            ctrl,
            shift,
            alt,
            wheel - _prevCapWheel,
            1f / 60f,
            out var chord);
        _prevCapKeys = keys;
        _prevCapMouse = [.. mouse];
        _prevCapPad = [.. pad];
        _prevCapWheel = wheel;
        if (status == BindCaptureStatus.Cancelled) {
            _captureIndex = -1;
            return;
        }

        if (status != BindCaptureStatus.Captured) {
            return;
        }

        var action = actions[_captureIndex];
        _captureIndex = -1;
        chord.Action = action;
        chord.Contexts = [InputContext.Gameplay];
        if (BindingClash.Reserved(_host.InputLayout, chord)) {
            _host.Modal.Show(
                _host.T("ui.options.bind_reserved_title"),
                _host.T("ui.options.bind_reserved_body", InputChord.Format(chord, Labels)),
                (_host.T("ui.common.close"), _host.DismissModal));
            return;
        }

        var conflicts = BindingClash.RemappableConflicts(_host.InputLayout, chord, action);
        if (conflicts.Count > 0) {
            var owners = string.Join(", ", conflicts.Select(b => GameplayBinds.DisplayName(b.Action, Labels)).Distinct());
            _host.Modal.Show(
                _host.T("ui.options.bind_steal_title"),
                _host.T(
                    "ui.options.bind_steal_body",
                    InputChord.Format(chord, Labels),
                    owners,
                    GameplayBinds.DisplayName(action, Labels)),
                (_host.T("ui.common.no"), _host.DismissModal),
                (_host.T("ui.common.yes"), () => {
                    GameplayBinds.ApplyCapture(_host.InputLayout, action, chord, conflicts);
                    _host.DismissModal();
                }));
            return;
        }

        ApplyCaptured(action, chord);
    }

    private void ApplyCaptured(InputAction action, InputBinding captured) {
        GameplayBinds.ApplyCapture(_host.InputLayout, action, captured);
    }

    private void DrawFixedRows(UiContext context, List<(string Name, string Chord)> rows) {
        for (var i = 0; i < 16; i++) {
            var index = i + _bindScroll;
            if (index >= rows.Count) {
                break;
            }

            var row = BindRow(i);
            var hovered = context.PointerLive && row.Contains(context.Pointer);
            UiDraw.TableRow(context, row, false, hovered);
            UiDraw.Text(context, rows[index].Name, new Vector2(row.X + 12, row.Y + 8), UiTheme.Text, UiType.Caption);
            UiDraw.TextRight(context, rows[index].Chord, new Vector2(row.Right - 12, row.Y + 8), UiTheme.TextMuted, UiType.Caption);
        }

        DrawBindScroll(context, rows.Count);
    }

    private void DrawBindRows(UiContext context, List<(string Name, string Chord)> rows) {
        for (var i = 0; i < BindVisible; i++) {
            var index = i + _bindScroll;
            if (index >= rows.Count) {
                break;
            }

            var row = BindRow(i);
            var focused = _bindSpots[i].Focused;
            var hovered = context.PointerLive && row.Contains(context.Pointer);
            UiDraw.TableRow(context, row, focused, hovered && !focused);

            var label = index == _captureIndex && focused ? _host.T("ui.options.press_key") : rows[index].Chord;
            UiDraw.Text(context, rows[index].Name, new Vector2(row.X + 12, row.Y + 8), UiTheme.Text, UiType.Caption);
            UiDraw.TextRight(context, label, new Vector2(row.Right - 16, row.Y + 8), UiTheme.TextAmber, UiType.Caption);
            if (_tab == 2) {
                UiDraw.Fill(context, new Rectangle(row.X + CommandCol, row.Y + 4, 1, row.Height - 8), UiTheme.Border);
            }
        }

        DrawBindScroll(context, rows.Count);
        _saveBinds.Draw(context);
        _exportBinds.Draw(context);
        _loadBinds.Draw(context);
        _resetBinds.Draw(context);
    }

    private string Chord(InputBinding binding) {
        return InputChord.Format(binding, Labels);
    }

    private void DrawBindScroll(UiContext context, int count) {
        _bindBar.Track = BindScrollTrack();
        _bindBar.Draw(context, _bindScroll, BindVisible, count);
    }

    private void ApplyBindScroll(int count, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _bindBar.Track = BindScrollTrack();
        _bindScroll = _bindBar.Update(_bindScroll, BindVisible, count, input, previousInput);
    }

    private Rectangle BindScrollTrack() {
        var first = BindRow(0);
        var last = BindRow(BindVisible - 1);
        return new Rectangle(
            first.Right + BindBarGap,
            first.Y,
            UiDraw.ScrollWidth,
            Math.Max(1, last.Bottom - first.Y));
    }

    private Rectangle BindRow(int visible) {
        if (_tab == 2) {
            var width = BindPanel.Width - BindPad * 2 - UiDraw.ScrollWidth - BindBarGap;
            return new Rectangle(BindPanel.X + BindPad, 268 + visible * 36, width, 32);
        }

        var menuWidth = 1760 - UiDraw.ScrollWidth - BindBarGap;
        return new Rectangle(80, 230 + visible * 40, menuWidth, 36);
    }

    private const int BindPad = 12;
    private const int BindBarGap = 6;
    private const int CommandCol = 720;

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
