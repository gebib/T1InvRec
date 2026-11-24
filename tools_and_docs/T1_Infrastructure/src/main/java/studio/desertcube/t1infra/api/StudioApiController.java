package studio.desertcube.t1infra.api;

import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.server.ResponseStatusException;
import studio.desertcube.t1infra.db.Store;
import studio.desertcube.t1infra.fault.FaultSettings;
import studio.desertcube.t1infra.hardware.HardwareRanker;

import java.util.LinkedHashMap;
import java.util.Map;

@RestController
@RequestMapping(path = "/v1", produces = "application/json;charset=UTF-8")
public class StudioApiController {
    public static final String VERSION = "0.3.0";

    private final Store store;
    private final FaultSettings faults;

    public StudioApiController(Store store, FaultSettings faults) {
        this.store = store;
        this.faults = faults;
    }

    @GetMapping("/health")
    public Map<String, Object> health() {
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("service", "T1_Infrastructure");
        out.put("mode", "studio-http");
        out.put("version", VERSION);
        out.put("accounts", store.accountCount());
        out.put("expectedDataHash", store.expectedDataHash());
        out.put("steam", faults.isSteamOutage() ? "outage" : "ticket-mock-only");
        return out;
    }

    @GetMapping("/version")
    public Map<String, Object> version() {
        return Map.of("ok", true, "version", VERSION, "api", "v1", "expectedDataHash", store.expectedDataHash());
    }

