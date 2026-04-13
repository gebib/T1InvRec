namespace T1InvRec.Data.Input;

/// <summary>
///     Player-facing names for keys, mouse buttons, pad parts, and action rows.
///     Missing locale entries fall back to English so chords never show raw loc keys.
/// </summary>
public sealed class InputLabels {
    private readonly Func<string, string> _resolve;

    public InputLabels(Func<string, string> resolve) {
        _resolve = resolve;
    }

    public static InputLabels English { get; } = new(ResolveEnglish);

    private static string ResolveEnglish(string key) {
        return EnglishFallback.TryGetValue(key, out var value) ? value : key;
    }

    public string Ctrl => T("ui.key.ctrl");
    public string Shift => T("ui.key.shift");
    public string Alt => T("ui.key.alt");
    public string Drag => T("ui.key.drag");
    public string HoldParen => " (" + T("ui.key.hold") + ")";

    public string T(string key) {
        var value = _resolve(key);
        if (!string.IsNullOrEmpty(value) && value != key) {
            return value;
        }

        return EnglishFallback.TryGetValue(key, out var english) ? english : key;
    }

    public string T(string key, params object[] args) {
        return args.Length == 0 ? T(key) : string.Format(T(key), args);
    }

    public string Key(string token) {
        if (string.IsNullOrEmpty(token)) {
            return "";
        }

        if (token.Length == 2 && token[0] == 'D' && char.IsDigit(token[1])) {
            return token[1].ToString();
        }

        if (token == "OemTilde") {
            return "`";
        }

        var loc = token switch {
            "LeftControl" or "RightControl" => "ui.key.ctrl",
            "LeftShift" or "RightShift" => "ui.key.shift",
            "LeftAlt" or "RightAlt" => "ui.key.alt",
            "Tab" => "ui.key.tab",
            "Enter" => "ui.key.enter",
            "Space" => "ui.key.space",
            "Escape" or "Esc" => "ui.key.esc",
            "Up" => "ui.key.up",
            "Down" => "ui.key.down",
            "Left" => "ui.key.left",
            "Right" => "ui.key.right",
            "PageUp" => "ui.key.pageup",
            "PageDown" => "ui.key.pagedown",
            "Home" => "ui.key.home",
            "End" => "ui.key.end",
            "Delete" => "ui.key.delete",
            "Back" or "Backspace" => "ui.key.backspace",
            "Insert" => "ui.key.insert",
            _ => null
        };
        return loc is null ? token : T(loc);
    }

    public string Mouse(string token) {
        var loc = token switch {
            "Left" => "ui.key.mouse.left",
            "Right" => "ui.key.mouse.right",
            "Middle" => "ui.key.mouse.middle",
            "Wheel" => "ui.key.mouse.wheel",
            "XButton1" => "ui.key.mouse.back",
            "XButton2" => "ui.key.mouse.forward",
            _ => null
        };
        return loc is null ? token : T(loc);
    }

    public string Pad(string pad, int padIndex = -1) {
        var parts = PadTokens.Parts(pad);
        if (parts.Count == 0) {
            return "";
        }

        var body = string.Join(" + ", parts.Select(PadPart));
        if (padIndex >= 0) {
            return T("ui.key.pad.player", padIndex + 1) + " " + body;
        }

        return body;
    }

