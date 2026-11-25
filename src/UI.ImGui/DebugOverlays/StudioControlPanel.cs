#if T1_DEVTOOLS
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ImGuiNET;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Prefs;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace T1InvRec.UI.ImGui.DebugOverlays;

/// <summary>
///     Scrollable left rail: InGame / Profiler tabs, color-grouped controls.
/// </summary>
internal static class StudioControlPanel {
    private const string CycleEachLaunch = "Cycle Each Launch";
    private static readonly Vector4 Studio = new(0.62f, 0.70f, 0.82f, 1f);
    private static readonly Vector4 Match = new(0.86f, 0.56f, 0.32f, 1f);
    private static readonly Vector4 AutoSkirmish = new(0.30f, 0.78f, 0.86f, 1f);
    private static readonly Vector4 AutoSkirmishBg = new(0.07f, 0.22f, 0.28f, 0.72f);
    private static readonly Vector4 AutoSkirmishFrame = new(0.14f, 0.42f, 0.52f, 0.95f);
    private static readonly Vector4 AutoSkirmishButton = new(0.16f, 0.50f, 0.60f, 1f);
    private static readonly Vector4 AutoSkirmishHover = new(0.22f, 0.62f, 0.72f, 1f);
    private static readonly Vector4 Time = new(0.28f, 0.78f, 0.74f, 1f);
    private static readonly Vector4 Render = new(0.92f, 0.42f, 0.28f, 1f);
    private static readonly Vector4 Sim = new(0.42f, 0.76f, 0.40f, 1f);
    private static readonly Vector4 Campaign = new(0.68f, 0.50f, 0.90f, 1f);
    private static readonly Vector4 Audio = new(0.92f, 0.76f, 0.30f, 1f);
    private static readonly Vector4 Net = new(0.48f, 0.64f, 0.88f, 1f);
    private static readonly string[] DifficultyComboItems = BuildDifficultyComboItems();
    private static readonly string[] PlayerComboItems = BuildPlayerComboItems();
    private static readonly string[] ColorComboItems = BuildColorComboItems();
    private static readonly string[] HourComboItems = BuildHourComboItems();
    private static readonly string[] FrameCapComboItems = ["Unlimited", "30", "60", "120", "144"];
    private static readonly int[] FrameCapValues = [0, 30, 60, 120, 144];

    private static int _infantry = 10;
    private static int _vehicles = 10;
    private static bool _resetGame = true;
    private static bool _resetDebug;
    private static bool _resetProfiler;
    private static bool _giveToAi;
    private static string _missionId = "";
    private static string _rank = "";
    private static string _gotoScreen = "options";
    private static bool _applySavedTab;

    public static void ApplySavedTab() {
        _applySavedTab = true;
    }

    public static void Draw(DebugTerminalSession session) {
        if (!ImGuiNET.ImGui.BeginTabBar("##studio_tabs", ImGuiTabBarFlags.None)) {
            return;
        }

        var saved = session.Runtime.StudioTab == 1 ? 1 : 0;
        var apply = _applySavedTab;
        if (apply) {
            _applySavedTab = false;
        }

        var inGameFlags = apply && saved == 0 ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        var profilerFlags = apply && saved == 1 ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        if (BeginTab("InGame", inGameFlags)) {
            RememberTab(session, 0);
            ScrollBody("##studio_ingame", () => DrawInGame(session));
            ImGuiNET.ImGui.EndTabItem();
        }

        if (BeginTab("Profiler", profilerFlags)) {
            RememberTab(session, 1);
            ScrollBody("##studio_profiler", () => DrawProfiler(session));
            ImGuiNET.ImGui.EndTabItem();
        }

        ImGuiNET.ImGui.EndTabBar();
    }

    private static unsafe bool BeginTab(string label, ImGuiTabItemFlags flags) {
        var n = Encoding.UTF8.GetByteCount(label);
        Span<byte> buf = stackalloc byte[n + 1];
        Encoding.UTF8.GetBytes(label, buf);
        buf[n] = 0;
        fixed (byte* p = buf) {
            return ImGuiNative.igBeginTabItem(p, null, flags) != 0;
        }
    }

