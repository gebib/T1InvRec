using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class SkirmishScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiCycleField _difficulty = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _load = new();
    private readonly UiCycleField _map = new();
    private readonly UiButton _start = new();
    private readonly UiCycleField _victory = new();
    private readonly UiCycleField _speed = new();
    private readonly UiEmblem[] _emblems = [new(), new(), new()];
    private int _emblem;
    private bool _wired;

    public SkirmishScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _back.Bounds = new Rectangle(620, 900, 280, 52);
        _load.Bounds = new Rectangle(920, 900, 380, 52);
        _start.Bounds = new Rectangle(1320, 900, 280, 52);
        _load.Disabled = true;
        _map.Bounds = new Rectangle(80, 620, 700, 40);
        _victory.Bounds = new Rectangle(80, 670, 700, 40);
        _speed.Bounds = new Rectangle(80, 720, 700, 40);
        _difficulty.Bounds = new Rectangle(80, 770, 700, 40);
        _map.Options = _host.PlayableMaps().Select(m => _host.T(m.DisplayNameKey)).ToList();
        if (_map.Options.Count == 0) {
            _map.Options = [_host.T("map.hilo_bay.name")];
        }

        var maps = _host.PlayableMaps().Select(m => m.Id).ToList();
        var mapIndex = Math.Max(0, maps.IndexOf(_host.Skirmish.MapId));
        _map.Index = mapIndex < 0 ? 0 : mapIndex;
        _victory.Options = [
            _host.T("ui.skirmish.victory.annihilation"),
            _host.T("ui.skirmish.victory.capture_hq"),
            _host.T("ui.skirmish.victory.destroy_hq")
        ];
        _victory.Index = (int)_host.Skirmish.Victory;
        _speed.Options = ["0.5x", "1x", "2x", "4x"];
        _speed.Index = _host.Skirmish.GameSpeed switch { 0.5f => 0, 2f => 2, 4f => 3, _ => 1 };
        _difficulty.Options = AiDifficultyCatalog.All.Select(d => _host.T(AiDifficultyCatalog.NameKey(d))).ToList();
        _difficulty.Index = (int)_host.Skirmish.Slots[1].Difficulty;
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _start.Clicked += Launch;
            _map.Changed += _ => Apply();
            _victory.Changed += _ => Apply();
            _speed.Changed += _ => Apply();
            _difficulty.Changed += _ => Apply();
            _wired = true;
        }

        _emblem = Math.Max(0, Array.IndexOf(CampaignLocks.PlayableEmblems, _host.Skirmish.Slots[0].Faction));
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _load.Text = _host.T("ui.skirmish.load");
        _load.Hint = _host.T("ui.skirmish.load_disabled");
        _start.Text = _host.T("ui.common.start");
        _map.Label = _host.T("ui.skirmish.map");
        _victory.Label = _host.T("ui.skirmish.victory");
        _speed.Label = _host.T("ui.skirmish.speed");
        _difficulty.Label = _host.T("ui.skirmish.difficulty");
        UiFit.Apply(context, _start, _back, _load);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        for (var i = 0; i < 3; i++) {
            _emblems[i].Bounds = EmblemBounds(i);
            _emblems[i].Faction = CampaignLocks.PlayableEmblems[i];
            _emblems[i].Selected = i == _emblem;
            _emblems[i].Update(input);
        }

        _focus.Set(_host, _emblems[0], _emblems[1], _emblems[2], _map, _victory, _speed, _difficulty, _start, _back, _load);
        _focus.Update(input, previousInput);
        for (var i = 0; i < 3; i++) {
            if (_emblems[i].Activated(input, previousInput)) {
                _emblem = i;
                Apply();
            }
        }

        _map.Update(context, input, previousInput);
        _victory.Update(context, input, previousInput);
        _speed.Update(context, input, previousInput);
        _difficulty.Update(context, input, previousInput);
        _start.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
        _load.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.skirmish.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        for (var i = 0; i < 3; i++) {
            _emblems[i].Draw(context);
        }

        DrawSlots(context);
        _map.Draw(context);
        _victory.Draw(context);
        _speed.Draw(context);
        _difficulty.Draw(context);
        _start.Draw(context);
        _back.Draw(context);
        _load.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.skirmish.title"), _host.T(CampaignLocks.FullNameKey(CampaignLocks.PlayableEmblems[_emblem])));
    }

    private void DrawSlots(UiContext context) {
        var panel = new Rectangle(900, 600, 980, 280);
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.skirmish.slots"), new Vector2(panel.X + 16, panel.Y + 10), UiTheme.Orange, UiType.Body);
        for (var i = 0; i < _host.Skirmish.Slots.Count; i++) {
            var slot = _host.Skirmish.Slots[i];
            var y = panel.Y + 44 + i * 28;
            if (y > panel.Bottom - 24) {
                break;
            }

            var kind = slot.Kind switch {
                MatchSlotKind.Human => _host.T("ui.skirmish.slot_human"),
                MatchSlotKind.Ai => _host.T("ui.skirmish.slot_ai"),
                MatchSlotKind.Open => _host.T("ui.skirmish.slot_open"),
                _ => _host.T("ui.skirmish.slot_closed")
            };
            var line = $"{i + 1}  {kind}  {_host.T("ui.skirmish.faction")} {_host.T(CampaignLocks.NameKey(slot.Faction))}  {_host.T("ui.skirmish.team")} {slot.Team}  {_host.T("ui.skirmish.color")} {slot.ColorIndex + 1}";
            UiDraw.Text(context, line, new Vector2(panel.X + 16, y), UiTheme.CyanSoft, UiType.Caption);
        }
    }

    private void Apply() {
        var maps = _host.PlayableMaps().ToList();
        if (maps.Count > 0) {
            _host.Skirmish.MapId = maps[Math.Clamp(_map.Index, 0, maps.Count - 1)].Id;
        }

        _host.Skirmish.Victory = (VictoryCondition)Math.Clamp(_victory.Index, 0, 2);
        _host.Skirmish.GameSpeed = _speed.Index switch { 0 => 0.5f, 2 => 2f, 3 => 4f, _ => 1f };
        _host.Skirmish.Slots[0].Faction = CampaignLocks.PlayableEmblems[_emblem];
        _host.Skirmish.Slots[0].Kind = MatchSlotKind.Human;
        _host.Skirmish.Slots[1].Kind = MatchSlotKind.Ai;
        _host.Skirmish.Slots[1].Faction = MatchSetup.OpponentOf(_host.Skirmish.Slots[0].Faction);
        _host.Skirmish.Slots[1].Difficulty = (AiDifficulty)Math.Clamp(_difficulty.Index, 0, AiDifficultyCatalog.All.Count - 1);
        _host.Skirmish.Kind = MatchKind.Skirmish;
    }

    private void Launch() {
        Apply();
        _host.Launch(_host.Skirmish);
    }

    private static Rectangle EmblemBounds(int index) {
        const int size = 220;
        const int gap = 70;
        var start = (UiContext.DesignWidth - (size * 3 + gap * 2)) / 2;
        return new Rectangle(start + index * (size + gap), 140, size, size);
    }
}
