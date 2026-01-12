using T1InvRec.Client;

namespace T1InvRec.App.Bootstrap;

/// <summary>
///     Application entry — boots the MonoGame client.
/// </summary>
public static class GameBootstrap {
    /// <summary>
    ///     Starts the game client.
    /// </summary>
    public static void Run(string[] args) {
        _ = args;
        using var game = new Game1(ClientLaunchOptions.Parse(args));
        game.Run();
    }
}
