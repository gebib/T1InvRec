using T1InvRec.Data.Input;

namespace T1InvRec.Client;

/// <summary>
///     One executable, several views. Pause sits on top of Gameplay — it is not a separate world.
/// </summary>
public enum ClientViewMode {
    Menu,
    Loading,
    Gameplay,
    Pause,
    Editor
}

/// <summary>
///     View-mode machine used by Game1. Loading / Gameplay are hooks for PT-09/10.
/// </summary>
public sealed class ClientShell {
    public ClientViewMode Mode { get; private set; } = ClientViewMode.Menu;

    public string LoadingMessage { get; private set; } = "";

    public bool ShowsMenu => Mode == ClientViewMode.Menu;

    public bool ShowsEditor => Mode == ClientViewMode.Editor;

    public bool ShowsWorld => Mode is ClientViewMode.Gameplay or ClientViewMode.Pause;

    public bool ShowsPauseChrome => Mode == ClientViewMode.Pause;

    public bool ShowsLoading => Mode == ClientViewMode.Loading;

    /// <summary>True when Sim exists under this view (not menu / editor / loading).</summary>
    public bool InMatch => Mode is ClientViewMode.Gameplay or ClientViewMode.Pause;

    public InputContext BaseInputContext => Mode switch {
        ClientViewMode.Gameplay or ClientViewMode.Pause => InputContext.Gameplay,
        _ => InputContext.Menu
    };

    public void EnterMenu() {
        Mode = ClientViewMode.Menu;
        LoadingMessage = "";
    }

    public void EnterEditor() {
        Mode = ClientViewMode.Editor;
        LoadingMessage = "";
    }

    public void EnterLoading(string message) {
        Mode = ClientViewMode.Loading;
        LoadingMessage = string.IsNullOrWhiteSpace(message) ? "Loading..." : message;
    }

    public void EnterGameplay() {
        Mode = ClientViewMode.Gameplay;
        LoadingMessage = "";
    }

    public void EnterPause() {
        if (Mode == ClientViewMode.Gameplay) {
            Mode = ClientViewMode.Pause;
        }
    }

    public void ResumeGameplay() {
        if (Mode == ClientViewMode.Pause) {
            Mode = ClientViewMode.Gameplay;
        }
    }
}
