using System.Diagnostics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Backend.Api;
using T1InvRec.Client.Debug;
using T1InvRec.Client.Gameplay;
using T1InvRec.Client.Input;
using T1InvRec.Client.Saving;
using T1InvRec.Client.Services;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Input;
using T1InvRec.Data.Layout;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Prefs;
using T1InvRec.Data.Replays;
using T1InvRec.Platform.Interfaces;
using T1InvRec.Platform.Online;
using T1InvRec.Render;
using T1InvRec.Render.Instancing;
using T1InvRec.Render.Shaders;
using T1InvRec.UI.Core;
using T1InvRec.UI.HUD;
using T1InvRec.UI.ImGui;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Screens;

namespace T1InvRec.Client;

public class Game1 : Game {
    private readonly ClientLaunchOptions _launch;
    private readonly ImGuiHost _editor = new();
    private readonly GraphicsDeviceManager _graphics;
    private readonly ClientShell _shell = new();
    private readonly UiRuntimeBootstrap _ui = new();
    private BackendApiClient? _backend;
    private CampaignProgressStore _campaign = null!;
#if T1_DEVTOOLS
    private DebugSessionPrefsStore _debugPrefs = null!;
    private DebugCommandHistoryStore _debugHistory = null!;
#endif
    private CodeFont? _codeFont;
    private DisplayPolicy _display = null!;
    private InputMap _input = null!;
    private DataPack? _pack;
    private Texture2D _pixel = null!;
    private readonly MatchPlay _match = new();
    private readonly PlayDebugOverlay _debugHud = new();
    private UserPreferencesStore _prefs = null!;
    private HardwareProfileStore _hardwareStore = null!;
    private HardwareProfile _hardware = new();
    private SpriteBatch _spriteBatch = null!;
    private StudioMenuClient? _studio;
    private IAccountService _steam = null!;
    private OnlineSessionAdapter _steamSession = null!;
    private Texture2D? _steamAvatar;
    private readonly ClientDevTools _dev = new();
    private readonly InGameChatController _chat = new();
#if T1_DEVTOOLS
    private bool _hpDebugWasOn;
#endif
    private readonly RtsCursor _shellCursor = new();
    private Dictionary<string, Texture2D> _cursorTextures = new(StringComparer.OrdinalIgnoreCase);
    private SpriteFont _uiFont = null!;
    private bool _leaveBattlePending;

    public Game1() : this(ClientLaunchOptions.Parse([])) {
    }

    public Game1(ClientLaunchOptions launch) {
        _launch = launch;
        _graphics = new GraphicsDeviceManager(this);
        _graphics.GraphicsProfile = GraphicsProfile.HiDef;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = false;
        _graphics.PreferMultiSampling = true;
        _graphics.PreparingDeviceSettings += (_, e) => {
            e.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 4;
        };
        _graphics.SynchronizeWithVerticalRetrace = false;
        _display = new DisplayPolicy(this, _graphics);
        _display.ApplyLaunch();
        _display.ResolutionChanged += OnResolutionChanged;
    }

    protected override void Initialize() {
        LocalizationBootstrap.Initialize("content/T1InvRec/Localization");
        UiLocalizationBridge.Initialize(LocalizationBootstrap.Service);
        _input = new InputMap(InputLayoutStore.LoadOrCreate());
        _campaign = CampaignProgressStore.LoadOrCreate();
        _prefs = UserPreferencesStore.LoadOrCreate();
        _hardwareStore = HardwareProfileStore.LoadOrCreate();
#if T1_DEVTOOLS
        _debugPrefs = DebugSessionPrefsStore.LoadOrCreate();
        _debugHistory = DebugCommandHistoryStore.LoadOrCreate();
#endif
        var native = DisplayPolicy.NativeDesktopSize(Window.Handle);
        var recommended = DisplayResolutions.Recommend(native.Width, native.Height);
        if (_prefs.CreatedNew) {
            QualityPresets.ApplyGraphics(_prefs.Prefs, QualityPresets.Medium);
            _prefs.Prefs.Resolution = recommended;
            _prefs.Save();
        }
        _steam = PlatformBootstrap.CreateAccountService();
        if (_steam is DevAccountService fake) {
            fake.ApplyClaim(fake.GetSteamId64(), fake.GetDisplayName(), DevAccountService.UniqueDeviceId());
        }

        _steamSession = new OnlineSessionAdapter(_steam);
        UiLocalizationBridge.TrySetLocale(_prefs.Prefs.Locale);
        LoadDataPack();
#if T1_DEVTOOLS
        _dev.Attach(CreateStudio());
        _hpDebugWasOn = RtsProfiler.IsTrackingActive;
#else
        _dev.InitShip(
            ReadVersion(),
            _pack?.DataHash ?? "",
            _pack?.SimulationHash ?? "",
            _prefs.Prefs.FogOfWar,
            _campaign.UnlockCampaigns);
#endif
        ApplyInputBase();
        _backend = BackendApiClient.FromConfig();
        _studio = new StudioMenuClient(_backend);
        Window.TextInput += OnWindowTextInput;
        SdlTextInput.Start();
        base.Initialize();
        _display.ApplyOsMinimumSize();
    }

