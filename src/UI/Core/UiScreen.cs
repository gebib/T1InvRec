namespace T1InvRec.UI.Core;

public abstract class UiScreen : UiElement {
    public abstract void OnEnter();

    public virtual void OnExit() {
    }

    /// <summary>True when Escape was consumed (cell/row focus) and should not pop the screen.</summary>
    public virtual bool TryEscape() {
        return false;
    }
}
