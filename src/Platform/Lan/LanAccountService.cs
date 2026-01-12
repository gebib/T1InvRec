using T1InvRec.Platform.Interfaces;

namespace T1InvRec.Platform.Lan;

/// <summary>
///     Local display name fallback when Steam unavailable (a3 §9.2).
/// </summary>
public sealed class LanAccountService : IAccountService {
    public string GetDisplayName() {
        return Environment.UserName;
    }

    public ulong GetPlatformUserId() {
        return 0;
    }

    public string GetSteamId64() {
        return "0";
    }

    public string GetDeviceId() {
        return "lan-" + Environment.MachineName;
    }

    public string GetSessionTicket() {
        return "dev:0:" + GetDisplayName();
    }

    public byte[] GetAvatarPng() {
        return [];
    }
}
