using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Debug;

/// <summary>
///     Debug-only resource cheat. Not a gameplay system — keep call sites in
///     <c>Data/Debug</c> and <c>Client/Debug</c>.
/// </summary>
public static class DebugFundGiver {
    public const int Unlimited = 1_000_000;

    public static string Give(Simulation sim, int localPlayerId, bool toAi) {
        if (toAi) {
            var ids = new List<int>();
            foreach (var slot in sim.Players) {
                if (slot.IsHuman || (uint)slot.PlayerId > 7) {
                    continue;
                }

                if (!ids.Contains(slot.PlayerId)) {
                    ids.Add(slot.PlayerId);
                }
            }

            if (ids.Count == 0) {
                return "give_fund: no AI in this match";
            }

            foreach (var id in ids) {
                sim.Economy.FillAll(id, Unlimited);
            }

            return "give_fund: unlimited resources to " + ids.Count + " AI";
        }

        if ((uint)localPlayerId > 7) {
            return "give_fund: no local player";
        }

        sim.Economy.FillAll(localPlayerId, Unlimited);
        return "give_fund: unlimited resources to local player";
    }
}
