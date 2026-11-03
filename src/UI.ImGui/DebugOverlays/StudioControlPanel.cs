#if T1_DEVTOOLS
using System.Globalization;
using ImGuiNET;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Menus;
using Vector4 = System.Numerics.Vector4;

namespace T1InvRec.UI.ImGui.DebugOverlays;

/// <summary>
///     Scrollable left rail: InGame / Profiler tabs, color-grouped controls.
/// </summary>
internal static class StudioControlPanel {
    private static readonly Vector4 Studio = new(0.62f, 0.70f, 0.82f, 1f);
    private static readonly Vector4 Match = new(0.86f, 0.56f, 0.32f, 1f);
    private static readonly Vector4 Time = new(0.28f, 0.78f, 0.74f, 1f);
    private static readonly Vector4 Render = new(0.92f, 0.42f, 0.28f, 1f);
    private static readonly Vector4 Sim = new(0.42f, 0.76f, 0.40f, 1f);
    private static readonly Vector4 Campaign = new(0.68f, 0.50f, 0.90f, 1f);
    private static readonly Vector4 Audio = new(0.92f, 0.76f, 0.30f, 1f);
    private static readonly Vector4 Net = new(0.48f, 0.64f, 0.88f, 1f);

    private static int _infantry = 10;
    private static int _vehicles = 10;
    private static bool _resetGame = true;
    private static bool _resetDebug;
    private static bool _resetProfiler;
    private static bool _giveToAi;
    private static string _missionId = "";
    private static string _rank = "";
    private static string _gotoScreen = "options";
    private static int _windowPreset;

    public static void Draw(DebugTerminalSession session) {
        if (!ImGuiNET.ImGui.BeginTabBar("##studio_tabs", ImGuiTabBarFlags.None)) {
            return;
        }

        if (ImGuiNET.ImGui.BeginTabItem("InGame")) {
            ScrollBody("##studio_ingame", () => DrawInGame(session));
            ImGuiNET.ImGui.EndTabItem();
        }

        if (ImGuiNET.ImGui.BeginTabItem("Profiler")) {
            ScrollBody("##studio_profiler", () => DrawProfiler(session));
            ImGuiNET.ImGui.EndTabItem();
        }

        ImGuiNET.ImGui.EndTabBar();
    }

    private static void DrawInGame(DebugTerminalSession session) {
        var runtime = session.Runtime;

        Header("Match", Match);
        Toggle(session, "Fog Of War", "fog", runtime.FogOfWar);
        Toggle(session, "Max Unit Limit 10k", "max_unit_limit_10k", UnitCaps.EnforceHard);
        Toggle(session, "Disable Cooldown", "disable_cooldown", runtime.DisableCooldown);
        Toggle(session, "God Mode", "god", false);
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

        ImGuiNET.ImGui.Spacing();
        if (ImGuiNET.ImGui.Button("Start Skirmish")) {
            session.ExecuteLine("start_skirmish");
        }

        ImGuiNET.ImGui.SameLine();
        if (ImGuiNET.ImGui.Button("List Maps")) {
            session.ExecuteLine("list_maps");
        }

        Toggle(session, "Auto Skirmish", "auto_skirmish", runtime.AutoSkirmish);
        var difficulty = runtime.AutoSkirmishDifficulty;
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        if (ImGuiNET.ImGui.SliderInt("Ai Difficulty", ref difficulty, 0, 7)) {
            session.ExecuteLine("auto_skirmish " + difficulty.ToString(CultureInfo.InvariantCulture));
        }

        var teams = runtime.AutoSkirmishPlayerCount;
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        if (ImGuiNET.ImGui.SliderInt("Players", ref teams, AutoSkirmishLayout.MinPlayers, AutoSkirmishLayout.MaxPlayers)) {
            session.ExecuteLine("auto_skirmish " + teams.ToString(CultureInfo.InvariantCulture));
        }

        Header("Time", Time);
        var gameSpeed = runtime.GameSpeedSetting;
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        if (ImGuiNET.ImGui.SliderInt("Game Speed", ref gameSpeed, DebugTimeScale.Min, DebugTimeScale.Max)) {
            session.ExecuteLine("game_speed " + gameSpeed.ToString(CultureInfo.InvariantCulture));
        }

        var daySpeed = runtime.DayNightCycleSpeed;
        ImGuiNET.ImGui.SetNextItemWidth(-1f);
        if (ImGuiNET.ImGui.SliderInt("Day Night Speed", ref daySpeed, DebugTimeScale.Min, DebugTimeScale.Max)) {
            session.ExecuteLine("day_night_speed " + daySpeed.ToString(CultureInfo.InvariantCulture));
        }

        Toggle(session, "Freeze Day", "time_of_day", runtime.FreezeDay);
        Toggle(session, "Freeze The Game", "freeze_the_game", runtime.FreezeGame);

        Header("Render", Render);
        Toggle(session, "Tile Grid", "tile_grid", runtime.ShowTileGrid);
        Toggle(session, "Collision Box", "collision_box", runtime.ShowCollisionBox);
        Toggle(session, "Debug Hud", "debug_hud", runtime.ShowDebugInfo);
        Toggle(session, "Show Outer Edge", "show_outer_edge", runtime.PanUnbound);
        var presets = new[] { "Hd", "2k", "4k" };
        if (ComboRow("Apply Window Size", "##winSize", ref _windowPreset, presets)) {
            session.ExecuteLine("set_default_window_size " + presets[_windowPreset].ToLowerInvariant());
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
        ImGuiNET.ImGui.Checkbox("Game##rst", ref _resetGame);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox("Debug##rst", ref _resetDebug);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.Checkbox("Profiler##rst", ref _resetProfiler);
        ImGuiNET.ImGui.SameLine();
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
        PushFieldWidth(button);
        ImGuiNET.ImGui.InputInt(id, ref value);
        ImGuiNET.ImGui.SameLine();
        return ImGuiNET.ImGui.Button(button);
    }

    private static bool TextRow(string button, string id, ref string value, uint max) {
        PushFieldWidth(button);
        ImGuiNET.ImGui.InputText(id, ref value, max);
        ImGuiNET.ImGui.SameLine();
        return ImGuiNET.ImGui.Button(button);
    }

    private static bool ComboRow(string button, string id, ref int index, string[] items) {
        PushFieldWidth(button);
        ImGuiNET.ImGui.Combo(id, ref index, items, items.Length);
        ImGuiNET.ImGui.SameLine();
        return ImGuiNET.ImGui.Button(button);
    }

    private static bool CheckRow(string button, string checkLabel, ref bool value) {
        ImGuiNET.ImGui.Checkbox(checkLabel, ref value);
        ImGuiNET.ImGui.SameLine();
        return ImGuiNET.ImGui.Button(button);
    }

    private static void PushFieldWidth(string button) {
        var style = ImGuiNET.ImGui.GetStyle();
        var buttonW = ImGuiNET.ImGui.CalcTextSize(button).X + style.FramePadding.X * 2f;
        var avail = ImGuiNET.ImGui.GetContentRegionAvail().X;
        ImGuiNET.ImGui.SetNextItemWidth(Math.Max(72f, avail - buttonW - style.ItemSpacing.X));
    }
}
#endif
