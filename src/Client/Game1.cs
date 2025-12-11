using System.Diagnostics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Backend.Api;
using T1InvRec.Client.Debug;
using T1InvRec.Client.Input;
using T1InvRec.Client.Saving;
using T1InvRec.Client.Services;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.UI.Core;
using T1InvRec.UI.ImGui;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Screens;

namespace T1InvRec.Client;

public class Game1 : Game {
    private readonly ImGuiHost _editor = new();
    private readonly GraphicsDeviceManager _graphics;
    private readonly ClientShell _shell = new();
    private readonly UiRuntimeBootstrap _ui = new();
    private BackendApiClient? _backend;
    private CampaignProgressStore _campaign = null!;
    private CodeFont? _codeFont;
    private DisplayPolicy _display = null!;
    private InputMap _input = null!;
    private Texture2D _pixel = null!;
    private SpriteBatch _spriteBatch = null!;
    private DebugTerminalOverlay _terminal = null!;
    private SpriteFont _uiFont = null!;

    public Game1() {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = false;
        _display = new DisplayPolicy(this, _graphics);
        _display.ApplyLaunch();
        _display.ResolutionChanged += OnResolutionChanged;
    }

    protected override void Initialize() {
        LocalizationBootstrap.Initialize("content/T1InvRec/Localization");
        UiLocalizationBridge.Initialize(LocalizationBootstrap.Service);
        _input = new InputMap(InputLayoutStore.LoadOrCreate());
        _campaign = CampaignProgressStore.LoadOrCreate();
        _terminal = CreateTerminal();
        ApplyInputBase();
        _backend = BackendApiClient.FromConfig();
        _ui.StatusLine = () => _backend?.StatusLine ?? "";
        _ = ProbeBackendAsync();
        Window.TextInput += OnWindowTextInput;
        base.Initialize();
        _display.ApplyOsMinimumSize();
    }

    protected override void LoadContent() {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _uiFont = Content.Load<SpriteFont>("UI/UiMain");
        _uiFont.DefaultCharacter = ' ';
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);

        _ui.Initialize(GraphicsDevice, _spriteBatch, _uiFont, _pixel);
        _ui.EditorRequested += OnEditorRequested;
        _ui.LoadPrimaryScreen();

        _codeFont = CodeFont.Load();
        _terminal.Font = _codeFont;
        _display.ApplyOsMinimumSize();

