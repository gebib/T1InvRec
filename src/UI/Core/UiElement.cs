namespace T1InvRec.UI.Core;

public abstract class UiElement {
    public bool Visible { get; set; } = true;

    public abstract void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput);

    public abstract void Draw(UiContext context);
}
