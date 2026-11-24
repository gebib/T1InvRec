using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Chat;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Input;
using T1InvRec.Data.Text;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.HUD;

public enum ChatChannel {
    All,
    Team,
    Clan,
    Friends
}

/// <summary>
///     In-match HUD chat: bottom-left of the world pane, inside the blue scroll limit.
///     Column never exceeds an A4 type width. The sim keeps running; only keys go to the field.
///     Closed overlay is ALL only. Team / clan / friends stay inside the window and blink their tab until seen.
/// </summary>
public sealed class InGameChatController {
    public const float WidthOfScreen = 0.32f;
    public const int BoxLeft = ChatHudPlace.EdgePadDesign;
    public const int BoxBottomPad = ChatHudPlace.EdgePadDesign;
    public const int MaxInputLength = 400;
    public const float IdleHoldSeconds = 8f;
    public const float IdleFadeSeconds = 3.5f;
    public const float TabBlinkHz = 2.5f;
    /// <summary>Blank rows between posts in the open window (idle overlay stays tight).</summary>
    public const int WindowGapLines = 1;

    private readonly List<HudChatEntry> _entries = [];
    private readonly List<string> _display = [];
    private readonly List<IReadOnlyList<UiGlyphRun>> _paints = [];
    private readonly List<float> _fade = [];
    private readonly List<(ChatChannel Channel, Rectangle Bounds)> _tabHits = [];
    private readonly HashSet<ChatChannel> _unread = [];
    private readonly UiTextField _field = new();
    private readonly UiTextPick _log = new();
    private readonly ChatFeedFollow _follow = new();
    private readonly ChatSmileyPicker _smileys = new();
    private readonly UiButton _send = new() {
        UseAtlas = true,
        Style = UiButtonStyle.Compact,
        ActivateOnConfirm = false
    };
    private UiInputSnapshot _previous;
    private KeyboardState _prevKeys;
    private ChatChannel _laidChannel = ChatChannel.All;
    private float _now;

    public InGameChatController() {
        _field.MaxLength = MaxInputLength;
        _field.Wrap = true;
        _field.MinLines = 1;
        _field.MaxLines = 16;
        _field.ExpandSmileys = true;
        _field.Submitted += OnSubmit;
        _send.Clicked += Send;
    }

    public bool Open { get; private set; }

    /// <summary>True after close until Enter is released, so send does not immediately reopen the composer.</summary>
    public bool HoldClosed { get; private set; }

    public ChatChannel Channel { get; private set; } = ChatChannel.All;

    public string SpeakerName { get; set; } = "Player";

    public string SpeakerSystemTag { get; set; } = "";

    public FactionId SpeakerFaction { get; set; } = FactionId.NAAF;

    public int SpeakerRank { get; set; }

    public string SpeakerClan { get; set; } = "";

    public bool ClanmatesInMatch { get; set; }

    public bool FriendsInMatch { get; set; } = true;

    public int ViewWidth { get; set; } = UiContext.DesignWidth;

    public int ViewHeight { get; set; } = UiContext.DesignHeight;

    public float UiScale { get; set; } = 1f;

    public int SidebarWidth { get; set; }

    /// <summary>On-screen blue scroll rect ∩ world pane. Empty means the full world pane.</summary>
    public Rectangle SafeArea { get; set; }

    public Rectangle HitBounds { get; private set; }

    public Rectangle SendBounds { get; private set; }

    public bool BlocksPointer(Point screen) {
        return HitBounds.Width > 0 && HitBounds.Contains(screen);
    }

    public UiTextField Field => _field;

    public IReadOnlyList<string> Lines => _entries.ConvertAll(e => e.Plain);

    public IReadOnlyList<ChatChannel> EntryChannels => _entries.ConvertAll(e => e.Channel);

    public bool HasUnread => _unread.Count > 0;

    public bool HasIdleInk =>
        !Open && (_unread.Count > 0 || _entries.Exists(e => e.Channel == ChatChannel.All && IdleAlpha(e, _now) > 0.02f));

