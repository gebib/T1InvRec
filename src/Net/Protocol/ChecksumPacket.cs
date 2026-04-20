namespace T1InvRec.Net.Protocol;

/*
 * File: src/Net/Protocol/ChecksumPacket.cs
 *
 * Periodic state fingerprint exchange.
 */

/// <summary>Checksum announcement for a completed tick.</summary>
public sealed class ChecksumPacket {
    public int Tick { get; init; }
    public int PlayerId { get; init; }
    public int Hash { get; init; }
}
