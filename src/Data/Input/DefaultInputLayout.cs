namespace T1InvRec.Data.Input;

/// <summary>
///     GDD §9 defaults plus PT-03 PauseOrBack (Esc), frozen mouse back/forward, and ToggleTerminal (` / ~ studio profiler).
/// </summary>
public static class DefaultInputLayout {
    public static InputLayout Create() {
        var layout = new InputLayout();
        var menu = new[] { InputContext.Menu };
        var game = new[] { InputContext.Gameplay };
        var pause = new[] { InputContext.Pause };
        var terminal = new[] { InputContext.Terminal };
        var text = new[] { InputContext.Text };
        var always = new[] { InputContext.Always };
        // PT-03 meta (not GDD §9, required by the prototype shell)
        Bind(layout, InputAction.PauseOrBack, "Escape", menu.Concat(game).Concat(pause).Concat(terminal).Concat(text).ToArray());
        // Frozen OS/menu browse buttons (mice that have them). Not remappable; not bound in gameplay.
        BindMouse(layout, InputAction.PauseOrBack, "XButton1", menu.Concat(pause).Concat(terminal).Concat(text).ToArray());
        BindMouse(layout, InputAction.MenuForward, "XButton2", menu.Concat(pause).ToArray());
        Bind(layout, InputAction.ToggleTerminal, "OemTilde", always);
        Bind(layout, InputAction.ToggleTerminal, "OemTilde", always, shift: true);
        Bind(layout, InputAction.ToggleTerminal, "OemTilde", always, ctrl: true);
        Bind(layout, InputAction.ToggleTerminal, "T", always, ctrl: true, alt: true);
        BindMouse(layout, InputAction.MenuScroll, "Wheel", menu.Concat(pause).ToArray());

        // 9.1 Mouse
        BindMouse(layout, InputAction.Select, "Left", game);
        BindMouse(layout, InputAction.BoxSelect, "Left", game, hold: true);
        BindMouse(layout, InputAction.LassoSelect, "Middle", game, hold: true);
        BindMouse(layout, InputAction.Command, "Left", game);
        BindMouse(layout, InputAction.DeployConfirm, "Left", game);
        BindMouse(layout, InputAction.Pan, "Right", game, hold: true);
        BindMouse(layout, InputAction.Zoom, "Wheel", game);
        BindMouse(layout, InputAction.AttackMove, "Left", game, ctrl: true, shift: true);
        BindMouse(layout, InputAction.ForceAttack, "Left", game, ctrl: true);
        BindMouse(layout, InputAction.Crush, "Left", game, alt: true);
        BindMouse(layout, InputAction.Defend, "Left", game, ctrl: true, alt: true);

        // 9.2 Keyboard — camera
        Bind(layout, InputAction.CameraPanUp, "Up", game, hold: true);
        Bind(layout, InputAction.CameraPanDown, "Down", game, hold: true);
        Bind(layout, InputAction.CameraPanLeft, "Left", game, hold: true);
        Bind(layout, InputAction.CameraPanRight, "Right", game, hold: true);
        Bind(layout, InputAction.CameraHomeBase, "H", game);
        Bind(layout, InputAction.CameraFollow, "F", game);
        Bind(layout, InputAction.CameraGoToAction, "Space", game);
        for (var i = 1; i <= 12; i++) {
            Bind(layout, InputAction.CameraBookmark, "F" + i, game, ctrl: true, slot: i);
        }

        // Selection
        Bind(layout, InputAction.SelectType, "T", game);
        Bind(layout, InputAction.SelectTypeAll, "T", game, taps: 2);
        Bind(layout, InputAction.SelectElite, "Y", game);
        Bind(layout, InputAction.SelectVeteran, "Y", game, taps: 2);
        Bind(layout, InputAction.SelectRegular, "Y", game, taps: 3);
        Bind(layout, InputAction.SelectAllOnScreen, "P", game);
        Bind(layout, InputAction.SelectAllMap, "P", game, taps: 2);
        Bind(layout, InputAction.SelectNext, "N", game);
        Bind(layout, InputAction.SelectPrevious, "M", game);
        for (var i = 1; i <= 9; i++) {
            Bind(layout, InputAction.ControlGroupSelect, "D" + i, game, slot: i);
            Bind(layout, InputAction.ControlGroupAssign, "D" + i, game, ctrl: true, slot: i);
        }

        // Orders
        Bind(layout, InputAction.Stop, "S", game);
        Bind(layout, InputAction.Guard, "G", game);
        Bind(layout, InputAction.WaypointMode, "Z", game, hold: true);
        Bind(layout, InputAction.Scatter, "X", game);
        Bind(layout, InputAction.Deploy, "D", game);
        Bind(layout, InputAction.RepairMode, "K", game);
        Bind(layout, InputAction.SellMode, "L", game);
        Bind(layout, InputAction.Cheer, "C", game);
        Bind(layout, InputAction.Ally, "A", game);
        Bind(layout, InputAction.Beacon, "B", game);

        // Build / economy tabs
        Bind(layout, InputAction.TabStructure, "Q", game);
        Bind(layout, InputAction.TabArmory, "W", game);
        Bind(layout, InputAction.TabInfantry, "E", game);
        Bind(layout, InputAction.TabUnits, "R", game);

        // Meta
        Bind(layout, InputAction.Diplomacy, "Tab", game.Concat(pause).ToArray());
        Bind(layout, InputAction.Chat, "Enter", game);
        Bind(layout, InputAction.TeamChat, "Enter", game, shift: true);

        return layout;
    }

    public static IReadOnlyList<InputAction> RequiredActions { get; } = Enum.GetValues<InputAction>();

    private static void Bind(
        InputLayout layout,
        InputAction action,
        string key,
        InputContext[] contexts,
        bool ctrl = false,
        bool shift = false,
        bool alt = false,
        bool hold = false,
        int taps = 1,
        int slot = 0) {
        layout.Bindings.Add(new InputBinding {
            Action = action,
            Key = key,
            Ctrl = ctrl,
            Shift = shift,
            Alt = alt,
            Hold = hold,
            Taps = taps,
            Slot = slot,
            Contexts = [..contexts]
        });
    }

    private static void BindMouse(
        InputLayout layout,
        InputAction action,
        string mouse,
        InputContext[] contexts,
        bool ctrl = false,
        bool shift = false,
        bool alt = false,
        bool hold = false) {
        layout.Bindings.Add(new InputBinding {
            Action = action,
            Mouse = mouse,
            Ctrl = ctrl,
            Shift = shift,
            Alt = alt,
            Hold = hold,
            Contexts = [..contexts]
        });
    }
}
