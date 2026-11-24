package studio.desertcube.t1infra.api;

public final class ApiDtos {
    public record AuthIn(String deviceId, String nickname, String steamTicket, String steamId, String steamPersona) {
    }

    public record ProfileIn(
            String nickname,
            String emblemSlot,
            Boolean speedrunBadge,
            Integer rankLevel,
            String rankVariant,
            Boolean hideSystemRank,
            String matchmakingArea,
            Boolean seenMpFirst,
            String systemRankTag
    ) {
    }

    public record QueueIn(Integer userId, String name, String endpoint, String dataHash, String playlist) {
    }

    public record ResultIn(
            String matchId,
            Integer winnerUserId,
            Integer loserUserId,
            String replayHash,
            String dataHash,
            String playlist,
            String mapId
    ) {
    }

    public record ReportIn(Integer reporterId, Integer targetId, String reason) {
    }

    public record ReplayIn(String matchId, String dataHash, String replayHash, String mapId, String playlist) {
    }

    public record LobbyCreateIn(
            Integer userId,
            String name,
            String mapId,
            String privacy,
            Integer maxPlayers,
            Integer unitCap,
            Double gameSpeed,
            String password,
            String dataHash,
            String faction
    ) {
    }

    public record LobbyJoinIn(Integer userId, String faction, String password) {
    }

    public record LobbyReadyIn(Integer userId, Boolean ready, String faction) {
    }

    public record LobbyStartIn(Integer userId, String dataHash) {
    }

    public record LobbyMapIn(Integer userId, String mapId) {
    }

    public record ClanIn(Integer userId, String name, String tag) {
    }

    public record ClanTargetIn(Integer userId, Integer targetId, Integer clanId) {
    }

    public record SocialIn(Integer targetId, Boolean present) {
    }

    public record ChatIn(Integer fromId, Integer toId, String lobbyId, String matchId, String channel, String text) {
    }

    public record SteamSessionIn(String deviceId, String steamId) {
    }

    public record PresenceIn(Integer userId, Boolean online, String area) {
    }

    public record HardwareDisplayIn(Integer width, Integer height, Boolean primary) {
    }

    public record HardwareCatalogIn(
            String cpu,
            String gpu,
            Integer ramMb,
            java.util.List<HardwareDisplayIn> displays
    ) {
    }

    public record HardwareRankIn(
            Integer accountId,
            String cpu,
            String gpu,
            Integer ramMb,
            String fingerprint,
            java.util.List<HardwareDisplayIn> displays,
            Integer cpuRank,
            Integer gpuRank,
            Integer ramRank,
            Integer displayRank
    ) {
    }

    private ApiDtos() {
    }
}
