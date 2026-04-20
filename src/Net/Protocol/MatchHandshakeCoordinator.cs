using T1InvRec.Net.Protocol;

namespace T1InvRec.Net.Protocol;

/*
 * File: src/Net/Protocol/MatchHandshakeCoordinator.cs
 *
 * Host proposes handshake; guest accepts only if data/sim hashes match.
 */

/// <summary>Validates match handshake before the first lockstep tick.</summary>
public sealed class MatchHandshakeCoordinator {
    public bool TryAccept(HandshakeMessage host, string localDataHash, string localSimHash, out string? reject) {
        if (!string.Equals(host.DataHash, localDataHash, StringComparison.OrdinalIgnoreCase)) {
            reject = "data hash mismatch";
            return false;
        }

        if (!string.Equals(host.SimHash, localSimHash, StringComparison.OrdinalIgnoreCase)) {
            reject = "sim hash mismatch";
            return false;
        }

        reject = null;
        return true;
    }
}
