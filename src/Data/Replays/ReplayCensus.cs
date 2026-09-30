using System.Globalization;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Replays;

public sealed class ReplayCensusSeries {
    public int Team { get; init; }
    public int ColorIndex { get; init; }
    public string Label { get; init; } = "";
    public bool Yours { get; init; }
    public int[] PlayerIndexes { get; init; } = [];
    public float[] Times { get; init; } = [];
    public float[] Infantry { get; init; } = [];
    public float[] Vehicles { get; init; } = [];
    public float[] Buildings { get; init; } = [];
}

/// <summary>
///     Per-team infantry / vehicle / structure counts along a replay. Dummy series until live census exists.
///     Always 2–8 teams; teammates share one set of three polylines.
/// </summary>
public static class ReplayCensus {
    public const int MinTeams = 2;
    public const int MaxTeams = 8;
    public const int MaxPlayers = 8;
    public const int MaxSpectators = 30;
    /// <summary>Graph axis for living-unit census (ADR 0004 hard cap). Not credits or embryos.</summary>
    public const int MaxAxis = 10_000;

    public static IReadOnlyList<ReplayCensusSeries> For(ReplayRecord replay) {
        var players = (replay.Players ?? []).ToList();
        if (players.Count == 0) {
            players.Add(new ReplayPlayer { Name = "A", Team = 1, ColorIndex = SlotPalette.NaafIndex });
            players.Add(new ReplayPlayer { Name = "B", Team = 2, ColorIndex = SlotPalette.AcfIndex });
        }

        var yoursName = (replay.HostName ?? "").Trim();
        var teams = players.Select(p => p.Team).Distinct().OrderBy(t => t).ToList();
        var ffa = teams.Count <= 1 || teams.Count == players.Count;
        var groups = ffa
            ? players.Select((p, i) => (
                Key: i + 1,
                Color: p.ColorIndex,
                Label: p.Name,
                Count: 1,
                Indexes: new[] { i },
                Yours: yoursName.Length > 0 && string.Equals(p.Name, yoursName, StringComparison.OrdinalIgnoreCase)
            )).ToList()
            : teams.Select(team => {
                var indexes = new List<int>();
                for (var i = 0; i < players.Count; i++) {
                    if (players[i].Team == team) {
                        indexes.Add(i);
                    }
                }

                var members = indexes.Select(i => players[i]).ToList();
                var yours = yoursName.Length > 0 && members.Any(p => string.Equals(p.Name, yoursName, StringComparison.OrdinalIgnoreCase));
                var lead = yours
                    ? members.First(p => string.Equals(p.Name, yoursName, StringComparison.OrdinalIgnoreCase))
                    : members[0];
                return (Key: team, Color: lead.ColorIndex, Label: "T" + team, Count: members.Count, Indexes: indexes.ToArray(), Yours: yours);
            }).ToList();

        while (groups.Count < MinTeams) {
            var used = groups.Select(g => g.Color).ToHashSet();
            var color = 0;
            while (used.Contains(color) && color < SlotPalette.Count - 1) {
                color++;
            }

            groups.Add((Key: groups.Count + 1, Color: color, Label: "T" + (groups.Count + 1), Count: 1, Indexes: [], Yours: false));
        }

        if (groups.Count > MaxTeams) {
            groups = groups.Take(MaxTeams).ToList();
        }

        var yoursIndex = groups.FindIndex(g => g.Yours);
        if (yoursIndex < 0) {
            yoursIndex = 0;
        }

        var length = Math.Max(30, replay.LengthSeconds);
        var seed = StableSeed(replay.Id);
        var clashes = FieldClashTimes(length, seed);
        var times = KeyTimes(replay, length, clashes);
        var series = new List<ReplayCensusSeries>(groups.Count);
        for (var g = 0; g < groups.Count; g++) {
            var group = groups[g];
            var plan = BattlePlan.For(g, seed, group.Count);
            var strikes = StrikePlan(replay, groups, g, length, seed, clashes);
            var inf = new float[times.Length];
            var veh = new float[times.Length];
            var bld = new float[times.Length];
            for (var i = 0; i < times.Length; i++) {
                var u = Math.Clamp(times[i] / length, 0f, 1f);
                var infantry = MobileAt(u, plan.InfCap, plan.InfRise, plan.InfWave, plan.InfHz, plan.Phase, 0.2f);
                var vehicles = MobileAt(u, plan.VehCap, plan.VehRise, plan.VehWave, plan.VehHz, plan.Phase + 1.1f, 0f);
                var buildings = PlateauAt(u, plan.BldCap, plan.BldRise, plan.BldCreep);
                foreach (var strike in strikes) {
                    infantry *= 1f - StrikeHole(u, strike.U, strike.InfHit, 0.11f);
                    vehicles *= 1f - StrikeHole(u, strike.U, strike.VehHit, 0.13f);
                    buildings *= 1f - StrikeHole(u, strike.U, strike.BldHit, 0.24f);
                }

                inf[i] = ClampCount(infantry, 0.2f);
                veh[i] = ClampCount(vehicles, 0f);
                bld[i] = ClampCount(buildings, 0.4f);
            }

            series.Add(new ReplayCensusSeries {
                Team = group.Key,
                ColorIndex = Math.Clamp(group.Color, 0, SlotPalette.Count - 1),
                Label = group.Label,
                Yours = g == yoursIndex,
                PlayerIndexes = group.Indexes,
                Times = times,
                Infantry = inf,
                Vehicles = veh,
                Buildings = bld
            });
        }

        return series;
    }

