using System.Diagnostics;
using System.Text;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Perf;

/// <summary>
///     Headless scale ladder. Default run is a cheap smoke. Set T1_SCALE_BENCH=1
///     to print 1k/2k/4k/8k isolation timings (sim only — no GPU).
/// </summary>
[Collection("RtsProfilerStatic")]
public sealed class ScaleBenchmark : IDisposable {
    private const string Tank = "naaf_sentinel_tank";
    private const int Warmup = 4;
    private const int Measure = 10;

    public ScaleBenchmark() {
        SimPerfCuts.Reset();
        RtsProfiler.Reset();
    }

    public void Dispose() {
        SimPerfCuts.Reset();
        RtsProfiler.Reset();
    }

    [Fact]
    public void Smoke_256Idle_StepsWithoutThrow() {
        var report = RunCase(256, move: false, twoFactions: false);
        Assert.True(report.Alive >= 256);
        Assert.True(report.StepMs >= 0);
    }

    [Fact]
    public void Ladder_WhenEnabled_PrintsIsolationTable() {
        if (!string.Equals(Environment.GetEnvironmentVariable("T1_SCALE_BENCH"), "1", StringComparison.Ordinal)) {
            return;
        }

        var counts = new[] { 1000, 2000, 4000, 8000, 16000 };
        var log = new StringBuilder();
        log.AppendLine("T1 SCALE BENCH  (headless sim, 10 Hz ticks, no render)");
        log.AppendLine("count  scenario                         step_ms  sim  coll  path  combat  fog  snap  alloc_kb");
        foreach (var n in counts) {
            foreach (var (name, setup) in Scenarios()) {
                setup();
                var row = RunCase(
                    n,
                    move: name.Contains("move", StringComparison.Ordinal),
                    twoFactions: name.Contains("2fac", StringComparison.Ordinal),
                    spread: name.Contains("spread", StringComparison.Ordinal));
                log.AppendLine(
                    $"{n,5}  {name,-32}  {row.StepMs,7:F2}  {row.SimMs,5:F2}  {row.CollisionMs,5:F2}  {row.PathMs,5:F2}  {row.CombatMs,6:F2}  {row.FogMs,4:F2}  {row.SnapMs,5:F2}  {row.AllocKb,8:F1}");
                SimPerfCuts.Reset();
            }
        }

        Console.WriteLine(log.ToString());
        var outPath = Path.Combine(FindRepoRoot(), "tools_and_docs", "tmp", "t1_scale_bench.txt");
        File.WriteAllText(outPath, log.ToString());
        Console.WriteLine("wrote " + outPath);
    }

    [Fact]
    public void Ceiling_WhenEnabled_PrintsMaxUnderTickBudget() {
        if (!string.Equals(Environment.GetEnvironmentVariable("T1_SCALE_CEILING"), "1", StringComparison.Ordinal)) {
            return;
        }

        const double Budget10Hz = 100.0;
        var counts = new[] { 4000, 8000, 16000, 24000, 32000, 40000, 50000 };
        var log = new StringBuilder();
        log.AppendLine("T1 SCALE CEILING  (headless Step only; 100 ms = 10 Hz budget)");
        log.AppendLine("scenario      count   step_ms   coll    path  combat    fog   snap  alloc_kb  under_budget");
        foreach (var (name, move, spread) in new[] {
            ("idle dense", false, false),
            ("idle spread", false, true),
            ("move dense", true, false),
            ("move spread", true, true)
        }) {
            var maxOk = 0;
            foreach (var n in counts) {
                SimPerfCuts.Reset();
                var row = RunCase(n, move, twoFactions: false, spread, snapshot: false);
                var ok = row.StepMs <= Budget10Hz;
                if (ok) {
                    maxOk = n;
                }

                var line =
                    $"{name,-12}  {n,6}  {row.StepMs,7:F2}  {row.CollisionMs,6:F2}  {row.PathMs,6:F2}  {row.CombatMs,6:F2}  {row.FogMs,5:F2}  {row.SnapMs,5:F2}  {row.AllocKb,8:F1}  {(ok ? "yes" : "NO")}";
                log.AppendLine(line);
                Console.WriteLine(line);
                if (row.StepMs > 180) {
                    break;
                }
            }

            log.AppendLine($"  -> {name} max under 100 ms: {maxOk}");
            Console.WriteLine($"  -> {name} max under 100 ms: {maxOk}");
        }

        var outPath = Path.Combine(FindRepoRoot(), "tools_and_docs", "tmp", "t1_scale_ceiling.txt");
        File.WriteAllText(outPath, log.ToString());
        Console.WriteLine("wrote " + outPath);
    }