    protected override void LoadContent() {
        CollectHardware();
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _uiFont = Content.Load<SpriteFont>("UI/UiMain");
        _uiFont.DefaultCharacter = ' ';
        _pixel = UiPixel.Create(GraphicsDevice);
        _codeFont = CodeFont.Load();
        _dev.SetFont(_codeFont);
        var sdf = TryLoadEffect(UiSdfText.ContentName);
        var typeface = UiTypeface.Load();
        _ui.Initialize(GraphicsDevice, _spriteBatch, _uiFont, _pixel, sdf, typeface);
        if (_pack is not null) {
            _match.Load(GraphicsDevice, _spriteBatch, _pixel, _uiFont, typeface, _pack);
            _match.TeamColor.Effect = TryLoadEffect(TeamColorPass.ContentName);
            _match.BindInstancedSprites(TryLoadEffect(InstancedSpriteRenderer.EffectContentName));
            _match.ReturnedToMenu += RequestLeaveBattle;
        }

        WireMenuHost();
        if (_ui.Host is not null) {
            _match.BindMenuAudio(_ui.Host.Audio);
            _match.ApplyAudioPrefs(_prefs.Prefs);
            _match.PlayMenuMusic();
        }

        SdlClipboard.Bind();
        ApplyVideoPrefs(_prefs.Prefs);
        ApplyStoredDefaultWindow();
        _display.ApplyOsMinimumSize();
        PrintBootVitals();
        _ = ProbeBackendAsync();

        _ui.LoadPrimaryScreen();

        LoadCursors();
        LoadSteamAvatar();

        if (ClientDevTools.CompiledIn && _dev.Runtime.AutoSkirmish) {
            StartQuickySkirmish();
        }

        _editor.Initialize(this);
    }

    protected override void UnloadContent() {
        Window.TextInput -= OnWindowTextInput;
        SdlTextInput.Stop();
        UnwireMenuHost();
        _display.ResolutionChanged -= OnResolutionChanged;
        _editor.Dispose();
        _match.ReturnedToMenu -= RequestLeaveBattle;
        _match.Dispose();
        foreach (var tex in _cursorTextures.Values) {
            tex.Dispose();
        }

        _cursorTextures.Clear();
        _ui.Dispose();
        _codeFont?.Dispose();
        _backend?.Dispose();
        _steamAvatar?.Dispose();
    }

    protected override void Update(GameTime gameTime) {
        RtsProfiler.BeginFrame();
        using (RtsProfiler.Scope("Update")) {
        _debugHud.BeginUpdate();
        InputListen.WindowActive = IsActive;
        UiCursor.BeginFrame();
        _dev.TickWork();
        _dev.Runtime.InMatch = _shell.InMatch;
        _dev.Runtime.UnlockCampaigns = _campaign.UnlockCampaigns;
        if (_ui.Host is { } host) {
            _input.InvertScrollVertical = host.Prefs.InvertScrollVertical;
            _input.InvertScrollHorizontal = host.Prefs.InvertScrollHorizontal;
        }

        _input.Stack.OverlayCapturesKeys = _input.Stack.TerminalOpen && _editor.WantTextInput;
        var inputEvents = _input.Update(gameTime);
        if (IsActive) {
            foreach (var evt in inputEvents) {
            if (evt.Kind != InputEventKind.Pressed) {
                continue;
            }

            if (evt.Action == InputAction.ToggleTerminal) {
                if (!ClientDevTools.CompiledIn) {
                    continue;
                }

                var wantOpen = !_input.Stack.TerminalOpen;
                if (wantOpen) {
                    CloseChat();
                    _match.MarkComposer.Close();
                }

                InputRouter.ToggleTerminal(_input.Stack);
                if (wantOpen && _input.Stack.TerminalOpen) {
                    _dev.Open();
                } else {
                    _dev.Close();
                }

                continue;
            }

            if (evt.Action == InputAction.Chat) {
                if (!_chat.Open && !_chat.HoldClosed) {
                    _match.MarkComposer.Close();
                    OpenChat(team: false);
                }

                continue;
            }

            if (evt.Action == InputAction.TeamChat) {
                if (!_chat.Open && !_chat.HoldClosed) {
                    _match.MarkComposer.Close();
                    OpenChat(team: true);
                }

                continue;
            }

            if (evt.Action == InputAction.PauseOrBack) {
                HandlePauseOrBack();
                continue;
            }

            if (evt.Action == InputAction.MenuForward) {
                HandleMenuForward();
            }
            }
        }

        if (ClientDevTools.CompiledIn && _input.Stack.TerminalOpen) {
            _input.Stack.OverlayCapturesKeys = _editor.WantTextInput;
            if (_dev.Runtime.ConsumeCloseOverlay()) {
                if (_input.Stack.TerminalOpen) {
                    InputRouter.ToggleTerminal(_input.Stack);
                }

                _dev.Close();
            }
        } else {
            _input.Stack.OverlayCapturesKeys = false;
            if (_dev.StudioVisible) {
                _dev.Close();
            }
        }

        if (_dev.Runtime.ConsumeOpenCredits()) {
            if (!_shell.ShowsMenu) {
                EnterMenu();
            }

            _ui.OpenCredits();
        }

        if (_dev.Runtime.ConsumeGotoScreen() is { } screen) {
            if (!_shell.ShowsMenu) {
                EnterMenu();
            }

            _ui.Host?.Goto(screen);
        }

        if (_dev.Runtime.ConsumeQuickySkirmish()) {
            StartQuickySkirmish();
        }

        _match.ShowDebugInfo = _dev.Runtime.ShowDebugInfo;
        if (_shell.InMatch) {
            var runtime = _dev.Runtime;
            _match.FreezeGame = runtime.FreezeGame;
            _match.GameSpeed = MatchGameSpeed();
            _match.ScrollSpeed = GameplayOptions.ClampScrollSpeed(_prefs.Prefs.DefaultScrollSpeed);
            _match.DayNightSpeed = DebugTimeScale.Multiplier(_dev.Runtime.DayNightCycleSpeed);
            var freezeDay = runtime.FreezeDay || !_prefs.Prefs.DayNightCycle;
            _match.SyncDayClock(freezeDay, runtime.JumpTimeOfDay);
            runtime.JumpTimeOfDay = null;
            runtime.TimeOfDay = _match.TimeOfDay;
            _match.ShowTileGrid = _dev.Runtime.ShowTileGrid;
            _match.ShowCollisionBox = _dev.Runtime.ShowCollisionBox;
            _match.PanUnbound = _dev.Runtime.PanUnbound;
            _match.FogOfWar = _dev.Runtime.FogOfWar;
            _match.AiCanBookmark = _dev.Runtime.AiCanBookmark;
            _match.HearEnemyBaseControl = _dev.Runtime.HearEnemyBaseControl;
            _match.DisableCooldowns = _dev.Runtime.DisableCooldown;
            _match.AutoSkirmish = _dev.Runtime.AutoSkirmish;
            _match.AutoSkirmishDifficulty = _dev.Runtime.AutoSkirmishDifficulty;
            _match.AutoSkirmishMapLabel = AutoSkirmishMaps.Status(
                _dev.Runtime, AutoSkirmishMaps.ForRuntime(_dev.Runtime))
                + "  " + AutoSkirmishColors.Status(_dev.Runtime);
            _match.UiScale = DisplayResolutions.UiScaleClamped(
                _prefs.Prefs.Resolution,
                GraphicsDevice.PresentationParameters.BackBufferWidth,
                GraphicsDevice.PresentationParameters.BackBufferHeight);
        }

        if (_shell.ShowsMenu) {
            _ui.Update(gameTime);
        } else if (_shell.ShowsPauseChrome) {
            _ui.UpdatePause(gameTime);
        } else if (_shell.ShowsWorld) {
            var playable = !_shell.ShowsPauseChrome && !_dev.Runtime.FreezeGame;
            var acceptInput = playable;
            var events = acceptInput && IsActive ? inputEvents : [];
            var mouse = DeviceInput.Mouse();
            var mousePt = new Point(mouse.X, mouse.Y);
            if (OverlayBlocksScreen(mousePt)) {
                events = events.Where(e => e.Action != InputAction.Zoom).ToList();
            }

            _match.ChatBlock = PointerBlockAt(mousePt);
            _match.Update(gameTime, playable, events, acceptInput);
            if (!_leaveBattlePending) {
                var vp = GraphicsDevice.Viewport;
                _ui.UpdateInGameChat(
                    _chat,
                    gameTime,
                    _match.LocalFaction,
                    vp.Width,
                    vp.Height,
                    _match.UiScale,
                    _match.Hud.SidebarWidth,
                    _match.ChatSafeArea(),
                    _match.MarkComposer);
                if (_chat.HoldClosed && DeviceInput.Keyboard().IsKeyUp(Keys.Enter)) {
                    _chat.ReleaseHoldClosed();
                }

                if (_match.MarkComposerOpen && _chat.Open) {
                    _chat.Close();
                }

                if ((_chat.Open || _match.MarkComposerOpen) && !_input.Stack.TextOpen) {
                    _input.Stack.Push(InputContext.Text);
                }

                if (!_chat.Open && !_match.MarkComposerOpen && _input.Stack.Top == InputContext.Text) {
                    _input.Stack.TryPop(InputContext.Text);
                }
            }
        }

        FlushLeaveBattle();

        var customCursor = IsActive && !UiCursor.WantText && _cursorTextures.ContainsKey("cursor_default");
        IsMouseVisible = !customCursor;
        _match.ShowCursor = false;

        UiCursor.Apply();
        _debugHud.EndUpdate();
#if T1_DEVTOOLS
        if (_hpDebugWasOn != RtsProfiler.IsTrackingActive) {
            _hpDebugWasOn = RtsProfiler.IsTrackingActive;
            _dev.Runtime.PersistSession?.Invoke();
        }
#endif

        base.Update(gameTime);
        PumpSdlText();
        }
    }

