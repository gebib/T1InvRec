using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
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
    private readonly UiCycleField _frameCap = new();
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
    private readonly UiCycleField _ccRepair = new();
    private readonly UiCycleField _superWeapons = new();
    private readonly UiCycleField _crates = new();
    private readonly UiCycleField _victory = new();
    private readonly UiCycleField _credits = new();
    private readonly UiCycleField _vehicles = new();
    private readonly UiCycleField _infantry = new();
    private readonly UiCycleField _dayNight = new();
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
    private bool _syncing;
    private KeyboardState _prevKeys;

    public OptionsScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _general.Bounds = new Rectangle(64, 168, 200, 40);
        _game.Bounds = new Rectangle(272, 168, 200, 40);
        _controls.Bounds = new Rectangle(480, 168, 220, 40);
        _menu.Bounds = new Rectangle(708, 168, 220, 40);
        _back.Bounds = MenuLayout.CenterColumn(MenuLayout.FooterButtonY());
        _resetAll.Bounds = new Rectangle(80, 900, 360, 44);
        LayoutGeneral();
        LayoutGame();
        _invertScrollV.Bounds = new Rectangle(80, 230, 800, 40);
        _invertScrollH.Bounds = new Rectangle(80, 274, 800, 40);
        _saveBinds.Bounds = new Rectangle(80, 900, 200, 40);
        _exportBinds.Bounds = new Rectangle(300, 900, 200, 40);
        _loadBinds.Bounds = new Rectangle(520, 900, 200, 40);
        _resetBinds.Bounds = new Rectangle(740, 900, 200, 40);
        _confirmYes.Bounds = new Rectangle(700, 520, 220, 48);
        _confirmNo.Bounds = new Rectangle(960, 520, 220, 48);
        _resolution.Options = ["1920x1080", "2560x1440", "3840x2160"];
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
                _bindSpots[i].Clicked += () => _captureIndex = row + _bindScroll;
            }

            WireGeneral();
            WireGame();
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
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var cycled = TryCyclePageTab(input, previousInput);
        _general.Selected = _tab == 0;
        _game.Selected = _tab == 1;
        _controls.Selected = _tab == 2;
        _menu.Selected = _tab == 3;
        _resolution.Label = _host.T("ui.options.resolution");
        _display.Label = _host.T("ui.options.display_mode");
        _vsync.Label = _host.T("ui.options.vsync");
        _frameCap.Label = _host.T("ui.options.framerate_cap");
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
        _ccRepair.Label = _host.T("ui.options.cc_repair");
        _superWeapons.Label = _host.T("ui.options.super_weapons");
        _crates.Label = _host.T("ui.options.supply_crates");
        _victory.Label = _host.T("ui.options.win_condition");
        _credits.Label = _host.T("ui.options.lump_sum");
        _vehicles.Label = _host.T("ui.options.start_vehicles");
        _infantry.Label = _host.T("ui.options.start_infantry");
        _dayNight.Label = _host.T("ui.options.day_night");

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
            FillLocalizedOptions();
            targets.AddRange(GeneralTargets());
        } else if (_tab == 1) {
            FillGameOptions();
            targets.AddRange(GameTargets());
        } else if (_tab == 2) {
            targets.AddRange([_invertScrollV, _invertScrollH, _saveBinds, _exportBinds, _loadBinds, _resetBinds]);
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
                    BindVisible,
                    count,
                    keySteps,
                    out nextIndex,
                    out nextScroll,
                    wrap: false);
            } else if (focusedVisible >= 0 && wheelSteps != 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _bindScroll,
                    BindVisible,
                    count,
                    wheelSteps,
                    out nextIndex,
                    out nextScroll);
            }

            if (stayInList) {
                _bindScroll = nextScroll;
            }

            for (var i = 0; i < BindVisible; i++) {
                var index = i + _bindScroll;
                _bindSpots[i].Bounds = BindRow(i);
                _bindSpots[i].WheelScope = _bindSpots;
                _bindSpots[i].Visible = index < count;
                _bindSpots[i].CaptureVerticalArrows = stayInList;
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
            targets.Add(_resetAll);
            _focus.Set(_host, [.. targets]);
            if (stayInList) {
                _focus.Focus(_menuListSpot);
            }
        }

        if (_tab != 2 && _tab != 3) {
            _focus.Set(_host, [.. targets]);
        }

        _focus.Update(input, previousInput);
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
        } else if (_tab == 2) {
            _invertScrollV.Label = _host.T("ui.options.invert_scroll_vertical");
            _invertScrollH.Label = _host.T("ui.options.invert_scroll_horizontal");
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
            _host.T(_tab == 1 ? "ui.options.game_subtitle" : "ui.options.subtitle"),
            new Vector2(64, 124),
            UiTheme.TextMuted,
            UiType.Body);
        _general.Draw(context);
        _game.Draw(context);
        _controls.Draw(context);
        _menu.Draw(context);
        if (_tab == 0) {
            DrawGeneral(context);
        } else if (_tab == 1) {
            DrawGame(context);
        } else if (_tab == 2) {
            _invertScrollV.Draw(context);
            _invertScrollH.Draw(context);
            UiDraw.Text(context, _host.T("ui.options.invert_scroll_hint"), new Vector2(80, 320), UiTheme.TextMuted, UiType.Caption);
            DrawBindRows(context, UniqueActions().Select(a => (a.ToString(), Chord(FirstBinding(a)))).ToList());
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

    private void LayoutGeneral() {
        _graphicsPreset.Bounds = new Rectangle(LeftX + LeftW - PresetW, HeadY, PresetW, RowH);
        _audioPreset.Bounds = new Rectangle(RightX + RightW - PresetW, HeadY, PresetW, RowH);
        PlaceColumn([
            _resolution, _display, _vsync, _frameCap, _integerScale, _spriteQuality, _lightLimit, _shadowQuality, _gi
        ], LeftX, LeftW, Row0);
        PlaceColumn([
            _master, _sfx, _voice, _music, _ambient, _channels, _drc, _bark
        ], RightX, RightW, Row0);
    }

    private void LayoutGame() {
        _gameSpeed.Bounds = new Rectangle(80, Row0, 1760, 62);
        _gameSpeed.Stops = GameplayOptions.Speeds;
        _gameSpeed.Step = 1;
        _gameSpeed.ShowTicks = true;
        _gameSpeed.FormatValue = v => v > 0 ? "+" + v + "x" : v + "x";
        PlaceColumn([
            _ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight
        ], 80, 1760, Row0 + 70);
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
            _graphicsPreset, _resolution, _display, _vsync, _frameCap, _integerScale, _spriteQuality, _lightLimit,
            _shadowQuality, _gi, _audioPreset, _channels
        ];
    }

    private IEnumerable<UiSlider> GeneralSliders() {
        return [_master, _sfx, _voice, _music, _ambient, _drc, _bark];
    }

    private IUiFocusTarget[] GeneralTargets() {
        return [
            _graphicsPreset, _resolution, _display, _vsync, _frameCap, _integerScale, _spriteQuality, _lightLimit,
            _shadowQuality, _gi, _audioPreset, _master, _sfx, _voice, _music, _ambient, _channels, _drc, _bark
        ];
    }

    private IEnumerable<UiCycleField> GameCycleFields() {
        return [_ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight];
    }

    private IUiFocusTarget[] GameTargets() {
        return [
            _gameSpeed, _ccRepair, _superWeapons, _crates, _victory, _credits, _vehicles, _infantry, _dayNight
        ];
    }

    private bool TryCyclePageTab(UiInputSnapshot input, UiInputSnapshot previous) {
        var next = _tab;
        if (!UiPageTabs.TryCycle(ref next, 4, input, previous)) {
            return false;
        }

        SelectTab(next);
        return true;
    }

    private void SelectTab(int tab) {
        _tab = tab;
        _bindScroll = 0;
        _captureIndex = -1;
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

    private int BindVisible => _tab == 2 ? 13 : 16;

    private void FillGameOptions() {
        _ccRepair.Options = OffOn();
        _superWeapons.Options = SuperWeaponLabels();
        _crates.Options = OffOn();
        _victory.Options = VictoryLabels();
        _credits.Options = GameplayOptions.StartingCredits.Select(CreditLabel).ToArray();
        _vehicles.Options = GameplayOptions.StartingCounts.Select(n => n.ToString()).ToArray();
        _infantry.Options = GameplayOptions.StartingCounts.Select(n => n.ToString()).ToArray();
        _dayNight.Options = DayHourLabels();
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

    private string[] DayHourLabels() {
        return GameplayOptions.DayHours.Select(h =>
            h < 0 ? _host.T("ui.common.off") : h.ToString()).ToArray();
    }

    private void SyncGameFromPrefs() {
        _syncing = true;
        var prefs = _host.Prefs;
        FillGameOptions();
        _gameSpeed.Value = GameplayOptions.ClampSpeed(prefs.DefaultGameSpeed);
        _ccRepair.Index = prefs.CommandCenterRepair ? 1 : 0;
        _superWeapons.Index = GameplayOptions.IndexOf(GameplayOptions.SuperWeaponLevels, prefs.SuperWeapons, 3);
        _crates.Index = prefs.SupplyCrates ? 1 : 0;
        _victory.Index = VictoryIndex(prefs.WinCondition);
        _credits.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCredits, prefs.StartingCredits, 1);
        _vehicles.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCounts, prefs.StartingVehicles, 1);
        _infantry.Index = GameplayOptions.IndexOf(GameplayOptions.StartingCounts, prefs.StartingInfantry, 2);
        _dayNight.Index = GameplayOptions.IndexOf(GameplayOptions.DayHours, prefs.DayNightHour, 3);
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
        prefs.CommandCenterRepair = _ccRepair.Index == 1;
        prefs.SuperWeapons = GameplayOptions.SuperWeaponLevels[Math.Clamp(_superWeapons.Index, 0, 3)];
        prefs.SupplyCrates = _crates.Index == 1;
        prefs.WinCondition = GameplayOptions.Victories[Math.Clamp(_victory.Index, 0, GameplayOptions.Victories.Length - 1)].ToString();
        prefs.StartingCredits = GameplayOptions.StartingCredits[Math.Clamp(_credits.Index, 0, GameplayOptions.StartingCredits.Length - 1)];
        prefs.StartingVehicles = GameplayOptions.StartingCounts[Math.Clamp(_vehicles.Index, 0, GameplayOptions.StartingCounts.Length - 1)];
        prefs.StartingInfantry = GameplayOptions.StartingCounts[Math.Clamp(_infantry.Index, 0, GameplayOptions.StartingCounts.Length - 1)];
        prefs.DayNightHour = GameplayOptions.DayHours[Math.Clamp(_dayNight.Index, 0, GameplayOptions.DayHours.Length - 1)];
    }

    private void WireGame() {
        void Changed() {
            if (_syncing) {
                return;
            }

            WriteGameToPrefs();
        }

        _gameSpeed.Changed += _ => Changed();
        _ccRepair.Changed += _ => Changed();
        _superWeapons.Changed += _ => Changed();
        _crates.Changed += _ => Changed();
        _victory.Changed += _ => Changed();
        _credits.Changed += _ => Changed();
        _vehicles.Changed += _ => Changed();
        _infantry.Changed += _ => Changed();
        _dayNight.Changed += _ => Changed();
    }

    private void DrawGame(UiContext context) {
        UiDraw.Panel(context, new Rectangle(48, 218, 1824, 530), UiTheme.PanelSolid, UiTheme.Border);
        foreach (var field in GameCycleFields()) {
            field.Draw(context);
        }

        _gameSpeed.Draw(context);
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

    private string[] FrameCapLabels() {
        return QualityPresets.FrameCaps.Select(cap =>
            cap <= 0 ? _host.T("ui.options.framerate.unlimited") : cap + " FPS").ToArray();
    }

    private string[] ChannelLabels() {
        return QualityPresets.Channels.Select(n => n.ToString()).ToArray();
    }

    private void FillLocalizedOptions() {
        _graphicsPreset.Options = OverallOptions(_host.Prefs.GraphicsQuality);
        _audioPreset.Options = OverallOptions(_host.Prefs.AudioQuality);
        _display.Options = [_host.T("ui.options.display.window"), _host.T("ui.options.display.fullscreen")];
        _vsync.Options = OnOff();
        _frameCap.Options = FrameCapLabels();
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
        _frameCap.Index = QualityPresets.IndexOf(QualityPresets.FrameCaps, prefs.FrameCap, 1);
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
        prefs.FrameCap = QualityPresets.FrameCaps[_frameCap.Index];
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
        }

        _resolution.Changed += _ => KnobsChanged();
        _display.Changed += _ => KnobsChanged();
        _vsync.Changed += _ => KnobsChanged();
        _frameCap.Changed += _ => KnobsChanged();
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
        for (var i = 0; i < BindVisible; i++) {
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
            UiDraw.TextRight(context, label, new Vector2(row.Right - 12, row.Y + 8), UiTheme.TextAmber, UiType.Caption);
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

    private Rectangle BindRow(int visible) {
        var top = _tab == 2 ? 360 : 230;
        return new Rectangle(80, top + visible * 40, 1760, 36);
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
