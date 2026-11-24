using System.Text.Json;
using T1InvRec.Backend;
using T1InvRec.Backend.Api;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Text;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.Client.Services;

/// <summary>
///     Menu-facing studio HTTP. Failures become connection state, never a crash.
/// </summary>
public sealed class StudioMenuClient : IStudioMenuClient {
    private readonly BackendApiClient _backend;
    private IOnlineSession? _steam;
    private string _actionError = "";

    public StudioMenuClient(BackendApiClient backend) {
        _backend = backend;
    }

    public string StatusLine => _backend.StatusLine;
    public string LastError => string.IsNullOrWhiteSpace(_actionError) ? (_backend.LastError ?? "") : _actionError;
    public bool IsConnected => _backend.Reachability == BackendReachability.Connected;
    public string Nickname { get; private set; } = "WorkStation";
    public int Mmr { get; private set; } = 1000;
    public string Season { get; private set; } = "dev-season-1";
    public int AccountId { get; private set; }
    public StudioProfile Profile { get; } = new();

    public async Task AuthenticateAsync(IOnlineSession steam) {
        _steam = steam;
        await _backend.ProbeHealthAsync().ConfigureAwait(false);
        if (!IsConnected) {
            return;
        }

        var json = await _backend.PostJsonAsync("v1/auth", new {
            deviceId = steam.DeviceId,
            steamTicket = steam.SessionTicket,
            steamId = steam.SteamId64,
            steamPersona = steam.PersonaName
        }).ConfigureAwait(false);
        if (json is { } root) {
            ApplyProfile(root);
        }

        await RefreshAsync().ConfigureAwait(false);
    }

    public async Task<SteamClaim?> ClaimSteamSessionAsync(string deviceId, string? steamId) {
        await _backend.ProbeHealthAsync().ConfigureAwait(false);
        if (!IsConnected) {
            return null;
        }

        var json = await _backend.PostJsonAsync("v1/steam/session", new { deviceId, steamId }).ConfigureAwait(false);
        if (json is not { } root) {
            return null;
        }

        return new SteamClaim {
            Ok = !root.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.False,
            SteamId = GetString(root, "steamId"),
            Persona = GetString(root, "persona"),
            DeviceId = GetString(root, "deviceId"),
            Ticket = GetString(root, "ticket")
        };
    }

    public async Task RefreshAsync() {
        await _backend.ProbeHealthAsync().ConfigureAwait(false);
        if (!IsConnected) {
            return;
        }

        if (_steam is not null && AccountId <= 0) {
            await AuthenticateAsync(_steam).ConfigureAwait(false);
        }

        if (AccountId > 0) {
            await _backend.PostJsonAsync("v1/presence", new { userId = AccountId, online = true }).ConfigureAwait(false);
        }

        var profile = await _backend.GetJsonAsync("v1/profile/" + AccountId).ConfigureAwait(false);
        if (profile is { } p) {
            ApplyProfile(p);
        }
    }