    protected override void Draw(GameTime gameTime) {
        // Back → front: gameplay (+ HUD) → menu environment (still / later 3D) → 1920×1080 plate → overlays.
        using (RtsProfiler.Scope("Draw")) {
        _debugHud.SampleFps(gameTime);
        _debugHud.BeginDraw();
        GraphicsDevice.Clear(Color.Black);

        if (_shell.ShowsMenu) {
            _ui.DrawMenuEnvironment();
            _ui.Draw();
        } else if (_shell.ShowsEditor) {
            _spriteBatch.Begin(samplerState: DrawBatch.Sampler);
            if (_editor.Draw(gameTime, _spriteBatch, updateInput: IsActive)) {
                EnterMenu();
            }

            _spriteBatch.End();
        } else if (_shell.ShowsWorld) {
            using (RtsProfiler.Scope("WorldRender")) {
                _match.Draw();
            }

            if (_shell.ShowsPauseChrome) {
                _ui.DrawPause();
            }

            _ui.DrawInGameChat(_chat, _match.MarkComposer);
        } else if (_shell.ShowsLoading) {
            _ui.DrawOverlay(ctx => ShellOverlays.DrawLoading(ctx, _shell.LoadingMessage));
        }

        _debugHud.EndDraw(GraphicsDevice);
        if (_dev.Runtime.ShowDebugInfo && _codeFont is { } debugFont) {
            var vp = GraphicsDevice.Viewport;
            var area = new Rectangle(vp.X, vp.Y, vp.Width, vp.Height);
            if (_shell.ShowsWorld) {
                area = _match.ChatSafeArea();
                area.Offset(vp.X, vp.Y);
            }

            _debugHud.Draw(_spriteBatch, _pixel, debugFont, _match, area, _shell.InMatch && _match.Running);
        }
        }

        using (RtsProfiler.Scope("ImGui")) {
#if T1_DEVTOOLS
            if (!_shell.ShowsEditor && _dev.StudioVisible) {
                _editor.DrawLiveOverlay(
                    gameTime,
                    _spriteBatch,
                    IsActive,
                    _debugHud.LastPanelRect,
                    _dev.Runtime.ShowDebugInfo);
            }
#endif
        }

        RtsProfiler.EndFrame();

        DrawShellCursor();
        base.Draw(gameTime);
    }

    public void BeginLoading(string? message = null) {
        _shell.EnterLoading(message ?? UiLocalizationBridge.Get("ui.loading.default"));
        ApplyInputBase();
    }

    public void EndLoadingToGameplay() {
        _shell.EnterGameplay();
        ApplyInputBase();
    }

