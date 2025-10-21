using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Interfaces;

/// <summary>
///     Lobby create, browse, join, and metadata (a3 §9.1).
/// </summary>
public interface ILobbyService {
    Task<string> CreateLobbyAsync(LobbySettings settings);
    Task<IReadOnlyList<LobbySummary>> BrowsePublicLobbiesAsync();
    Task JoinLobbyAsync(string lobbyId);
    void SetLobbyMetadata(LobbyMetadata meta);
    void InviteFriend(ulong friendPlatformId);
}