    private static void RememberTab(DebugTerminalSession session, int index) {
        if (session.Runtime.StudioTab == index) {
            return;
        }

        session.Runtime.StudioTab = index;
        session.Runtime.PersistSession?.Invoke();
    }

    private static void DrawInGame(DebugTerminalSession session) {
        var runtime = session.Runtime;

        Header("Match", Match);
        Toggle(session, "Fog Of War", "fog", runtime.FogOfWar);
        Toggle(session, "Ai Can Bookmark", "ai_can_bookmark", runtime.AiCanBookmark);
        Toggle(session, "Max Unit Limit 10k", "max_unit_limit_10k", UnitCaps.EnforceHard);
        Toggle(session, "Disable Cooldown", "disable_cooldown", runtime.DisableCooldown);
        Toggle(session, "God Mode", "god", false);
        Toggle(session, "Freeze The Game", "freeze_the_game", runtime.FreezeGame);
        if (ImGuiNET.ImGui.Button("Win")) {
            session.ExecuteLine("win");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Lose")) {
            session.ExecuteLine("lose");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("End Mission")) {
            session.ExecuteLine("end_mission");
        }

        ImGuiNET.ImGui.Spacing();
        if (IntRow("Spawn Infantry", "##infCount", ref _infantry)) {
            session.ExecuteLine("spawn_infantry " + _infantry.ToString(CultureInfo.InvariantCulture));
        }

        if (IntRow("Spawn Vehicle", "##vehCount", ref _vehicles)) {
            session.ExecuteLine("spawn_vehicle " + _vehicles.ToString(CultureInfo.InvariantCulture));
        }

        if (CheckRow("Give Fund", "Give To Ai", ref _giveToAi)) {
            session.ExecuteLine("give_fund " + (_giveToAi ? "true" : "false"));
        }

        DrawAutoSkirmish(session);

        Header("Time", Time);
        var hour = DebugDayClock.HourOf(runtime.TimeOfDay);
        var hourIndex = 0;
        for (var i = 0; i < GameplayOptions.DayHours.Length; i++) {
            if (GameplayOptions.DayHours[i] <= hour) {
                hourIndex = i;
            }
        }

        if (LabeledCombo("Time Of Day", "##tod", ref hourIndex, HourComboItems)) {
            var pinned = GameplayOptions.DayHours[hourIndex];
            runtime.TimeOfDay = DebugDayClock.AtHour(pinned);
            runtime.JumpTimeOfDay = runtime.TimeOfDay;
            runtime.FreezeDay = true;
            Persist(session);
        }

        Toggle(session, "Freeze Day", "time_of_day", runtime.FreezeDay);
        var daySpeed = runtime.DayNightCycleSpeed;
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        if (ImGuiNET.ImGui.SliderInt("Day Night Speed", ref daySpeed, DebugTimeScale.Min, DebugTimeScale.Max)) {
            runtime.DayNightCycleSpeed = daySpeed;
            Persist(session);
        }

        Header("Render", Render);
        Toggle(session, "Tile Grid", "tile_grid", runtime.ShowTileGrid);
        Toggle(session, "Collision Box", "collision_box", runtime.ShowCollisionBox);
        Toggle(session, "Debug Hud", "debug_hud", runtime.ShowDebugInfo);
        Toggle(session, "Show Outer Edge", "show_outer_edge", runtime.PanUnbound);
        var capIndex = 0;
        for (var i = 0; i < FrameCapValues.Length; i++) {
            if (FrameCapValues[i] == DebugFrameCap.Clamp(runtime.FrameCap)) {
                capIndex = i;
                break;
            }
        }

        if (LabeledCombo("Frame Cap", "##frameCap", ref capIndex, FrameCapComboItems)) {
            session.ExecuteLine("frame_cap " + FrameCapValues[capIndex].ToString(CultureInfo.InvariantCulture));
        }

        Header("Campaign", Campaign);
        Toggle(session, "Unlock Campaigns", "unlock_campaigns", runtime.UnlockCampaigns);
        Toggle(session, "Unlock Speedrun", "unlock_speedrun", runtime.UnlockSpeedrun);
        Toggle(session, "Show Keys", "show_keys", runtime.ShowMenuKeys);
        if (TextRow("Complete Mission", "##missionId", ref _missionId, 64)
            && !string.IsNullOrWhiteSpace(_missionId)) {
            session.ExecuteLine("complete_mission " + _missionId.Trim());
        }

        if (ImGuiNET.ImGui.Button("Reset Progress")) {
            session.ExecuteLine("reset_progress");
        }

        if (TextRow("Set Rank", "##rank", ref _rank, 48) && !string.IsNullOrWhiteSpace(_rank)) {
            session.ExecuteLine("set_rank " + _rank.Trim());
        }

        if (TextRow("Goto", "##goto", ref _gotoScreen, 32) && !string.IsNullOrWhiteSpace(_gotoScreen)) {
            session.ExecuteLine("goto " + _gotoScreen.Trim());
        }

        if (ImGuiNET.ImGui.Button("Credits")) {
            session.ExecuteLine("credits");
        }

        Header("Audio", Audio);
        Toggle(session, "Hear Enemy", "hear_enemy", runtime.HearEnemyBaseControl);

        Header("Net And Save", Net);
        if (ImGuiNET.ImGui.Button("Net Status")) {
            session.ExecuteLine("net status");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Net Hash")) {
            session.ExecuteLine("net hash");
        }

        if (ImGuiNET.ImGui.Button("Save")) {
            session.ExecuteLine("save");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Load")) {
            session.ExecuteLine("load");
        }
    }

