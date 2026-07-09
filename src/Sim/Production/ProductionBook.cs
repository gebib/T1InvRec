using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Economy;

namespace T1InvRec.Sim.Production;

/// <summary>One paid sidebar order. Chronological; only the front job may run.</summary>
public sealed class ProductionJob {
    public required string DefId { get; init; }
    public bool IsBuilding { get; init; }
    public int Remaining { get; set; }
    public int Total { get; init; }
    public bool Standby { get; set; }
    public bool Ready { get; set; }
}

/// <summary>
///     One global build/train pipeline per player. Buildings that finish wait for placement
///     before the next job starts; units dequeue immediately.
/// </summary>
public sealed class ProductionBook {
    private readonly List<ProductionJob>[] _jobs = Enumerable.Range(0, 8).Select(_ => new List<ProductionJob>()).ToArray();

    public IReadOnlyList<ProductionJob> Jobs(int playerId) {
        return InRange(playerId) ? _jobs[playerId] : [];
    }

    public bool Busy(int playerId) {
        return InRange(playerId) && _jobs[playerId].Count > 0;
    }

    public ProductionJob? Front(int playerId) {
        return InRange(playerId) && _jobs[playerId].Count > 0 ? _jobs[playerId][0] : null;
    }

    public string? ReadyId(int playerId) {
        var front = Front(playerId);
        return front is { Ready: true, IsBuilding: true } ? front.DefId : null;
    }

    public int CountOf(int playerId, string defId) {
        if (!InRange(playerId)) {
            return 0;
        }

        var n = 0;
        foreach (var job in _jobs[playerId]) {
            if (string.Equals(job.DefId, defId, StringComparison.Ordinal)) {
                n++;
            }
        }

        return n;
    }

    public bool IsStandby(int playerId, string defId) {
        if (!InRange(playerId)) {
            return false;
        }

        foreach (var job in _jobs[playerId]) {
            if (job.Standby && string.Equals(job.DefId, defId, StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    public void Enqueue(int playerId, string defId, bool isBuilding, int ticks) {
        if (!InRange(playerId)) {
            return;
        }

        var total = Math.Max(1, ticks);
        _jobs[playerId].Add(new ProductionJob {
            DefId = defId,
            IsBuilding = isBuilding,
            Remaining = total,
            Total = total
        });
    }

    /// <summary>
    ///     Right-click: cancel a halted job; otherwise cancel a waiting extra of this def;
    ///     otherwise halt the front job of this def (including a finished building).
    /// </summary>
    public bool HoldCancel(
        int playerId,
        string defId,
        DefinitionRegistry data,
        EconomySystem economy,
        FactionId faction) {
        if (!InRange(playerId)) {
            return false;
        }

        var jobs = _jobs[playerId];
        for (var i = 0; i < jobs.Count; i++) {
            if (!jobs[i].Standby || !string.Equals(jobs[i].DefId, defId, StringComparison.Ordinal)) {
                continue;
            }

            Refund(jobs[i], data, economy, playerId, faction);
            jobs.RemoveAt(i);
            return true;
        }

        for (var i = jobs.Count - 1; i >= 1; i--) {
            if (!string.Equals(jobs[i].DefId, defId, StringComparison.Ordinal)) {
                continue;
            }

            Refund(jobs[i], data, economy, playerId, faction);
            jobs.RemoveAt(i);
            return true;
        }

        if (jobs.Count > 0 && string.Equals(jobs[0].DefId, defId, StringComparison.Ordinal) && !jobs[0].Standby) {
            jobs[0].Standby = true;
            return true;
        }

        return false;
    }

    public bool TryResume(int playerId, string defId) {
        var front = Front(playerId);
        if (front is null || !front.Standby || !string.Equals(front.DefId, defId, StringComparison.Ordinal)) {
            return false;
        }

        front.Standby = false;
        return true;
    }

    public bool CompleteReady(int playerId, string defId) {
        var front = Front(playerId);
        if (front is null || !front.Ready || !string.Equals(front.DefId, defId, StringComparison.Ordinal)) {
            return false;
        }

        _jobs[playerId].RemoveAt(0);
        return true;
    }

    /// <summary>Counts down the front job. Returns a completed unit (removed) or a building that just became ready (kept).</summary>
    public ProductionJob? Advance(int playerId, bool stall, Func<string, bool>? slowUnderStall = null, int tick = 0) {
        if (stall && slowUnderStall is not null) {
            PromoteSlowJob(playerId, slowUnderStall);
        }

        var front = Front(playerId);
        if (front is null || front.Standby || front.Ready) {
            return null;
        }

        if (stall) {
            var slow = slowUnderStall?.Invoke(front.DefId) == true;
            if (slowUnderStall is not null && !slow) {
                return null;
            }

            if ((tick & 1) != 0) {
                return null;
            }
        }

        front.Remaining--;
        if (front.Remaining > 0) {
            return null;
        }

        if (front.IsBuilding) {
            front.Ready = true;
            return front;
        }

        _jobs[playerId].RemoveAt(0);
        return front;
    }

    private void PromoteSlowJob(int playerId, Func<string, bool> slowUnderStall) {
        if (!InRange(playerId)) {
            return;
        }

        var jobs = _jobs[playerId];
        if (jobs.Count == 0) {
            return;
        }

        var front = jobs[0];
        if (front.Ready || slowUnderStall(front.DefId)) {
            return;
        }

        for (var i = 1; i < jobs.Count; i++) {
            if (jobs[i].Ready || !slowUnderStall(jobs[i].DefId)) {
                continue;
            }

            var job = jobs[i];
            jobs.RemoveAt(i);
            jobs.Insert(0, job);
            return;
        }
    }

    public void MixChecksum(ref uint hash) {
        unchecked {
            for (var p = 0; p < _jobs.Length; p++) {
                hash ^= (uint)(p * 131 + _jobs[p].Count);
                hash *= 16777619u;
                foreach (var job in _jobs[p]) {
                    hash ^= (uint)job.DefId.Length;
                    hash *= 16777619u;
                    hash ^= (uint)job.Remaining;
                    hash *= 16777619u;
                    hash ^= job.Standby ? 1u : 0u;
                    hash *= 16777619u;
                    hash ^= job.Ready ? 2u : 0u;
                    hash *= 16777619u;
                }
            }
        }
    }

    private static void Refund(
        ProductionJob job,
        DefinitionRegistry data,
        EconomySystem economy,
        int playerId,
        FactionId faction) {
        if (data.HasUnit(job.DefId)) {
            economy.Refund(playerId, data.Unit(job.DefId).Cost, faction);
            return;
        }

        if (data.HasBuilding(job.DefId)) {
            economy.Refund(playerId, data.Building(job.DefId).Cost, faction);
        }
    }

    private static bool InRange(int playerId) {
        return (uint)playerId < 8u;
    }
}
