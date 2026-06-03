using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.Data.Layout;

namespace T1InvRec.UI.Core;

/// <summary>
///     Shared draw/input state for all player-facing UI screens and widgets.
///     Layout coordinates use a 1920×1080 design space that stays 1:1 pixels when the window is larger
///     and is centered in the client area. <see cref="Scale" /> is 1 except as a fallback below the minimum.
/// </summary>
public sealed class UiContext {
    public const int DesignWidth = LetterboxMath.DesignWidth;
    public const int DesignHeight = LetterboxMath.DesignHeight;
    private const float DoubleClickSeconds = 0.4f;
    private const int DoubleClickPixels = 16;

    public UiContext(
        GraphicsDevice graphicsDevice,
        SpriteBatch spriteBatch,
        SpriteFont font,
        Texture2D pixel,
        Effect? sdfEffect = null,
        UiTypeface? typeface = null) {
        Manager = new UiManager(graphicsDevice, spriteBatch, font, pixel, sdfEffect);
        GraphicsDevice = graphicsDevice;
        SpriteBatch = spriteBatch;
        Font = font;
        Pixel = pixel;
        Typeface = typeface;
    }

    public UiManager Manager { get; }
    public GraphicsDevice GraphicsDevice { get; }
    public SpriteBatch SpriteBatch { get; }
    public SpriteFont Font { get; }
    public UiTypeface? Typeface { get; }
    public Texture2D Pixel { get; }
    public UiContent? MenuContent { get; set; }
    public MenuKeyLayout? MenuKeys { get; set; }
    public bool Typing { get; set; }
    public bool InvertScrollVertical { get; set; }
    public bool InvertScrollHorizontal { get; set; }
    public float MenuTime { get; set; }
    public Action<string>? PlayMenuSfx { get; set; }
    public UiHoverSfx HoverSfx { get; } = new();
    public Point Pointer { get; private set; }
    public bool PointerLive { get; private set; } = true;
    private UiInputSnapshot _lastInput;
    private bool _pointerLive = true;
    private Point _pointerAnchor;
    private int _wheelValue;
    private int _horizontalWheelValue;
    private bool _wheelPrimed;
    private float _lastCaptureTime = -1f;
    private readonly HoldRepeat _repeatUp = new();
    private readonly HoldRepeat _repeatDown = new();
    private readonly HoldRepeat _repeatLeft = new();
    private readonly HoldRepeat _repeatRight = new();
    private readonly HoldRepeat _repeatTab = new();
    private readonly HoldRepeat _repeatFocusPrev = new();
    private readonly HoldRepeat _repeatPageUp = new();
    private readonly HoldRepeat _repeatPageDown = new();
    private readonly HoldRepeat _repeatNextTab = new();
    private readonly HoldRepeat _repeatPrevTab = new();
    private bool _primaryWasDown;
    private float _lastClickTime = -1f;
    private Point _lastClickPos;

    public float Scale { get; private set; } = 1f;
    public Point DesignOffset { get; private set; }

