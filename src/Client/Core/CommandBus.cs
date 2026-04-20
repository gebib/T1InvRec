using T1InvRec.Net.Lockstep;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Client.Core;

/*
 * File: src/Client/Core/CommandBus.cs
 *
 * UI/input intents become GameCommands on the lockstep session (delay-ready).
 */

/// <summary>Routes UI/input intents to the lockstep session.</summary>
public sealed class CommandBus {
    private LockstepSession? _session;

    public void Bind(LockstepSession? session) => _session = session;

    public void Submit(GameCommand command) {
        _session?.SubmitLocal(command);
    }
}