    public async Task<IReadOnlyList<MenuLobbyRow>> FetchLobbiesAsync() {
        var json = await _backend.GetJsonAsync("v1/lobbies").ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("lobbies", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuLobbyRow>();
        foreach (var item in list.EnumerateArray()) {
            var filled = 0;
            if (item.TryGetProperty("slots", out var slotList) && slotList.ValueKind == JsonValueKind.Array) {
                foreach (var slot in slotList.EnumerateArray()) {
                    if (slot.TryGetProperty("empty", out var empty) && empty.ValueKind == JsonValueKind.False) {
                        filled++;
                    }
                }
            }

            rows.Add(new MenuLobbyRow {
                Id = GetString(item, "lobbyId"),
                Name = GetString(item, "name"),
                MapId = GetString(item, "mapId"),
                Privacy = GetString(item, "privacy"),
                Players = filled,
                MaxPlayers = GetInt(item, "maxPlayers", 8),
                Host = GetString(item, "hostNickname")
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<MenuHistoryRow>> FetchHistoryAsync() {
        var json = await _backend.GetJsonAsync("v1/ranked/history").ConfigureAwait(false);
        if (json is not { } root || root.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuHistoryRow>();
        foreach (var item in root.EnumerateArray()) {
            rows.Add(new MenuHistoryRow {
                MatchId = GetString(item, "matchId"),
                MapId = GetString(item, "mapId"),
                Playlist = GetString(item, "playlist"),
                Result = GetString(item, "winnerNickname")
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<MenuReplayRow>> FetchReplayMetadataAsync() {
        var json = await _backend.GetJsonAsync("v1/replays/metadata").ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("replays", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuReplayRow>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuReplayRow {
                MatchId = GetString(item, "matchId"),
                MapId = GetString(item, "mapId"),
                Playlist = GetString(item, "playlist"),
                Source = "studio"
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<MenuCommanderRow>> FetchCommandersAsync(string filter) {
        var json = await _backend.GetJsonAsync("v1/commanders?accountId=" + AccountId + "&filter=" + Uri.EscapeDataString(filter))
            .ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("commanders", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuCommanderRow>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuCommanderRow {
                AccountId = GetInt(item, "userId", 0),
                Name = CallsignFormat.Shown(
                    First(GetString(item, "nickname"), GetString(item, "steamPersona")),
                    GetString(item, "systemRankTag"),
                    !item.TryGetProperty("hideSystemRank", out var hide) || hide.ValueKind != JsonValueKind.False),
                Clan = GetString(item, "clanTag"),
                SystemRankTag = GetString(item, "systemRankTag"),
                RankLevel = GetInt(item, "rankLevel", 0),
                Online = item.TryGetProperty("online", out var on) && on.ValueKind == JsonValueKind.True,
                Friend = item.TryGetProperty("friend", out var fr) && fr.ValueKind == JsonValueKind.True,
                Favorite = item.TryGetProperty("favorite", out var fav) && fav.ValueKind == JsonValueKind.True,
                Blocked = item.TryGetProperty("blocked", out var bl) && bl.ValueKind == JsonValueKind.True
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<MenuChatLine>> FetchChatAsync(int? peerId) {
        var url = "v1/chat?accountId=" + AccountId + (peerId is null ? "" : "&peerId=" + peerId);
        var json = await _backend.GetJsonAsync(url).ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("messages", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuChatLine>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuChatLine {
                FromId = GetInt(item, "fromId", 0),
                FromName = GetString(item, "fromName"),
                Text = GetString(item, "text")
            });
        }

        return rows;
    }

    public async Task SendChatAsync(int? peerId, string text) {
        await _backend.PostJsonAsync("v1/chat", new { fromId = AccountId, toId = peerId, text = Utf8Text.ClipChat(text) }).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<MenuChatLine>> FetchLobbyChatAsync(string lobbyId) {
        return FetchChatUrlAsync("v1/chat?accountId=" + AccountId + "&lobbyId=" + Uri.EscapeDataString(lobbyId));
    }

    public Task<IReadOnlyList<MenuChatLine>> FetchChannelChatAsync(string channel) {
        return FetchChatUrlAsync("v1/chat?accountId=" + AccountId + "&channel=" + Uri.EscapeDataString(channel));
    }

    public async Task SendLobbyChatAsync(string lobbyId, string text) {
        await _backend.PostJsonAsync("v1/chat", new { fromId = AccountId, lobbyId, text = Utf8Text.ClipChat(text) }).ConfigureAwait(false);
    }

    public async Task SendChannelChatAsync(string channel, string text) {
        await _backend.PostJsonAsync("v1/chat", new { fromId = AccountId, channel, text = Utf8Text.ClipChat(text) }).ConfigureAwait(false);
    }

    public async Task SetBlockAsync(int targetId, bool blocked) {
        await _backend.PostJsonAsync("v1/social/" + AccountId + (blocked ? "/block" : "/unblock"), new { targetId })
            .ConfigureAwait(false);
    }

    public async Task SetFriendAsync(int targetId, bool friend) {
        await _backend.PostJsonAsync("v1/social/" + AccountId + "/friend", new { targetId, present = friend })
            .ConfigureAwait(false);
    }

    public async Task SetFavoriteAsync(int targetId, bool favorite) {
        await _backend.PostJsonAsync("v1/social/" + AccountId + "/favorite", new { targetId, present = favorite })
            .ConfigureAwait(false);
    }

    public async Task SetNicknameAsync(string nickname) {
        await _backend.PutJsonAsync("v1/profile/" + AccountId, new { nickname }).ConfigureAwait(false);
        Nickname = nickname;
        Profile.Nickname = nickname;
    }

    public async Task SetRankAsync(int level, string variant) {
        await _backend.PutJsonAsync("v1/profile/" + AccountId, new { rankLevel = level, rankVariant = variant })
            .ConfigureAwait(false);
        Profile.RankLevel = level;
        Profile.RankVariant = variant;
    }

    public async Task SetHideSystemRankAsync(bool hide) {
        await _backend.PutJsonAsync("v1/profile/" + AccountId, new { hideSystemRank = hide }).ConfigureAwait(false);
        Profile.HideSystemRank = hide;
    }

    public async Task<SystemRankResult?> RankHardwareAsync(HardwareProfile profile) {
        var displays = profile.Displays.Select(d => new { width = d.Width, height = d.Height, primary = d.Primary }).ToList();
        var scores = await _backend.PostJsonAsync("v1/hardware/catalog-scores", new {
            cpu = profile.CpuName,
            gpu = profile.GpuName,
            ramMb = profile.RamMegabytes,
            displays
        }).ConfigureAwait(false);
        var cpuRank = OptionalScore(scores, "cpuRank");
        var gpuRank = OptionalScore(scores, "gpuRank");
        var ramRank = OptionalScore(scores, "ramRank");
        var displayRank = OptionalScore(scores, "displayRank");
        var json = await _backend.PostJsonAsync("v1/hardware/rank", new {
            accountId = AccountId,
            cpu = profile.CpuName,
            gpu = profile.GpuName,
            ramMb = profile.RamMegabytes,
            fingerprint = profile.Fingerprint,
            displays,
            cpuRank,
            gpuRank,
            ramRank,
            displayRank
        }).ConfigureAwait(false);
        if (json is not { } root) {
            return null;
        }

        var tag = First(GetString(root, "tag"), GetString(root, "systemRankTag"));
        var result = new SystemRankResult {
            Fingerprint = First(GetString(root, "fingerprint"), profile.Fingerprint),
            CpuName = profile.CpuName,
            GpuName = profile.GpuName,
            RamMegabytes = profile.RamMegabytes,
            Displays = profile.Displays,
            CpuRank = GetInt(root, "cpuRank", 5),
            GpuRank = GetInt(root, "gpuRank", 5),
            RamRank = GetInt(root, "ramRank", 5),
            DisplayRank = GetInt(root, "displayRank", 5),
            CatalogAverage = GetDouble(root, "catalogAverage", 5),
            PeerRank = GetInt(root, "peerRank", 5),
            Overall = GetDouble(root, "overall", 5),
            Tag = tag,
            Title = First(GetString(root, "title"), SystemRankCatalog.Title(tag))
        };
        Profile.SystemRankTag = result.Tag;
        Profile.CpuRank = result.CpuRank;
        Profile.GpuRank = result.GpuRank;
        Profile.RamRank = result.RamRank;
        Profile.DisplayRank = result.DisplayRank;
        return result;
    }

    public async Task SetMatchmakingAreaAsync(string area) {
        await _backend.PutJsonAsync("v1/profile/" + AccountId, new { matchmakingArea = area }).ConfigureAwait(false);
        Profile.MatchmakingArea = area;
    }

    public async Task MarkMpIntroSeenAsync() {
        await _backend.PutJsonAsync("v1/profile/" + AccountId, new { seenMpFirst = true }).ConfigureAwait(false);
        Profile.SeenMpFirst = true;
    }

    public async Task<IReadOnlyList<MenuClanRow>> FetchClansAsync() {
        var json = await _backend.GetJsonAsync("v1/clans?accountId=" + AccountId).ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("clans", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuClanRow>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuClanRow {
                Id = GetInt(item, "id", 0),
                Name = GetString(item, "name"),
                Tag = GetString(item, "tag"),
                OwnerId = GetInt(item, "ownerId", 0),
                IsMine = item.TryGetProperty("isMine", out var mine) && mine.ValueKind == JsonValueKind.True
                         || GetInt(item, "ownerId", 0) == AccountId,
                IsMember = item.TryGetProperty("isMember", out var member) && member.ValueKind == JsonValueKind.True
            });
        }

        return rows;
    }

    public async Task<bool> CreateClanAsync(string name, string tag = "") {
        var json = await _backend.PostJsonAsync("v1/clans", new { userId = AccountId, name, tag }).ConfigureAwait(false);
        return Ok(json);
    }

    public async Task DeleteOwnClanAsync() {
        await _backend.PostJsonAsync("v1/clans/delete", new { userId = AccountId }).ConfigureAwait(false);
    }

    public async Task<bool> RequestJoinClanAsync(int clanId) {
        var json = await _backend.PostJsonAsync("v1/clans/join", new { userId = AccountId, clanId }).ConfigureAwait(false);
        return Ok(json);
    }

    public async Task<bool> AcceptClanRequestAsync(int fromId) {
        var json = await _backend.PostJsonAsync("v1/clans/accept", new { userId = AccountId, targetId = fromId }).ConfigureAwait(false);
        return Ok(json);
    }

    public async Task<bool> KickClanMemberAsync(int accountId) {
        var json = await _backend.PostJsonAsync("v1/clans/kick", new { userId = AccountId, targetId = accountId }).ConfigureAwait(false);
        return Ok(json);
    }

    public async Task<IReadOnlyList<MenuClanRequest>> FetchClanRequestsAsync() {
        var json = await _backend.GetJsonAsync("v1/clans/requests?accountId=" + AccountId).ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("requests", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuClanRequest>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuClanRequest {
                FromId = GetInt(item, "fromId", 0),
                FromName = GetString(item, "fromName"),
                ClanId = GetInt(item, "clanId", 0),
                ClanName = GetString(item, "clanName")
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<MenuClanMember>> FetchClanMembersAsync(int clanId) {
        var json = await _backend.GetJsonAsync("v1/clans/members?clanId=" + clanId).ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("members", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuClanMember>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuClanMember {
                AccountId = GetInt(item, "accountId", 0),
                Name = GetString(item, "name"),
                IsOwner = item.TryGetProperty("isOwner", out var owner) && owner.ValueKind == JsonValueKind.True
            });
        }

        return rows;
    }

    public async Task<MenuQueueState> QueueQuickAsync(string dataHash, string playlist = "quick") {
        return await QueueAsync(dataHash, playlist).ConfigureAwait(false);
    }

    public async Task<MenuQueueState> QueueRankedAsync(string dataHash) {
        return await QueueAsync(dataHash, "ranked").ConfigureAwait(false);
    }

    public async Task<MenuQueueState> PollQueueAsync() {
        var json = await _backend.GetJsonAsync("v1/ranked/queue/" + AccountId).ConfigureAwait(false);
        return ToQueue(json);
    }

    public async Task CancelQueueAsync() {
        await _backend.PostJsonAsync("v1/ranked/queue/" + AccountId + "/cancel", new { }).ConfigureAwait(false);
    }

    public async Task<string?> CreateLobbyAsync(MatchSetup setup, string dataHash) {
        var json = await _backend.PostJsonAsync("v1/lobbies", new {
            userId = AccountId,
            name = "Custom match",
            mapId = setup.MapId,
            privacy = setup.Privacy,
            maxPlayers = SkirmishMapCatalog.PlayerSlotsFor(setup.MapId),
            unitCap = 1000,
            gameSpeed = setup.GameSpeed,
            dataHash,
            faction = setup.Slots.FirstOrDefault()?.Faction.ToString()
        }).ConfigureAwait(false);
        return json is { } root ? GetString(root, "lobbyId") : null;
    }

    public async Task<bool> JoinLobbyAsync(string lobbyId) {
        var json = await _backend.PostJsonAsync("v1/lobbies/" + lobbyId + "/join", new { userId = AccountId })
            .ConfigureAwait(false);
        return json is not null;
    }

    public async Task LeaveLobbyAsync(string lobbyId) {
        await _backend.PostJsonAsync("v1/lobbies/" + lobbyId + "/leave", new { userId = AccountId }).ConfigureAwait(false);
    }

    public async Task<MenuLobbyDetail?> SetLobbyReadyAsync(string lobbyId, bool ready, string? faction) {
        var json = await _backend.PostJsonAsync("v1/lobbies/" + lobbyId + "/ready", new { userId = AccountId, ready, faction })
            .ConfigureAwait(false);
        return json is { } root ? ParseLobby(root) : null;
    }

    public async Task<MenuLobbyDetail?> SetLobbyMapAsync(string lobbyId, string mapId) {
        var json = await _backend.PutJsonAsync("v1/lobbies/" + lobbyId + "/map", new { userId = AccountId, mapId })
            .ConfigureAwait(false);
        return json is { } root ? ParseLobby(root) : null;
    }

    public async Task<MenuLobbyDetail?> StartLobbyAsync(string lobbyId, string dataHash) {
        var json = await _backend.PostJsonAsync("v1/lobbies/" + lobbyId + "/start", new { userId = AccountId, dataHash })
            .ConfigureAwait(false);
        return json is { } root ? ParseLobby(root) : null;
    }

    public async Task<MenuLobbyDetail?> FetchLobbyAsync(string lobbyId) {
        var json = await _backend.GetJsonAsync("v1/lobbies/" + lobbyId).ConfigureAwait(false);
        return json is { } root ? ParseLobby(root) : null;
    }

    public async Task<IReadOnlyList<MenuMapRow>> FetchMapsAsync() {
        var json = await _backend.GetJsonAsync("v1/maps").ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("maps", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuMapRow>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuMapRow {
                MapId = GetString(item, "mapId"),
                DisplayName = GetString(item, "displayName"),
                Kind = GetString(item, "kind"),
                Faction = GetString(item, "faction"),
                Description = GetString(item, "description")
            });
        }

        return rows;
    }

    private async Task<IReadOnlyList<MenuChatLine>> FetchChatUrlAsync(string url) {
        var json = await _backend.GetJsonAsync(url).ConfigureAwait(false);
        if (json is not { } root || !root.TryGetProperty("messages", out var list) || list.ValueKind != JsonValueKind.Array) {
            return [];
        }

        var rows = new List<MenuChatLine>();
        foreach (var item in list.EnumerateArray()) {
            rows.Add(new MenuChatLine {
                FromId = GetInt(item, "fromId", 0),
                FromName = GetString(item, "fromName"),
                Text = GetString(item, "text")
            });
        }

        return rows;
    }

    private async Task<MenuQueueState> QueueAsync(string dataHash, string playlist) {
        var json = await _backend.PostJsonAsync("v1/ranked/queue", new {
            userId = AccountId,
            name = Nickname,
            endpoint = "127.0.0.1:0",
            dataHash,
            playlist
        }).ConfigureAwait(false);
        return ToQueue(json);
    }

    private void ApplyProfile(JsonElement p) {
        AccountId = GetInt(p, "accountId", GetInt(p, "userId", AccountId));
        Nickname = First(GetString(p, "nickname"), GetString(p, "steamPersona"), Nickname);
        Mmr = GetInt(p, "mmr", Mmr);
        Season = First(GetString(p, "season"), Season);
        Profile.AccountId = AccountId;
        Profile.Nickname = Nickname;
        Profile.SteamPersona = GetString(p, "steamPersona");
        Profile.SteamId = GetString(p, "steamId");
        Profile.Mmr = Mmr;
        Profile.Season = Season;
        Profile.RankLevel = GetInt(p, "rankLevel", Profile.RankLevel);
        Profile.RankVariant = First(GetString(p, "rankVariant"), Profile.RankVariant);
        Profile.HideSystemRank = !p.TryGetProperty("hideSystemRank", out var hide) || hide.ValueKind != JsonValueKind.False;
        Profile.SystemRankTag = GetString(p, "systemRankTag");
        Profile.CpuRank = GetInt(p, "cpuRank", Profile.CpuRank);
        Profile.GpuRank = GetInt(p, "gpuRank", Profile.GpuRank);
        Profile.RamRank = GetInt(p, "ramRank", Profile.RamRank);
        Profile.DisplayRank = GetInt(p, "displayRank", Profile.DisplayRank);
        Profile.MatchmakingArea = First(GetString(p, "matchmakingArea"), Profile.MatchmakingArea);
        Profile.ClanTag = GetString(p, "clanTag");
        Profile.OwnClanId = p.TryGetProperty("ownClanId", out var clan) && clan.ValueKind == JsonValueKind.Number
            ? clan.GetInt32()
            : Profile.OwnClanId;
        Profile.SeenMpFirst = p.TryGetProperty("seenMpFirst", out var seen) && seen.ValueKind == JsonValueKind.True;
    }

    private bool Ok(JsonElement? json) {
        _actionError = "";
        if (json is not { } root) {
            _actionError = _backend.LastError ?? "unreachable";
            return false;
        }

        if (root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.False) {
            _actionError = GetString(root, "error");
            if (string.IsNullOrWhiteSpace(_actionError)) {
                _actionError = "request_failed";
            }

            return false;
        }

        return true;
    }

    private static MenuQueueState ToQueue(JsonElement? json) {
        if (json is not { } root) {
            return new MenuQueueState { Status = "fail", Detail = "unreachable" };
        }

        var status = GetString(root, "status");
        if (string.IsNullOrEmpty(status)) {
            status = root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True ? "idle" : "fail";
        }

        if (string.Equals(status, "matched", StringComparison.OrdinalIgnoreCase)) {
            status = "found";
        }

        return new MenuQueueState {
            Status = status,
            Detail = GetString(root, "error"),
            MatchId = GetString(root, "matchId"),
            MapId = GetString(root, "mapId")
        };
    }

    private static MenuLobbyDetail ParseLobby(JsonElement root) {
        var detail = new MenuLobbyDetail {
            LobbyId = GetString(root, "lobbyId"),
            Name = GetString(root, "name"),
            MapId = GetString(root, "mapId"),
            Privacy = GetString(root, "privacy"),
            Status = GetString(root, "status"),
            HostUserId = GetInt(root, "hostUserId", 0),
            HostNickname = GetString(root, "hostNickname"),
            MaxPlayers = GetInt(root, "maxPlayers", 8)
        };
        if (root.TryGetProperty("slots", out var slots) && slots.ValueKind == JsonValueKind.Array) {
            foreach (var slot in slots.EnumerateArray()) {
                int? account = null;
                if (slot.TryGetProperty("accountId", out var id) && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var n)) {
                    account = n;
                }

                detail.Slots.Add(new MenuLobbySlot {
                    Slot = GetInt(slot, "slot", 0),
                    AccountId = account,
                    Nickname = GetString(slot, "nickname"),
                    Faction = GetString(slot, "faction"),
                    Team = GetInt(slot, "team", 0),
                    Ready = slot.TryGetProperty("ready", out var ready) && ready.ValueKind == JsonValueKind.True,
                    Empty = !slot.TryGetProperty("empty", out var empty) || empty.ValueKind != JsonValueKind.False
                });
            }
        }

        return detail;
    }

    private static int? OptionalScore(JsonElement? json, string name) {
        if (json is not { } root) {
            return null;
        }

        var n = GetInt(root, name, 0);
        return n >= SystemRankCatalog.MinScore ? n : null;
    }

    private static string First(params string[] values) {
        return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "";
    }

    private static string GetString(JsonElement el, string name) {
        return el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    }

    private static int GetInt(JsonElement el, string name, int fallback) {
        if (!el.TryGetProperty(name, out var v)) {
            return fallback;
        }

        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)) {
            return n;
        }

        return fallback;
    }

    private static double GetDouble(JsonElement el, string name, double fallback) {
        if (!el.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number) {
            return fallback;
        }

        return v.TryGetDouble(out var n) ? n : fallback;
    }
}