    public static float MaxValue(IReadOnlyList<ReplayCensusSeries> series) {
        var max = 0f;
        foreach (var row in series) {
            max = Math.Max(max, row.Infantry.DefaultIfEmpty(0).Max());
            max = Math.Max(max, row.Vehicles.DefaultIfEmpty(0).Max());
            max = Math.Max(max, row.Buildings.DefaultIfEmpty(0).Max());
        }

        return Math.Min(MaxAxis, max);
    }

    public static string FormatAxis(int value) {
        var n = Math.Clamp(value, 0, MaxAxis);
        if (n <= 1000) {
            return n.ToString(CultureInfo.InvariantCulture);
        }

        return (n / 1000f).ToString("0.#", CultureInfo.InvariantCulture) + "K";
    }

    private static float ClampCount(float value, float floor) {
        return Math.Clamp(value, floor, MaxAxis);
    }

    private static float[] KeyTimes(ReplayRecord replay, float length, List<float> clashes) {
        var marks = new List<float>();
        for (var k = 0; k <= 24; k++) {
            marks.Add(length * k / 24f);
        }

        foreach (var clash in clashes) {
            var t = Math.Clamp(clash * length, 0f, length);
            marks.Add(Math.Max(0f, t - 6f));
            marks.Add(t);
            marks.Add(Math.Min(length, t + 14f));
            marks.Add(Math.Min(length, t + 28f));
        }

        foreach (var ev in replay.SuperWeaponEvents ?? []) {
            var t = Math.Clamp(ev.TimeSeconds, 0f, length);
            marks.Add(Math.Max(0f, t - 8f));
            marks.Add(t);
            marks.Add(Math.Min(length, t + 16f));
            marks.Add(Math.Min(length, t + 32f));
        }

        return marks
            .Select(t => MathF.Round(Math.Clamp(t, 0f, length), 2))
            .Distinct()
            .OrderBy(t => t)
            .ToArray();
    }

    private static List<float> FieldClashTimes(float length, int seed) {
        _ = length;
        var count = 1 + seed % 3;
        var hits = new List<float>();
        for (var i = 0; i < count; i++) {
            hits.Add(Math.Clamp(0.18f + i * 0.28f + (seed % 13) * 0.012f + i * ((seed / 7) % 5) * 0.01f, 0.12f, 0.88f));
        }

        return hits;
    }

    private readonly record struct BattlePlan(
        float InfCap,
        float VehCap,
        float BldCap,
        float InfRise,
        float VehRise,
        float BldRise,
        float BldCreep,
        float InfWave,
        float VehWave,
        float InfHz,
        float VehHz,
        float Phase) {
        public static BattlePlan For(int g, int seed, int count) {
            var n = Math.Max(1, count);
            var pick = (seed + g * 17) % 6;
            var jitter = 0.70f + ((seed / (g + 1)) % 45) / 80f;
            var phase = g * 0.47f + (seed % 9) * 0.13f;
            // Dummy peaks stay under the 10k living-unit hard cap (ADR 0004).
            var plan = pick switch {
                0 => new BattlePlan(3600 + n * 320, 2400 + n * 180, 1600 + n * 140, 0.28f, 0.50f, 0.40f, 0.08f, 0.34f, 0.14f, 11.2f, 6.4f, phase),
                1 => new BattlePlan(1600 + n * 180, 3200 + n * 280, 1700 + n * 150, 0.48f, 0.34f, 0.32f, 0.09f, 0.14f, 0.30f, 6.1f, 10.4f, phase),
                2 => new BattlePlan(1800 + n * 160, 2400 + n * 160, 2800 + n * 220, 0.54f, 0.58f, 0.26f, 0.05f, 0.12f, 0.10f, 5.2f, 4.8f, phase),
                3 => new BattlePlan(2800 + n * 260, 2600 + n * 200, 1900 + n * 160, 0.66f, 0.70f, 0.50f, 0.14f, 0.18f, 0.16f, 7.4f, 7.0f, phase),
                4 => new BattlePlan(2200 + n * 200, 2500 + n * 180, 1600 + n * 100, 0.22f, 0.30f, 0.46f, 0.04f, 0.38f, 0.32f, 13.5f, 12.1f, phase),
                _ => new BattlePlan(2500 + n * 220, 2400 + n * 170, 1800 + n * 140, 0.40f, 0.44f, 0.36f, 0.11f, 0.20f, 0.18f, 8.6f, 8.0f, phase)
            };
            return plan with {
                InfCap = plan.InfCap * jitter,
                VehCap = plan.VehCap * (2.05f - jitter),
                BldCap = plan.BldCap * (0.82f + (1.18f - jitter))
            };
        }
    }

