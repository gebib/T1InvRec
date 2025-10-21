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
}