    private void HandlePauseOrBack() {
        var result = InputRouter.ResolvePauseOrBack(_input.Stack);
        switch (result) {
            case PauseOrBackResult.CloseTerminal:
            case PauseOrBackResult.CloseText:
                _match.MarkComposer.Close();
                CloseChat();
                break;
            case PauseOrBackResult.PauseGameplay:
                _match.MarkComposer.Close();
                CloseChat();
                _shell.EnterPause();
                _ui.EnterPause();
                break;
            case PauseOrBackResult.ResumeGameplay:
                if (_ui.TryPauseBack()) {
                    _input.Stack.Push(InputContext.Pause);
                    break;
                }

                _ui.ExitPause();
                _shell.ResumeGameplay();
                ApplyInputBase();
                break;
            case PauseOrBackResult.MenuBack:
                if (_shell.ShowsEditor) {
                    EnterMenu();
                } else {
                    _ui.TryBack();
                }

                break;
        }
    }

    private void HandleMenuForward() {
        if (_input.Stack.TerminalOpen || _input.Stack.TextOpen) {
            return;
        }

        if (_input.Stack.Top == InputContext.Pause) {
            _ui.TryPauseForward();
            return;
        }

        if (_input.Stack.Top == InputContext.Menu) {
            _ui.Host?.TryForward();
        }
    }

    private void OnEditorRequested() {
        _shell.EnterEditor();
        ApplyInputBase();
    }

    private void EnterMenu() {
        var wall = _ui.Host?.PendingSpeedrunWall == true;
        if (_ui.Host is not null) {
            _ui.Host.PendingSpeedrunWall = false;
        }

        _match.Stop();
        _chat.Clear();
        _ui.ExitPause();
        _shell.EnterMenu();
        _ui.Host?.OpenRoot();
        if (wall) {
            _ui.Host?.OpenSpeedrun();
            _ui.Host?.OpenSpeedrunWall();
        }

        ApplyInputBase();
    }

    private void RequestLeaveBattle() {
        _leaveBattlePending = true;
    }

    private void FlushLeaveBattle() {
        if (!_leaveBattlePending) {
            return;
        }

        _leaveBattlePending = false;
        ExitBattleToMenu();
    }

    private void ExitBattleToMenu() {
        _leaveBattlePending = false;
        _match.Stop();
        _chat.Clear();
        _ui.ExitPause();
        _shell.EnterMenu();
        _ui.Host?.RestoreAfterBattle();
        ApplyInputBase();
    }

    private void ApplyVideoPrefs(UserPrefs prefs) {
        var size = prefs.ParseResolution();
        _display.ApplyPreferred(size.Width, size.Height, prefs.IsFullscreen, prefs.VSync);
        if (!prefs.IsFullscreen) {
            var runtime = _dev.Runtime;
            runtime.GameWindow = new GameWindowPlacement(
                runtime.GameWindow.X,
                runtime.GameWindow.Y,
                size.Width,
                size.Height,
                false);
        }

        var cap = 0;
#if T1_DEVTOOLS
        cap = DebugFrameCap.Clamp(_dev.Runtime.FrameCap);
#endif
        if (cap <= 0) {
            IsFixedTimeStep = false;
            return;
        }

        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromTicks(Math.Max(1, TimeSpan.TicksPerSecond / cap));
    }

    private void ApplyStoredDefaultWindow() {
        if (_prefs.Prefs.IsFullscreen) {
            return;
        }

        var runtime = _dev.Runtime;
        var size = _prefs.Prefs.ParseResolution();
        if (runtime.GameWindow.X == 0 && runtime.GameWindow.Y == 0 && !runtime.GameWindow.IsCustomSize) {
            return;
        }

        var desktop = DisplayPolicy.NativeDesktopSize(Window.Handle);
        var box = new GameWindowPlacement(
            runtime.GameWindow.X,
            runtime.GameWindow.Y,
            size.Width,
            size.Height,
            false).ClampToDesktop(desktop.Width, desktop.Height);
        runtime.GameWindow = box;
        _display.ApplyPlacement(box);
    }

    private void ApplyDefaultWindowSize(int width, int height) {
        var runtime = _dev.Runtime;
        var desktop = DisplayPolicy.NativeDesktopSize(Window.Handle);
        var box = DebugWindowSize.Centered(width, height, desktop.Width, desktop.Height);
        runtime.GameWindow = box;
        if (_prefs.Prefs.IsFullscreen) {
            return;
        }

        _display.ApplyPlacement(box);
    }

    private void ApplyInputBase() {
        var terminal = _input.Stack.TerminalOpen;
        var text = _chat.Open || _match.MarkComposerOpen;
        _input.Stack.SetBase(_shell.BaseInputContext);
        if (_shell.ShowsPauseChrome) {
            _input.Stack.Push(InputContext.Pause);
        }

        if (text) {
            _input.Stack.Push(InputContext.Text);
        }

        if (terminal && ClientDevTools.CompiledIn) {
            _input.Stack.Push(InputContext.Terminal);
        }
    }

    private void WireMenuHost() {
        var host = _ui.Host;
        if (host is null) {
            return;
        }

        host.Pack = _pack;
        host.Flags = _campaign.Flags;
        host.Prefs = _prefs.Prefs;
        ApplyHardwareToHost(host);
        host.Studio = _studio;
        host.Steam = _steamSession;
        host.SteamAvatar = _steamAvatar;
        host.InputLayout = _input.Layout;
        MenuLayoutStore.LoadOrCreate();
        host.MenuKeys = DefaultMenuLayout.Create();
        host.Replays = ReplayStore.Open(Path.Combine(AppContext.BaseDirectory, "replays"));
        host.LocalReplayIds = host.Replays.List().Select(r => r.Id).ToArray();
        host.EditorRequested += OnEditorRequested;
        host.QuitRequested += Exit;
        host.MatchRequested += OnMatchRequested;
        host.PersistFlags += () => _campaign.Save();
        host.PersistPrefs += () => _prefs.Save();
        host.PersistInputLayout += () => {
            InputLayoutStore.Save(host.InputLayout);
            _input = new InputMap(host.InputLayout);
        };
        host.PersistMenuLayout += () => MenuLayoutStore.Save(host.MenuKeys);
        host.ApplyDisplay += ApplyVideoPrefs;
        host.ApplyAudio += ApplyAudioPrefs;
        host.ApplyGameplay += ApplyGameplayPrefs;
        host.ResumeFromPause += () => {
            _ui.ExitPause();
            _shell.ResumeGameplay();
            ApplyInputBase();
        };
        host.ExitToMenuFromPause += RequestLeaveBattle;
    }

