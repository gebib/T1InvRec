using T1InvRec.Platform.Interfaces;
using T1InvRec.Platform.Models;

namespace T1InvRec.Platform.Online;

/// <summary>
///     Steam lobby adapter for ILobbyService (a3 §11).
/// </summary>
public sealed class OnlineLobbyService : ILobbyService {
    public Task<string> CreateLobbyAsync(LobbySettings settings) {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<LobbySummary>> BrowsePublicLobbiesAsync() {
        throw new NotImplementedException();
    }

    public Task JoinLobbyAsync(string lobbyId) {
        throw new NotImplementedException();
    }

    public void SetLobbyMetadata(LobbyMetadata meta) {
        throw new NotImplementedException();
    }

    public void InviteFriend(ulong friendPlatformId) {
        throw new NotImplementedException();
    }
}