    public void BeginFrame(SamplerState? sampler = null, bool screenSpace = false) {
        var viewport = GraphicsDevice.Viewport;
        if (screenSpace) {
            Scale = 1f;
            DesignOffset = Point.Zero;
        } else {
            var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
            Scale = fit.Scale;
            DesignOffset = new Point(fit.OffsetX, fit.OffsetY);
        }

        var transform = Manager.DesignTransform(Scale, DesignOffset);
        if (sampler is null || ReferenceEquals(sampler, UiBatch.Sampler)) {
            UiBatch.Begin(SpriteBatch, transform);
            return;
        }

        SpriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            sampler,
            transformMatrix: transform);
    }

    public void EndFrame() {
        SpriteBatch.End();
    }

    public Rectangle ToDesign(Rectangle screenBounds) {
        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var (x, y) = fit.ScreenToDesign(screenBounds.X, screenBounds.Y);
        var (x2, y2) = fit.ScreenToDesign(screenBounds.Right, screenBounds.Bottom);
        return new Rectangle(x, y, Math.Max(0, x2 - x), Math.Max(0, y2 - y));
    }

    public Point ReadDesignPointer() {
        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var mouse = DeviceInput.Mouse();
        var (dx, dy) = fit.ScreenToDesign(mouse.X, mouse.Y);
        return new Point(dx, dy);
    }

    public UiInputSnapshot CaptureInput(bool screenSpace = false) {
        if (!InputListen.WindowActive) {
            return CaptureIdle();
        }

        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var mouse = DeviceInput.Mouse();
        var keys = DeviceInput.Keyboard();
        Point pos;
        if (screenSpace) {
            pos = new Point(mouse.X, mouse.Y);
        } else {
            var (dx, dy) = fit.ScreenToDesign(mouse.X, mouse.Y);
            pos = new Point(dx, dy);
        }
        var wheel = mouse.ScrollWheelValue;
        var horizontalWheel = mouse.HorizontalScrollWheelValue;
        var wheelDelta = 0;
        var horizontalWheelDelta = 0;
        if (!_wheelPrimed) {
            _wheelValue = wheel;
            _horizontalWheelValue = horizontalWheel;
            _wheelPrimed = true;
        } else {
            wheelDelta = wheel - _wheelValue;
            horizontalWheelDelta = horizontalWheel - _horizontalWheelValue;
            _wheelValue = wheel;
            _horizontalWheelValue = horizontalWheel;
        }

        if (InvertScrollVertical) {
            wheelDelta = -wheelDelta;
        }

        if (!InvertScrollHorizontal) {
            horizontalWheelDelta = -horizontalWheelDelta;
        }

        var primary = mouse.LeftButton == ButtonState.Pressed;
        var pressed = primary && !_primaryWasDown;
        var doubleClick = false;
        if (pressed) {
            var dt = MenuTime - _lastClickTime;
            var dist = Math.Abs(pos.X - _lastClickPos.X) + Math.Abs(pos.Y - _lastClickPos.Y);
            doubleClick = _lastClickTime >= 0 && dt <= DoubleClickSeconds && dist <= DoubleClickPixels;
            _lastClickTime = MenuTime;
            _lastClickPos = pos;
        }

        _primaryWasDown = primary;
        Pointer = pos;
        var pressedNames = keys.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
        var shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        var alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
        var nav = MenuMatcher.Read(MenuKeys ?? DefaultMenuLayout.Create(), pressedNames, ctrl, shift, alt);
        if (Typing) {
            var enter = keys.IsKeyDown(Keys.Enter);
            nav = new MenuNavHeld(
                Confirm: nav.Confirm && enter,
                FocusNext: nav.FocusNext,
                FocusPrev: nav.FocusPrev,
                CloseTab: nav.CloseTab,
                ReopenTab: nav.ReopenTab,
                NextTab: nav.NextTab,
                PrevTab: nav.PrevTab);
        }

        var captureDt = _lastCaptureTime < 0f ? 0f : Math.Max(0f, MenuTime - _lastCaptureTime);
        _lastCaptureTime = MenuTime;
        var repeat = UiNavRepeat.None;
        if (_repeatUp.Extra(nav.Up, captureDt) > 0) {
            repeat |= UiNavRepeat.Up;
        }

        if (_repeatDown.Extra(nav.Down, captureDt) > 0) {
            repeat |= UiNavRepeat.Down;
        }

        if (_repeatLeft.Extra(nav.Left, captureDt) > 0) {
            repeat |= UiNavRepeat.Left;
        }

        if (_repeatRight.Extra(nav.Right, captureDt) > 0) {
            repeat |= UiNavRepeat.Right;
        }

        if (_repeatTab.Extra(nav.FocusNext, captureDt) > 0) {
            repeat |= UiNavRepeat.Tab;
        }

        if (_repeatFocusPrev.Extra(nav.FocusPrev, captureDt) > 0) {
            repeat |= UiNavRepeat.FocusPrev;
        }

        if (_repeatPageUp.Extra(nav.PageUp, captureDt) > 0) {
            repeat |= UiNavRepeat.PageUp;
        }

        if (_repeatPageDown.Extra(nav.PageDown, captureDt) > 0) {
            repeat |= UiNavRepeat.PageDown;
        }

        if (_repeatNextTab.Extra(nav.NextTab, captureDt) > 0) {
            repeat |= UiNavRepeat.NextTab;
        }

        if (_repeatPrevTab.Extra(nav.PrevTab, captureDt) > 0) {
            repeat |= UiNavRepeat.PrevTab;
        }

        var snapshot = new UiInputSnapshot(
            pos,
            primary,
            nav.Confirm,
            nav.Up,
            nav.Down,
            nav.Left,
            nav.Right,
            wheelDelta,
            mouse.RightButton == ButtonState.Pressed,
            mouse.MiddleButton == ButtonState.Pressed,
            nav.FocusNext,
            nav.FocusPrev,
            nav.CloseTab,
            nav.ReopenTab,
            nav.NextTab,
            nav.PrevTab,
            nav.Refresh,
            nav.NewItem,
            nav.Delete,
            nav.Home,
            nav.End,
            doubleClick,
            nav.EditCell,
            nav.OpenList,
            nav.SelectRow,
            nav.PageUp,
            nav.PageDown,
            nav.JumpStart,
            nav.JumpEnd,
            horizontalWheelDelta,
            repeat);
        _pointerLive = UiNav.NextPointerLive(_pointerLive, snapshot, _lastInput, ref _pointerAnchor);
        PointerLive = _pointerLive;
        snapshot = snapshot with { PointerLive = _pointerLive };
        _lastInput = snapshot;
        return snapshot;
    }

    public void PlayHoverSfx(object identity) {
        if (HoverSfx.ShouldPlay(identity, _lastInput.DesignPosition)) {
            PlayMenuSfx?.Invoke("ui_hover");
        }
    }

    public void PlayClickSfx() {
        PlayMenuSfx?.Invoke("click");
        HoverSfx.SuppressUntilPointerMoves(_lastInput.DesignPosition);
    }

    public void ResetHoverSfx() {
        HoverSfx.Reset();
        HoverSfx.SuppressUntilPointerMoves(_lastInput.DesignPosition);
    }

    private UiInputSnapshot CaptureIdle() {
        var mouse = Mouse.GetState();
        _wheelValue = mouse.ScrollWheelValue;
        _horizontalWheelValue = mouse.HorizontalScrollWheelValue;
        _wheelPrimed = true;
        _primaryWasDown = false;
        _repeatUp.Reset();
        _repeatDown.Reset();
        _repeatLeft.Reset();
        _repeatRight.Reset();
        _repeatTab.Reset();
        _repeatFocusPrev.Reset();
        _repeatPageUp.Reset();
        _repeatPageDown.Reset();
        _repeatNextTab.Reset();
        _repeatPrevTab.Reset();
        var idle = new UiInputSnapshot(Pointer, false, PointerLive: _pointerLive);
        _lastInput = idle;
        return idle;
    }
}

