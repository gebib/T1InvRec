using T1InvRec.Data.Debug;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Menus;

/// <summary>
///     Auto-skirmish occupies N players (2–8) as exactly two teams, split as evenly
///     as possible and seated on the farthest-apart spawn pads.
/// </summary>
public static class AutoSkirmishLayout {
    public const int MinPlayers = 2;
    public const int MaxPlayers = 8;

    public static int ClampPlayers(int count) {
        return Math.Clamp(count, MinPlayers, MaxPlayers);
    }

    public static (int Team1, int Team2) Split(int count) {
        var n = ClampPlayers(count);
        var team1 = (n + 1) / 2;
        return (team1, n - team1);
    }

    public static string Status(int count) {
        var (a, b) = Split(count);
        return "teams " + ClampPlayers(count) + " (" + a + "v" + b + ")";
    }

    public static string PlayerOptionLabel(int count) {
        var n = ClampPlayers(count);
        var (a, b) = Split(n);
        return n + " (" + a + "v" + b + ")";
    }

    /// <summary>Uses the stored player count for this launch; when cycling, advances 2–8 then wraps.</summary>
    public static int TakePlayers(DebugRuntimeState runtime) {
        var count = ClampPlayers(runtime.AutoSkirmishPlayerCount);
        if (runtime.AutoSkirmishCyclePlayers) {
            runtime.AutoSkirmishPlayerCount = count >= MaxPlayers ? MinPlayers : count + 1;
        }

        return count;
    }

    public static void Apply(
        MatchSetup setup,
        int requested,
        MapDef? map,
        AiDifficulty difficulty) {
        var spawnCount = map is { Spawns.Count: > 0 } ? map.Spawns.Count : Math.Max(2, setup.PlayerSlots);
        var count = Math.Min(ClampPlayers(requested), Math.Clamp(spawnCount, MinPlayers, MaxPlayers));
        setup.ResizeSlots(Math.Max(count, Math.Clamp(spawnCount, MinPlayers, MaxPlayers)));
        var (team1, team2) = Split(count);
        var seats = AssignSeats(map, count, team1);

        for (var i = 0; i < setup.Slots.Count; i++) {
            var slot = setup.Slots[i];
            if (i >= count) {
                MatchSlotRules.ClearOpen(slot);
                continue;
            }

            var team = i < team1 ? 1 : 2;
            var faction = team == 1 ? FactionId.NAAF : FactionId.ACF;
            slot.Kind = i == 0 ? MatchSlotKind.Human : MatchSlotKind.Ai;
            slot.Faction = faction;
            slot.Team = team;
            slot.Position = seats[i];
            slot.Difficulty = difficulty;
            slot.Name = i == 0 ? "Player" : "CPU";
            slot.ColorIndex = -1;
            slot.Ready = false;
        }
    }

    public static int[] AssignSeats(MapDef? map, int count, int team1Count) {
        var n = ClampPlayers(count);
        var t1 = Math.Clamp(team1Count, 1, n - 1);
        var pads = Pads(map);
        if (pads.Count < n) {
            return Sequential(n);
        }

        var (seed1, seed2) = FarthestPair(pads);
        var used = new HashSet<int> { seed1, seed2 };
        var team1 = new List<int> { pads[seed1].Slot };
        var team2 = new List<int> { pads[seed2].Slot };
        while (team1.Count < t1) {
            var next = NearestUnused(pads, seed1, used);
            if (next < 0) {
                break;
            }

            used.Add(next);
            team1.Add(pads[next].Slot);
        }

        while (team2.Count < n - t1) {
            var next = NearestUnused(pads, seed2, used);
            if (next < 0) {
                break;
            }

            used.Add(next);
            team2.Add(pads[next].Slot);
        }

        var seats = new int[n];
        var i = 0;
        foreach (var slot in team1) {
            if (i < n) {
                seats[i++] = slot;
            }
        }

        foreach (var slot in team2) {
            if (i < n) {
                seats[i++] = slot;
            }
        }

        while (i < n) {
            seats[i] = i;
            i++;
        }

        return seats;
    }

    private static int[] Sequential(int n) {
        var seats = new int[n];
        for (var i = 0; i < n; i++) {
            seats[i] = i;
        }

        return seats;
    }

    private static List<(int Slot, int X, int Y)> Pads(MapDef? map) {
        var pads = new List<(int Slot, int X, int Y)>();
        if (map is null) {
            return pads;
        }

        foreach (var spawn in map.Spawns) {
            pads.Add((spawn.Slot, spawn.X, spawn.Y));
        }

        return pads;
    }

    private static (int A, int B) FarthestPair(List<(int Slot, int X, int Y)> pads) {
        var bestA = 0;
        var bestB = pads.Count > 1 ? 1 : 0;
        var best = -1;
        for (var i = 0; i < pads.Count; i++) {
            for (var j = i + 1; j < pads.Count; j++) {
                var dx = pads[i].X - pads[j].X;
                var dy = pads[i].Y - pads[j].Y;
                var d = dx * dx + dy * dy;
                if (d > best) {
                    best = d;
                    bestA = i;
                    bestB = j;
                }
            }
        }

        return (bestA, bestB);
    }

    private static int NearestUnused(List<(int Slot, int X, int Y)> pads, int seed, HashSet<int> used) {
        var best = -1;
        var bestD = int.MaxValue;
        var sx = pads[seed].X;
        var sy = pads[seed].Y;
        for (var i = 0; i < pads.Count; i++) {
            if (used.Contains(i)) {
                continue;
            }

            var dx = pads[i].X - sx;
            var dy = pads[i].Y - sy;
            var d = dx * dx + dy * dy;
            if (d < bestD) {
                bestD = d;
                best = i;
            }
        }

        return best;
    }
}
