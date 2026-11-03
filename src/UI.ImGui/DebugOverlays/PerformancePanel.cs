#if T1_DEVTOOLS
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using ImGuiNET;
using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace T1InvRec.UI.ImGui.DebugOverlays;

/// <summary>
///     Live studio profiler: left command rail + right metrics / log. Never pauses sim.
/// </summary>
public static class PerformancePanel {
    private const string Title = "Studio Profiler";
    private const float LeftWidth = 392f;
    private const float PlotHeight = 64f;
    private const float TableHeight = 180f;
    private const float LogHeight = 140f;
    private const ImGuiWindowFlags Flags =
        ImGuiWindowFlags.NoScrollbar
        | ImGuiWindowFlags.NoScrollWithMouse
        | ImGuiWindowFlags.NoSavedSettings;
    private const ImGuiTableFlags TableFlags =
        ImGuiTableFlags.Borders
        | ImGuiTableFlags.RowBg
        | ImGuiTableFlags.SizingStretchProp
        | ImGuiTableFlags.ScrollY;
    private const ImGuiTableFlags CutsTableFlags =
        ImGuiTableFlags.Borders
        | ImGuiTableFlags.RowBg
        | ImGuiTableFlags.SizingStretchProp;
    private const ImGuiTreeNodeFlags TreeFlags =
        ImGuiTreeNodeFlags.DefaultOpen
        | ImGuiTreeNodeFlags.SpanFullWidth
        | ImGuiTreeNodeFlags.FramePadding;
    private const ImGuiTreeNodeFlags LeafFlags =
        ImGuiTreeNodeFlags.Leaf
        | ImGuiTreeNodeFlags.NoTreePushOnOpen
        | ImGuiTreeNodeFlags.SpanFullWidth
        | ImGuiTreeNodeFlags.FramePadding;

    private static readonly Vector4 Green = new(0.28f, 0.86f, 0.40f, 1f);
    private static readonly Vector4 Red = new(0.95f, 0.24f, 0.24f, 1f);
    private static readonly Vector4 Amber = new(0.92f, 0.78f, 0.28f, 1f);
    private static readonly Vector4 Muted = new(0.72f, 0.74f, 0.78f, 1f);
    private static readonly Vector4 TitleCol = new(0.92f, 0.94f, 0.98f, 1f);
    private static readonly byte[] Utf8 = new byte[48];
    private static readonly char[] Chars = new char[32];

    /// <summary>Last drawn window in backbuffer pixels. Empty when the profiler is off.</summary>
    public static Rectangle LastScreenRect { get; private set; }

    /// <summary>True while <c>~</c> has the studio panel open.</summary>
    public static bool Open { get; set; }

    private static DebugTerminalSession? _session;
    private static bool _placed;

    public static void Bind(DebugTerminalSession session) {
        _session = session;
    }

    public static void ForgetPlacement() {
        _placed = false;
    }

    public static void Draw() {
        if (!Open) {
            LastScreenRect = Rectangle.Empty;
            _placed = false;
            return;
        }

        if (!RtsProfiler.IsTrackingActive) {
            RtsProfiler.SetActive(true);
        }

        PlaceWindow();
        var open = true;
        if (!ImGuiNET.ImGui.Begin(Title, ref open, Flags)) {
            ClampToDisplay();
            CaptureBounds();
            PersistBounds();
            ImGuiNET.ImGui.End();
            if (!open) {
                RequestClose();
            }

            return;
        }

        if (!open) {
            ImGuiNET.ImGui.End();
            RequestClose();
            return;
        }

        ClampToDisplay();
        CaptureBounds();
        PersistBounds();

        if (_session is not null
            && ImGuiNET.ImGui.BeginChild(
                "##studio_left",
                new Vector2(LeftWidth, 0f),
                ImGuiChildFlags.Borders,
                ImGuiWindowFlags.None)) {
            StudioControlPanel.Draw(_session);
            ImGuiNET.ImGui.EndChild();
            ImGuiNET.ImGui.SameLine();
        }

        if (ImGuiNET.ImGui.BeginChild("##studio_right", Vector2.Zero, ImGuiChildFlags.None, ImGuiWindowFlags.None)) {
            DrawHeader();
            ImGuiNET.ImGui.Separator();
            DrawKpis();
            DrawPlot();
            ImGuiNET.ImGui.Separator();
            DrawOutputLog();
            ImGuiNET.ImGui.Separator();
            DrawCuts();
            ImGuiNET.ImGui.Separator();
            DrawTable();
            ImGuiNET.ImGui.Separator();
            DrawSpikes();
            ImGuiNET.ImGui.EndChild();
        }

        ImGuiNET.ImGui.End();
    }

