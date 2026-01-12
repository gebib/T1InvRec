using T1InvRec.Platform.Interfaces;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.Client.Services;

public sealed class OnlineSessionAdapter : IOnlineSession {
    private readonly IAccountService _account;

    public OnlineSessionAdapter(IAccountService account) {
        _account = account;
    }

    public string PersonaName => _account.GetDisplayName();
    public string SteamId64 => _account.GetSteamId64();
    public string DeviceId => _account.GetDeviceId();
    public string SessionTicket => _account.GetSessionTicket();
}