    private void UnwireMenuHost() {
        var host = _ui.Host;
        if (host is null) {
            return;
        }

        host.EditorRequested -= OnEditorRequested;
        host.QuitRequested -= Exit;
        host.MatchRequested -= OnMatchRequested;
        host.ApplyDisplay -= ApplyVideoPrefs;
        host.ApplyAudio -= ApplyAudioPrefs;
        host.ApplyGameplay -= ApplyGameplayPrefs;
    }

    private void OnMatchRequested(MatchLaunch launch) {
        BeginLoading();
        if (_pack is not null) {
            launch.Setup.GameSpeed = GameplayOptions.SpeedMultiplier(_prefs.Prefs.DefaultGameSpeed);
            _match.ApplyAudioPrefs(_prefs.Prefs);
            _match.Start(launch, _prefs.Prefs.StartingCredits);
            ApplyMatchDayClock();
        }

        _chat.Clear();
        EndLoadingToGameplay();
    }

    /// <summary>
    ///     Debug <c>time_of_day</c> freeze pins the clock. Otherwise Options day/night cycle on/off.
    /// </summary>
    private void ApplyMatchDayClock() {
        var runtime = _dev.Runtime;
        if (runtime.FreezeDay) {
            _match.SyncDayClock(true, runtime.TimeOfDay);
            runtime.JumpTimeOfDay = null;
            return;
        }

        _match.SyncDayClock(!_prefs.Prefs.DayNightCycle);
    }

    private float MatchGameSpeed() {
        return GameplayOptions.SpeedMultiplier(_prefs.Prefs.DefaultGameSpeed);
    }

    private void ApplyAudioPrefs(UserPrefs prefs) => _match.ApplyAudioPrefs(prefs);

    private void ApplyGameplayPrefs(UserPrefs prefs) {
        if (!_shell.InMatch) {
            return;
        }

        _match.GameSpeed = GameplayOptions.SpeedMultiplier(prefs.DefaultGameSpeed);
        _match.ScrollSpeed = GameplayOptions.ClampScrollSpeed(prefs.DefaultScrollSpeed);
    }

    private void StartQuickySkirmish() {
        _ui.ExitPause();
        var setup = MatchSetup.DefaultSkirmish();
        GameplayOptions.ApplyLaunchPrefs(setup, _prefs.Prefs);
        var runtime = _dev.Runtime;
        var maps = AutoSkirmishMaps.ForRuntime(runtime);
        var chosen = AutoSkirmishMaps.TakeForLaunch(runtime, maps);
        var difficulty = AiDifficultyCatalog.TakeForLaunch(runtime);
        var players = AutoSkirmishLayout.TakePlayers(runtime);
        setup.MapId = chosen.Id;
        setup.ResizeSlots(Math.Max(2, chosen.PlayerSlots));
        MapDef? map = null;
        _pack?.Registry.TryGetMap(chosen.Id, out map);
        AutoSkirmishLayout.Apply(
            setup,
            players,
            map,
            difficulty);
        AutoSkirmishColors.ApplyForLaunch(setup, runtime);
        runtime.PersistSession?.Invoke();
        if (_ui.Host is { } host) {
            host.Launch(setup);
            host.BattleReturn = BattleReturn.Root;
            return;
        }

        OnMatchRequested(new MatchLaunch { Setup = setup });
    }

