using System.Security.Cryptography;
using System.Text;
using T1InvRec.Data.Definitions;

namespace T1InvRec.Data.Hashing;

/// <summary>
///     Simulation compatibility hash (protocol + tick rate + starting economy). Printed next to data_hash at boot.
/// </summary>
public sealed class SimulationHashService {
    public string Compute(PackManifest pack, BalanceConstants balance) {
        var payload =
            $"protocol={pack.SimulationProtocol}\n" +
            $"tickHz={balance.TickRateHz}\n" +
            $"maxPlayers={balance.MaxPlayers}\n" +
            $"startCredits={balance.StartingCredits}\n" +
            $"startOre={balance.StartingOre}\n" +
            $"ufoGeoMin={balance.UfoUplinkGeoMinimum}\n";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
