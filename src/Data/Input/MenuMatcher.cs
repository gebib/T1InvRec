namespace T1InvRec.Data.Input;

/// <summary>
///     Held-state poll of <see cref="MenuKeyLayout" /> against a keyboard snapshot (string key names).
/// </summary>
public static class MenuMatcher {
    public static MenuNavHeld Read(
        MenuKeyLayout layout,
        IReadOnlyCollection<string> keysDown,
        bool ctrl,
        bool shift,
        bool alt) {
        var set = new HashSet<string>(keysDown, StringComparer.OrdinalIgnoreCase);
        var confirm = false;
        var focusNext = false;
        var focusPrev = false;
        var up = false;
        var down = false;
        var left = false;
        var right = false;
        var closeTab = false;
        var reopenTab = false;
        var nextTab = false;
        var prevTab = false;
        var refresh = false;
        var newItem = false;
        var delete = false;
        var home = false;
        var end = false;
        var editCell = false;
        var openList = false;
        var selectRow = false;
        var pageUp = false;
        var pageDown = false;
        var jumpStart = false;
        var jumpEnd = false;
        foreach (var binding in layout.Bindings) {
            if (binding.Ctrl != ctrl || binding.Shift != shift || binding.Alt != alt) {
                continue;
            }

            if (string.IsNullOrEmpty(binding.Key) || !set.Contains(binding.Key)) {
                continue;
            }

            switch (binding.Action) {
                case MenuAction.Confirm:
                    confirm = true;
                    break;
                case MenuAction.FocusNext:
                    focusNext = true;
                    break;
                case MenuAction.FocusPrev:
                    focusPrev = true;
                    break;
                case MenuAction.MoveUp:
                    up = true;
                    break;
                case MenuAction.MoveDown:
                    down = true;
                    break;
                case MenuAction.MoveLeft:
                    left = true;
                    break;
                case MenuAction.MoveRight:
                    right = true;
                    break;
                case MenuAction.CloseTab:
                    closeTab = true;
                    break;
                case MenuAction.ReopenTab:
                    reopenTab = true;
                    break;
                case MenuAction.NextTab:
                    nextTab = true;
                    break;
                case MenuAction.PrevTab:
                    prevTab = true;
                    break;
                case MenuAction.Refresh:
                    refresh = true;
                    break;
                case MenuAction.NewItem:
                    newItem = true;
                    break;
                case MenuAction.Delete:
                    delete = true;
                    break;
                case MenuAction.Home:
                    home = true;
                    break;
                case MenuAction.End:
                    end = true;
                    break;
                case MenuAction.EditCell:
                    editCell = true;
                    break;
                case MenuAction.OpenList:
                    openList = true;
                    break;
                case MenuAction.SelectRow:
                    selectRow = true;
                    break;
                case MenuAction.PageUp:
                    pageUp = true;
                    break;
                case MenuAction.PageDown:
                    pageDown = true;
                    break;
                case MenuAction.JumpStart:
                    jumpStart = true;
                    break;
                case MenuAction.JumpEnd:
                    jumpEnd = true;
                    break;
            }
        }

        return new MenuNavHeld(
            confirm, focusNext, focusPrev, up, down, left, right,
            closeTab, reopenTab, nextTab, prevTab, refresh, newItem, delete, home, end,
            editCell, openList, selectRow, pageUp, pageDown, jumpStart, jumpEnd);
    }
}
