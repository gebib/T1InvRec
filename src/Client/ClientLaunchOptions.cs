namespace T1InvRec.Client;

public sealed class ClientLaunchOptions {
    public string? SteamId { get; init; }

    public static ClientLaunchOptions Parse(string[] args) {
        var steamId = Environment.GetEnvironmentVariable("T1INVREC_STEAM_ID");
        if (args is not null) {
            foreach (var arg in args) {
                if (arg.StartsWith("--steam-id=", StringComparison.OrdinalIgnoreCase)) {
                    steamId = arg["--steam-id=".Length..];
                } else if (arg.StartsWith("--steam=", StringComparison.OrdinalIgnoreCase)) {
                    steamId = arg["--steam=".Length..];
                }
            }
        }

        return new ClientLaunchOptions { SteamId = string.IsNullOrWhiteSpace(steamId) ? null : steamId.Trim() };
    }
}
