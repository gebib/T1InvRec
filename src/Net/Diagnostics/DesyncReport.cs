namespace T1InvRec.Net.Diagnostics;

/*
 * File: src/Net/Diagnostics/DesyncReport.cs
 *
 * Written when checksums diverge. Enough to dump a replay beside the hashes.
 */

/// <summary>Lockstep desync record.</summary>
public sealed class DesyncReport {
    public int Tick { get; init; }
    public int LocalHash { get; init; }
    public int RemoteHash { get; init; }
    public int LocalPlayerId { get; init; }
    public DateTime Utc { get; init; } = DateTime.UtcNow;
}
