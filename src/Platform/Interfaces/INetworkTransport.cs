using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Interfaces;

/// <summary>
///     Send/receive lockstep packets (a3 §9.1).
/// </summary>
public interface INetworkTransport {
    void Send(int playerId, ReadOnlySpan<byte> lockstepPacket);
    bool TryReceive(out NetworkPacket packet);
    void Pump();
}