    private readonly record struct Strike(float U, float InfHit, float VehHit, float BldHit);

    private static List<Strike> StrikePlan(
        ReplayRecord replay,
        IReadOnlyList<(int Key, int Color, string Label, int Count, int[] Indexes, bool Yours)> groups,
        int groupIndex,
        float length,
        int seed,
        List<float> clashes) {
        var strikes = new List<Strike>();
        var n = Math.Max(1, groups.Count);
        for (var i = 0; i < clashes.Count; i++) {
            var a = (seed + i * 3) % n;
            var b = n == 1 ? a : (a + 1 + (seed + i) % (n - 1)) % n;
            if (groupIndex == a || groupIndex == b) {
                strikes.Add(new Strike(clashes[i], 0.38f, 0.44f, 0.08f));
            }
        }

        var events = replay.SuperWeaponEvents ?? [];
        for (var i = 0; i < events.Count; i++) {
            var ev = events[i];
            var firer = FirerGroup(replay, ev, groups);
            var victim = n == 1 ? firer : (firer + 1 + (seed + i * 5) % (n - 1)) % n;
            if (groupIndex != victim) {
                continue;
            }

            strikes.Add(WeaponStrike(Math.Clamp(ev.TimeSeconds / length, 0.04f, 0.96f), ev.WeaponId));
        }

        return strikes;
    }

    private static int FirerGroup(
        ReplayRecord replay,
        ReplaySwEvent ev,
        IReadOnlyList<(int Key, int Color, string Label, int Count, int[] Indexes, bool Yours)> groups) {
        var color = ReplayCatalog.DeployColorIndex(replay, ev);
        var roster = replay.Players ?? [];
        for (var g = 0; g < groups.Count; g++) {
            if (groups[g].Color == color) {
                return g;
            }

            foreach (var index in groups[g].Indexes) {
                if (index >= 0 && index < roster.Count && roster[index].ColorIndex == color) {
                    return g;
                }
            }
        }

        return 0;
    }

    private static Strike WeaponStrike(float u, string weaponId) {
        var id = (weaponId ?? "").Trim().ToLowerInvariant();
        if (id.Contains("tsar", StringComparison.Ordinal)
            || id.Contains("event_horizon", StringComparison.Ordinal)
            || id.Contains("antimatter", StringComparison.Ordinal)) {
            return new Strike(u, 0.20f, 0.16f, 0.78f);
        }

        if (id.Contains("tempest", StringComparison.Ordinal) || id.Contains("swarm", StringComparison.Ordinal)) {
            return new Strike(u, 0.72f, 0.36f, 0.10f);
        }

        if (id.Contains("gravity", StringComparison.Ordinal)) {
            return new Strike(u, 0.16f, 0.70f, 0.14f);
        }

        return new Strike(u, 0.40f, 0.34f, 0.28f);
    }

    private static float MobileAt(float u, float cap, float rise, float wave, float hz, float phase, float floor) {
        var ramp = Smooth01(u / Math.Max(0.12f, rise));
        var wobble = 1f - wave + wave * (0.5f + 0.5f * MathF.Sin(u * hz + phase));
        return floor + cap * ramp * wobble;
    }

    private static float PlateauAt(float u, float cap, float rise, float creep) {
        var ramp = Smooth01(u / Math.Max(0.12f, rise));
        var hold = u <= rise ? 0f : creep * Smooth01((u - rise) / 0.55f);
        return 0.8f + cap * ramp * (1f + hold);
    }

    private static float StrikeHole(float u, float at, float hit, float linger) {
        if (u < at || hit <= 0f) {
            return 0f;
        }

        return hit * MathF.Exp(-(u - at) / Math.Max(0.04f, linger));
    }

    private static float Smooth01(float t) {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static int StableSeed(string id) {
        var hash = 17;
        foreach (var c in id ?? "") {
            hash = hash * 31 + c;
        }

        return hash == int.MinValue ? 1 : Math.Abs(hash);
    }
}