    private void LoadDataPack() {
        try {
            _pack = new DataLoader().Load();
        } catch (Exception ex) {
            IdeLog.Line("T1InvRec data pack failed: " + ex.Message);
        }

        if (_pack is not null && !ClientDevTools.CompiledIn) {
            Trace.WriteLine($"T1InvRec data_hash={_pack.DataHash}");
            Trace.WriteLine($"T1InvRec simulation_hash={_pack.SimulationHash}");
        }
    }

#if T1_DEVTOOLS
    private DebugTerminalSession CreateStudio() {
        var runtime = new DebugRuntimeState {
            Version = ReadVersion(),
            UnlockCampaigns = _campaign.UnlockCampaigns,
            DataHash = _pack?.DataHash ?? "",
            SimulationHash = _pack?.SimulationHash ?? "",
            PersistUnlockCampaigns = on => {
                _campaign.SetUnlockCampaigns(on);
                if (_ui.Host is not null) {
                    _ui.Host.Flags.UnlockAll = on;
                }
            },
            UnlockSpeedrun = _campaign.Flags.UnlockSpeedrun,
            PersistUnlockSpeedrun = on => {
                _campaign.Flags.UnlockSpeedrun = on;
                _campaign.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Flags.UnlockSpeedrun = on;
                }
            },
            CompleteMission = CompleteMissionFromDebug,
            ResetProgress = () => {
                _campaign.Flags = new CampaignFlags { UnlockAll = _campaign.Flags.UnlockAll };
                _campaign.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Flags = _campaign.Flags;
                }
            },
            PersistMpFirstTime = on => {
                _prefs.Prefs.SeenMultiplayerIntro = !on;
                _prefs.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Prefs.SeenMultiplayerIntro = !on;
                }
            },
            SetRank = name => {
                if (!RankCatalog.TryParse(name, out var level, out var variant)) {
                    return;
                }

                _prefs.Prefs.RankLevel = level;
                _prefs.Prefs.RankVariant = variant;
                _prefs.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Prefs.RankLevel = level;
                    _ui.Host.Prefs.RankVariant = variant;
                }

                _ = _studio?.SetRankAsync(level, variant);
            },
            PersistHideServiceStatus = on => {
                _prefs.Prefs.HideServiceStatus = on;
                _prefs.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Prefs.HideServiceStatus = on;
                }
            },
            ShowMenuKeys = _prefs.Prefs.ShowMenuKeys,
            PersistShowMenuKeys = on => {
                _prefs.Prefs.ShowMenuKeys = on;
                _prefs.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Prefs.ShowMenuKeys = on;
                }
            },
            ShowDebugInfo = _prefs.Prefs.ShowDebugInfo,
            PersistShowDebugInfo = on => {
                _prefs.Prefs.ShowDebugInfo = on;
                _prefs.Save();
                if (_ui.Host is not null) {
                    _ui.Host.Prefs.ShowDebugInfo = on;
                }
            },
            SpawnSidebarUnits = (tab, count) => DebugMatchHooks.SpawnSidebar(_match, tab, count),
            BeginSpawnWork = (tab, count) => DebugMatchHooks.BeginSpawnWork(_match, tab, count),
            GiveFund = toAi => DebugMatchHooks.GiveFund(_match, toAi),
            ListMaps = () => AutoSkirmishMaps.All(_pack),
            Assets = () => _pack is null ? DebugAssetIndex.FromMaps(AutoSkirmishMaps.All()) : DebugAssetIndex.FromPack(_pack)
        };

        if (_debugPrefs.CreatedNew) {
            runtime.FogOfWar = _prefs.Prefs.FogOfWar;
        } else {
            _debugPrefs.Prefs.ApplyTo(runtime);
            _prefs.Prefs.ShowDebugInfo = runtime.ShowDebugInfo;
        }

        runtime.ShowHpDebug = false;

        runtime.ApplyDefaultWindowSize = (width, height) => ApplyDefaultWindowSize(width, height);
        runtime.ApplyStudioVideo = () => ApplyVideoPrefs(_prefs.Prefs);
        runtime.ResetLocal = ResetLocalPrefs;
        runtime.PersistSession = () => {
            _debugPrefs.Prefs = DebugSessionPrefs.FromRuntime(runtime);
            _debugPrefs.Save();
            if (_prefs.Prefs.ShowDebugInfo == runtime.ShowDebugInfo) {
                return;
            }

            _prefs.Prefs.ShowDebugInfo = runtime.ShowDebugInfo;
            _prefs.Save();
            if (_ui.Host is not null) {
                _ui.Host.Prefs.ShowDebugInfo = runtime.ShowDebugInfo;
            }
        };
        SimPerfCuts.Persist = () => runtime.PersistSession?.Invoke();

        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), runtime);
        session.PumpWorkExternally = true;
        session.History.Load(_debugHistory.State.Lines, _debugHistory.State.FamilyUses);
        session.PersistHistory = () => {
            _debugHistory.CopyFrom(session.History);
            _debugHistory.Save();
        };
        UiNavTrace.Sink = line => session.WriteLine(line, DebugLogKind.Group);
        return session;
    }

    private void ResetLocalPrefs(IReadOnlyList<DebugResetScope> scopes) {
        foreach (var scope in scopes) {
            switch (scope) {
                case DebugResetScope.Game:
                    _prefs.ResetToDefaults();
                    if (_ui.Host is not null) {
                        _ui.Host.Prefs = _prefs.Prefs;
                    }

                    ApplyVideoPrefs(_prefs.Prefs);
                    ApplyAudioPrefs(_prefs.Prefs);
                    ApplyStoredDefaultWindow();
                    break;
                case DebugResetScope.Debug:
                    _debugPrefs.Reset();
                    _debugHistory.Reset();
                    _dev.Session?.History.Clear();
                    _debugPrefs.Prefs.ApplyTo(_dev.Runtime);
                    _dev.Runtime.FogOfWar = _prefs.Prefs.FogOfWar;
                    _debugPrefs.Save();
                    break;
                case DebugResetScope.Profiler:
                    DeleteImGuiIni();
                    T1InvRec.UI.ImGui.DebugOverlays.PerformancePanel.ForgetPlacement();
                    _dev.Runtime.ResetStudioLayout();
                    _dev.Runtime.ShowHpDebug = false;
                    _debugPrefs.Prefs = DebugSessionPrefs.FromRuntime(_dev.Runtime);
                    _debugPrefs.Save();
                    break;
            }
        }
    }

    private static void DeleteImGuiIni() {
        foreach (var path in new[] {
            Path.Combine(AppContext.BaseDirectory, "imgui.ini"),
            Path.Combine(Environment.CurrentDirectory, "imgui.ini")
        }) {
            if (File.Exists(path)) {
                File.Delete(path);
            }
        }
    }
