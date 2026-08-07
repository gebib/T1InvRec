using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using ImGuiNET;
using T1InvRec.Data.Debug;
using Vector2 = System.Numerics.Vector2;

namespace T1InvRec.UI.ImGui.DebugOverlays;

/// <summary>
///     Live hierarchical profiler window. Drawn on the running game loop; never pauses sim.
/// </summary>
public static class PerformancePanel {
    private const string Title = "Performance Analytics Dashboard";
    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.None;
    private const ImGuiTableFlags TableFlags =
        ImGuiTableFlags.Borders
        | ImGuiTableFlags.RowBg
        | ImGuiTableFlags.SizingStretchProp
        | ImGuiTableFlags.ScrollY;
    private const ImGuiTreeNodeFlags TreeFlags =
        ImGuiTreeNodeFlags.DefaultOpen
        | ImGuiTreeNodeFlags.SpanFullWidth
        | ImGuiTreeNodeFlags.FramePadding;
    private const ImGuiTreeNodeFlags LeafFlags =
        ImGuiTreeNodeFlags.Leaf
        | ImGuiTreeNodeFlags.NoTreePushOnOpen
        | ImGuiTreeNodeFlags.SpanFullWidth
        | ImGuiTreeNodeFlags.FramePadding;

    private static readonly byte[] Utf8 = new byte[48];
    private static readonly char[] Chars = new char[32];

    public static void Draw() {
        if (!RtsProfiler.IsTrackingActive) {
            return;
        }

        var io = ImGuiNET.ImGui.GetIO();
        ImGuiNET.ImGui.SetNextWindowPos(
            new Vector2(io.DisplaySize.X * 0.5f, io.DisplaySize.Y * 0.5f),
            ImGuiCond.FirstUseEver,
            new Vector2(0.5f, 0.5f));
        ImGuiNET.ImGui.SetNextWindowSize(new Vector2(820f, 460f), ImGuiCond.FirstUseEver);

        var open = true;
        if (!ImGuiNET.ImGui.Begin(Title, ref open, Flags)) {
            ImGuiNET.ImGui.End();
            if (!open) {
                RtsProfiler.HandleDebugCommand(RtsProfiler.DisableArgs);
            }

            return;
        }

        if (!open) {
            ImGuiNET.ImGui.End();
            RtsProfiler.HandleDebugCommand(RtsProfiler.DisableArgs);
            return;
        }

        DrawTotals();
        ImGuiNET.ImGui.Separator();
        DrawTable();
        ImGuiNET.ImGui.End();
    }

    private static void DrawTotals() {
        ImGuiNET.ImGui.TextUnformatted("Frame");
        ImGuiNET.ImGui.SameLine();
        TextMs(RtsProfiler.FrameMs);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextUnformatted("  avg60");
        ImGuiNET.ImGui.SameLine();
        TextMs(RtsProfiler.FrameAvg60Ms);
        ImGuiNET.ImGui.SameLine();
        ImGuiNET.ImGui.TextUnformatted("  peak120");
        ImGuiNET.ImGui.SameLine();
        TextMs(RtsProfiler.FramePeak120Ms);

        var count = RtsProfiler.PlotCount;
        if (count <= 0) {
            return;
        }

        var yMax = RtsProfiler.FramePeak120Ms;
        if (yMax < 8f) {
            yMax = 8f;
        }

        ImGuiNET.ImGui.PlotLines(
            "##hp_frame_plot",
            ref RtsProfiler.PlotValues[0],
            count,
            RtsProfiler.PlotOffset,
            "300-frame ms",
            0f,
            yMax * 1.15f,
            new Vector2(-1f, 72f));
    }

    private static void DrawTable() {
        var samples = RtsProfiler.SampleCount;
        if (samples <= 0) {
            ImGuiNET.ImGui.TextUnformatted("No samples this frame.");
            return;
        }

        var frameMs = RtsProfiler.FrameMs;
        if (frameMs < 0.0001f) {
            frameMs = 0.0001f;
        }

        if (!ImGuiNET.ImGui.BeginTable("hp_scopes", 5, TableFlags)) {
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
