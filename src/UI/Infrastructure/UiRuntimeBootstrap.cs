using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Layout;
using T1InvRec.Data.Loading;
using T1InvRec.UI.Core;
using T1InvRec.UI.HUD;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Screens;

namespace T1InvRec.UI.Infrastructure;

/// <summary>
///     Boots the custom MonoGame player UI stack (screens, widgets, localization bridge).
/// </summary>
public sealed class UiRuntimeBootstrap : IDisposable {
    private UiContext? _context;
    private UiInputSnapshot _pausePrevious;

    public UiScreenManager Screens { get; } = new();
    public UiContent Content { get; } = new();
    public MenuHost? Host { get; private set; }
    public PauseMenuScreen? Pause { get; private set; }

    public void Initialize(
        GraphicsDevice graphicsDevice,
        SpriteBatch spriteBatch,
        SpriteFont font,
        Texture2D pixel,
        Effect? sdfEffect = null,
        UiTypeface? typeface = null) {
        _context = new UiContext(graphicsDevice, spriteBatch, font, pixel, sdfEffect, typeface);
        Content.Load(graphicsDevice);
        _context.MenuContent = Content;
        Host = new MenuHost(Screens, Content);
        Pause = new PauseMenuScreen(Host);
        Screens.PreUpdate = (ctx, input, prev) => Host.HandleOverlays(ctx, input, prev);
        Screens.AfterDraw = ctx => Host.DrawOverlays(ctx);
    }

    public void LoadPrimaryScreen() {
        Host?.OpenRoot();
    }

    public void Update(GameTime gameTime) {
        if (_context is null || Host is null) {
            return;
        }

        Host.Tick(gameTime);
        _context.MenuTime = Host.Time;
        _context.PlayMenuSfx = Host.Audio.PlaySfx;
        _context.MenuContent = Content;
        _context.MenuKeys = Host.MenuKeys;
        _context.Typing = Host.FocusedField is { Editing: true };
        _context.InvertScrollVertical = Host.Prefs.InvertScrollVertical;
        _context.InvertScrollHorizontal = Host.Prefs.InvertScrollHorizontal;
        Screens.Update(_context);
    }

    public void Draw() {
        if (_context is null) {
            return;
        }

        _context.MenuContent = Content;
        Screens.Draw(_context);
    }

    /// <summary>
    ///     Layer under the 1920×1080 plate: native still today, full-viewport 3D later.
    /// </summary>
    public void DrawMenuEnvironment() {
        if (_context is null || Content.WindowBackdrop is null) {
            return;
        }

        var vp = _context.GraphicsDevice.Viewport;
        MenuEnvironment.DrawStill(_context.SpriteBatch, Content.WindowBackdrop, vp.Width, vp.Height);
    }

    public void UpdatePause(GameTime gameTime) {
        if (_context is null || Pause is null || Host is null) {
            return;
        }

        Host.Tick(gameTime);
        _context.PlayMenuSfx = Host.Audio.PlaySfx;
        _context.MenuContent = Content;
        _context.MenuKeys = Host.MenuKeys;
        _context.Typing = Host.FocusedField is { Editing: true };
        _context.InvertScrollVertical = Host.Prefs.InvertScrollVertical;
        _context.InvertScrollHorizontal = Host.Prefs.InvertScrollHorizontal;
        var input = _context.CaptureInput();
        if (Host.HandleOverlays(_context, input, _pausePrevious)) {
            _pausePrevious = input;
            return;
        }

        Pause.Update(_context, input, _pausePrevious);
        _pausePrevious = input;
    }

    public void DrawPause() {
        if (_context is null || Pause is null) {
            return;
        }

        _context.BeginFrame();
        Pause.Draw(_context);
        Host?.DrawOverlays(_context);
        _context.EndFrame();
    }

    public bool TryBack() {
        return Host?.TryBack() == true;
    }

    public bool TryPauseBack() {
        return Pause?.TryBack() == true;
    }

    public bool TryPauseForward() {
        return Pause?.TryForward() == true;
    }

    public void EnterPause() {
        Pause?.OnEnter();
    }

    public void ExitPause() {
        Pause?.OnExit();
    }

    public void OpenCredits() {
        Host?.OpenCredits();
    }

    public Point DesignPointer() {
        return _context?.ReadDesignPointer() ?? default;
    }

    /// <summary>
    ///     Client area in 1920×1080 design units. Wider windows extend past the centered plate.
    /// </summary>
    public Rectangle DesignWorkArea() {
        if (_context is null) {
            return new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight);
        }

        var viewport = _context.GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var (x, y, width, height) = fit.DesignWorkArea();
        return new Rectangle(x, y, width, height);
    }

    public void UpdateInGameChat(
        InGameChatController chat,
        GameTime gameTime,
        FactionId faction,
        int viewWidth,
        int viewHeight,
        float uiScale,
        int sidebarWidth,
        Rectangle safeArea,
        TacticalMarkComposer? marks = null) {
        if (_context is null || Host is null) {
            return;
        }

        var name = Host.Prefs.GameNickname;
        if (string.IsNullOrWhiteSpace(name)) {
            name = Host.Studio?.Profile.Nickname ?? "Player";
        }

        chat.SpeakerName = name.Trim();
        chat.SpeakerSystemTag = Host.Prefs.HideSystemRank
            ? ""
            : Host.SystemRank?.Tag ?? Host.Studio?.Profile.SystemRankTag ?? "";
        chat.SpeakerFaction = faction == FactionId.None ? FactionId.NAAF : faction;
        chat.SpeakerRank = Host.Studio?.Profile.RankLevel ?? Host.Prefs.RankLevel;
        chat.SpeakerClan = Host.Studio?.Profile.ClanTag ?? "";
        chat.ViewWidth = viewWidth;
        chat.ViewHeight = viewHeight;
        chat.UiScale = uiScale;
        chat.SidebarWidth = sidebarWidth;
        chat.SafeArea = safeArea;
        _context.MenuTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
        _context.Typing = chat.Open || (marks?.Open ?? false);
        var input = _context.CaptureInput(screenSpace: true);
        chat.Update(_context, input);
        marks?.Update(_context, input);
    }

    public void DrawInGameChat(InGameChatController chat, TacticalMarkComposer? marks = null) {
        if (_context is null) {
            return;
        }

        if (chat.Open || chat.HasIdleInk) {
            DrawOverlay(chat.Draw, screenSpace: true);
        }

        if (marks is { Open: true }) {
            DrawOverlay(marks.Draw, screenSpace: true);
        }
    }

    public void DrawOverlay(Action<UiContext> draw, SamplerState? sampler = null, bool screenSpace = false) {
        if (_context is null) {
            return;
        }

        _context.BeginFrame(sampler, screenSpace);
        draw(_context);
        _context.EndFrame();
    }

    public void Dispose() {
        Content.Dispose();
        _context?.Typeface?.Dispose();
    }
}
