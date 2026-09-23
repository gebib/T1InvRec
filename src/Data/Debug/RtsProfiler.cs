using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Zero-allocation hierarchical wall-clock profiler for the live RTS loop.
///     When <see cref="IsTrackingActive"/> is false, <see cref="Scope"/> is a single bool
///     check and a default struct — no timestamps, no writes.
/// </summary>
/// <remarks>
///     Terminal hook (the command already calls this; keep the same shape if you add another parser):
///     <code>
///     // Inside DebugCommandRegistry.Execute / your terminal submit path:
    ///     if (tokens[0].Equals("t1_profiler", StringComparison.OrdinalIgnoreCase)) {
    ///         RtsProfiler.HandleDebugCommand(tokens.Skip(1).ToArray());
    ///     }
///     </code>
///     System scopes (call every tick; interned name literals allocate nothing):
///     <code>
///     using (RtsProfiler.Scope("AI")) { _ai.Tick(...); }
///     using (RtsProfiler.Scope("Pathfinding")) { MoveUnits(); }
///     using (RtsProfiler.Scope("Collision")) { SeparateUnits(); }
///     </code>
/// </remarks>
public static class RtsProfiler {
    public const int AvgWindow = 60;
    public const int PeakWindow = 120;
    public const int PlotWindow = 300;
    public const int MaxNodes = 96;
    public const int MaxDepth = 16;
    public const int SpikeLogSize = 8;
    public const int SpikeScopeCap = 24;
    public const float SpikeMajorMs = 50f;

    public static readonly string[] EnableArgs = ["true"];
    public static readonly string[] DisableArgs = ["false"];

    private static readonly Node[] Nodes = CreatePool();
    private static readonly int[] Stack = new int[MaxDepth];
    private static readonly ProfileSample[] Samples = new ProfileSample[MaxNodes];
    private static readonly float[] FramePlot = new float[PlotWindow];
    private static readonly double TickToMs = 1000.0 / Stopwatch.Frequency;

    private static int _used = 1;
    private static int _depth;
    private static int _sampleCount;
    private static int _plotCount;
    private static int _plotNext;
    private static long _frameStart;
    private static bool _frameOpen;
    private static float _frameMs;
    private static float _frameAvg;
    private static float _framePeak;
    private static int _frameIndex;
    private static int _selectedCount;
    private static int _unitCount;
    private static int _simSteps;
    private static int _simStepsWanted;
    private static float _simBacklogMs;
    private static bool _simCatchUpCapped;
    private static float _simTickAvgMs;
    private static int _colQueries;
    private static int _colCandidates;
    private static int _colPairs;
    private static int _colMaxNeighbors;
    private static int _aiTick;
    private static bool _aiActed;
    private static int _aiCooldown;
    private static int _aiHostiles;
    private static int _aiIdle;
    private static int _aiOrders;
    private static float _aiAllocKb;
    private static float _colAllocKb;
    private static float _pathAllocKb;
    private static float _snapAllocKb;
    private static long _allocStart;
    private static float _allocKb;
    private static int _gc0;
    private static int _gc1;
    private static int _gc2;
    private static int _gc0Start;
    private static int _gc1Start;
    private static int _gc2Start;
    private static int _spikeCount;
    private static int _spikeNext;
    private static readonly SpikeRecord[] Spikes = CreateSpikes();

    /// <summary>When false, every <see cref="Scope"/> call takes the empty path.</summary>
    public static bool IsTrackingActive { get; private set; }

    public static int SampleCount => _sampleCount;

    public static float FrameMs => _frameMs;

    public static float FrameAvg60Ms => _frameAvg;

    public static float FramePeak120Ms => _framePeak;

    public static int PlotCount => _plotCount;

    public static int PlotOffset => _plotCount < PlotWindow ? 0 : _plotNext;

    public static float[] PlotValues => FramePlot;

