using T1InvRec.Platform.Interfaces;
using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Lan;

/// <summary>
///     UDP LAN transport for lockstep (a3 §9.2).
/// </summary>
public sealed class LanTransport : INetworkTransport {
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