    public bool TeamOnly => Channel == ChatChannel.Team;

    public void OpenAll() {
        OpenChannel(ChatChannel.All);
    }

    public void OpenTeam() {
        OpenChannel(ChatChannel.Team);
    }

    public void OpenChannel(ChatChannel channel) {
        SelectChannel(channel);
        HoldClosed = false;
        if (Open) {
            return;
        }

        Open = true;
        _follow.Reset();
        _field.Text = "";
        _field.Visible = true;
        _field.BeginEdit();
    }

    public void Close() {
        Open = false;
        HoldClosed = true;
        _follow.Reset();
        _log.Doc.ClearSelection();
        _smileys.Open = false;
        _field.EndEdit();
        _field.Focused = false;
        _field.Text = "";
        _field.Visible = false;
    }

    public void ReleaseHoldClosed() {
        HoldClosed = false;
    }

    /// <summary>Same path as Enter in the composer: empty closes, otherwise posts and closes.</summary>
    public void Send() {
        OnSubmit(_field.Text);
    }

    public void Clear() {
        Close();
        HoldClosed = false;
        _entries.Clear();
        _unread.Clear();
        _display.Clear();
        _paints.Clear();
        _fade.Clear();
        _log.SetLines([]);
        _log.ViewStart = 0;
    }

    public bool IsUnread(ChatChannel channel) {
        return _unread.Contains(channel);
    }

    public bool TabBlinks(ChatChannel channel) {
        return IsUnread(channel) && ((int)MathF.Floor(_now * TabBlinkHz) & 1) == 0;
    }

    /// <summary>Inject a line as if it arrived on a channel (tests and later net).</summary>
    public void Receive(ChatChannel channel, string body) {
        var name = string.IsNullOrWhiteSpace(SpeakerName) ? "Player" : SpeakerName.Trim();
        var stamp = ChatLinePaint.Stamp(DateTimeOffset.Now);
        var rank = ChatLinePaint.RankToken(SpeakerFaction, SpeakerRank);
        body = Utf8Text.ClipChat(body).Trim();
        if (body.Length == 0) {
            return;
        }

        _entries.Add(new HudChatEntry {
            Channel = channel,
            Plain = ChatLinePaint.Plain(stamp, rank, SpeakerClan, name, body, SpeakerSystemTag),
            Runs = ChatLinePaint.Match(
                stamp,
                rank,
                ChatLinePaint.RankColor(SpeakerFaction),
                SpeakerClan,
                name,
                body,
                SpeakerSystemTag),
            PostedAt = _now
        });
        MarkUnread(channel);
    }

    public void Update(UiContext context, UiInputSnapshot input) {
        _now = context.MenuTime;
        if (Open) {
            _unread.Remove(Channel);
        }

        Layout(context, gutter: 0);
        RebuildDisplay(context);
        if (Open && UiDraw.Overflows(_display.Count, _log.MaxVisible)) {
            Layout(context, UiDraw.CodeScrollGutter(overflow: true));
            RebuildDisplay(context);
        }

        BindLogScroll();
        _field.Placeholder = UiLocalizationBridge.Get("ui.chat.placeholder");
        _field.Visible = Open;
        _field.Focused = Open;
        _field.DeferClipboardChords = Open && (_log.Hovered || _log.HasSelection || _log.Doc.Armed || _smileys.Hovered);
        if (Open) {
            var viewBefore = _log.ViewStart;
            var pickerAte = _smileys.Update(input, _previous, out var pick);
            if (pick is not null) {
                _field.InsertText(pick.Glyph);
            }

            _send.Visible = SendBounds.Width > 0;
            _send.Bounds = SendBounds;
            _send.Update(context, input, _previous);
            _field.DeferClipboardChords = _field.DeferClipboardChords || _send.Hovered;

            if (pickerAte) {
                FollowLive(input, viewBefore);
            } else if (_send.Hovered) {
                FollowLive(input, viewBefore);
            } else {
                HandlePageScroll(input);
                _log.Update(context, input, _previous);
                FollowLive(input, viewBefore);
                _field.Update(context, input, _previous);
                if (_field.Hovered && input.PrimaryPressed(_previous)) {
                    _log.Doc.ClearSelection();
                }

                HandleTabs(input);
            }
        } else {
            _send.Visible = false;
            _follow.Reset();
            _log.ViewStart = ChatFeedFollow.LiveStart(_log.Doc.Lines.Count, _log.MaxVisible);
            HandleTabs(input);
        }

        _previous = input;
        _prevKeys = DeviceInput.Keyboard();
    }

