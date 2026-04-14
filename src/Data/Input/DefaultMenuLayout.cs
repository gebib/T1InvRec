namespace T1InvRec.Data.Input;

/// <summary>
///     Everyday Windows-style menu chords. Frozen (not remappable). Mouse back/forward (XButton1 / XButton2)
///     are frozen the same way via <see cref="DefaultInputLayout"/> — not this key list.
///     Gameplay binds, including the in-match mouse, are the remappable list.
/// </summary>
public static class DefaultMenuLayout {
    public static MenuKeyLayout Create() {
        var layout = new MenuKeyLayout();
        Bind(layout, MenuAction.Confirm, "Enter");
        Bind(layout, MenuAction.Confirm, "Space");
        Bind(layout, MenuAction.FocusNext, "Tab");
        Bind(layout, MenuAction.FocusPrev, "Tab", shift: true);
        Bind(layout, MenuAction.MoveUp, "Up");
        Bind(layout, MenuAction.MoveDown, "Down");
        Bind(layout, MenuAction.MoveLeft, "Left");
        Bind(layout, MenuAction.MoveRight, "Right");
        Bind(layout, MenuAction.CloseTab, "W", ctrl: true);
        Bind(layout, MenuAction.ReopenTab, "T", ctrl: true, shift: true);
        Bind(layout, MenuAction.NextTab, "Tab", ctrl: true);
        Bind(layout, MenuAction.PrevTab, "Tab", ctrl: true, shift: true);
        Bind(layout, MenuAction.Refresh, "F5");
        Bind(layout, MenuAction.NewItem, "N", ctrl: true);
        Bind(layout, MenuAction.Delete, "Delete");
        Bind(layout, MenuAction.Home, "Home");
        Bind(layout, MenuAction.End, "End");
        Bind(layout, MenuAction.EditCell, "F2");
        Bind(layout, MenuAction.EditCell, "Insert");
        Bind(layout, MenuAction.OpenList, "Down", alt: true);
        Bind(layout, MenuAction.SelectRow, "Space", shift: true);
        Bind(layout, MenuAction.PageUp, "PageUp");
        Bind(layout, MenuAction.PageDown, "PageDown");
        Bind(layout, MenuAction.JumpStart, "Home", ctrl: true);
        Bind(layout, MenuAction.JumpEnd, "End", ctrl: true);
        return layout;
    }

    public static IReadOnlyList<MenuAction> RequiredActions { get; } = Enum.GetValues<MenuAction>();

    private static void Bind(MenuKeyLayout layout, MenuAction action, string key, bool ctrl = false, bool shift = false, bool alt = false) {
        layout.Bindings.Add(new MenuBinding {
            Action = action,
            Key = key,
            Ctrl = ctrl,
            Shift = shift,
            Alt = alt
        });
    }
}
