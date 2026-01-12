namespace T1InvRec.UI.Menus;

/// <summary>
///     Ambient menu loop hook. Prototype 1 may no-op until audio beds land.
/// </summary>
public sealed class MenuAudioHook {
    public bool AmbientRequested { get; private set; }

    public void EnsureAmbient() {
        AmbientRequested = true;
    }
}
