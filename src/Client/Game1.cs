using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Backend.Api;
using T1InvRec.Client.Input;
using T1InvRec.Client.Services;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.UI.ImGui;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;

namespace T1InvRec.Client;

public class Game1 : Game {
    private readonly ImGuiHost _editor = new();
    private readonly GraphicsDeviceManager _graphics;
    private readonly UiRuntimeBootstrap _ui = new();
    private BackendApiClient? _backend;
    private InputMap _input = null!;
    private Texture2D _pixel = null!;
    private SpriteBatch _spriteBatch = null!;
    private SpriteFont _uiFont = null!;
    private ClientViewMode _viewMode = ClientViewMode.MainMenu;

    public Game1() {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = false;
        _graphics.PreferredBackBufferWidth = 1920;
        _graphics.PreferredBackBufferHeight = 1080;
    }

    protected override void Initialize() {
        LocalizationBootstrap.Initialize("content/T1InvRec/Localization");
        UiLocalizationBridge.Initialize(LocalizationBootstrap.Service);
        PrintDataHashes();
        _input = new InputMap(InputLayoutStore.LoadOrCreate());
        _input.Stack.SetBase(InputContext.Menu);
        _backend = BackendApiClient.FromConfig();
        _ui.StatusLine = () => _backend?.StatusLine ?? "";
        _ = ProbeBackendAsync();
        base.Initialize();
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

        _editor.Initialize(this);
    }

    protected override void UnloadContent() {
        _ui.EditorRequested -= OnEditorRequested;
        _editor.Dispose();
        _backend?.Dispose();
    }

    protected override void Update(GameTime gameTime) {
        foreach (var evt in _input.Update(gameTime)) {
            if (evt.Kind != InputEventKind.Pressed) {
                continue;
            }

            if (evt.Action == InputAction.ToggleTerminal) {
                InputRouter.ToggleTerminal(_input.Stack);
                continue;
            }

            if (evt.Action == InputAction.PauseOrBack) {
                HandlePauseOrBack();
            }
        }

        if (_viewMode == ClientViewMode.MainMenu && !_input.Stack.TerminalOpen) {
            _ui.Update(gameTime);
        }

        base.Update(gameTime);
    }

    private readonly Vector2 _test = new Vector2(100, 100); //TEST

    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(_viewMode == ClientViewMode.Editor ? new Color(32, 32, 36) : new Color(26, 26, 30));

        if (_viewMode == ClientViewMode.MainMenu) {
            _ui.Draw();
        } else {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            if (_editor.Draw(gameTime, _spriteBatch)) {
                _viewMode = ClientViewMode.MainMenu;
            }

            _spriteBatch.End();
        }

        if (_input.Stack.TerminalOpen) {
            DrawTerminalStub();
        }

        base.Draw(gameTime);
    }

    private void HandlePauseOrBack() {
        var result = InputRouter.ResolvePauseOrBack(_input.Stack);
        if (result == PauseOrBackResult.MenuBack && _viewMode == ClientViewMode.Editor && !_input.Stack.TerminalOpen) {
            _viewMode = ClientViewMode.MainMenu;
        }
    }

    private void DrawTerminalStub() {
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        var bar = new Rectangle(40, 40, 720, 72);
        _spriteBatch.Draw(_pixel, bar, new Color(12, 16, 28, 220));
        _spriteBatch.DrawString(_uiFont, "Debug terminal  (PT-04)   Esc closes   never quits", new Vector2(56, 58), Color.White);
        _spriteBatch.End();
    }

    private void OnEditorRequested() {
        _viewMode = ClientViewMode.Editor;
    }

    private static void PrintDataHashes() {
        try {
            var pack = new DataLoader().Load();
            Trace.WriteLine($"T1InvRec data_hash={pack.DataHash}");
            Trace.WriteLine($"T1InvRec simulation_hash={pack.SimulationHash}");
        } catch (Exception ex) {
            Trace.WriteLine("T1InvRec data pack failed: " + ex.Message);
        }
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
