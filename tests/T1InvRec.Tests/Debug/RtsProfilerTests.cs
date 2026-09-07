using System.Diagnostics;
using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

[Collection("RtsProfilerStatic")]
public sealed class RtsProfilerTests : IDisposable {
    public RtsProfilerTests() {
        RtsProfiler.Reset();
    }

    public void Dispose() {
        RtsProfiler.Reset();
    }

    [Fact]
    public void Scope_WhenTrackingOff_IsNoOp() {
        Assert.False(RtsProfiler.IsTrackingActive);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) {
            using (RtsProfiler.Scope("Pathfinding")) {
                using (RtsProfiler.Scope("Collision")) {
                }
            }
        }

        RtsProfiler.BeginFrame();
        RtsProfiler.EndFrame();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        Assert.Equal(0, RtsProfiler.SampleCount);
    }

    [Fact]
    public void HandleDebugCommand_TrueStartsTracking_FalseStops() {
        RtsProfiler.HandleDebugCommand(["t1_profiler", "true"]);
        Assert.True(RtsProfiler.IsTrackingActive);
        RtsProfiler.HandleDebugCommand(["false"]);
        Assert.False(RtsProfiler.IsTrackingActive);
        RtsProfiler.HandleDebugCommand(RtsProfiler.EnableArgs);
        Assert.True(RtsProfiler.IsTrackingActive);
        RtsProfiler.HandleDebugCommand(RtsProfiler.DisableArgs);
        Assert.False(RtsProfiler.IsTrackingActive);
    }

    [Fact]
    public void HandleDebugCommand_InvalidToken_DoesNotChange() {
        RtsProfiler.HandleDebugCommand(["maybe"]);
        Assert.False(RtsProfiler.IsTrackingActive);
        RtsProfiler.SetActive(true);
        RtsProfiler.HandleDebugCommand(["maybe"]);
        Assert.True(RtsProfiler.IsTrackingActive);
    }

    [Fact]
    public void NestedScopes_RecordHierarchyAndAverages() {
        RtsProfiler.SetActive(true);
        for (var i = 0; i < 8; i++) {
            RtsProfiler.BeginFrame();
            using (RtsProfiler.Scope("AI")) {
                Busy(Stopwatch.Frequency / 20000);
                using (RtsProfiler.Scope("Pathfinding")) {
                    Busy(Stopwatch.Frequency / 20000);
                }
            }

            using (RtsProfiler.Scope("Collision")) {
                Busy(Stopwatch.Frequency / 20000);
            }

            RtsProfiler.EndFrame();
        }

        Assert.True(RtsProfiler.FrameMs > 0f);
        Assert.True(RtsProfiler.FrameAvg60Ms > 0f);
        Assert.True(RtsProfiler.FramePeak120Ms >= RtsProfiler.FrameAvg60Ms);
        Assert.True(RtsProfiler.SampleCount >= 4);

        Assert.Equal("Frame", RtsProfiler.SampleAt(0).Name);
        Assert.Equal(0, RtsProfiler.SampleAt(0).Depth);

        var ai = Find("AI");
        var path = Find("Pathfinding");
        var collision = Find("Collision");
        Assert.Equal(1, ai.Depth);
        Assert.Equal(2, path.Depth);
        Assert.Equal(1, collision.Depth);
        Assert.True(ai.CurrentMs > 0f);
        Assert.True(path.CurrentMs > 0f);
        Assert.True(collision.CurrentMs > 0f);
        Assert.True(ai.Avg60Ms > 0f);
        Assert.True(ai.Peak120Ms >= path.CurrentMs * 0.25f);
    }

    [Fact]
    public void ActiveScope_DoesNotAllocate() {
        RtsProfiler.SetActive(true);
        RtsProfiler.BeginFrame();
        using (RtsProfiler.Scope("warmup")) {
        }

        RtsProfiler.EndFrame();

        RtsProfiler.BeginFrame();
        var before = GC.GetAllocatedBytesForCurrentThread();
        using (RtsProfiler.Scope("AI")) {
            using (RtsProfiler.Scope("Pathfinding")) {
                using (RtsProfiler.Scope("Collision")) {
                }
            }
        }

        RtsProfiler.EndFrame();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void EndFrame_Over50Ms_CapturesSpikeOwner() {
        RtsProfiler.SetActive(true);
        RtsProfiler.NoteMeta(selected: 8000, units: 8000, simSteps: 1);
        RtsProfiler.BeginFrame();
        using (RtsProfiler.Scope("Input")) {
            using (RtsProfiler.Scope("Selection")) {
                Busy(Stopwatch.Frequency / 10);
            }
        }

        RtsProfiler.EndFrame();
        Assert.True(RtsProfiler.SpikeCount >= 1);
        var spike = RtsProfiler.SpikeChronological(RtsProfiler.SpikeCount - 1);
        Assert.Equal(8000, spike.Selected);
        Assert.Equal(8000, spike.Units);
        Assert.Equal(1, spike.SimSteps);
        Assert.True(spike.FrameMs >= 50f);
        var names = string.Join(",", spike.ScopeNames.Take(spike.ScopeCount));
        Assert.Contains("Selection", names, StringComparison.Ordinal);
    }

    private static ProfileSample Find(string name) {
        for (var i = 0; i < RtsProfiler.SampleCount; i++) {
            var sample = RtsProfiler.SampleAt(i);
            if (sample.Name == name) {
                return sample;
            }
        }

        throw new InvalidOperationException("missing sample " + name);
    }

    private static void Busy(long minTicks) {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetTimestamp() - start < minTicks) {
        }
    }
}