    public void Draw(UiContext context) {
        if (Open) {
            DrawPlate(context);
        }

        if (Open || _unread.Count > 0) {
            DrawTabs(context);
        }

        _log.DrawLines(context, i => {
            var runs = i < _paints.Count ? _paints[i] : [new UiGlyphRun(_log.Doc.Line(i), UiTheme.Text)];
            if (Open || i >= _fade.Count || _fade[i] >= 0.99f) {
                return runs;
            }

            return runs.Select(run => new UiGlyphRun(run.Text, Fade(run.Color, _fade[i]))).ToList();
        });

        if (Open) {
            _field.Draw(context);
            DrawSend(context);
            _smileys.Draw(context, context.Typeface?.Smileys);
        }
    }

    public void AcceptChar(char c) {
        if (Open) {
            _field.AcceptChar(c);
        }
    }

    public void AcceptString(string text) {
        if (Open) {
            _field.AcceptString(text);
        }
    }

    private void SelectChannel(ChatChannel channel) {
        Channel = Normalize(channel);
        if (Open) {
            _unread.Remove(Channel);
        }
    }

    private void MarkUnread(ChatChannel channel) {
        if (Open && Channel == channel) {
            return;
        }

        if (!Open && channel == ChatChannel.All) {
            return;
        }

        _unread.Add(channel);
    }

    private void HandleTabs(UiInputSnapshot input) {
        var keys = DeviceInput.Keyboard();
        if (Open && keys.IsKeyDown(Keys.Tab) && _prevKeys.IsKeyUp(Keys.Tab)) {
            if (_field.AcceptSmileySuggestion()) {
                return;
            }

            CycleTab(keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift));
            return;
        }

        if (!input.PrimaryPressed(_previous)) {
            return;
        }