    private static void PlaceWindow() {
        var io = ImGuiNET.ImGui.GetIO();
        var display = io.DisplaySize;
        var min = new Vector2(Math.Min(860f, display.X), Math.Min(520f, display.Y));
        ImGuiNET.ImGui.SetNextWindowSizeConstraints(min, display);

        var runtime = _session?.Runtime;
        var recenter = runtime is { RequestStudioRecenter: true };
        if (recenter && runtime is not null) {
            runtime.RequestStudioRecenter = false;
            runtime.HasStudioWindow = false;
            _placed = false;
        }

        if (_placed) {
            return;
        }

        var width = Math.Min(1180f, display.X * 0.92f);
        var height = Math.Min(760f, display.Y * 0.92f);
        if (runtime is { HasStudioWindow: true } && runtime.StudioW > 0 && runtime.StudioH > 0) {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(runtime.StudioX, runtime.StudioY), ImGuiCond.Always);
            ImGuiNET.ImGui.SetNextWindowSize(new Vector2(runtime.StudioW, runtime.StudioH), ImGuiCond.Always);
        } else {
            ImGuiNET.ImGui.SetNextWindowPos(
                new Vector2(display.X * 0.5f, display.Y * 0.5f),
                ImGuiCond.Always,
                new Vector2(0.5f, 0.5f));
            ImGuiNET.ImGui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.Always);
        }

        _placed = true;
    }

    private static void ClampToDisplay() {
        var display = ImGuiNET.ImGui.GetIO().DisplaySize;
        var pos = ImGuiNET.ImGui.GetWindowPos();
        var size = ImGuiNET.ImGui.GetWindowSize();
        var maxW = Math.Max(160f, display.X);
        var maxH = Math.Max(160f, display.Y);
        size.X = Math.Clamp(size.X, 160f, maxW);
        size.Y = Math.Clamp(size.Y, 160f, maxH);
        pos.X = Math.Clamp(pos.X, 0f, Math.Max(0f, display.X - size.X));
        pos.Y = Math.Clamp(pos.Y, 0f, Math.Max(0f, display.Y - size.Y));
        ImGuiNET.ImGui.SetWindowSize(size);
        ImGuiNET.ImGui.SetWindowPos(pos);
    }

    private static void PersistBounds() {
        var runtime = _session?.Runtime;
        if (runtime is null) {
            return;
        }

        var pos = ImGuiNET.ImGui.GetWindowPos();
        var size = ImGuiNET.ImGui.GetWindowSize();
        var x = (int)MathF.Round(pos.X);
        var y = (int)MathF.Round(pos.Y);
        var w = Math.Max(0, (int)MathF.Round(size.X));
        var h = Math.Max(0, (int)MathF.Round(size.Y));
        if (runtime.HasStudioWindow
            && runtime.StudioX == x
            && runtime.StudioY == y
            && runtime.StudioW == w
            && runtime.StudioH == h) {
            return;
        }

        runtime.HasStudioWindow = true;
        runtime.StudioX = x;
        runtime.StudioY = y;
        runtime.StudioW = w;
        runtime.StudioH = h;
        runtime.PersistSession?.Invoke();
    }

    private static void RequestClose() {
        LastScreenRect = Rectangle.Empty;
        Open = false;
        _placed = false;
        RtsProfiler.HandleDebugCommand(RtsProfiler.DisableArgs);
        if (_session is not null) {
            _session.Runtime.CloseOverlayRequested = true;
        }
    }

    private static void DrawOutputLog() {
        ImGuiNET.ImGui.SetWindowFontScale(1.1f);
        ImGuiNET.ImGui.TextUnformatted("Output Log");
        ImGuiNET.ImGui.SetWindowFontScale(1f);
        if (!ImGuiNET.ImGui.BeginChild(
                "##studio_log",
                new Vector2(0f, LogHeight),
                ImGuiChildFlags.Borders,
                ImGuiWindowFlags.HorizontalScrollbar)) {
            ImGuiNET.ImGui.EndChild();
            return;
        }

        if (_session is null || _session.Scrollback.Count == 0) {
            ImGuiNET.ImGui.TextColored(Muted, "Command output appears here.");
        } else {
            foreach (var line in _session.Scrollback) {
                var color = line.Kind switch {
                    DebugLogKind.Error => Red,
                    DebugLogKind.Input => Amber,
                    DebugLogKind.Group => TitleCol,
                    _ => Muted
                };
                ImGuiNET.ImGui.TextColored(color, line.Text);
            }

            if (ImGuiNET.ImGui.GetScrollY() >= ImGuiNET.ImGui.GetScrollMaxY() - 8f) {
                ImGuiNET.ImGui.SetScrollHereY(1f);
            }
        }

        ImGuiNET.ImGui.EndChild();
    }

    private static void CaptureBounds() {
        var pos = ImGuiNET.ImGui.GetWindowPos();
        var size = ImGuiNET.ImGui.GetWindowSize();
        LastScreenRect = new Rectangle(
            (int)pos.X,
            (int)pos.Y,
            Math.Max(0, (int)MathF.Ceiling(size.X)),
            Math.Max(0, (int)MathF.Ceiling(size.Y)));
    }

    private static void DrawHeader() {
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Text, TitleCol);
        ImGuiNET.ImGui.SetWindowFontScale(1.15f);
        ImGuiNET.ImGui.TextUnformatted("Live match  ·  sim keeps ticking");
        ImGuiNET.ImGui.SetWindowFontScale(1f);
        ImGuiNET.ImGui.PopStyleColor();
        ImGuiNET.ImGui.TextColored(Muted, "Cut a system (red) to isolate CPU. Green = that system is running. Safe bypass — no crash. Left rail stays visible.");
    }

    private static void DrawKpis() {
        if (!ImGuiNET.ImGui.BeginTable("hp_kpis", 6, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchSame)) {
            return;
        }

        ImGuiNET.ImGui.TableNextRow();
        KpiCell("this frame", RtsProfiler.FrameMs);
        KpiCell("avg 60", RtsProfiler.FrameAvg60Ms);
        KpiCell("peak 120", RtsProfiler.FramePeak120Ms);
        CountCell("selected", RtsProfiler.SelectedCount);
        CountCell("sim ticks", RtsProfiler.SimSteps);
        AllocCell();
        ImGuiNET.ImGui.EndTable();
        var gcLine = RtsProfiler.Gc0 + RtsProfiler.Gc1 + RtsProfiler.Gc2 > 0
            ? "GC this frame  gen0 " + RtsProfiler.Gc0 + "  gen1 " + RtsProfiler.Gc1 + "  gen2 " + RtsProfiler.Gc2
            : "GC this frame  none";
        ImGuiNET.ImGui.TextColored(
            RtsProfiler.Gc0 + RtsProfiler.Gc1 + RtsProfiler.Gc2 > 0 ? Red : Muted,
            gcLine);
        var catchLine = "catch-up  ran " + RtsProfiler.SimSteps.ToString(CultureInfo.InvariantCulture)
            + "  wanted " + RtsProfiler.SimStepsWanted.ToString(CultureInfo.InvariantCulture)
            + "  tick " + RtsProfiler.SimTickAvgMs.ToString("F1", CultureInfo.InvariantCulture) + " ms"
            + "  backlog " + RtsProfiler.SimBacklogMs.ToString("F0", CultureInfo.InvariantCulture) + " ms"
            + (RtsProfiler.SimCatchUpCapped ? "  CAPPED" : "");
        ImGuiNET.ImGui.TextColored(RtsProfiler.SimCatchUpCapped || RtsProfiler.SimSteps >= 3 ? Red : Muted, catchLine);
        var steps = Math.Max(1, RtsProfiler.SimSteps);
        var colMs = CollisionFrameMs();
        ImGuiNET.ImGui.TextColored(
            colMs > 40f ? Red : Muted,
            "collision  " + (colMs / steps).ToString("F1", CultureInfo.InvariantCulture) + " ms/tick × "
            + RtsProfiler.SimSteps.ToString(CultureInfo.InvariantCulture)
            + "  (" + colMs.ToString("F1", CultureInfo.InvariantCulture) + " ms frame)  q "
            + RtsProfiler.ColQueries.ToString(CultureInfo.InvariantCulture)
            + "  cand " + RtsProfiler.ColCandidates.ToString(CultureInfo.InvariantCulture)
            + "  pairs " + RtsProfiler.ColPairs.ToString(CultureInfo.InvariantCulture)
            + "  maxN " + RtsProfiler.ColMaxNeighbors.ToString(CultureInfo.InvariantCulture));
        ImGuiNET.ImGui.TextColored(
            RtsProfiler.AiActed && RtsProfiler.AiHostiles > 1000 ? Amber : Muted,
            "AI  tick " + RtsProfiler.AiTick.ToString(CultureInfo.InvariantCulture)
            + (RtsProfiler.AiActed ? "  ACT" : "  wait")
            + "  cd " + RtsProfiler.AiCooldown.ToString(CultureInfo.InvariantCulture)
            + "  hostiles " + RtsProfiler.AiHostiles.ToString(CultureInfo.InvariantCulture)
            + "  idle " + RtsProfiler.AiIdle.ToString(CultureInfo.InvariantCulture)
            + "  orders " + RtsProfiler.AiOrders.ToString(CultureInfo.InvariantCulture));
        ImGuiNET.ImGui.TextColored(
            RtsProfiler.AllocKb > 256f ? Red : Muted,
            "alloc KB  AI " + RtsProfiler.AiAllocKb.ToString("F0", CultureInfo.InvariantCulture)
            + "  col " + RtsProfiler.ColAllocKb.ToString("F0", CultureInfo.InvariantCulture)
            + "  path " + RtsProfiler.PathAllocKb.ToString("F0", CultureInfo.InvariantCulture)
            + "  snap " + RtsProfiler.SnapAllocKb.ToString("F0", CultureInfo.InvariantCulture));
    }

    private static float CollisionFrameMs() {
        var n = RtsProfiler.SampleCount;
        for (var i = 0; i < n; i++) {
            ref readonly var sample = ref RtsProfiler.SampleAt(i);
            if (sample.Name == "Collision") {
                return sample.CurrentMs;
            }
        }

        return 0f;
    }

    private static void CountCell(string label, int value) {
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.TextColored(Muted, label);
        ImGuiNET.ImGui.SetWindowFontScale(1.45f);
        ImGuiNET.ImGui.TextUnformatted(value.ToString(CultureInfo.InvariantCulture));
        ImGuiNET.ImGui.SetWindowFontScale(1f);
    }

    private static void AllocCell() {
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.TextColored(Muted, "alloc KB");
        ImGuiNET.ImGui.SetWindowFontScale(1.45f);
        ImGuiNET.ImGui.TextColored(RtsProfiler.AllocKb > 256f ? Red : Muted, RtsProfiler.AllocKb.ToString("F0", CultureInfo.InvariantCulture));
        ImGuiNET.ImGui.SetWindowFontScale(1f);
    }

    private static void KpiCell(string label, float ms) {
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.TextColored(Muted, label);
        ImGuiNET.ImGui.SetWindowFontScale(1.45f);
        ImGuiNET.ImGui.TextColored(BudgetColor(ms), FormatMs(ms));
        ImGuiNET.ImGui.SetWindowFontScale(1f);
    }

    private static Vector4 BudgetColor(float ms) {
        if (ms < 8f) {
            return Green;
        }

        return ms < 16.7f ? Amber : Red;
    }

    private static void DrawPlot() {
        var count = RtsProfiler.PlotCount;
        var yMax = RtsProfiler.FramePeak120Ms;
        if (yMax < 8f) {
            yMax = 8f;
        }

        ImGuiNET.ImGui.Spacing();
        if (count <= 0) {
            ImGuiNET.ImGui.Dummy(new Vector2(ImGuiNET.ImGui.GetContentRegionAvail().X, PlotHeight));
            return;
        }

        ImGuiNET.ImGui.PlotLines(
            "##hp_frame_plot",
            ref RtsProfiler.PlotValues[0],
            count,
            RtsProfiler.PlotOffset,
            "300-frame ms",
            0f,
            yMax * 1.15f,
            new Vector2(-1f, PlotHeight));
    }

    private static void DrawSpikes() {
        ImGuiNET.ImGui.SetWindowFontScale(1.1f);
        ImGuiNET.ImGui.TextUnformatted("Spike log  (≥ 50 ms)");
        ImGuiNET.ImGui.SetWindowFontScale(1f);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextColored(Muted, "  drag the window taller to see more");

        if (!ImGuiNET.ImGui.BeginChild("##hp_spike_log", Vector2.Zero, ImGuiChildFlags.Borders, ImGuiWindowFlags.HorizontalScrollbar)) {
            ImGuiNET.ImGui.EndChild();
            return;
        }

        var n = RtsProfiler.SpikeCount;
        if (n <= 0) {
            ImGuiNET.ImGui.TextColored(Muted, "No frame ≥ 50 ms captured yet. 10 Hz sim ticks on uncapped draw look like small periodic bumps — a freeze is a row here.");
        } else {
            for (var i = n - 1; i >= 0; i--) {
                var spike = RtsProfiler.SpikeChronological(i);
                var owner = spike.ScopeCount > 1 ? spike.ScopeNames[1] : "Frame";
                var ownerMs = 0f;
                for (var s = 1; s < spike.ScopeCount; s++) {
                    if (spike.ScopeMs[s] > ownerMs) {
                        ownerMs = spike.ScopeMs[s];
                        owner = spike.ScopeNames[s];
                    }
                }

                ImGuiNET.ImGui.TextColored(
                    spike.FrameMs >= 500f ? Red : Amber,
                    "f" + spike.Frame.ToString(CultureInfo.InvariantCulture)
                    + "  " + spike.FrameMs.ToString("F0", CultureInfo.InvariantCulture) + " ms  "
                    + owner + " " + ownerMs.ToString("F1", CultureInfo.InvariantCulture) + " ms  "
                    + "sel " + spike.Selected.ToString(CultureInfo.InvariantCulture)
                    + "  units " + spike.Units.ToString(CultureInfo.InvariantCulture)
                    + "  sim " + spike.SimSteps.ToString(CultureInfo.InvariantCulture)
                    + "/" + spike.SimStepsWanted.ToString(CultureInfo.InvariantCulture)
                    + (spike.CatchUpCapped ? " CAP" : "")
                    + "  alloc " + spike.AllocKb.ToString("F0", CultureInfo.InvariantCulture) + " KB"
                    + (spike.Gc0 + spike.Gc1 + spike.Gc2 > 0 ? "  GC" : ""));
            }
        }

        ImGuiNET.ImGui.EndChild();
    }

    private static void DrawCuts() {
        ImGuiNET.ImGui.SetWindowFontScale(1.1f);
        ImGuiNET.ImGui.TextUnformatted("System cuts");
        ImGuiNET.ImGui.SetWindowFontScale(1f);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextColored(Green, "  GREEN running");
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextColored(Red, "  RED bypassed");
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextColored(Amber, "  N/A unavailable");
        ImGuiNET.ImGui.TextColored(Muted, "Click a flag or checkbox. Same flags persist in debug prefs and the left Sim Cuts group.");

        if (!ImGuiNET.ImGui.BeginTable("hp_cuts", 4, CutsTableFlags)) {
            return;
        }

        ImGuiNET.ImGui.TableSetupColumn("System", ImGuiTableColumnFlags.WidthFixed, 150f);
        ImGuiNET.ImGui.TableSetupColumn("Flag", ImGuiTableColumnFlags.WidthFixed, 88f);
        ImGuiNET.ImGui.TableSetupColumn("When red", ImGuiTableColumnFlags.WidthStretch, 2.2f);
        ImGuiNET.ImGui.TableSetupColumn("Run", ImGuiTableColumnFlags.WidthFixed, 52f);
        ImGuiNET.ImGui.TableHeadersRow();

        CutRow(
            "AI",
            !SimPerfCuts.TurnOffAi,
            "Skirmish commanders idle. Player commands still apply.",
            running => SimPerfCuts.TurnOffAi = !running);
        CutRow(
            "Pathfinding",
            !SimPerfCuts.TurnOffPathFinding,
            "No A*, region path, flow, or terrain detour. Units walk straight at Goal.",
            running => SimPerfCuts.TurnOffPathFinding = !running);
        CutRow(
            "Collision",
            !SimPerfCuts.TurnOffCollision,
            "No separate / sidestep / make-way. Units may overlap.",
            running => SimPerfCuts.TurnOffCollision = !running);
        CutRow(
            "Spatial queries",
            !SimPerfCuts.TurnOffSpatialQueries,
            "Hash grid off. Nearby lookups scan living units (safe with collision on or off).",
            running => SimPerfCuts.TurnOffSpatialQueries = !running);
        CutRow(
            "Combat",
            !SimPerfCuts.TurnOffCombat,
            "No target acquire or weapon ticks.",
            running => SimPerfCuts.TurnOffCombat = !running);
        CutRow(
            "Movement",
            !SimPerfCuts.TurnOffMovement,
            "No steer / collision / path follow. Units stay put.",
            running => SimPerfCuts.TurnOffMovement = !running);
        LockedRow(
            "Multithreading",
            "Lockstep sim is one thread. No worker pool to cut — a toggle here would desync or crash.");

        ImGuiNET.ImGui.EndTable();
    }

    private static void CutRow(string name, bool running, string whenRed, Action<bool> setRunning) {
        ImGuiNET.ImGui.TableNextRow();
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextUnformatted(name);

        ImGuiNET.ImGui.TableNextColumn();
        if (FlagButton(running, name)) {
            setRunning(!running);
            SimPerfCuts.NotifyChanged();
        }

        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextColored(Muted, whenRed);

        ImGuiNET.ImGui.TableNextColumn();
        var on = running;
        ImGuiNET.ImGui.PushID(name);
        if (ImGuiNET.ImGui.Checkbox("##run", ref on)) {
            setRunning(on);
            SimPerfCuts.NotifyChanged();
        }

        ImGuiNET.ImGui.PopID();
    }

    private static void LockedRow(string name, string reason) {
        ImGuiNET.ImGui.TableNextRow();
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextUnformatted(name);
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.22f, 0.20f, 0.10f, 1f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.22f, 0.20f, 0.10f, 1f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.22f, 0.20f, 0.10f, 1f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Text, Amber);
        ImGuiNET.ImGui.BeginDisabled();
        ImGuiNET.ImGui.Button(" N/A ##mt");
        ImGuiNET.ImGui.EndDisabled();
        ImGuiNET.ImGui.PopStyleColor(4);
        ImGuiNET.ImGui.TableNextColumn();
        ImGuiNET.ImGui.AlignTextToFramePadding();
        ImGuiNET.ImGui.TextColored(Muted, reason);
        ImGuiNET.ImGui.TableNextColumn();
    }

    private static bool FlagButton(bool running, string id) {
        var color = running ? Green : Red;
        var label = running ? " ON ##" : " OFF##";
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(color.X, color.Y, color.Z, 0.22f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(color.X, color.Y, color.Z, 0.38f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(color.X, color.Y, color.Z, 0.50f));
        ImGuiNET.ImGui.PushStyleColor(ImGuiCol.Text, color);
        var clicked = ImGuiNET.ImGui.Button(label + id);
        ImGuiNET.ImGui.PopStyleColor(4);
        return clicked;
    }

    private static void DrawTable() {
        ImGuiNET.ImGui.SetWindowFontScale(1.1f);
        ImGuiNET.ImGui.TextUnformatted("Subsystem timing");
        ImGuiNET.ImGui.SetWindowFontScale(1f);

        if (!ImGuiNET.ImGui.BeginChild("##hp_scopes", new Vector2(0f, TableHeight), ImGuiChildFlags.Borders, ImGuiWindowFlags.None)) {
            ImGuiNET.ImGui.EndChild();
            return;
        }

        var samples = RtsProfiler.SampleCount;
        if (samples <= 0) {
            ImGuiNET.ImGui.TextColored(Muted, "No samples this frame. Scopes still wrap cut systems so their ms drops toward 0.");
            ImGuiNET.ImGui.EndChild();
            return;
        }

        var frameMs = RtsProfiler.FrameMs;
        if (frameMs < 0.0001f) {
            frameMs = 0.0001f;
        }

        if (!ImGuiNET.ImGui.BeginTable("hp_scopes", 5, TableFlags, ImGuiNET.ImGui.GetContentRegionAvail())) {
            ImGuiNET.ImGui.EndChild();
            return;
        }

        ImGuiNET.ImGui.TableSetupScrollFreeze(0, 1);
        ImGuiNET.ImGui.TableSetupColumn("Subsystem", ImGuiTableColumnFlags.WidthStretch, 1.6f);
        ImGuiNET.ImGui.TableSetupColumn("Current Frame (ms)", ImGuiTableColumnFlags.WidthFixed, 130f);
        ImGuiNET.ImGui.TableSetupColumn("60-Frame Avg (ms)", ImGuiTableColumnFlags.WidthFixed, 130f);
        ImGuiNET.ImGui.TableSetupColumn("Historic Peak (ms)", ImGuiTableColumnFlags.WidthFixed, 130f);
        ImGuiNET.ImGui.TableSetupColumn("Frame Budget Share %", ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGuiNET.ImGui.TableHeadersRow();

        var skipUntil = -1;
        var pushed = 0;
        for (var i = 0; i < samples; i++) {
            ref readonly var sample = ref RtsProfiler.SampleAt(i);
            if (skipUntil >= 0) {
                if (sample.Depth > skipUntil) {
                    continue;
                }

                skipUntil = -1;
            }

            while (pushed > sample.Depth) {
                ImGuiNET.ImGui.TreePop();
                pushed--;
            }

            ImGuiNET.ImGui.TableNextRow();
            ImGuiNET.ImGui.TableNextColumn();
            ImGuiNET.ImGui.PushID(i);
            if (sample.HasChildren) {
                var expanded = ImGuiNET.ImGui.TreeNodeEx(sample.Name ?? "", TreeFlags);
                if (!expanded) {
                    skipUntil = sample.Depth;
                } else {
                    pushed++;
                }
            } else {
                ImGuiNET.ImGui.TreeNodeEx(sample.Name ?? "", LeafFlags);
            }

            ImGuiNET.ImGui.TableNextColumn();
            TextMs(sample.CurrentMs);
            ImGuiNET.ImGui.TableNextColumn();
            TextMs(sample.Avg60Ms);
            ImGuiNET.ImGui.TableNextColumn();
            TextMs(sample.Peak120Ms);
            ImGuiNET.ImGui.TableNextColumn();
            var share = sample.CurrentMs / frameMs;
            if (share < 0f) {
                share = 0f;
            } else if (share > 1f) {
                share = 1f;
            }

            ImGuiNET.ImGui.ProgressBar(share, new Vector2(-1f, 0f), "");
            ImGuiNET.ImGui.PopID();
        }

        while (pushed > 0) {
            ImGuiNET.ImGui.TreePop();
            pushed--;
        }

        ImGuiNET.ImGui.EndTable();
        ImGuiNET.ImGui.EndChild();
    }

    private static string FormatMs(float ms) {
        return ms.ToString("F2", CultureInfo.InvariantCulture) + " ms";
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void TextMs(float ms) {
        if (!ms.TryFormat(Chars, out var chars, "F3", CultureInfo.InvariantCulture)) {
            ImGuiNET.ImGui.TextUnformatted("0.000");
            return;
        }

        var n = Encoding.UTF8.GetBytes(Chars, 0, chars, Utf8, 0);
        if (n <= 0) {
            ImGuiNET.ImGui.TextUnformatted("0.000");
            return;
        }

        fixed (byte* p = Utf8) {
            ImGuiNative.igTextUnformatted(p, p + n);
        }
    }
}
#endif
