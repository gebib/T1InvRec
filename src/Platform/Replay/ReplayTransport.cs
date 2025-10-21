using T1InvRec.Platform.Interfaces;
using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Replay;

/// <summary>
///     Feeds recorded commands without sockets (a3 §9.2).
/// </summary>
public sealed class ReplayTransport : INetworkTransport {
    public void Send(int playerId, ReadOnlySpan<byte> lockstepPacket) {
    }

    public bool TryReceive(out NetworkPacket packet) {
        packet = default;
        return false;
    }

    public void Pump() {
    }
}