    public static int SelectedCount => _selectedCount;
    public static int UnitCount => _unitCount;
    public static int SimSteps => _simSteps;
    public static int SimStepsWanted => _simStepsWanted;
    public static float SimBacklogMs => _simBacklogMs;
    public static bool SimCatchUpCapped => _simCatchUpCapped;
    public static float SimTickAvgMs => _simTickAvgMs;
    public static int ColQueries => _colQueries;
    public static int ColCandidates => _colCandidates;
    public static int ColPairs => _colPairs;
    public static int ColMaxNeighbors => _colMaxNeighbors;
    public static int AiTick => _aiTick;
    public static bool AiActed => _aiActed;
    public static int AiCooldown => _aiCooldown;
    public static int AiHostiles => _aiHostiles;
    public static int AiIdle => _aiIdle;
    public static int AiOrders => _aiOrders;
    public static float AiAllocKb => _aiAllocKb;
    public static float ColAllocKb => _colAllocKb;
    public static float PathAllocKb => _pathAllocKb;
    public static float SnapAllocKb => _snapAllocKb;
    public static float AllocKb => _allocKb;
    public static int Gc0 => _gc0;
    public static int Gc1 => _gc1;
    public static int Gc2 => _gc2;
    public static int SpikeCount => _spikeCount;

    public static void NoteMeta(int selected, int units, int simSteps) {
        _selectedCount = selected;
        _unitCount = units;
        _simSteps = simSteps;
    }

    public static void NoteSimPump(int wanted, int executed, double leftoverMs, bool capped, float tickAvgMs) {
        _simStepsWanted = wanted;
        _simSteps = executed;
        _simBacklogMs = (float)leftoverMs;
        _simCatchUpCapped = capped;
        _simTickAvgMs = tickAvgMs;
    }

    public static void NoteCollision(int queries, int candidates, int pairs, int maxNeighbors) {
        _colQueries += queries;
        _colCandidates += candidates;
        _colPairs += pairs;
        if (maxNeighbors > _colMaxNeighbors) {
            _colMaxNeighbors = maxNeighbors;
        }
    }

    public static void NoteAi(int tick, bool acted, int cooldown, int hostiles, int idle, int orders) {
        _aiTick = tick;
        _aiActed = acted;
        _aiCooldown = cooldown;
        _aiHostiles = hostiles;
        _aiIdle = idle;
        _aiOrders = orders;
    }

    public static void AddAllocKb(float ai, float collision, float path, float snapshot) {
        _aiAllocKb += ai;
        _colAllocKb += collision;
        _pathAllocKb += path;
        _snapAllocKb += snapshot;
    }

    public static SpikeRecord SpikeChronological(int i) {
        var start = (_spikeNext - _spikeCount + SpikeLogSize) % SpikeLogSize;
        return Spikes[(start + i) % SpikeLogSize];
    }

    public static SpikeRecord SpikeAt(int index) {
        return Spikes[index];
    }

    /// <summary>
    ///     Parses <c>t1_profiler [true/false]</c> (with or without the command token; <c>hp_debug</c> still accepted).
    ///     Invalid tokens are ignored so the terminal can print usage.
    /// </summary>
    public static void HandleDebugCommand(string[] args) {
        if (args is null || args.Length == 0) {
            return;
        }

        var i = 0;
        if (args[0].Equals("t1_profiler", StringComparison.OrdinalIgnoreCase)
            || args[0].Equals("hp_debug", StringComparison.OrdinalIgnoreCase)) {
            i = 1;
        }

        if (i >= args.Length) {
            return;
        }

        var parsed = DebugLineParser.ParseToggle(args[i]);
        if (parsed is null) {
            return;
        }

        SetActive(parsed.Value);
    }

    public static void SetActive(bool on) {
        if (IsTrackingActive == on) {
            return;
        }

        IsTrackingActive = on;
        if (!on) {
            _depth = 0;
            _frameOpen = false;
        }
    }