        foreach (var (channel, bounds) in _tabHits) {
            if (!bounds.Contains(input.DesignPosition)) {
                continue;
            }

            if (Open) {
                SelectChannel(channel);
            } else {
                OpenChannel(channel);
            }

            return;
        }
    }

    private void CycleTab(bool back) {
        var tabs = VisibleTabs();
        if (tabs.Count == 0) {
            return;
        }

        var i = tabs.IndexOf(Channel);
        if (i < 0) {
            i = 0;
        }

        SelectChannel(tabs[(i + (back ? tabs.Count - 1 : 1)) % tabs.Count]);
    }

    private List<ChatChannel> VisibleTabs() {
        var tabs = new List<ChatChannel> { ChatChannel.All, ChatChannel.Team };
        if (ClanmatesInMatch || !string.IsNullOrWhiteSpace(SpeakerClan)) {
            tabs.Add(ChatChannel.Clan);
        }

        if (FriendsInMatch) {
            tabs.Add(ChatChannel.Friends);
        }

        return tabs;
    }

    private ChatChannel Normalize(ChatChannel channel) {
        var tabs = VisibleTabs();
        return tabs.Contains(channel) ? channel : ChatChannel.All;
    }

    private void OnSubmit(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            Close();
            return;
        }

        Receive(Channel, text);
        Close();
    }

    private void Layout(UiContext context, int gutter) {
        var scale = ChatHudPlace.TypeScale(UiScale);
        var line = UiTypeface.LineBox(scale);
        var pad = ChatHudPlace.Pad(UiScale);
        var inset = ChatHudPlace.TextInset(UiScale);
        var pane = SafeArea.Width >= 64
            ? SafeArea
            : ChatHudPlace.WorldPane(ViewWidth, ViewHeight, SidebarWidth);
        var width = ChatHudPlace.WidthInPane(
            ChatHudPlace.WorldWidth(ViewWidth, SidebarWidth),
            UiScale);
        width = Math.Min(width, Math.Max(1, pane.Width - pad * 2));
        var x = pane.X + pad;
        var bottom = pane.Bottom - pad;
        var minY = pane.Y + pad;
        var gap = ChatHudPlace.Px(8, UiScale);
        var tabH = ChatHudPlace.Px(ChatHudPlace.TabHeightDesign, UiScale);
        _field.Scale = scale;
        var minField = ChatHudPlace.FieldHeight(UiScale);
        var reservedAbove = tabH + gap + (int)MathF.Round(ChatHudPlace.MinLogLines * line);
        var maxFieldH = Math.Max(minField, bottom - minY - reservedAbove);
        var padY = ChatHudPlace.Px(UiTheme.TextFieldPad, UiScale) * 2;
        _field.MaxLines = Math.Max(1, (int)MathF.Floor((maxFieldH - padY) / Math.Max(1f, line)));
        var btn = Open ? minField : 0;
        var sendLabel = SendLabel();
        var sendW = 0;
        if (Open) {
            var sendPad = ChatHudPlace.Px(18, UiScale);
            sendW = Math.Max(
                minField,
                (int)MathF.Ceiling(UiDraw.Measure(context, sendLabel, scale).X) + sendPad);
            sendW = Math.Min(sendW, Math.Max(minField, width / 3));
        }

        var actions = Open ? gap + btn + gap + sendW : 0;
        var fieldW = Open ? Math.Max(minField, width - actions) : width;
        _field.Bounds = new Rectangle(x, 0, fieldW, minField);
        var fieldH = Open ? Math.Clamp(_field.PreferredHeight(context), minField, maxFieldH) : 0;
        var field = Open
            ? new Rectangle(x, bottom - fieldH, fieldW, fieldH)
            : new Rectangle(x, bottom, width, 0);
        _field.Bounds = field;
        var button = Open
            ? new Rectangle(x + fieldW + gap, field.Bottom - btn, btn, btn)
            : Rectangle.Empty;
        SendBounds = Open
            ? new Rectangle(button.Right + gap, field.Bottom - btn, sendW, btn)
            : Rectangle.Empty;
        var panelH = ChatSmileyPicker.PanelHeight(UiScale);
        var panelY = Open ? Math.Max(minY, field.Y - gap - panelH) : 0;
        var panel = Open
            ? new Rectangle(x, panelY, width, Math.Max(1, field.Y - gap - panelY))
            : Rectangle.Empty;
        _smileys.Layout(button, _smileys.Open ? panel : Rectangle.Empty);
        var hostH = pane.Height;
        var logH = ChatHudPlace.LogHeight(hostH, UiScale, Open);
        var logY = Open ? field.Y - gap - logH : bottom - logH;
        if (logY < minY) {
            logH = Math.Max(1, (Open ? field.Y - gap : bottom) - minY);
            logY = minY;
        }

        var logLines = Math.Max(1, UiDraw.VisibleRows(logH, line));
        var log = new Rectangle(x, logY, Math.Max(1, width - Math.Max(0, gutter)), logH);
        _log.Bounds = log;
        _log.Origin = new Vector2(log.X + inset, log.Y);
        _log.Scale = scale;
        _log.LineHeight = line;
        _log.MaxVisible = logLines;
        var platePad = ChatHudPlace.Px(8, UiScale);
        var tabLift = ChatHudPlace.Px(30, UiScale);
        _tabHits.Clear();
        var showTabs = Open || _unread.Count > 0;
        if (showTabs) {
            var tabX = log.X;
            var tabY = log.Y - tabH;
            foreach (var channel in VisibleTabs()) {
                var label = TabLabel(channel);
                var w = Math.Max(
                    ChatHudPlace.Px(48, UiScale),
                    (int)MathF.Ceiling(UiDraw.Measure(context, label, scale).X) + ChatHudPlace.Px(16, UiScale));
                _tabHits.Add((channel, new Rectangle(tabX, tabY, w, tabH)));
                tabX += w + gap;
            }
        }

        if (Open) {
            var hit = new Rectangle(
                x - platePad,
                log.Y - tabLift,
                width + platePad * 2,
                field.Bottom - (log.Y - tabLift) + platePad);
            if (_smileys.Open && _smileys.PanelBounds.Width > 0) {
                hit = Rectangle.Union(hit, Rectangle.Union(_smileys.PanelBounds, _smileys.ButtonBounds));
            } else if (_smileys.ButtonBounds.Width > 0) {
                hit = Rectangle.Union(hit, _smileys.ButtonBounds);
            }

            if (SendBounds.Width > 0) {
                hit = Rectangle.Union(hit, SendBounds);
            }

            HitBounds = hit;
        } else if (_unread.Count > 0 && _tabHits.Count > 0) {
            var first = _tabHits[0].Bounds;
            var last = _tabHits[^1].Bounds;
            HitBounds = Rectangle.Union(first, last);
        } else {
            HitBounds = Rectangle.Empty;
        }

        _log.ScrollChrome = UiDraw.ScrollChrome.Code;
        _log.WheelStep = UiDraw.CodeScrollWheelLines;
        _log.WheelBounds = Open ? HitBounds : Rectangle.Empty;
    }

    private void BindLogScroll() {
        var overflow = Open && UiDraw.Overflows(_log.Doc.Lines.Count, _log.MaxVisible);
        _log.ShowScrollBar = overflow;
        _log.ScrollTrackBounds = overflow
            ? UiDraw.CodeScrollTrack(HitBounds, _log.Bounds.Y, _log.Bounds.Bottom)
            : null;
        if (!overflow) {
            _log.ViewStart = 0;
        }
    }

    private void RebuildDisplay(UiContext context) {
        _display.Clear();
        _paints.Clear();
        _fade.Clear();
        var log = _log.Bounds;
        float Measure(string sample) => UiDraw.Measure(context, sample, _log.Scale).X;
        if (Channel != _laidChannel) {
            _follow.Reset();
            _laidChannel = Channel;
        }

        var posted = false;
        var blocks = new List<(List<string> Lines, List<IReadOnlyList<UiGlyphRun>> Paints, List<float> Fade)>();
        foreach (var entry in _entries) {
            if (!VisibleInLog(entry.Channel)) {
                continue;
            }

            var alpha = Open ? 1f : IdleAlpha(entry, _now);
            if (alpha <= 0.02f) {
                continue;
            }

            if (Open && posted) {
                AddWindowGap();
            }

            posted = true;
            var ink = Math.Max(1, log.Width - ChatHudPlace.TextInset(UiScale) * 2);
            entry.EnsureWrap(ink, Measure);
            if (Open) {
                foreach (var row in entry.Rows) {
                    _display.Add(row.Line);
                    _paints.Add(row.Paint);
                    _fade.Add(alpha);
                }
            } else {
                var block = (
                    Lines: new List<string>(),
                    Paints: new List<IReadOnlyList<UiGlyphRun>>(),
                    Fade: new List<float>());
                foreach (var row in entry.Rows) {
                    block.Lines.Add(row.Line);
                    block.Paints.Add(row.Paint);
                    block.Fade.Add(alpha);
                }

                blocks.Add(block);
            }
        }

        if (!Open) {
            AppendNewestHeads(blocks, _log.MaxVisible);
        }

        _log.SetLines(_display);
    }

    private void AppendNewestHeads(
        List<(List<string> Lines, List<IReadOnlyList<UiGlyphRun>> Paints, List<float> Fade)> blocks,
        int wanted) {
        var keep = new List<(List<string> Lines, List<IReadOnlyList<UiGlyphRun>> Paints, List<float> Fade)>();
        var used = 0;
        for (var i = blocks.Count - 1; i >= 0 && used < wanted; i--) {
            var block = blocks[i];
            var n = Math.Min(block.Lines.Count, wanted - used);
            if (n == block.Lines.Count) {
                keep.Add(block);
            } else {
                keep.Add((
                    block.Lines.GetRange(0, n),
                    block.Paints.GetRange(0, n),
                    block.Fade.GetRange(0, n)));
            }

            used += n;
        }

        keep.Reverse();
        foreach (var block in keep) {
            _display.AddRange(block.Lines);
            _paints.AddRange(block.Paints);
            _fade.AddRange(block.Fade);
        }
    }

    /// <summary>
    ///     Idle overlay keeps the start of each kept post (callsign first), newest first,
    ///     so a max-length wrap does not drop the name.
    /// </summary>
    public static List<string> KeepNewestHeads(IReadOnlyList<IReadOnlyList<string>> posts, int wanted) {
        var keep = new List<IReadOnlyList<string>>();
        var used = 0;
        for (var i = posts.Count - 1; i >= 0 && used < wanted; i--) {
            var post = posts[i];
            var n = Math.Min(post.Count, wanted - used);
            keep.Add(n == post.Count ? post : post.Take(n).ToList());
            used += n;
        }

        keep.Reverse();
        return keep.SelectMany(post => post).ToList();
    }

    private void AddWindowGap() {
        for (var i = 0; i < WindowGapLines; i++) {
            _display.Add("");
            _paints.Add([]);
            _fade.Add(1f);
        }
    }

    /// <summary>Blank line between posts for the scrollable window. Idle overlay does not use this.</summary>
    public static List<string> SeparatePosts(IReadOnlyList<IReadOnlyList<string>> posts) {
        var lines = new List<string>();
        for (var i = 0; i < posts.Count; i++) {
            if (i > 0) {
                for (var g = 0; g < WindowGapLines; g++) {
                    lines.Add("");
                }
            }

            lines.AddRange(posts[i]);
        }

        return lines;
    }

    private bool VisibleInLog(ChatChannel channel) {
        if (!Open) {
            return channel == ChatChannel.All;
        }

        return channel == Channel;
    }

    private void HandlePageScroll(UiInputSnapshot input) {
        var step = 0;
        if (input.PageUpPressed(_previous)) {
            step = -_log.MaxVisible;
        } else if (input.PageDownPressed(_previous)) {
            step = _log.MaxVisible;
        }

        if (step == 0 || _log.Doc.Lines.Count <= _log.MaxVisible) {
            return;
        }

        _log.ViewStart = Math.Clamp(
            _log.ViewStart + step,
            0,
            ChatFeedFollow.LiveStart(_log.Doc.Lines.Count, _log.MaxVisible));
    }

    private void FollowLive(UiInputSnapshot input, int viewBefore) {
        var over = HitBounds.Contains(input.DesignPosition) || _log.BarDragging;
        var wheel = UiNav.Notches(input.WheelDelta) != 0 || UiNav.Notches(input.HorizontalWheelDelta) != 0;
        var hold = _log.BarDragging || _log.HasSelection || (over && input.PrimaryDown);
        var interacted = _log.BarDragging
            || _log.ViewStart != viewBefore
            || (over && (wheel || input.PrimaryDown || input.PrimaryPressed(_previous)));
        var wasPinned = _follow.Pinned;
        _log.ViewStart = _follow.Apply(
            _log.ViewStart,
            _log.Doc.Lines.Count,
            _log.MaxVisible,
            interacted,
            hold,
            _now);
        if (wasPinned && !_follow.Pinned) {
            _log.Doc.ClearSelection();
        }
    }

    private void DrawSend(UiContext context) {
        if (SendBounds.Width <= 0) {
            return;
        }

        _send.Visible = true;
        _send.Bounds = SendBounds;
        _send.Draw(context);
        var label = SendLabel();
        var color = _send.Hovered ? UiTheme.CyanSoft : UiTheme.Text;
        UiDraw.TextCenteredInk(context, label, SendBounds, color, ChatHudPlace.TypeScale(UiScale));
    }

    private static string SendLabel() {
        return UiLocalizationBridge.Get("ui.chat.send").ToUpperInvariant();
    }

    private void DrawPlate(UiContext context) {
        if (HitBounds.Width <= 0) {
            return;
        }

        UiDraw.Fill(context, HitBounds, UiTheme.Panel);
        UiDraw.Border(context, HitBounds, UiTheme.Border);
    }

    private void DrawTabs(UiContext context) {
        var scale = _log.Scale;
        var underline = ChatHudPlace.Px(2, UiScale);
        var inset = ChatHudPlace.Px(8, UiScale);
        foreach (var (channel, bounds) in _tabHits) {
            var on = Open && channel == Channel;
            var unread = _unread.Contains(channel);
            var blink = unread && ((int)MathF.Floor(_now * TabBlinkHz) & 1) == 0;
            var color = on
                ? UiTheme.TabOn
                : blink
                    ? UiTheme.Orange
                    : unread
                        ? UiTheme.CyanSoft
                        : UiTheme.TextMuted;
            UiDraw.Text(
                context,
                TabLabel(channel),
                new Vector2(bounds.X, bounds.Y + ChatHudPlace.Px(4, UiScale)),
                color,
                scale);
            if (on) {
                UiDraw.Fill(
                    context,
                    new Rectangle(bounds.X, bounds.Bottom - ChatHudPlace.Px(4, UiScale), bounds.Width - inset, underline),
                    UiTheme.Orange);
            } else if (unread) {
                UiDraw.Fill(
                    context,
                    new Rectangle(bounds.X, bounds.Bottom - ChatHudPlace.Px(4, UiScale), bounds.Width - inset, underline),
                    blink ? UiTheme.Orange : UiTheme.CyanSoft);
            }
        }
    }

    private static string TabLabel(ChatChannel channel) {
        return channel switch {
            ChatChannel.Team => "TEAM",
            ChatChannel.Clan => "CLAN",
            ChatChannel.Friends => "FRIENDS",
            _ => "ALL"
        };
    }

    private static float IdleAlpha(HudChatEntry entry, float now) {
        var age = now - entry.PostedAt;
        if (age <= IdleHoldSeconds) {
            return 1f;
        }

        var t = (age - IdleHoldSeconds) / IdleFadeSeconds;
        return t >= 1f ? 0f : 1f - t;
    }

    private static Color Fade(Color color, float t) {
        var a = Math.Clamp(t, 0f, 1f);
        return new Color(color.R / 255f * a, color.G / 255f * a, color.B / 255f * a, color.A / 255f * a);
    }

    private sealed class HudChatEntry {
        public ChatChannel Channel { get; init; }
        public required string Plain { get; init; }
        public required IReadOnlyList<UiGlyphRun> Runs { get; init; }
        public float PostedAt { get; init; }
        public int WrapWidth { get; set; } = -1;
        public List<(string Line, IReadOnlyList<UiGlyphRun> Paint)> Rows { get; } = [];

        public void EnsureWrap(int width, Func<string, float> measure) {
            if (WrapWidth == width && Rows.Count > 0) {
                return;
            }

            WrapWidth = width;
            Rows.Clear();
            foreach (var span in UiTextFit.WrapSpans(Plain, Math.Max(8, width), measure)) {
                Rows.Add((Plain.Substring(span.Start, span.Length), ChatLinePaint.Slice(Runs, span.Start, span.Length)));
            }
        }
    }
}
