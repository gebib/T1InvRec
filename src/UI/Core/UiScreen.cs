namespace T1InvRec.UI.Core;

public abstract class UiScreen : UiElement {
    public abstract void OnEnter();

    public virtual void OnExit() {
    }
}
