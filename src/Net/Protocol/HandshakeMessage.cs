namespace T1InvRec.Net.Protocol;

/*
 * File: src/Net/Protocol/HandshakeMessage.cs
 *
 * Match start agreement: map, seed, hashes, ranked flag, player slot.
 */

/// <summary>Lockstep handshake payload.</summary>
public sealed class HandshakeMessage {
    public string MapId { get; init; } = "";
    public int Seed { get; init; }
    public string DataHash { get; init; } = "";
    public string SimHash { get; init; } = "";
    public bool Ranked { get; init; }
    public int AssignedPlayerId { get; init; }
    public int DelayTicks { get; init; } = 2;
}
