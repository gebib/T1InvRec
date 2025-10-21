namespace T1InvRec.Platform.Interfaces;

/// <summary>
///     Display identity and platform user id (a3 §9.1).
/// </summary>
public interface IAccountService {
    string GetDisplayName();
    ulong GetPlatformUserId();
}
