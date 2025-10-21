namespace T1InvRec.Platform.Interfaces;

/// <summary>
///     Platform init, ownership, and build version (a3 §9.1).
/// </summary>
public interface IPlatformServices {
    bool IsOnlineAvailable { get; }
    bool Initialize();
    string GetBuildVersion();
    void Shutdown();
}