    public string PadPart(string part) {
        if (part.StartsWith("JoyButton", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(part["JoyButton".Length..], out var button)) {
            return T("ui.key.pad.joy_btn", button);
        }

        if (part.StartsWith("JoyAxis", StringComparison.OrdinalIgnoreCase)) {
            return T("ui.key.pad.joy_axis", part["JoyAxis".Length..]);
        }

        if (part.StartsWith("JoyHat", StringComparison.OrdinalIgnoreCase)) {
            return T("ui.key.pad.joy_hat", part["JoyHat".Length..]);
        }

        var loc = part switch {
            "LeftShoulder" => "ui.key.pad.lb",
            "RightShoulder" => "ui.key.pad.rb",
            "LeftStickPress" => "ui.key.pad.ls_click",
            "RightStickPress" => "ui.key.pad.rs_click",
            "LeftStick" => "ui.key.pad.left_stick",
            "RightStick" => "ui.key.pad.right_stick",
            "LeftTrigger" => "ui.key.pad.lt",
            "RightTrigger" => "ui.key.pad.rt",
            "DPadUp" => "ui.key.pad.dpad_up",
            "DPadDown" => "ui.key.pad.dpad_down",
            "DPadLeft" => "ui.key.pad.dpad_left",
            "DPadRight" => "ui.key.pad.dpad_right",
            "BigButton" => "ui.key.pad.guide",
            "Start" => "ui.key.pad.start",
            "Back" => "ui.key.pad.back",
            _ => null
        };
        return loc is null ? part : T(loc);
    }

    public string Menu(MenuAction action) => Named("ui.menu_action.", action.ToString());

    public string Text(TextEditAction action) => Named("ui.text_action.", action.ToString());

    public string Bind(InputAction action) => Named("ui.bind.", action.ToString());

    public string MenuRow(MenuAction action) => T("ui.options.menu_row", Menu(action));

    public string TextRow(TextEditAction action) => T("ui.options.text_row", Text(action));

    public string JoinPair(string a, string b) => a + " / " + b;

    private string Named(string prefix, string enumName) {
        var key = prefix + Snake(enumName);
        var value = _resolve(key);
        if (!string.IsNullOrEmpty(value) && value != key) {
            return value;
        }

        return EnglishFallback.TryGetValue(key, out var english) ? english : TitleCase(enumName);
    }

    public static string Snake(string name) {
        var chars = new List<char>(name.Length + 8);
        foreach (var c in name) {
            if (chars.Count > 0 && char.IsUpper(c)) {
                chars.Add('_');
            }

            chars.Add(char.ToLowerInvariant(c));
        }

        return new string(chars.ToArray());
    }

    public static string TitleCase(string name) {
        var chars = new List<char>(name.Length + 8);
        foreach (var c in name) {
            if (chars.Count > 0 && char.IsUpper(c)) {
                chars.Add(' ');
            }

            chars.Add(c);
        }

        return new string(chars.ToArray());
    }

    public static readonly Dictionary<string, string> EnglishFallback = new(StringComparer.Ordinal) {
        ["ui.key.ctrl"] = "Ctrl",
        ["ui.key.shift"] = "Shift",
        ["ui.key.alt"] = "Alt",
        ["ui.key.tab"] = "Tab",
        ["ui.key.enter"] = "Enter",
        ["ui.key.space"] = "Space",
        ["ui.key.esc"] = "Esc",
        ["ui.key.up"] = "Up Arrow",
        ["ui.key.down"] = "Down Arrow",
        ["ui.key.left"] = "Left Arrow",
        ["ui.key.right"] = "Right Arrow",
        ["ui.key.pageup"] = "PageUp",
        ["ui.key.pagedown"] = "PageDown",
        ["ui.key.home"] = "Home",
        ["ui.key.end"] = "End",
        ["ui.key.delete"] = "Delete",
        ["ui.key.backspace"] = "Backspace",
        ["ui.key.insert"] = "Insert",
        ["ui.key.hold"] = "Hold",
        ["ui.key.drag"] = "Drag",
        ["ui.key.mouse.left"] = "LMB",
        ["ui.key.mouse.right"] = "RMB",
        ["ui.key.mouse.middle"] = "MMB",
        ["ui.key.mouse.wheel"] = "Wheel",
        ["ui.key.mouse.back"] = "Mouse Back",
        ["ui.key.mouse.forward"] = "Mouse Forward",
        ["ui.key.pad.lb"] = "LB",
        ["ui.key.pad.rb"] = "RB",
        ["ui.key.pad.ls_click"] = "LS Click",
        ["ui.key.pad.rs_click"] = "RS Click",
        ["ui.key.pad.left_stick"] = "Left Stick",
        ["ui.key.pad.right_stick"] = "Right Stick",
        ["ui.key.pad.lt"] = "LT",
        ["ui.key.pad.rt"] = "RT",
        ["ui.key.pad.dpad_up"] = "D-Pad Up",
        ["ui.key.pad.dpad_down"] = "D-Pad Down",
        ["ui.key.pad.dpad_left"] = "D-Pad Left",
        ["ui.key.pad.dpad_right"] = "D-Pad Right",
        ["ui.key.pad.guide"] = "Guide",
        ["ui.key.pad.start"] = "Start",
        ["ui.key.pad.back"] = "Back",
        ["ui.key.pad.player"] = "P{0}",
        ["ui.key.pad.joy_btn"] = "Joy Btn {0}",
        ["ui.key.pad.joy_axis"] = "Joy Axis {0}",
        ["ui.key.pad.joy_hat"] = "Joy Hat {0}",
        ["ui.options.menu_row"] = "Menu · {0}",
        ["ui.options.text_row"] = "Text · {0}",
        ["ui.menu_action.confirm"] = "Confirm",
        ["ui.menu_action.focus_next"] = "Next focus",
        ["ui.menu_action.focus_prev"] = "Previous focus",
        ["ui.menu_action.move_up"] = "Move up",
        ["ui.menu_action.move_down"] = "Move down",
        ["ui.menu_action.move_left"] = "Move left",
        ["ui.menu_action.move_right"] = "Move right",
        ["ui.menu_action.close_tab"] = "Close tab",
        ["ui.menu_action.reopen_tab"] = "Reopen tab",
        ["ui.menu_action.next_tab"] = "Next tab",
        ["ui.menu_action.prev_tab"] = "Previous tab",
        ["ui.menu_action.refresh"] = "Refresh",
        ["ui.menu_action.new_item"] = "New item",
        ["ui.menu_action.delete"] = "Delete",
        ["ui.menu_action.home"] = "Home",
        ["ui.menu_action.end"] = "End",
        ["ui.menu_action.edit_cell"] = "Edit cell",
        ["ui.menu_action.open_list"] = "Open list",
        ["ui.menu_action.select_row"] = "Select row",
        ["ui.menu_action.page_up"] = "Page up",
        ["ui.menu_action.page_down"] = "Page down",
        ["ui.menu_action.jump_start"] = "Jump to start",
        ["ui.menu_action.jump_end"] = "Jump to end",
        ["ui.text_action.move_left"] = "Move left",
        ["ui.text_action.move_right"] = "Move right",
        ["ui.text_action.move_word_left"] = "Move word left",
        ["ui.text_action.move_word_right"] = "Move word right",
        ["ui.text_action.move_home"] = "Move to start",
        ["ui.text_action.move_end"] = "Move to end",
        ["ui.text_action.select_left"] = "Select left",
        ["ui.text_action.select_right"] = "Select right",
        ["ui.text_action.select_word_left"] = "Select word left",
        ["ui.text_action.select_word_right"] = "Select word right",
        ["ui.text_action.select_home"] = "Select to start",
        ["ui.text_action.select_end"] = "Select to end",
        ["ui.text_action.select_all"] = "Select all",
        ["ui.text_action.backspace"] = "Backspace",
        ["ui.text_action.delete"] = "Delete",
        ["ui.text_action.delete_word_back"] = "Delete word back",
        ["ui.text_action.delete_word_forward"] = "Delete word forward",
        ["ui.text_action.copy"] = "Copy",
        ["ui.text_action.cut"] = "Cut",
        ["ui.text_action.paste"] = "Paste",
        ["ui.text_action.undo"] = "Undo",
        ["ui.text_action.redo"] = "Redo",
        ["ui.bind.select"] = "Select",
        ["ui.bind.box_select"] = "Box select",
        ["ui.bind.command"] = "Command",
        ["ui.bind.deploy_confirm"] = "Deploy confirm",
        ["ui.bind.pan"] = "Pan camera",
        ["ui.bind.zoom"] = "Zoom",
        ["ui.bind.attack_move"] = "Attack move",
        ["ui.bind.force_attack"] = "Force attack",
        ["ui.bind.crush"] = "Crush",
        ["ui.bind.defend"] = "Defend",
        ["ui.bind.camera_pan_up"] = "Camera up",
        ["ui.bind.camera_pan_down"] = "Camera down",
        ["ui.bind.camera_pan_left"] = "Camera left",
        ["ui.bind.camera_pan_right"] = "Camera right",
        ["ui.bind.camera_home_base"] = "Camera home base",
        ["ui.bind.camera_follow"] = "Camera follow",
        ["ui.bind.camera_go_to_action"] = "Go to action",
        ["ui.bind.camera_bookmark"] = "Camera bookmark",
        ["ui.bind.select_type"] = "Select type",
        ["ui.bind.select_type_all"] = "Select type (all)",
        ["ui.bind.select_elite"] = "Select elite",
        ["ui.bind.select_veteran"] = "Select veteran",
        ["ui.bind.select_regular"] = "Select regular",
        ["ui.bind.select_all_on_screen"] = "Select all on screen",
        ["ui.bind.select_all_map"] = "Select all on map",
        ["ui.bind.select_next"] = "Select next",
        ["ui.bind.select_previous"] = "Select previous",
        ["ui.bind.control_group_select"] = "Control group",
        ["ui.bind.control_group_assign"] = "Assign control group",
        ["ui.bind.stop"] = "Stop",
        ["ui.bind.guard"] = "Guard",
        ["ui.bind.waypoint_mode"] = "Waypoint mode",
        ["ui.bind.scatter"] = "Scatter",
        ["ui.bind.deploy"] = "Deploy",
        ["ui.bind.repair_mode"] = "Repair mode",
        ["ui.bind.sell_mode"] = "Sell mode",
        ["ui.bind.cheer"] = "Cheer",
        ["ui.bind.ally"] = "Ally",
        ["ui.bind.beacon"] = "Beacon",
        ["ui.bind.tab_structure"] = "Structures tab",
        ["ui.bind.tab_armory"] = "Armory tab",
        ["ui.bind.tab_infantry"] = "Infantry tab",
        ["ui.bind.tab_units"] = "Units tab",
        ["ui.bind.diplomacy"] = "Diplomacy",
        ["ui.bind.chat"] = "Chat",
        ["ui.bind.team_chat"] = "Team chat",
        ["ui.bind.pause_or_back"] = "Pause / back",
        ["ui.bind.toggle_terminal"] = "Toggle terminal",
        ["ui.bind.menu_scroll"] = "Menu scroll",
        ["ui.bind.menu_forward"] = "Menu forward",
        ["ui.terminal.ctrl.tab"] = "complete the command",
        ["ui.terminal.ctrl.shift_tab"] = "previous completion",
        ["ui.terminal.ctrl.enter"] = "run the line",
        ["ui.terminal.ctrl.history"] = "command history",
        ["ui.terminal.ctrl.scroll"] = "scroll the log",
        ["ui.terminal.ctrl.esc"] = "close the terminal",
        ["ui.terminal.ctrl.quit"] = "close the terminal",
        ["ui.terminal.ctrl.help"] = "list commands",
        ["ui.terminal.ctrl.clear"] = "clear the log"
    };
}
