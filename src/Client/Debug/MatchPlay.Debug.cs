using T1InvRec.Sim.Debug;

namespace T1InvRec.Client.Gameplay;

/// <summary>
///     Debug-only surface for <see cref="MatchPlay"/>. Do not call from gameplay systems.
/// </summary>
public sealed partial class MatchPlay {
    public string DebugSpawnSidebar(string tab, int count) {
        if (_loop.Sim is null || _data is null) {
            return "spawn: needs a match";
        }

        var result = DebugUnitSpawner.SpawnSidebar(_loop.Sim, _data, _localPlayer, tab, count);
        _loop.CaptureSnapshot();
        return result;
    }
}
