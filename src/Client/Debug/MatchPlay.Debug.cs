using T1InvRec.Data.Debug;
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

    public IDebugTerminalWork DebugBeginSpawnWork(string tab, int count) {
        if (_loop.Sim is null || _data is null) {
            return new DebugCallbackWork("spawn", () => false, () => "spawn: needs a match", DebugLogKind.Error);
        }

        if (!DebugUnitSpawner.TryBegin(_loop.Sim, _data, _localPlayer, tab, count, out var inner, out var error)) {
            return new DebugCallbackWork("spawn", () => false, () => error, DebugLogKind.Error);
        }

        return new DebugCallbackWork(
            inner.Label,
            () => inner.Tick(DebugSidebarSpawnWork.Batch),
            () => {
                _loop.CaptureSnapshot();
                return inner.Result;
            },
            DebugLogKind.Output,
            () => inner.Percent);
    }

    public string DebugGiveFund(bool toAi) {
        if (_loop.Sim is null) {
            return "give_fund: needs a match";
        }

        var result = DebugFundGiver.Give(_loop.Sim, _localPlayer, toAi);
        _loop.CaptureSnapshot();
        return result;
    }
}