#endif

    private void LoadCursors() {
        foreach (var tex in _cursorTextures.Values) {
            tex.Dispose();
        }

        _cursorTextures.Clear();
        var root = _pack?.ContentRoot ?? Path.Combine("content", "T1InvRec");
        foreach (var name in RtsCursor.TextureStems) {
            var path = Path.Combine(root, "_disposable", "cursors", name + "_disposable.png");
            if (!File.Exists(path)) {
                continue;
            }

            using var stream = File.OpenRead(path);
            _cursorTextures["cursor_" + name] = Texture2D.FromStream(GraphicsDevice, stream);
        }
    }

    private void DrawShellCursor() {
        if (IsMouseVisible || !_cursorTextures.ContainsKey("cursor_default")) {
            return;
        }

        var inMatch = _shell.ShowsWorld && !_shell.ShowsPauseChrome && _match.Running;
        DrawBatch.Begin(_spriteBatch);
        if (inMatch) {
            _match.DrawCursor(_spriteBatch);
        } else {
            _shellCursor.Kind = RtsCursorKind.Default;
            _shellCursor.PlaceSpriteKey = null;
            _shellCursor.Scale = _match.UiScale;
            _shellCursor.Draw(_spriteBatch, _cursorTextures);
        }

        _spriteBatch.End();
    }

    private void LoadSteamAvatar() {
        try {
            var png = _steam.GetAvatarPng();
            if (png.Length == 0) {
                return;
            }

            using var stream = new MemoryStream(png);
            _steamAvatar = Texture2D.FromStream(GraphicsDevice, stream);
            if (_ui.Host is not null) {
                _ui.Host.SteamAvatar = _steamAvatar;
            }
        } catch (Exception ex) {
            IdeLog.Line("DevAccount avatar failed: " + ex.Message);
        }
    }

    private void CompleteMissionFromDebug(string id) {
        var flags = _campaign.Flags;
        var raw = id.Trim().ToLowerInvariant();
        if (raw.Contains("naaf") && raw.Contains("02") || raw.Contains("naaf") && raw.Contains("m2")) {
            flags.MarkWon(FactionId.NAAF, 2);
        } else if (raw.Contains("naaf")) {
            flags.MarkWon(FactionId.NAAF, 1);
        } else if (raw.Contains("acf") && (raw.Contains("02") || raw.Contains("m2"))) {
            flags.MarkWon(FactionId.ACF, 2);
        } else if (raw.Contains("acf")) {
            flags.MarkWon(FactionId.ACF, 1);
        } else if ((raw.Contains("ufo") || raw.Contains("keth")) && (raw.Contains("02") || raw.Contains("m2"))) {
            flags.MarkWon(FactionId.UFO_Kethrani, 2);
        } else if (raw.Contains("ufo") || raw.Contains("keth")) {
            flags.MarkWon(FactionId.UFO_Kethrani, 1);
        } else if (_pack is not null && _pack.Registry.Missions.TryGetValue(id, out var mission)) {
            flags.MarkWon(mission.Faction, mission.MissionIndex);
        }

        _campaign.Save();
        if (_ui.Host is not null) {
            _ui.Host.Flags = flags;
        }
    }

    private void OnWindowTextInput(object? sender, TextInputEventArgs e) {
        if (SdlTextInput.Enabled && e.Character is not ('\r' or '\n')) {
            return;
        }

        RouteTypedChar(e.Character);
    }

    private void PumpSdlText() {
        if (!SdlTextInput.Enabled) {
            return;
        }

        while (SdlTextInput.TryDequeue(out var text)) {
            RouteTypedText(text);
        }
    }

    private void RouteTypedText(string text) {
        if (string.IsNullOrEmpty(text) || !IsActive) {
            return;
        }

        if (ClientDevTools.CompiledIn && _input.Stack.TerminalOpen) {
            _editor.AddInputText(text);
            return;
        }

        if (_chat.Open) {
            _chat.AcceptString(text);
            return;
        }

        if (_match.MarkComposerOpen) {
            _match.MarkComposer.AcceptString(text);
            return;
        }

        _ui.Host?.AcceptText(text);
    }

    private void RouteTypedChar(char character) {
        if (!IsActive) {
            return;
        }

        if (ClientDevTools.CompiledIn && _input.Stack.TerminalOpen) {
            _editor.AddInputChar(character);
            return;
        }

        if (_chat.Open) {
            _chat.AcceptChar(character);
            return;
        }

        if (_match.MarkComposerOpen) {
            _match.MarkComposer.AcceptChar(character);
            return;
        }

        _ui.Host?.AcceptText(character);
    }

    private void OpenChat(bool team) {
        if (!_shell.ShowsWorld || _shell.ShowsPauseChrome || _input.Stack.TerminalOpen) {
            return;
        }

        if (team) {
            _chat.OpenTeam();
        } else {
            _chat.OpenAll();
        }

        if (!_input.Stack.TextOpen) {
            _input.Stack.Push(InputContext.Text);
        }
    }

    private void CloseChat() {
        _chat.Close();
        if (_input.Stack.Top == InputContext.Text) {
            _input.Stack.TryPop(InputContext.Text);
        }
    }

    private void OnResolutionChanged(int width, int height) {
        _editor.OnResolutionChanged(width, height);
    }

    private bool OverlayBlocksScreen(Point screen) {
        if (_chat.BlocksPointer(screen)) {
            return true;
        }

        if (_match.MarkComposer.BlocksPointer(screen)) {
            return true;
        }

        var profiler = _editor.OverlayBounds;
        return profiler.Width > 0 && profiler.Contains(screen);
    }

    private Rectangle PointerBlockAt(Point screen) {
        if (_chat.HitBounds.Width > 0 && _chat.HitBounds.Contains(screen)) {
            return _chat.HitBounds;
        }

        if (_match.MarkComposer.BlocksPointer(screen)) {
            return _match.MarkComposer.Bounds;
        }

        var profiler = _editor.OverlayBounds;
        if (profiler.Width > 0 && profiler.Contains(screen)) {
            return profiler;
        }

        return Rectangle.Empty;
    }

    private static string ReadVersion() {
        var asm = Assembly.GetEntryAssembly() ?? typeof(Game1).Assembly;
        var informational = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var version = string.IsNullOrWhiteSpace(informational) ? asm.GetName().Version?.ToString() ?? "0.0.0" : informational;
        return "T1InvRec " + version;
    }

    private void PrintBootVitals() {
        if (!ClientDevTools.CompiledIn) {
            return;
        }

        var desktop = DisplayPolicy.NativeDesktopSize(Window.Handle);
        var bounds = Window.ClientBounds;
        var pp = GraphicsDevice.PresentationParameters;
        var displays = _hardware.Displays.Count == 0
            ? ""
            : string.Join("; ", _hardware.Displays.Select(d => d.Id + (d.Primary ? " (window)" : "")));
        var snap = new BootVitalsSnapshot {
            Version = ReadVersion(),
            StudioProfiler = true,
            ContentRoot = AppContext.BaseDirectory,
            DataHash = _pack?.DataHash ?? "",
            SimulationHash = _pack?.SimulationHash ?? "",
            Locale = _prefs.Prefs.Locale,
            DisplayIndex = SdlWindow.DisplayIndexForWindow(Window.Handle),
            DisplayWidth = desktop.Width,
            DisplayHeight = desktop.Height,
            RecommendedResolution = _ui.Host?.RecommendedResolution
                ?? DisplayResolutions.Recommend(desktop.Width, desktop.Height),
            SettingsResolution = _prefs.Prefs.Resolution,
            DisplayMode = _prefs.Prefs.DisplayMode,
            VSync = _prefs.Prefs.VSync,
            GraphicsQuality = _prefs.Prefs.GraphicsQuality,
            BackBufferWidth = pp.BackBufferWidth,
            BackBufferHeight = pp.BackBufferHeight,
            WindowWidth = bounds.Width,
            WindowHeight = bounds.Height,
            UiScale = DisplayResolutions.UiScaleClamped(
                _prefs.Prefs.Resolution,
                pp.BackBufferWidth,
                pp.BackBufferHeight),
            GpuName = _hardware.GpuName,
            CpuName = _hardware.CpuName,
            RamGigabytes = _hardware.RamGigabytes,
            Displays = displays,
            RankTag = _hardwareStore.Snapshot.HasTag ? _hardwareStore.Snapshot.Tag : "",
            Persona = _steam.GetDisplayName(),
            SteamId = _steam.GetSteamId64(),
            StudioUrl = _backend?.BaseUrl ?? "",
            PlayableCap = UnitCaps.Playable,
            HardCap = UnitCaps.Hard,
            EnforceHardCap = UnitCaps.EnforceHard,
            FogOfWar = _prefs.Prefs.FogOfWar
        };
        Action<string>? also = null;
#if T1_DEVTOOLS
        also = line => _dev.Session?.WriteLine(line, DebugLogKind.Banner);
#endif
        IdeLog.WriteVitals(BootVitals.Format(snap), also);
    }

    private void CollectHardware() {
        _hardware = SystemHardwareProbe.Collect(Window.Handle);
        if (_hardwareStore.Matches(_hardware)) {
            ApplyCachedRank(_hardwareStore.Snapshot);
        } else if (_hardwareStore.Snapshot.HasTag && _hardware.SameAs(_hardwareStore.Snapshot.ToProfile())) {
            ApplyCachedRank(_hardwareStore.Snapshot);
        }
    }

    private void ApplyHardwareToHost(MenuHost host) {
        var desktop = DisplayPolicy.NativeDesktopSize(Window.Handle);
        var display = SdlWindow.DisplayIndexForWindow(Window.Handle);
        var modes = SdlWindow.ListUniqueSizes(display);
        var recommended = DisplayResolutions.Recommend(desktop.Width, desktop.Height);
        var options = DisplayResolutions.OptionsFor(
            desktop.Width,
            desktop.Height,
            modes,
            _prefs.Prefs.Resolution);

        host.Hardware = _hardware;
        host.SystemRank = _hardwareStore.Snapshot.HasTag ? _hardwareStore.Snapshot : host.SystemRank;
        host.RecommendedResolution = recommended;
        host.ResolutionOptions = options;

        var next = _prefs.CreatedNew
            ? recommended
            : DisplayResolutions.ClampToNative(_prefs.Prefs.Resolution, desktop.Width, desktop.Height);
        if (!string.Equals(next, _prefs.Prefs.Resolution, StringComparison.OrdinalIgnoreCase)) {
            _prefs.Prefs.Resolution = next;
            _prefs.Save();
        }
    }

    private void ApplyCachedRank(SystemRankResult result) {
        if (_studio is not null) {
            _studio.Profile.SystemRankTag = result.Tag;
        }

        if (_ui.Host is { } host) {
            host.SystemRank = result;
            host.Hardware = _hardware;
        }
    }

    private async Task SyncHardwareRankAsync() {
        if (_studio is not { IsConnected: true } || _studio.AccountId <= 0) {
            return;
        }

        if (_hardwareStore.Matches(_hardware)) {
            ApplyCachedRank(_hardwareStore.Snapshot);
            return;
        }

        var ranked = await _studio.RankHardwareAsync(_hardware).ConfigureAwait(false);
        if (ranked is null || !ranked.HasTag) {
            return;
        }

        ranked.CpuName = _hardware.CpuName;
        ranked.GpuName = _hardware.GpuName;
        ranked.RamMegabytes = _hardware.RamMegabytes;
        ranked.Displays = _hardware.Displays;
        ranked.Fingerprint = _hardware.Fingerprint;
        _hardwareStore.Remember(ranked);
        ApplyCachedRank(ranked);
    }

    private async Task ProbeBackendAsync() {
        if (_studio is null) {
            return;
        }

        try {
            var deviceId = _steam.GetDeviceId();
            var claim = await _studio.ClaimSteamSessionAsync(deviceId, _launch.SteamId).ConfigureAwait(false);
            if (claim is { Ok: true } && !string.IsNullOrWhiteSpace(claim.SteamId) && _steam is DevAccountService fake) {
                fake.ApplyClaim(claim.SteamId, claim.Persona, string.IsNullOrWhiteSpace(claim.DeviceId) ? deviceId : claim.DeviceId);
                _steamSession = new OnlineSessionAdapter(_steam);
            }

            await _studio.AuthenticateAsync(_steamSession).ConfigureAwait(false);
            IdeLog.Line(_studio.StatusLine);
            if (_ui.Host is not null) {
                _ui.Host.Steam = _steamSession;
            }

            await SyncHardwareRankAsync().ConfigureAwait(false);
        } catch (Exception ex) {
            IdeLog.Line("Backend probe failed: " + ex.Message);
        }
    }

    private Effect? TryLoadEffect(string name) {
        try {
            return Content.Load<Effect>(name);
        } catch (Exception ex) {
            IdeLog.Line("Effect '" + name + "' not loaded: " + ex.Message);
            return null;
        }
    }
}