    private static string FindRepoRoot() {
        return Path.GetFullPath(Path.Combine(TestPaths.ContentRoot, "..", ".."));
    }

    private static IEnumerable<(string Name, Action Setup)> Scenarios() {
        yield return ("A idle dense full", () => { });
        yield return ("A2 idle spread full", () => { });
        yield return ("B idle no-collision", () => SimPerfCuts.TurnOffCollision = true);
        yield return ("C idle no-combat", () => SimPerfCuts.TurnOffCombat = true);
        yield return ("D idle no-move", () => SimPerfCuts.TurnOffMovement = true);
        yield return ("E idle 2fac full", () => { });
        yield return ("F move dense full", () => { });
        yield return ("F2 move spread full", () => { });
        yield return ("G move no-path", () => SimPerfCuts.TurnOffPathFinding = true);
        yield return ("H move no-collision", () => SimPerfCuts.TurnOffCollision = true);
    }

    private static BenchRow RunCase(int count, bool move, bool twoFactions, bool spread = false, bool snapshot = true) {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });

        SpawnCluster(sim, 0, count / (twoFactions ? 2 : 1), 12, 12, spread);
        if (twoFactions) {
            SpawnCluster(sim, 1, count - count / 2, 18, 12, spread);
        }

        if (move) {
            var dest = FixedVector2.FromTile(30, 20);
            foreach (var unit in sim.Units.Alive) {
                if (unit.DefId != Tank) {
                    continue;
                }

                sim.Enqueue(new GameCommand {
                    Type = CommandType.Move,
                    PlayerId = unit.PlayerId,
                    Source = unit.Id,
                    Destination = dest
                });
            }
        }

        for (var i = 0; i < Warmup; i++) {
            sim.Step();
            if (snapshot) {
                _ = sim.Snapshot();
            }
        }

        RtsProfiler.Reset();
        RtsProfiler.SetActive(true);
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        for (var i = 0; i < Measure; i++) {
            RtsProfiler.BeginFrame();
            sim.Step();
            if (snapshot) {
                _ = sim.Snapshot();
            }

            RtsProfiler.EndFrame();
        }

        sw.Stop();
        var allocKb = (GC.GetAllocatedBytesForCurrentThread() - allocBefore) / 1024.0 / Measure;
        var row = new BenchRow {
            Alive = sim.Units.Alive.Count,
            StepMs = sw.Elapsed.TotalMilliseconds / Measure,
            AllocKb = allocKb,
            SimMs = ScopeAvg("Simulation"),
            CollisionMs = ScopeAvg("Collision"),
            PathMs = ScopeAvg("Pathfinding"),
            CombatMs = ScopeAvg("Combat"),
            FogMs = ScopeAvg("Fog"),
            SnapMs = ScopeAvg("Snapshot")
        };
        RtsProfiler.SetActive(false);
        RtsProfiler.Reset();
        return row;
    }

    private static float ScopeAvg(string name) {
        var n = RtsProfiler.SampleCount;
        for (var i = 0; i < n; i++) {
            ref readonly var sample = ref RtsProfiler.SampleAt(i);
            if (sample.Name == name) {
                return sample.Avg60Ms;
            }
        }

        return 0f;
    }

    private static void SpawnCluster(Simulation sim, int playerId, int count, int originTileX, int originTileY, bool spread = false) {
        var maxX = Math.Max(1, sim.Map.Width - 2);
        var maxY = Math.Max(1, sim.Map.Height - 2);
        if (spread) {
            var tiles = Math.Max(1, maxX * maxY);
            for (var i = 0; i < count; i++) {
                var t = i % tiles;
                var x = 1 + t % maxX;
                var y = 1 + t / maxX;
                sim.Units.Create(playerId, Tank, FixedVector2.FromTile(x, y), 400);
            }

            return;
        }

        var cols = (int)Math.Ceiling(Math.Sqrt(count));
        for (var i = 0; i < count; i++) {
            var x = Math.Clamp(originTileX + i % cols, 1, maxX);
            var y = Math.Clamp(originTileY + i / cols, 1, maxY);
            sim.Units.Create(playerId, Tank, FixedVector2.FromTile(x, y), 400);
        }
    }

    private sealed class BenchRow {
        public int Alive;
        public double StepMs;
        public double AllocKb;
        public float SimMs;
        public float CollisionMs;
        public float PathMs;
        public float CombatMs;
        public float FogMs;
        public float SnapMs;
    }
}
