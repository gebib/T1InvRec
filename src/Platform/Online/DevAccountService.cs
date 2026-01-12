using System.Text.Json;
using T1InvRec.Platform.Interfaces;

namespace T1InvRec.Platform.Online;

/// <summary>
///     Local stand-in for platform SDK persona, SteamID, session ticket, and avatar.
///     Later <see cref="OnlinePlatformServices"/> talks to the real client with this same account interface.
/// </summary>
public sealed class DevAccountService : IAccountService {
    public const string ExampleRelativePath = "config/platform/dev_account.json.example";
    public const string ConfigRelativePath = "config/platform/dev_account.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly DevAccountConfig _config;
    private readonly byte[] _avatarPng;

    public DevAccountService(DevAccountConfig config, byte[] avatarPng) {
        _config = config;
        _avatarPng = avatarPng;
    }

    public string GetDisplayName() {
        return _config.PersonaName;
    }

    public ulong GetPlatformUserId() {
        return ulong.TryParse(_config.SteamId, out var id) ? id : 0;
    }

    public string GetSteamId64() {
        return _config.SteamId;
    }

    public string GetDeviceId() {
        return _config.DeviceId;
    }

    public string GetSessionTicket() {
        return "dev:" + _config.SteamId + ":" + _config.PersonaName;
    }

    public byte[] GetAvatarPng() {
        return _avatarPng;
    }

    public void ApplyClaim(string steamId, string persona, string deviceId) {
        _config.SteamId = steamId;
        _config.PersonaName = persona;
        _config.DeviceId = deviceId;
    }

    public static string UniqueDeviceId() {
        return Environment.MachineName + "-" + Environment.ProcessId;
    }

    public static DevAccountService Load(string? hintRoot = null) {
        var config = LoadConfig(hintRoot);
        var png = LoadAvatar(config, hintRoot);
        return new DevAccountService(config, png);
    }

    private static DevAccountConfig LoadConfig(string? hintRoot) {
        foreach (var path in CandidateFiles(hintRoot, ConfigRelativePath, ExampleRelativePath)) {
            if (!File.Exists(path)) {
                continue;
            }

            try {
                var loaded = JsonSerializer.Deserialize<DevAccountConfig>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null && !string.IsNullOrWhiteSpace(loaded.SteamId)) {
                    return loaded;
                }
            } catch (JsonException) {
            }
        }

        return new DevAccountConfig();
    }

    private static byte[] LoadAvatar(DevAccountConfig config, string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(config.AvatarPath) && File.Exists(config.AvatarPath)) {
            return File.ReadAllBytes(config.AvatarPath);
        }

        foreach (var path in CandidateFiles(hintRoot, "content/T1InvRec/UI/Online/default_avatar.png")) {
            if (File.Exists(path)) {
                return File.ReadAllBytes(path);
            }
        }

        return MinimalGrayPng();
    }

    private static IEnumerable<string> CandidateFiles(string? hint, params string[] relative) {
        var roots = new List<string>();
        if (!string.IsNullOrWhiteSpace(hint)) {
            roots.Add(hint);
        }

        if (!string.IsNullOrWhiteSpace(AppContext.BaseDirectory)) {
            roots.Add(AppContext.BaseDirectory);
        }

        roots.Add(Directory.GetCurrentDirectory());
        foreach (var root in roots) {
            var dir = new DirectoryInfo(root);
            for (var i = 0; i < 10 && dir is not null; i++) {
                foreach (var name in relative) {
                    yield return Path.Combine(dir.FullName, name.Replace('/', Path.DirectorySeparatorChar));
                }

                dir = dir.Parent;
            }
        }
    }

    private static byte[] MinimalGrayPng() {
        return Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
    }
}

public sealed class DevAccountConfig {
    public string SteamId { get; set; } = "76561198000000007";
    public string PersonaName { get; set; } = "WS_L5_Host";
    public string DeviceId { get; set; } = "dev-pc-wsl5";
    public string AvatarPath { get; set; } = "";
}

public static class PlatformBootstrap {
    public static IAccountService CreateAccountService() {
        return DevAccountService.Load();
    }
}
