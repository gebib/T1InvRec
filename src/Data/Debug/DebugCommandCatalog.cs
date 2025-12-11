using T1InvRec.Data.Debug.Commands;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Wires core builtins plus module stubs. Systems replace stubs with <see cref="DebugCommandRegistry.Register" />.
/// </summary>
public static class DebugCommandCatalog {
    public static DebugCommandRegistry CreateDefault() {
        var registry = new DebugCommandRegistry();
        RegisterAll(registry);
        return registry;
    }

    public static void RegisterAll(DebugCommandRegistry registry) {
        CoreDebugCommands.Register(registry);
        ModuleDebugStubs.Register(registry);
    }
}