public readonly record struct UiInputSnapshot(
    Point DesignPosition,
    bool PrimaryDown,
    bool ConfirmDown = false,
    bool UpDown = false,
    bool DownDown = false,
    bool LeftDown = false,
    bool RightDown = false,
    int WheelDelta = 0,
    bool SecondaryDown = false,
    bool MiddleDown = false,
    bool TabDown = false,
    bool FocusPrevDown = false,
    bool CloseTabDown = false,
    bool ReopenTabDown = false,
    bool NextTabDown = false,
    bool PrevTabDown = false,
    bool RefreshDown = false,
    bool NewDown = false,
    bool DeleteDown = false,
    bool HomeDown = false,
    bool EndDown = false,
    bool DoubleClick = false,
    bool EditCellDown = false,
    bool OpenListDown = false,
    bool SelectRowDown = false,
    bool PageUpDown = false,
    bool PageDownDown = false,
    bool JumpStartDown = false,
    bool JumpEndDown = false,
    int HorizontalWheelDelta = 0,
    UiNavRepeat Repeat = UiNavRepeat.None,
    bool PointerLive = true) {
    public bool PointerOver(Rectangle bounds) {
        return PointerLive && bounds.Contains(DesignPosition);
    }
    public bool PrimaryPressed(UiInputSnapshot previous) {
        return PrimaryDown && !previous.PrimaryDown;
    }

    public bool SecondaryPressed(UiInputSnapshot previous) {
        return SecondaryDown && !previous.SecondaryDown;
    }

    public bool MiddlePressed(UiInputSnapshot previous) {
        return MiddleDown && !previous.MiddleDown;
    }

    public bool ActivatePressed(UiInputSnapshot previous) {
        return ConfirmPressed(previous) || MiddlePressed(previous);
    }

    public bool ConfirmPressed(UiInputSnapshot previous) {
        return ConfirmDown && !previous.ConfirmDown;
    }

    public bool UpPressed(UiInputSnapshot previous) {
        return Edge(UpDown, previous.UpDown) || Repeat.Has(UiNavRepeat.Up);
    }

    public bool DownPressed(UiInputSnapshot previous) {
        return Edge(DownDown, previous.DownDown) || Repeat.Has(UiNavRepeat.Down);
    }

    public bool LeftPressed(UiInputSnapshot previous) {
        return Edge(LeftDown, previous.LeftDown) || Repeat.Has(UiNavRepeat.Left);
    }

    public bool RightPressed(UiInputSnapshot previous) {
        return Edge(RightDown, previous.RightDown) || Repeat.Has(UiNavRepeat.Right);
    }

    public bool TabPressed(UiInputSnapshot previous) {
        return Edge(TabDown, previous.TabDown) || Repeat.Has(UiNavRepeat.Tab);
    }

    public bool FocusPrevPressed(UiInputSnapshot previous) {
        return Edge(FocusPrevDown, previous.FocusPrevDown) || Repeat.Has(UiNavRepeat.FocusPrev);
    }

    public bool CloseTabPressed(UiInputSnapshot previous) {
        return CloseTabDown && !previous.CloseTabDown;
    }

    public bool ReopenTabPressed(UiInputSnapshot previous) {
        return ReopenTabDown && !previous.ReopenTabDown;
    }

    public bool NextTabPressed(UiInputSnapshot previous) {
        return Edge(NextTabDown, previous.NextTabDown) || Repeat.Has(UiNavRepeat.NextTab);
    }

    public bool PrevTabPressed(UiInputSnapshot previous) {
        return Edge(PrevTabDown, previous.PrevTabDown) || Repeat.Has(UiNavRepeat.PrevTab);
    }

    public bool RefreshPressed(UiInputSnapshot previous) {
        return RefreshDown && !previous.RefreshDown;
    }

    public bool NewPressed(UiInputSnapshot previous) {
        return NewDown && !previous.NewDown;
    }

    public bool DeletePressed(UiInputSnapshot previous) {
        return DeleteDown && !previous.DeleteDown;
    }

    public bool HomePressed(UiInputSnapshot previous) {
        return HomeDown && !previous.HomeDown;
    }

    public bool EndPressed(UiInputSnapshot previous) {
        return EndDown && !previous.EndDown;
    }

    public bool EditCellPressed(UiInputSnapshot previous) {
        return EditCellDown && !previous.EditCellDown;
    }

    public bool OpenListPressed(UiInputSnapshot previous) {
        return OpenListDown && !previous.OpenListDown;
    }

    public bool SelectRowPressed(UiInputSnapshot previous) {
        return SelectRowDown && !previous.SelectRowDown;
    }

    public bool PageUpPressed(UiInputSnapshot previous) {
        return Edge(PageUpDown, previous.PageUpDown) || Repeat.Has(UiNavRepeat.PageUp);
    }

    public bool PageDownPressed(UiInputSnapshot previous) {
        return Edge(PageDownDown, previous.PageDownDown) || Repeat.Has(UiNavRepeat.PageDown);
    }

    public bool JumpStartPressed(UiInputSnapshot previous) {
        return JumpStartDown && !previous.JumpStartDown;
    }

    public bool JumpEndPressed(UiInputSnapshot previous) {
        return JumpEndDown && !previous.JumpEndDown;
    }

    private static bool Edge(bool down, bool previousDown) {
        return down && !previousDown;
    }
}

[Flags]
public enum UiNavRepeat {
    None = 0,
    Up = 1,
    Down = 2,
    Left = 4,
    Right = 8,
    Tab = 16,
    FocusPrev = 32,
    PageUp = 64,
    PageDown = 128,
    NextTab = 256,
    PrevTab = 512
}

public static class UiNavRepeatExtensions {
    public static bool Has(this UiNavRepeat flags, UiNavRepeat bit) {
        return (flags & bit) != 0;
    }
}