    private static void DrawAutoSkirmish(DebugTerminalSession session) {
        var runtime = session.Runtime;
        ImGuiNET.ImGui.Spacing();
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ChildBg, AutoSkirmishBg);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Border, AutoSkirmish);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.FrameBg, AutoSkirmishFrame);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, AutoSkirmishHover);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Button, AutoSkirmishButton);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ButtonHovered, AutoSkirmishHover);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.CheckMark, AutoSkirmish);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Header, AutoSkirmishFrame);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.HeaderHovered, AutoSkirmishHover);
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.PopupBg, AutoSkirmishBg);
        if (!ImGuiNET.ImGui.BeginChild(
                "##auto_skirmish",
                Vector2.Zero,
                ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY,
                ImGuiWindowFlags.None)) {
            ImGuiNET.ImGui.EndChild();
            ImGuiNET.ImGui.PopStyleColor(10);
            return;
        }

        Header("Auto Skirmish", AutoSkirmish);
        Toggle(session, "Start Skirmish On Boot", "auto_skirmish", runtime.AutoSkirmish);

        var maps = AutoSkirmishMaps.ForRuntime(runtime);
        var mapItems = new string[maps.Count + 1];
        mapItems[0] = CycleEachLaunch;
        var mapIndex = 0;
        for (var i = 0; i < maps.Count; i++) {
            mapItems[i + 1] = maps[i].Name + "  (" + maps[i].Id + ")";
            if (!runtime.AutoSkirmishCycleMaps
                && maps[i].Id.Equals(runtime.AutoSkirmishMapId, StringComparison.OrdinalIgnoreCase)) {
                mapIndex = i + 1;
            }
        }

        if (LabeledCombo("Map", "##asMap", ref mapIndex, mapItems)) {
            runtime.AutoSkirmishCycleMaps = mapIndex == 0;
            runtime.AutoSkirmishMapId = mapIndex == 0 ? "" : maps[mapIndex - 1].Id;
            Persist(session);
        }

        var difficultyIndex = runtime.AutoSkirmishCycleDifficulty
            ? 0
            : 1 + Math.Clamp(runtime.AutoSkirmishDifficulty, 0, AiDifficultyCatalog.All.Count - 1);
        if (LabeledCombo("AI Difficulty", "##asDiff", ref difficultyIndex, DifficultyComboItems)) {
            runtime.AutoSkirmishCycleDifficulty = difficultyIndex == 0;
            if (difficultyIndex > 0) {
                runtime.AutoSkirmishDifficulty = difficultyIndex - 1;
            }

            Persist(session);
        }

        var playerIndex = runtime.AutoSkirmishCyclePlayers
            ? 0
            : 1 + (AutoSkirmishLayout.ClampPlayers(runtime.AutoSkirmishPlayerCount) - AutoSkirmishLayout.MinPlayers);
        if (LabeledCombo("Players", "##asPlayers", ref playerIndex, PlayerComboItems)) {
            runtime.AutoSkirmishCyclePlayers = playerIndex == 0;
            if (playerIndex > 0) {
                runtime.AutoSkirmishPlayerCount = AutoSkirmishLayout.MinPlayers + playerIndex - 1;
            }

            Persist(session);
        }

        var colorIndex = runtime.AutoSkirmishCycleColors
            ? 0
            : 1 + AutoSkirmishColors.Wrap(runtime.AutoSkirmishCycleColorIndex);
        var swatchIndex = AutoSkirmishColors.Wrap(runtime.AutoSkirmishCycleColorIndex);
        var (sr, sg, sb) = SlotPalette.Hex[swatchIndex];
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextUnformatted("Team Colors");
        ImGuiNET.ImGui.SetNextItemWidth(Math.Max(80f, ImGuiNET.ImGui.GetContentRegionAvail().X - 28f));
        var colorChanged = ImGuiNET.ImGui.Combo("##asColors", ref colorIndex, ColorComboItems, ColorComboItems.Length);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.ColorButton(
            "##asColorSwatch",
            new Vector4(sr / 255f, sg / 255f, sb / 255f, 1f),
            ImGuiColorEditFlags.NoTooltip | ImGuiColorEditFlags.NoDragDrop,
            new Vector2(22f, 22f));
        if (colorChanged) {
            runtime.AutoSkirmishCycleColors = colorIndex == 0;
            if (colorIndex > 0) {
                runtime.AutoSkirmishCycleColorIndex = colorIndex - 1;
            }

            Persist(session);
        }

        if (ImGuiNET.ImGui.Button("Start Skirmish Now")) {
            session.ExecuteLine("start_skirmish");
        }

        ImGuiNET.ImGui.EndChild();
        ImGuiNET.ImGui.PopStyleColor(10);
    }

    private static void Persist(DebugTerminalSession session) {
        session.Runtime.PersistSession?.Invoke();
    }

    private static string[] BuildDifficultyComboItems() {
        var items = new string[AiDifficultyCatalog.All.Count + 1];
        items[0] = CycleEachLaunch;
        for (var i = 0; i < AiDifficultyCatalog.All.Count; i++) {
            items[i + 1] = AiDifficultyCatalog.DisplayName(AiDifficultyCatalog.All[i]);
        }

        return items;
    }

    private static string[] BuildPlayerComboItems() {
        var count = AutoSkirmishLayout.MaxPlayers - AutoSkirmishLayout.MinPlayers + 1;
        var items = new string[count + 1];
        items[0] = CycleEachLaunch;
        for (var i = 0; i < count; i++) {
            items[i + 1] = AutoSkirmishLayout.PlayerOptionLabel(AutoSkirmishLayout.MinPlayers + i);
        }

        return items;
    }

    private static string[] BuildColorComboItems() {
        var items = new string[SlotPalette.Count + 1];
        items[0] = CycleEachLaunch;
        for (var i = 0; i < SlotPalette.Count; i++) {
            items[i + 1] = SlotPalette.Label(i);
        }

        return items;
    }

    private static string[] BuildHourComboItems() {
        var items = new string[GameplayOptions.DayHours.Length];
        for (var i = 0; i < items.Length; i++) {
            items[i] = GameplayOptions.DayHours[i].ToString("00") + ":00";
        }

        return items;
    }

    private static void DrawProfiler(DebugTerminalSession session) {
        var runtime = session.Runtime;

        Header("Studio", Studio);
        if (ImGuiNET.ImGui.Button("Clear Log")) {
            session.ExecuteLine("clear");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Close")) {
            session.ExecuteLine("quit");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Help")) {
            session.ExecuteLine("help");
        }

        if (ImGuiNET.ImGui.Button("Version")) {
            session.ExecuteLine("version");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("Data Hash")) {
            session.ExecuteLine("data_hash");
        }

        Toggle(session, "Track Performance", "t1_profiler", RtsProfiler.IsTrackingActive);

        Header("Reset Saved", Studio);
        if (ImGuiNET.ImGui.Button("Reset Selected")) {
            var parts = new List<string>();
            if (_resetGame) {
                parts.Add("game");
            }

            if (_resetDebug) {
                parts.Add("debug");
            }

            if (_resetProfiler) {
                parts.Add("profiler");
            }

            if (parts.Count > 0) {
                session.ExecuteLine("reset " + string.Join(' ', parts));
            }
        }

        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox("Game##rst", ref _resetGame);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox("Debug##rst", ref _resetDebug);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox("Profiler##rst", ref _resetProfiler);

        if (ImGuiNET.ImGui.Button("Reset All")) {
            session.ExecuteLine("reset all");
        }

        Header("Sim Cuts", Sim);
        Toggle(session, "Turn Off Ai", "turn_off_ai", runtime.TurnOffAi);
        Toggle(session, "Turn Off Path Finding", "turn_off_path_finding", runtime.TurnOffPathFinding);
        Toggle(session, "Turn Off Collision", "turn_off_collision", runtime.TurnOffCollision);
        Toggle(session, "Turn Off Spatial Queries", "turn_off_spatial_queries", runtime.TurnOffSpatialQueries);
        Toggle(session, "Turn Off Combat", "turn_off_combat", runtime.TurnOffCombat);
        Toggle(session, "Turn Off Movement", "turn_off_movement", runtime.TurnOffMovement);
    }

    private static void ScrollBody(string id, Action draw) {
        if (!ImGuiNET.ImGui.BeginChild(id, System.Numerics.Vector2.Zero, ImGuiChildFlags.None, ImGuiWindowFlags.AlwaysVerticalScrollbar)) {
            ImGuiNET.ImGui.EndChild();
            return;
        }

        draw();
        ImGuiNET.ImGui.EndChild();
    }

    private static void Header(string title, Vector4 color) {
        ImGuiNET.ImGui.Spacing();
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGuiNET.ImGui.SeparatorText(title);
        ImGuiNET.ImGui.PopStyleColor();
    }

    private static void Toggle(DebugTerminalSession session, string label, string command, bool value) {
        var next = value;
        if (ImGuiNET.ImGui.Checkbox(label, ref next) && next != value) {
            session.ExecuteLine(command + " " + (next ? "true" : "false"));
        }
    }

    private static bool IntRow(string button, string id, ref int value) {
        var clicked = ImGuiNET.ImGui.Button(button);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        ImGuiNET.ImGui.InputInt(id, ref value);
        return clicked;
    }

    private static bool TextRow(string button, string id, ref string value, uint max) {
        var clicked = ImGuiNET.ImGui.Button(button);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        ImGuiNET.ImGui.InputText(id, ref value, max);
        return clicked;
    }

    private static bool LabeledCombo(string label, string id, ref int index, string[] items) {
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextUnformatted(label);
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        return ImGuiNET.ImGui.Combo(id, ref index, items, items.Length);
    }

    private static bool CheckRow(string button, string checkLabel, ref bool value) {
        var clicked = ImGuiNET.ImGui.Button(button);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox(checkLabel, ref value);
        return clicked;
    }
}
#endif