        _editor.Initialize(this);
    }

    protected override void UnloadContent() {
        Window.TextInput -= OnWindowTextInput;
        _ui.EditorRequested -= OnEditorRequested;
        _display.ResolutionChanged -= OnResolutionChanged;
        _editor.Dispose();
        _codeFont?.Dispose();
        _backend?.Dispose();
    }

    protected override void Update(GameTime gameTime) {
        _terminal.Session.Runtime.InMatch = _shell.InMatch;

        foreach (var evt in _input.Update(gameTime)) {
            if (evt.Kind != InputEventKind.Pressed) {
                continue;
            }

            if (evt.Action == InputAction.ToggleTerminal) {
                var opened = !_input.Stack.TerminalOpen;
                InputRouter.ToggleTerminal(_input.Stack);
                if (opened && _input.Stack.TerminalOpen) {
                    _terminal.Open();
                }

                continue;
            }

            if (evt.Action == InputAction.PauseOrBack) {
                HandlePauseOrBack();
            }
        }

        if (_input.Stack.TerminalOpen) {
            _terminal.Update(gameTime);
            if (_terminal.Session.Runtime.ConsumeCloseOverlay()) {
                if (_input.Stack.TerminalOpen) {
                    InputRouter.ToggleTerminal(_input.Stack);
                }
            }
        }

        if (_shell.ShowsMenu && !_input.Stack.TerminalOpen) {
            _ui.Update(gameTime);
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(Color.Black);

        if (_shell.ShowsMenu) {
            _ui.Draw();
        } else if (_shell.ShowsEditor) {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            if (_editor.Draw(gameTime, _spriteBatch, updateInput: !_input.Stack.TerminalOpen)) {
                EnterMenu();
            }

            _spriteBatch.End();
        } else if (_shell.ShowsWorld) {
            _ui.DrawOverlay(ShellOverlays.DrawGameplayPlaceholder);
            if (_shell.ShowsPauseChrome) {
                _ui.DrawOverlay(ShellOverlays.DrawPause);
            }
        } else if (_shell.ShowsLoading) {
            _ui.DrawOverlay(ctx => ShellOverlays.DrawLoading(ctx, _shell.LoadingMessage));
        }

        if (_input.Stack.TerminalOpen) {
            _ui.DrawOverlay(_terminal.Draw, SamplerState.LinearClamp);
        }

        base.Draw(gameTime);
    }

    /// <summary>PT-09/10 map load hook — black panel + message. Does not invent a second loading path.</summary>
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
            case PauseOrBackResult.PauseGameplay:
                _shell.EnterPause();
                break;
            case PauseOrBackResult.ResumeGameplay:
                _shell.ResumeGameplay();
                break;
            case PauseOrBackResult.MenuBack:
                if (_shell.ShowsEditor) {
                    EnterMenu();
                }

                break;
        }
    }

    private void OnEditorRequested() {
        _shell.EnterEditor();
        ApplyInputBase();
    }

    private void EnterMenu() {
        _shell.EnterMenu();
        ApplyInputBase();
    }

    private void ApplyInputBase() {
        var terminal = _input.Stack.TerminalOpen;
        _input.Stack.SetBase(_shell.BaseInputContext);
        if (_shell.ShowsPauseChrome) {
            _input.Stack.Push(InputContext.Pause);
        }

        if (terminal) {
            _input.Stack.Push(InputContext.Terminal);
        }
    }

    private DebugTerminalOverlay CreateTerminal() {
        var runtime = new DebugRuntimeState {
            Version = ReadVersion(),
            UnlockCampaigns = _campaign.UnlockCampaigns,
            PersistUnlockCampaigns = on => _campaign.SetUnlockCampaigns(on)
        };

        try {
            var pack = new DataLoader().Load();
            runtime.DataHash = pack.DataHash;
            runtime.SimulationHash = pack.SimulationHash;
            Trace.WriteLine($"T1InvRec data_hash={pack.DataHash}");
            Trace.WriteLine($"T1InvRec simulation_hash={pack.SimulationHash}");
        } catch (Exception ex) {
            Trace.WriteLine("T1InvRec data pack failed: " + ex.Message);
        }

        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), runtime);
        return new DebugTerminalOverlay(session);
    }

    private void OnWindowTextInput(object? sender, TextInputEventArgs e) {
        if (!_input.Stack.TerminalOpen) {
            return;
        }

        var keyboard = Keyboard.GetState();
        var ctrlOrAlt = keyboard.IsKeyDown(Keys.LeftControl)
                        || keyboard.IsKeyDown(Keys.RightControl)
                        || keyboard.IsKeyDown(Keys.LeftAlt)
                        || keyboard.IsKeyDown(Keys.RightAlt);
        _terminal.OnTextInput(e.Character, ctrlOrAlt);
    }

    private void OnResolutionChanged(int width, int height) {
        _editor.OnResolutionChanged(width, height);
    }

    private static string ReadVersion() {
        var asm = Assembly.GetEntryAssembly() ?? typeof(Game1).Assembly;
        var informational = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var version = string.IsNullOrWhiteSpace(informational) ? asm.GetName().Version?.ToString() ?? "0.0.0" : informational;
        return "T1InvRec " + version;
    }

    private async Task ProbeBackendAsync() {
        if (_backend is null) {
            return;
        }

        try {
            await _backend.ProbeHealthAsync().ConfigureAwait(false);
            Trace.WriteLine(_backend.StatusLine);
        } catch (Exception ex) {
            Trace.WriteLine("Backend probe failed: " + ex.Message);
        }
    }
}
