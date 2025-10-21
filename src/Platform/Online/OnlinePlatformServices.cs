using T1InvRec.Platform.Interfaces;

namespace T1InvRec.Platform.Online;

/// <summary>
///     platform SDK adapter for IPlatformServices (a3 §11).
/// </summary>
public sealed class OnlinePlatformServices : IPlatformServices {
    public bool Initialize() {
        throw new NotImplementedException();
    }

    public bool IsOnlineAvailable => false;

    public string GetBuildVersion() {
        return VersionInfoPlaceholder.Value;
    }

    public void Shutdown() {
    }

    private static class VersionInfoPlaceholder {
        public static string Value => "0.0.0";
    }
}
