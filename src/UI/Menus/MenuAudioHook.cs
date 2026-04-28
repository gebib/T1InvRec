namespace T1InvRec.UI.Menus;

/// <summary>
///     Ambient menu loop hook. Prototype 1 may no-op until audio beds land.
/// </summary>
public sealed class MenuAudioHook {
    public bool AmbientRequested { get; private set; }
    public Action<string>? PlaySfx { get; set; }

    public void EnsureAmbient() {
        AmbientRequested = true;
    }

    public void Click() => PlaySfx?.Invoke("click");
    public void Hover() => PlaySfx?.Invoke("ui_hover");
    public void Confirm() => PlaySfx?.Invoke("confirm");
}
