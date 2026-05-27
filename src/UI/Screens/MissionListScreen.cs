using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class MissionListScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _missionSpots = Enumerable.Range(0, 4).Select(_ => new UiHotspot()).ToArray();
    private readonly object _missionWheel = new();
    private readonly UiScrollBar _scrollBar = new();
    private readonly MenuHost _host;
    private int _index;
    private int _scroll;
    private bool _wired;

    public MissionListScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _back.Bounds = new Rectangle(780, 980, 360, 52);
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            for (var i = 0; i < _missionSpots.Length; i++) {
                var visible = i;
                _missionSpots[i].Clicked += () => {
                    var list = _host.MissionsFor(_host.CampaignFaction).ToList();
                    var index = visible + _scroll;
                    if (index < 0 || index >= list.Count) {
                        return;
                    }

                    _index = index;
                    TryOpen(list);
                };
            }

            _wired = true;
        }

        _index = 0;
        _scroll = 0;
    }

    public override bool TryEscape() {
        return _focus.TryLeaveScope();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var missions = _host.MissionsFor(_host.CampaignFaction).ToList();
        _scrollBar.Track = ScrollTrack();
        _scroll = _scrollBar.Update(_scroll, _missionSpots.Length, missions.Count, input, previousInput);
        var targets = new List<IUiFocusTarget>();
        for (var i = 0; i < _missionSpots.Length; i++) {
            var index = i + _scroll;
            _missionSpots[i].Bounds = Row(i);
            _missionSpots[i].WheelScope = _missionWheel;
            _missionSpots[i].GroupBounds = new Rectangle(Row(0).X, Row(0).Y, Row(0).Width, Row(3).Bottom - Row(0).Y);
            _missionSpots[i].Visible = index < missions.Count;
            if (_missionSpots[i].Visible) {
                targets.Add(_missionSpots[i]);
            }
        }

        var focusedVisible = -1;
        for (var i = 0; i < _missionSpots.Length; i++) {
            if (_missionSpots[i].Focused) {
                focusedVisible = i;
            }
        }

        var pointerOnList = false;
        for (var i = 0; i < _missionSpots.Length; i++) {
            if (_missionSpots[i].Visible && _missionSpots[i].Bounds.Contains(input.DesignPosition)) {
                pointerOnList = true;
                break;
            }
        }

        var entered = _focus.Entered(_missionWheel);
        var keySteps = entered ? UiNav.ArrowVerticalSteps(input, previousInput) : 0;
        var wheelSteps = pointerOnList ? -UiNav.Notches(input.WheelDelta) : 0;
        if (wheelSteps == 0 && pointerOnList) {
            wheelSteps = UiNav.Notches(input.HorizontalWheelDelta);
        }

        var stayInList = false;
        var nextIndex = _index;
        var nextScroll = _scroll;
        if (focusedVisible >= 0 && keySteps != 0) {
            stayInList = UiNav.TryStepVisible(
                focusedVisible,
                _scroll,
                _missionSpots.Length,
                missions.Count,
                keySteps,
                out nextIndex,
                out nextScroll,
                wrap: false);
        } else if (pointerOnList && wheelSteps != 0) {
            if (entered && focusedVisible >= 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _scroll,
                    _missionSpots.Length,
                    missions.Count,
                    wheelSteps,
                    out nextIndex,
                    out nextScroll);
            } else {
                _scroll = Math.Clamp(_scroll + wheelSteps, 0, Math.Max(0, missions.Count - _missionSpots.Length));
            }
        }

        if (stayInList) {
            _index = nextIndex;
            _scroll = nextScroll;
        }

        for (var i = 0; i < _missionSpots.Length; i++) {
            _missionSpots[i].CaptureVerticalArrows = entered && focusedVisible >= 0 && (stayInList || keySteps == 0);
        }

        targets.Add(_back);
        _focus.Set(_host, [.. targets]);
        if (stayInList) {
            var vis = _index - _scroll;
            if (vis >= 0 && vis < _missionSpots.Length) {
                _focus.Focus(_missionSpots[vis]);
            }
        }

        _focus.Update(input, previousInput, context);
        for (var i = 0; i < _missionSpots.Length; i++) {
            if (_missionSpots[i].Focused) {
                _index = i + _scroll;
            }
        }

        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var accent = UiEmblem.FactionGlow(_host.CampaignFaction);
        UiDraw.Text(context, _host.T("ui.campaign.select_mission"), new Vector2(48, 92), accent, UiType.Title);
        var missions = _host.MissionsFor(_host.CampaignFaction).ToList();
        for (var visible = 0; visible < 4; visible++) {
            var i = visible + _scroll;
            if (i >= missions.Count) {
                break;
            }

            var mission = missions[i];
            var row = Row(visible);
            var locked = !CampaignLocks.MissionUnlocked(_host.Flags, mission.Faction, mission.MissionIndex);
            var on = visible < _missionSpots.Length && _missionSpots[visible].Focused;
            UiDraw.Panel(context, row, UiTheme.PanelSolid, on ? accent : UiTheme.Border);

            var tex = context.MenuContent?.Emblem(mission.Faction, locked, false);
            var thumb = new Rectangle(row.X + 16, row.Y + 16, 140, 140);
            if (tex is not null) {
                context.SpriteBatch.Draw(tex, thumb, Color.White);
            }

            var titleColor = locked ? UiTheme.TextMuted : accent;
            UiDraw.Text(context, _host.T(mission.TitleKey), new Vector2(row.X + 176, row.Y + 28), titleColor, UiType.Label);
            var briefing = _host.T(mission.BriefingKey);
            if (briefing.Length > 140) {
                briefing = briefing[..137] + "...";
            }

            UiDraw.Text(context, briefing, new Vector2(row.X + 176, row.Y + 70), locked ? UiTheme.TextMuted : UiTheme.Text, UiType.Small);
            if (locked) {
                UiDraw.Padlock(context, new Rectangle(thumb.X + 8, thumb.Bottom - 40, 28, 32), UiTheme.TextMuted);
                UiDraw.Text(context, _host.T("ui.campaign.locked_m1"), new Vector2(row.X + 176, row.Y + 128), UiTheme.Red, UiType.Caption);
            }
        }

        var list = new Rectangle(Row(0).X, Row(0).Y, Row(0).Width, Row(3).Bottom - Row(0).Y);
        _scrollBar.Track = ScrollTrack();
        _scrollBar.Draw(context, _scroll, 4, missions.Count);
        _focus.DrawComponentChrome(context);

        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.campaign.title"), _host.T(CampaignLocks.FullNameKey(_host.CampaignFaction)));
    }

    private void TryOpen(List<T1InvRec.Data.Definitions.MissionDef> missions) {
        if (_index < 0 || _index >= missions.Count) {
            return;
        }

        var mission = missions[_index];
        if (CampaignLocks.MissionUnlocked(_host.Flags, mission.Faction, mission.MissionIndex)) {
            _host.OpenBriefing(mission);
        }
    }

    private static Rectangle Row(int visibleIndex) {
        return new Rectangle(220, 160 + visibleIndex * 190, 1480, 176);
    }

    private static Rectangle ScrollTrack() {
        var list = new Rectangle(Row(0).X, Row(0).Y, Row(0).Width, Row(3).Bottom - Row(0).Y);
        return new Rectangle(list.Right + 8, list.Y, UiDraw.ScrollWidth, list.Height);
    }
}
