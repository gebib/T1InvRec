using T1InvRec.Platform.Interfaces;
using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Online;

/// <summary>
///     Steam Networking P2P/relay transport (a3 §11).
/// </summary>
public sealed class OnlineTransport : INetworkTransport {
    public void Send(int playerId, ReadOnlySpan<byte> lockstepPacket) {
        throw new NotImplementedException();
    }

    public bool TryReceive(out NetworkPacket packet) {
        packet = default;
        return false;
    }

    public void Pump() {
    }
}
