namespace T1InvRec.Platform.Interfaces;

/// <summary>
///     Display identity and platform user id (a3 §9.1). DevAccount implements this now;
///     platform SDK fills the same surface at ship so menus do not need a second identity path.
/// </summary>
public interface IAccountService {
    string GetDisplayName();
    ulong GetPlatformUserId();
    string GetSteamId64();
    string GetDeviceId();
    string GetSessionTicket();
    byte[] GetAvatarPng();
}
