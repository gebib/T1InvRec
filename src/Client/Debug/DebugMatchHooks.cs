using T1InvRec.Client.Gameplay;
using T1InvRec.Data.Debug;
using T1InvRec.Sim.Debug;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Debug-only match hooks. Lives here so <c>MatchPlay</c> gameplay code stays free of cheat logic.
/// </summary>
public static class DebugMatchHooks {
    public static string SpawnSidebar(MatchPlay match, string tab, int count) {
        return match.DebugSpawnSidebar(tab, count);
    }

    public static IDebugTerminalWork BeginSpawnWork(MatchPlay match, string tab, int count) {
        return match.DebugBeginSpawnWork(tab, count);
    }

    public static string GiveFund(MatchPlay match, bool toAi) {
        return match.DebugGiveFund(toAi);
    }
}