    @PostMapping("/auth")
    public Map<String, Object> auth(@RequestBody ApiDtos.AuthIn body) {
        if (body == null || body.deviceId() == null || body.deviceId().isBlank()) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "deviceId required");
        }
        String steamId = body.steamId();
        String persona = body.steamPersona();
        String ticket = body.steamTicket() == null ? "" : body.steamTicket().strip();
        if (ticket.startsWith("dev:")) {
            String[] parts = ticket.split(":");
            if (parts.length >= 2 && !parts[1].isBlank()) {
                steamId = steamId == null || steamId.isBlank() ? parts[1] : steamId;
            }
            if (parts.length >= 3 && !parts[2].isBlank()) {
                persona = persona == null || persona.isBlank() ? parts[2] : persona;
            }
        } else if (!ticket.isBlank() && (steamId == null || steamId.isBlank())) {
            steamId = "fake-" + ticket.substring(0, Math.min(12, ticket.length()));
        }
        var account = store.upsertAccount(body.deviceId(), body.nickname(), steamId, persona);
        store.setPresence(num(account.get("id")), true, "global");
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("token", "dev-" + account.get("id") + "-" + account.get("device_id"));
        out.put("accountId", account.get("id"));
        out.putAll(store.publicAccount(account));
        return out;
    }

    @GetMapping("/profile/{accountId}")
    public Map<String, Object> getProfile(@PathVariable int accountId) {
        return store.publicAccount(require(accountId));
    }

    @PutMapping("/profile/{accountId}")
    public Map<String, Object> putProfile(@PathVariable int accountId, @RequestBody ApiDtos.ProfileIn body) {
        require(accountId);
        if (body.emblemSlot() != null && !body.emblemSlot().equals("NAAF") && !body.emblemSlot().equals("ACF") && !body.emblemSlot().equals("UFO")) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "emblemSlot must be NAAF, ACF, or UFO");
        }
        var account = store.setProfile(
                accountId,
                body.nickname(),
                body.emblemSlot(),
                body.speedrunBadge(),
                body.rankLevel(),
                body.rankVariant(),
                body.hideSystemRank(),
                body.matchmakingArea(),
                body.seenMpFirst(),
                body.systemRankTag());
        return store.publicAccount(account);
    }

    @GetMapping("/ranking/{accountId}")
    public Map<String, Object> ranking(@PathVariable int accountId) {
        require(accountId);
        var mmr = store.getMmr(accountId);
        return Map.of("userId", accountId, "mmr" , mmr.get("rating"), "season", mmr.get("season"));
    }

    @PostMapping("/hardware/catalog-scores")
    public Map<String, Object> hardwareCatalog(@RequestBody(required = false) ApiDtos.HardwareCatalogIn body) {
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("source", "catalog-mock");
        out.put("cpu", body == null ? "" : body.cpu());
        out.put("gpu", body == null ? "" : body.gpu());
        out.put("ramMb", body == null || body.ramMb() == null ? 0 : body.ramMb());
        out.put("cpuRank", HardwareRanker.catalogRank());
        out.put("gpuRank", HardwareRanker.catalogRank());
        out.put("ramRank", HardwareRanker.catalogRank());
        out.put("displayRank", HardwareRanker.catalogRank());
        return out;
    }

    @PostMapping("/hardware/rank")
    public Map<String, Object> hardwareRank(@RequestBody ApiDtos.HardwareRankIn body) {
        require(body.accountId());
        var result = store.rankHardware(
                body.accountId(),
                body.cpu(),
                body.gpu(),
                body.ramMb() == null ? 0 : body.ramMb(),
                body.fingerprint(),
                joinDisplays(body.displays()),
                body.cpuRank(),
                body.gpuRank(),
                body.ramRank(),
                body.displayRank());
        if (result == null) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "unknown account");
        }
        return result;
    }

    @GetMapping("/hardware/{accountId}")
    public Map<String, Object> hardwareGet(@PathVariable int accountId) {
        require(accountId);
        var result = store.hardwarePayload(accountId);
        if (result == null) {
            return Map.of("ok", true, "accountId", accountId, "tag", "");
        }
        return result;
    }

    private static String joinDisplays(java.util.List<ApiDtos.HardwareDisplayIn> displays) {
        if (displays == null || displays.isEmpty()) {
            return "";
        }
        StringBuilder sb = new StringBuilder();
        for (var d : displays) {
            if (d == null || d.width() == null || d.height() == null) {
                continue;
            }
            if (sb.length() > 0) {
                sb.append(',');
            }
            sb.append(d.width()).append('x').append(d.height());
        }
        return sb.toString();
    }

    @GetMapping("/ranking")
    public Map<String, Object> leaderboard() {
        return Map.of("ok", true, "season", "dev-season-1", "entries", store.leaderboard());
    }

    @PostMapping("/ranked/queue")
    public ResponseEntity<?> queue(@RequestBody ApiDtos.QueueIn body) {
        require(body.userId());
        var result = store.enqueue(
                body.userId(),
                body.name() == null ? "" : body.name(),
                body.endpoint() == null ? "" : body.endpoint(),
                body.dataHash() == null ? "" : body.dataHash(),
                body.playlist() == null ? "quick" : body.playlist());
        if ("data_hash_mismatch".equals(result.get("error"))) {
            return ResponseEntity.status(HttpStatus.CONFLICT).body(result);
        }
        return ResponseEntity.ok(result);
    }

    @GetMapping("/ranked/queue/{accountId}")
    public Map<String, Object> queueStatus(@PathVariable int accountId) {
        var found = store.getMatchFor(accountId);
        return found != null ? found : Map.of("ok", true, "status", "idle");
    }

    @PostMapping("/ranked/queue/{accountId}/cancel")
    public Map<String, Object> cancelQueue(@PathVariable int accountId) {
        require(accountId);
        return store.cancelQueue(accountId);
    }

    @PostMapping("/ranked/result")
    public Map<String, Object> result(@RequestBody ApiDtos.ResultIn body) {
        store.applyResult(
                body.matchId(),
                body.winnerUserId(),
                body.loserUserId(),
                body.replayHash() == null ? "" : body.replayHash(),
                body.dataHash() == null ? "" : body.dataHash(),
                body.playlist() == null ? "ranked" : body.playlist(),
                body.mapId() == null ? "hilo_bay" : body.mapId());
        return Map.of("ok", true);
    }

    @GetMapping("/ranked/history")
    public Object history(@RequestParam(required = false) Integer accountId) {
        return store.history(accountId);
    }

    @PostMapping("/moderation/report")
    public Map<String, Object> report(@RequestBody ApiDtos.ReportIn body) {
        store.addReport(body.reporterId(), body.targetId(), body.reason() == null ? "" : body.reason());
        return Map.of("ok", true);
    }

    @PostMapping("/replays/metadata")
    public Map<String, Object> replayPut(@RequestBody ApiDtos.ReplayIn body) {
        store.putReplay(
                body.matchId(),
                body.dataHash() == null ? "" : body.dataHash(),
                body.replayHash() == null ? "" : body.replayHash(),
                body.mapId() == null ? "hilo_bay" : body.mapId(),
                body.playlist() == null ? "skirmish" : body.playlist());
        return Map.of("ok", true);
    }

    @GetMapping("/replays/metadata")
    public Map<String, Object> replayList() {
        return Map.of("ok", true, "replays", store.listReplays());
    }

    @GetMapping("/replays/metadata/{matchId}")
    public Map<String, Object> replayGet(@PathVariable String matchId) {
        var found = store.getReplay(matchId);
        if (found == null) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "no metadata");
        }
        return Map.of(
                "matchId", found.get("match_id"),
                "mapId", found.get("map_id"),
                "playlist", found.get("playlist"),
                "dataHash", found.get("data_hash"),
                "replayHash", found.get("replay_hash"));
    }

    @GetMapping("/lobbies")
    public Map<String, Object> lobbies(@RequestParam(required = false) String privacy) {
        return Map.of("ok", true, "lobbies", store.listLobbies(privacy));
    }

    @PostMapping("/lobbies")
    public ResponseEntity<?> lobbyCreate(@RequestBody ApiDtos.LobbyCreateIn body) {
        require(body.userId());
        var result = store.createLobby(
                body.userId(),
                body.name(),
                body.mapId(),
                body.privacy(),
                body.maxPlayers() == null ? 8 : body.maxPlayers(),
                body.unitCap() == null ? 1000 : body.unitCap(),
                body.gameSpeed() == null ? 1.0 : body.gameSpeed(),
                body.password(),
                body.dataHash() == null ? "" : body.dataHash(),
                body.faction());
        if ("data_hash_mismatch".equals(result.get("error"))) {
            return ResponseEntity.status(HttpStatus.CONFLICT).body(result);
        }
        return ResponseEntity.ok(result);
    }

    @GetMapping("/lobbies/{lobbyId}")
    public Map<String, Object> lobbyGet(@PathVariable String lobbyId) {
        var payload = store.lobbyPayload(lobbyId);
        if (payload == null) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "unknown lobby");
        }
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.putAll(payload);
        return out;
    }

    @PostMapping("/lobbies/{lobbyId}/join")
    public ResponseEntity<?> lobbyJoin(@PathVariable String lobbyId, @RequestBody ApiDtos.LobbyJoinIn body) {
        require(body.userId());
        var result = store.joinLobby(lobbyId, body.userId(), body.faction(), body.password());
        return okOrBad(result);
    }

    @PostMapping("/lobbies/{lobbyId}/leave")
    public ResponseEntity<?> lobbyLeave(@PathVariable String lobbyId, @RequestBody ApiDtos.LobbyJoinIn body) {
        return okOrBad(store.leaveLobby(lobbyId, body.userId()));
    }

    @PostMapping("/lobbies/{lobbyId}/ready")
    public ResponseEntity<?> lobbyReady(@PathVariable String lobbyId, @RequestBody ApiDtos.LobbyReadyIn body) {
        return okOrBad(store.setReady(lobbyId, body.userId(), body.ready() == null || body.ready(), body.faction()));
    }

    @PutMapping("/lobbies/{lobbyId}/map")
    public ResponseEntity<?> lobbyMap(@PathVariable String lobbyId, @RequestBody ApiDtos.LobbyMapIn body) {
        require(body.userId());
        return okOrBad(store.setLobbyMap(lobbyId, body.userId(), body.mapId()));
    }

    @PostMapping("/lobbies/{lobbyId}/start")
    public ResponseEntity<?> lobbyStart(@PathVariable String lobbyId, @RequestBody ApiDtos.LobbyStartIn body) {
        var result = store.startLobby(lobbyId, body.userId(), body.dataHash() == null ? "" : body.dataHash());
        if ("data_hash_mismatch".equals(result.get("error"))) {
            return ResponseEntity.status(HttpStatus.CONFLICT).body(result);
        }
        return okOrBad(result);
    }

    @GetMapping("/maps")
    public Map<String, Object> maps() {
        return Map.of("ok", true, "maps", store.listMaps());
    }

    @GetMapping("/commanders")
    public Map<String, Object> commanders(@RequestParam int accountId, @RequestParam(defaultValue = "all") String filter) {
        require(accountId);
        return Map.of("ok", true, "commanders", store.commanders(accountId, filter));
    }

    @GetMapping("/clans")
    public Map<String, Object> clans(@RequestParam(required = false) Integer accountId) {
        return Map.of("ok", true, "clans", store.listClans(accountId));
    }

    @PostMapping("/clans")
    public Map<String, Object> clanCreate(@RequestBody ApiDtos.ClanIn body) {
        require(body.userId());
        return store.createClan(body.userId(), body.name(), body.tag() == null ? "" : body.tag());
    }

    @PostMapping("/clans/delete")
    public Map<String, Object> clanDelete(@RequestBody ApiDtos.ClanIn body) {
        require(body.userId());
        return store.deleteOwnClan(body.userId());
    }

    @PostMapping("/clans/join")
    public Map<String, Object> clanJoin(@RequestBody ApiDtos.ClanTargetIn body) {
        require(body.userId());
        require(body.clanId());
        return store.requestJoinClan(body.userId(), body.clanId());
    }

    @PostMapping("/clans/accept")
    public Map<String, Object> clanAccept(@RequestBody ApiDtos.ClanTargetIn body) {
        require(body.userId());
        require(body.targetId());
        return store.acceptClanRequest(body.userId(), body.targetId());
    }

    @PostMapping("/clans/kick")
    public Map<String, Object> clanKick(@RequestBody ApiDtos.ClanTargetIn body) {
        require(body.userId());
        require(body.targetId());
        return store.kickClanMember(body.userId(), body.targetId());
    }

    @GetMapping("/clans/requests")
    public Map<String, Object> clanRequests(@RequestParam int accountId) {
        require(accountId);
        return Map.of("ok", true, "requests", store.incomingClanRequests(accountId));
    }

    @GetMapping("/clans/members")
    public Map<String, Object> clanMembers(@RequestParam int clanId) {
        return Map.of("ok", true, "members", store.clanMembers(clanId));
    }

    @PostMapping("/social/{accountId}/block")
    public Map<String, Object> socialBlock(@PathVariable int accountId, @RequestBody ApiDtos.SocialIn body) {
        require(accountId);
        store.setEdge(accountId, body.targetId(), "block", true);
        return Map.of("ok", true);
    }

    @PostMapping("/social/{accountId}/unblock")
    public Map<String, Object> socialUnblock(@PathVariable int accountId, @RequestBody ApiDtos.SocialIn body) {
        require(accountId);
        store.setEdge(accountId, body.targetId(), "block", false);
        return Map.of("ok", true);
    }

    @PostMapping("/social/{accountId}/friend")
    public Map<String, Object> socialFriend(@PathVariable int accountId, @RequestBody ApiDtos.SocialIn body) {
        require(accountId);
        store.setEdge(accountId, body.targetId(), "friend", body.present() == null || body.present());
        return Map.of("ok", true);
    }

    @PostMapping("/social/{accountId}/favorite")
    public Map<String, Object> socialFavorite(@PathVariable int accountId, @RequestBody ApiDtos.SocialIn body) {
        require(accountId);
        store.setEdge(accountId, body.targetId(), "favorite", body.present() == null || body.present());
        return Map.of("ok", true);
    }

    @GetMapping("/chat")
    public Map<String, Object> chatList(
            @RequestParam int accountId,
            @RequestParam(required = false) Integer peerId,
            @RequestParam(required = false) String lobbyId,
            @RequestParam(required = false) String matchId,
            @RequestParam(required = false) String channel) {
        require(accountId);
        return Map.of("ok", true, "messages", store.listChat(accountId, peerId, lobbyId, matchId, channel));
    }

    @PostMapping("/chat")
    public Map<String, Object> chatSend(@RequestBody ApiDtos.ChatIn body) {
        require(body.fromId());
        store.addChat(body.fromId(), body.toId(), body.lobbyId(), body.matchId(), body.channel(), body.text());
        return Map.of("ok", true, "messages", store.listChat(body.fromId(), body.toId(), body.lobbyId(), body.matchId(), body.channel()));
    }

    @PostMapping("/presence")
    public Map<String, Object> presence(@RequestBody ApiDtos.PresenceIn body) {
        require(body.userId());
        store.setPresence(body.userId(), body.online() == null || body.online(), body.area() == null ? "global" : body.area());
        return Map.of("ok", true);
    }

    @PostMapping("/steam/session")
    public ResponseEntity<?> steamSession(@RequestBody ApiDtos.SteamSessionIn body) {
        if (body == null || body.deviceId() == null || body.deviceId().isBlank()) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "deviceId required");
        }
        var result = store.claimSteam(body.deviceId(), body.steamId());
        if (Boolean.FALSE.equals(result.get("ok"))) {
            return ResponseEntity.status(HttpStatus.CONFLICT).body(result);
        }
        return ResponseEntity.ok(result);
    }

    @PostMapping("/steam/session/release")
    public Map<String, Object> steamRelease(@RequestBody ApiDtos.SteamSessionIn body) {
        return store.releaseSteam(body.deviceId());
    }

    @GetMapping("/steam/personas")
    public Map<String, Object> steamPersonas() {
        return Map.of("ok", true, "personas", store.listPersonas(), "sessions", store.listSessions());
    }

    private Map<String, Object> require(Integer accountId) {
        if (accountId == null) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "userId required");
        }
        var account = store.getAccount(accountId);
        if (account == null) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "unknown account");
        }
        return account;
    }

    private static ResponseEntity<?> okOrBad(Map<String, Object> result) {
        if (Boolean.FALSE.equals(result.get("ok"))) {
            return ResponseEntity.badRequest().body(result);
        }
        return ResponseEntity.ok(result);
    }

    private static int num(Object o) {
        return o instanceof Number n ? n.intValue() : 0;
    }
}
