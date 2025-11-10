using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Backend.Api;
using T1InvRec.Client.Services;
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
    private Texture2D _pixel = null!;
    private KeyboardState _previousKeyboard;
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
        var keyboard = Keyboard.GetState();
        var escapePressed = keyboard.IsKeyDown(Keys.Escape) && !_previousKeyboard.IsKeyDown(Keys.Escape);

        if (escapePressed) {
            if (_viewMode == ClientViewMode.Editor) {
                _viewMode = ClientViewMode.MainMenu;
            } else {
                Exit();
            }
        }

        _previousKeyboard = keyboard;

        if (_viewMode == ClientViewMode.MainMenu) {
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

        base.Draw(gameTime);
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
