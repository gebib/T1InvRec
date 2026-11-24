using T1InvRec.Data.Hardware;
using T1InvRec.Data.Menus;

namespace T1InvRec.UI.Infrastructure;

public interface IOnlineSession {
    string PersonaName { get; }
    string SteamId64 { get; }
    string DeviceId { get; }
    string SessionTicket { get; }
}

public interface IStudioMenuClient {
    string StatusLine { get; }
    string LastError { get; }
    bool IsConnected { get; }
    string Nickname { get; }
    int Mmr { get; }
    string Season { get; }
    int AccountId { get; }
    StudioProfile Profile { get; }

    Task RefreshAsync();
    Task AuthenticateAsync(IOnlineSession steam);
    Task<SteamClaim?> ClaimSteamSessionAsync(string deviceId, string? steamId);
    Task<IReadOnlyList<MenuLobbyRow>> FetchLobbiesAsync();
    Task<MenuLobbyDetail?> FetchLobbyAsync(string lobbyId);
    Task<IReadOnlyList<MenuHistoryRow>> FetchHistoryAsync();
    Task<IReadOnlyList<MenuReplayRow>> FetchReplayMetadataAsync();
    Task<IReadOnlyList<MenuCommanderRow>> FetchCommandersAsync(string filter);
    Task<IReadOnlyList<MenuMapRow>> FetchMapsAsync();
    Task<IReadOnlyList<MenuChatLine>> FetchChatAsync(int? peerId);
    Task<IReadOnlyList<MenuChatLine>> FetchLobbyChatAsync(string lobbyId);
    Task<IReadOnlyList<MenuChatLine>> FetchChannelChatAsync(string channel);
    Task SendChatAsync(int? peerId, string text);
    Task SendLobbyChatAsync(string lobbyId, string text);
    Task SendChannelChatAsync(string channel, string text);
    Task SetBlockAsync(int targetId, bool blocked);
    Task SetFriendAsync(int targetId, bool friend);
    Task SetFavoriteAsync(int targetId, bool favorite);
    Task SetNicknameAsync(string nickname);
    Task SetRankAsync(int level, string variant);
    Task SetHideSystemRankAsync(bool hide);
    Task<SystemRankResult?> RankHardwareAsync(HardwareProfile profile);
    Task SetMatchmakingAreaAsync(string area);
    Task MarkMpIntroSeenAsync();
    Task<IReadOnlyList<MenuClanRow>> FetchClansAsync();
    Task<bool> CreateClanAsync(string name, string tag = "");
    Task DeleteOwnClanAsync();
    Task<bool> RequestJoinClanAsync(int clanId);
    Task<bool> AcceptClanRequestAsync(int fromId);
    Task<bool> KickClanMemberAsync(int accountId);
    Task<IReadOnlyList<MenuClanRequest>> FetchClanRequestsAsync();
    Task<IReadOnlyList<MenuClanMember>> FetchClanMembersAsync(int clanId);
    Task<MenuQueueState> QueueQuickAsync(string dataHash, string playlist = "quick");
    Task<MenuQueueState> QueueRankedAsync(string dataHash);
    Task<MenuQueueState> PollQueueAsync();
    Task CancelQueueAsync();
    Task<string?> CreateLobbyAsync(MatchSetup setup, string dataHash);
    Task<bool> JoinLobbyAsync(string lobbyId);
    Task LeaveLobbyAsync(string lobbyId);
    Task<MenuLobbyDetail?> SetLobbyReadyAsync(string lobbyId, bool ready, string? faction);
    Task<MenuLobbyDetail?> SetLobbyMapAsync(string lobbyId, string mapId);
    Task<MenuLobbyDetail?> StartLobbyAsync(string lobbyId, string dataHash);
}

public sealed class StudioProfile {
    public int AccountId { get; set; }
    public string SteamPersona { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string SteamId { get; set; } = "";
    public int Mmr { get; set; } = 1000;
    public string Season { get; set; } = "dev-season-1";
    public int RankLevel { get; set; }
    public string RankVariant { get; set; } = "a";
    public bool HideSystemRank { get; set; }
    public string SystemRankTag { get; set; } = "";
    public int CpuRank { get; set; }
    public int GpuRank { get; set; }
    public int RamRank { get; set; }
    public int DisplayRank { get; set; }
    public string MatchmakingArea { get; set; } = "global";
    public string ClanTag { get; set; } = "";
    public int? OwnClanId { get; set; }
    public bool SeenMpFirst { get; set; }
}

public sealed class MenuLobbyRow {
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string MapId { get; set; } = "";
    public string Privacy { get; set; } = "";
    public int Players { get; set; }
    public int MaxPlayers { get; set; }
    public string Host { get; set; } = "";
}

public sealed class MenuHistoryRow {
    public string MatchId { get; set; } = "";
    public string MapId { get; set; } = "";
    public string Playlist { get; set; } = "";
    public string Result { get; set; } = "";
}

public sealed class MenuReplayRow {
    public string MatchId { get; set; } = "";
    public string MapId { get; set; } = "";
    public string Playlist { get; set; } = "";
    public string Source { get; set; } = "";
}

public sealed class MenuCommanderRow {
    public int AccountId { get; set; }
    public string Name { get; set; } = "";
    public string Clan { get; set; } = "";
    public string SystemRankTag { get; set; } = "";
    public int RankLevel { get; set; }
    public bool Online { get; set; }
    public bool Friend { get; set; }
    public bool Favorite { get; set; }
    public bool Blocked { get; set; }
}

public sealed class MenuChatLine {
    public int FromId { get; set; }
    public string FromName { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class MenuClanRow {
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Tag { get; set; } = "";
    public int OwnerId { get; set; }
    public bool IsMine { get; set; }
    public bool IsMember { get; set; }
}

public sealed class MenuClanMember {
    public int AccountId { get; set; }
    public string Name { get; set; } = "";
    public bool IsOwner { get; set; }
}

public sealed class MenuClanRequest {
    public int FromId { get; set; }
    public string FromName { get; set; } = "";
    public int ClanId { get; set; }
    public string ClanName { get; set; } = "";
}

public sealed class MenuQueueState {
    public string Status { get; set; } = "idle";
    public string Detail { get; set; } = "";
    public string MatchId { get; set; } = "";
    public string MapId { get; set; } = "";
    public bool Found => string.Equals(Status, "found", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(Status, "matched", StringComparison.OrdinalIgnoreCase);
}

public sealed class SteamClaim {
    public bool Ok { get; set; }
    public string SteamId { get; set; } = "";
    public string Persona { get; set; } = "";
    public string DeviceId { get; set; } = "";
    public string Ticket { get; set; } = "";
}

public sealed class MenuMapRow {
    public string MapId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Faction { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class MenuLobbySlot {
    public int Slot { get; set; }
    public int? AccountId { get; set; }
    public string Nickname { get; set; } = "";
    public string Faction { get; set; } = "";
    public int Team { get; set; }
    public bool Ready { get; set; }
    public bool Empty { get; set; }
}

public sealed class MenuLobbyDetail {
    public string LobbyId { get; set; } = "";
    public string Name { get; set; } = "";
    public string MapId { get; set; } = "";
    public string Privacy { get; set; } = "";
    public string Status { get; set; } = "";
    public int HostUserId { get; set; }
    public string HostNickname { get; set; } = "";
    public int MaxPlayers { get; set; } = 8;
    public List<MenuLobbySlot> Slots { get; set; } = [];
}