    /// <summary>Test helper. Drops samples and turns tracking off.</summary>
    public static void Reset() {
        IsTrackingActive = false;
        _depth = 0;
        _frameOpen = false;
        _used = 1;
        _sampleCount = 0;
        _plotCount = 0;
        _plotNext = 0;
        _frameMs = 0;
        _frameAvg = 0;
        _framePeak = 0;
        _frameIndex = 0;
        _selectedCount = 0;
        _unitCount = 0;
        _simSteps = 0;
        _simStepsWanted = 0;
        _simBacklogMs = 0;
        _simCatchUpCapped = false;
        _simTickAvgMs = 0;
        _colQueries = 0;
        _colCandidates = 0;
        _colPairs = 0;
        _colMaxNeighbors = 0;
        _aiTick = 0;
        _aiActed = false;
        _aiCooldown = 0;
        _aiHostiles = 0;
        _aiIdle = 0;
        _aiOrders = 0;
        _aiAllocKb = 0;
        _colAllocKb = 0;
        _pathAllocKb = 0;
        _snapAllocKb = 0;
        _allocKb = 0;
        _gc0 = 0;
        _gc1 = 0;
        _gc2 = 0;
        _spikeCount = 0;
        _spikeNext = 0;
        Array.Clear(FramePlot);
        var root = Nodes[0];
        root.Name = "Frame";
        root.Parent = -1;
        root.Depth = 0;
        root.FirstChild = -1;
        root.NextSibling = -1;
        root.AccumTicks = 0;
        root.CurrentMs = 0;
        root.AvgCount = 0;
        root.AvgNext = 0;
        root.AvgSum = 0;
        root.PeakCount = 0;
        root.PeakNext = 0;
        Array.Clear(root.AvgRing);
        Array.Clear(root.PeakRing);
        for (var n = 1; n < MaxNodes; n++) {
            var node = Nodes[n];
            node.Name = "";
            node.Parent = -1;
            node.Depth = 0;
            node.FirstChild = -1;
            node.NextSibling = -1;
            node.AccumTicks = 0;
            node.CurrentMs = 0;
            node.AvgCount = 0;
            node.AvgNext = 0;
            node.AvgSum = 0;
            node.PeakCount = 0;
            node.PeakNext = 0;
            Array.Clear(node.AvgRing);
            Array.Clear(node.PeakRing);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void BeginFrame() {
        if (!IsTrackingActive) {
            return;
        }

        _frameStart = Stopwatch.GetTimestamp();
        _frameOpen = true;
        _depth = 1;
        Stack[0] = 0;
        _colQueries = 0;
        _colCandidates = 0;
        _colPairs = 0;
        _colMaxNeighbors = 0;
        _aiAllocKb = 0;
        _colAllocKb = 0;
        _pathAllocKb = 0;
        _snapAllocKb = 0;
        _allocStart = GC.GetAllocatedBytesForCurrentThread();
        _gc0Start = GC.CollectionCount(0);
        _gc1Start = GC.CollectionCount(1);
        _gc2Start = GC.CollectionCount(2);
        for (var i = 0; i < _used; i++) {
            Nodes[i].AccumTicks = 0;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProfileScope Scope(string name) {
        if (!IsTrackingActive || !_frameOpen) {
            return default;
        }

        return Push(name);
    }

    public static void EndFrame() {
        if (!IsTrackingActive || !_frameOpen) {
            _frameOpen = false;
            _depth = 0;
            return;
        }

        var now = Stopwatch.GetTimestamp();
        Nodes[0].AccumTicks = now - _frameStart;
        _depth = 0;
        _frameOpen = false;

        for (var i = 0; i < _used; i++) {
            var node = Nodes[i];
            var ms = (float)(node.AccumTicks * TickToMs);
            node.CurrentMs = ms;
            PushAvg(node, ms);
            PushPeak(node, ms);
        }

        _frameMs = Nodes[0].CurrentMs;
        _frameAvg = Nodes[0].AvgCount == 0 ? 0f : (float)(Nodes[0].AvgSum / Nodes[0].AvgCount);
        _framePeak = MaxOf(Nodes[0].PeakRing, Nodes[0].PeakCount);
        _allocKb = (GC.GetAllocatedBytesForCurrentThread() - _allocStart) / 1024f;
        _gc0 = GC.CollectionCount(0) - _gc0Start;
        _gc1 = GC.CollectionCount(1) - _gc1Start;
        _gc2 = GC.CollectionCount(2) - _gc2Start;
        _frameIndex++;
        PushFramePlot(_frameMs);
        RebuildSamples();
        if (_frameMs >= SpikeMajorMs) {
            CaptureSpike();
        }
    }

    public static ref readonly ProfileSample SampleAt(int index) {
        return ref Samples[index];
    }

    private static ProfileScope Push(string name) {
        if (_depth <= 0 || _depth >= MaxDepth) {
            return default;
        }

        var parent = Stack[_depth - 1];
        var node = FindOrCreate(parent, name);
        if (node < 0) {
            return default;
        }

        Stack[_depth] = node;
        _depth++;
        return new ProfileScope(true, node, Stopwatch.GetTimestamp());
    }

    internal static void Pop(int node, long start) {
        if (!IsTrackingActive || !_frameOpen || _depth <= 1) {
            return;
        }

        Nodes[node].AccumTicks += Stopwatch.GetTimestamp() - start;
        _depth--;
    }

    private static int FindOrCreate(int parent, string name) {
        var child = Nodes[parent].FirstChild;
        while (child >= 0) {
            var node = Nodes[child];
            if (ReferenceEquals(node.Name, name) || node.Name == name) {
                return child;
            }

            child = node.NextSibling;
        }

        if (_used >= MaxNodes) {
            return -1;
        }

        var id = _used++;
        var created = Nodes[id];
        created.Name = name;
        created.Parent = parent;
        created.Depth = Nodes[parent].Depth + 1;
        created.FirstChild = -1;
        created.NextSibling = Nodes[parent].FirstChild;
        created.AccumTicks = 0;
        Nodes[parent].FirstChild = id;
        return id;
    }

    private static void RebuildSamples() {
        _sampleCount = 0;
        Walk(0);
    }

    private static void Walk(int id) {
        if (_sampleCount >= MaxNodes) {
            return;
        }

        var node = Nodes[id];
        Samples[_sampleCount++] = new ProfileSample(
            node.Name,
            node.Depth,
            node.CurrentMs,
            node.AvgCount == 0 ? 0f : (float)(node.AvgSum / node.AvgCount),
            MaxOf(node.PeakRing, node.PeakCount),
            node.FirstChild >= 0);
        WalkChildrenOldestFirst(id);
    }

    private static void WalkChildrenOldestFirst(int parent) {
        var n = 0;
        Span<int> ids = stackalloc int[MaxNodes];
        var child = Nodes[parent].FirstChild;
        while (child >= 0 && n < MaxNodes) {
            ids[n++] = child;
            child = Nodes[child].NextSibling;
        }

        for (var i = n - 1; i >= 0; i--) {
            Walk(ids[i]);
        }
    }

    private static void PushAvg(Node node, float ms) {
        if (node.AvgCount < AvgWindow) {
            node.AvgRing[node.AvgCount] = ms;
            node.AvgSum += ms;
            node.AvgCount++;
            return;
        }

        node.AvgSum -= node.AvgRing[node.AvgNext];
        node.AvgRing[node.AvgNext] = ms;
        node.AvgSum += ms;
        node.AvgNext = (node.AvgNext + 1) % AvgWindow;
    }

    private static void PushPeak(Node node, float ms) {
        if (node.PeakCount < PeakWindow) {
            node.PeakRing[node.PeakCount++] = ms;
            return;
        }

        node.PeakRing[node.PeakNext] = ms;
        node.PeakNext = (node.PeakNext + 1) % PeakWindow;
    }

    private static void PushFramePlot(float ms) {
        FramePlot[_plotNext] = ms;
        _plotNext = (_plotNext + 1) % PlotWindow;
        if (_plotCount < PlotWindow) {
            _plotCount++;
        }
    }

    private static float MaxOf(float[] ring, int count) {
        if (count <= 0) {
            return 0f;
        }

        var max = ring[0];
        for (var i = 1; i < count; i++) {
            if (ring[i] > max) {
                max = ring[i];
            }
        }

        return max;
    }

    private static void CaptureSpike() {
        var spike = Spikes[_spikeNext];
        spike.Frame = _frameIndex;
        spike.FrameMs = _frameMs;
        spike.Selected = _selectedCount;
        spike.Units = _unitCount;
        spike.SimSteps = _simSteps;
        spike.SimStepsWanted = _simStepsWanted;
        spike.CatchUpCapped = _simCatchUpCapped;
        spike.AllocKb = _allocKb;
        spike.Gc0 = _gc0;
        spike.Gc1 = _gc1;
        spike.Gc2 = _gc2;
        var n = _sampleCount < SpikeScopeCap ? _sampleCount : SpikeScopeCap;
        spike.ScopeCount = n;
        for (var i = 0; i < n; i++) {
            ref readonly var sample = ref Samples[i];
            spike.ScopeNames[i] = sample.Name;
            spike.ScopeMs[i] = sample.CurrentMs;
        }

        _spikeNext = (_spikeNext + 1) % SpikeLogSize;
        if (_spikeCount < SpikeLogSize) {
            _spikeCount++;
        }
    }

    private static SpikeRecord[] CreateSpikes() {
        var spikes = new SpikeRecord[SpikeLogSize];
        for (var i = 0; i < SpikeLogSize; i++) {
            spikes[i] = new SpikeRecord();
        }

        return spikes;
    }

    private static Node[] CreatePool() {
        var pool = new Node[MaxNodes];
        for (var i = 0; i < MaxNodes; i++) {
            pool[i] = new Node();
        }

        pool[0].Name = "Frame";
        pool[0].Parent = -1;
        pool[0].FirstChild = -1;
        pool[0].NextSibling = -1;
        return pool;
    }

    private sealed class Node {
        public string Name = "";
        public int Parent = -1;
        public int Depth;
        public int FirstChild = -1;
        public int NextSibling = -1;
        public long AccumTicks;
        public float CurrentMs;
        public readonly float[] AvgRing = new float[AvgWindow];
        public int AvgCount;
        public int AvgNext;
        public double AvgSum;
        public readonly float[] PeakRing = new float[PeakWindow];
        public int PeakCount;
        public int PeakNext;
    }
}

/// <summary>Stack-only timing token. Default (inactive) is a no-op <see cref="IDisposable"/>.</summary>
public readonly struct ProfileScope : IDisposable {
    private readonly bool _active;
    private readonly int _node;
    private readonly long _start;

    internal ProfileScope(bool active, int node, long start) {
        _active = active;
        _node = node;
        _start = start;
    }

    public void Dispose() {
        if (!_active) {
            return;
        }

        RtsProfiler.Pop(_node, _start);
    }
}

/// <summary>One committed-frame row for the ImGui table. Copied by value; no heap.</summary>
public readonly struct ProfileSample {
    public readonly string Name;
    public readonly int Depth;
    public readonly float CurrentMs;
    public readonly float Avg60Ms;
    public readonly float Peak120Ms;
    public readonly bool HasChildren;

    public ProfileSample(string name, int depth, float currentMs, float avg60Ms, float peak120Ms, bool hasChildren) {
        Name = name;
        Depth = depth;
        CurrentMs = currentMs;
        Avg60Ms = avg60Ms;
        Peak120Ms = peak120Ms;
        HasChildren = hasChildren;
    }
}

/// <summary>Last catastrophic frame. Arrays are pooled; do not store the instance.</summary>
public sealed class SpikeRecord {
    public int Frame;
    public float FrameMs;
    public int Selected;
    public int Units;
    public int SimSteps;
    public int SimStepsWanted;
    public bool CatchUpCapped;
    public float AllocKb;
    public int Gc0;
    public int Gc1;
    public int Gc2;
    public int ScopeCount;
    public readonly string[] ScopeNames = new string[RtsProfiler.SpikeScopeCap];
    public readonly float[] ScopeMs = new float[RtsProfiler.SpikeScopeCap];
}
