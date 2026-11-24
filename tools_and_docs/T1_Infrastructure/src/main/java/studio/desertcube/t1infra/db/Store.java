package studio.desertcube.t1infra.db;

import org.springframework.stereotype.Component;
import studio.desertcube.t1infra.config.InfraProperties;
import studio.desertcube.t1infra.log.RequestLog;
import studio.desertcube.t1infra.hardware.HardwareRanker;
import studio.desertcube.t1infra.seed.SeedCatalog;
import studio.desertcube.t1infra.text.UnicodeText;

import java.nio.file.Files;
import java.nio.file.Path;
import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.ResultSetMetaData;
import java.sql.SQLException;
import java.sql.Statement;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

@Component
public class Store {
    /** SQLite TEXT is UTF-8, including 4-byte emoji (utf8mb4 equivalent). */
    private static final String SCHEMA = """
            CREATE TABLE IF NOT EXISTS meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS accounts (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                device_id TEXT NOT NULL UNIQUE,
                steam_id TEXT UNIQUE,
                steam_persona TEXT NOT NULL DEFAULT '',
                nickname TEXT NOT NULL DEFAULT '',
                emblem TEXT,
                speedrun_badge INTEGER NOT NULL DEFAULT 0,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS mmr (
                account_id INTEGER PRIMARY KEY,
                rating INTEGER NOT NULL DEFAULT 1000,
                season TEXT NOT NULL DEFAULT 'dev-season-1',
                FOREIGN KEY(account_id) REFERENCES accounts(id)
            );
            CREATE TABLE IF NOT EXISTS match_history (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                match_id TEXT NOT NULL,
                playlist TEXT NOT NULL DEFAULT 'skirmish',
                map_id TEXT NOT NULL DEFAULT 'hilo_bay',
                winner_id INTEGER NOT NULL,
                loser_id INTEGER NOT NULL,
                replay_hash TEXT,
                data_hash TEXT,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS queue (
                account_id INTEGER PRIMARY KEY,
                name TEXT NOT NULL,
                endpoint TEXT,
                data_hash TEXT,
                playlist TEXT NOT NULL DEFAULT 'quick',
                queued_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS matches (
                match_id TEXT PRIMARY KEY,
                playlist TEXT NOT NULL,
                map_id TEXT NOT NULL,
                seed INTEGER NOT NULL,
                host_id INTEGER NOT NULL,
                guest_id INTEGER NOT NULL,
                host_endpoint TEXT,
                guest_endpoint TEXT,
                status TEXT NOT NULL,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS reports (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                reporter_id INTEGER,
                target_id INTEGER,
                reason TEXT,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS replay_meta (
                match_id TEXT PRIMARY KEY,
                map_id TEXT NOT NULL DEFAULT 'hilo_bay',
                playlist TEXT NOT NULL DEFAULT 'skirmish',
                data_hash TEXT,
                replay_hash TEXT,
                uploaded_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS lobbies (
                lobby_id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                host_id INTEGER NOT NULL,
                map_id TEXT NOT NULL,
                privacy TEXT NOT NULL DEFAULT 'public',
                max_players INTEGER NOT NULL DEFAULT 8,
                unit_cap INTEGER NOT NULL DEFAULT 1000,
                game_speed REAL NOT NULL DEFAULT 1.0,
                password TEXT,
                data_hash TEXT NOT NULL,
                status TEXT NOT NULL DEFAULT 'open',
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS lobby_slots (
                lobby_id TEXT NOT NULL,
                slot INTEGER NOT NULL,
                account_id INTEGER,
                faction TEXT,
                team INTEGER NOT NULL DEFAULT 0,
                ready INTEGER NOT NULL DEFAULT 0,
                PRIMARY KEY (lobby_id, slot),
                FOREIGN KEY(lobby_id) REFERENCES lobbies(lobby_id)
            );
            CREATE TABLE IF NOT EXISTS clans (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE,
                tag TEXT NOT NULL DEFAULT '',
                owner_id INTEGER NOT NULL,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS clan_members (
                clan_id INTEGER NOT NULL,
                account_id INTEGER NOT NULL,
                PRIMARY KEY (clan_id, account_id)
            );
            CREATE TABLE IF NOT EXISTS clan_requests (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                clan_id INTEGER NOT NULL,
                from_id INTEGER NOT NULL,
                created_at REAL NOT NULL,
                UNIQUE(clan_id, from_id)
            );
            CREATE TABLE IF NOT EXISTS social_edges (
                owner_id INTEGER NOT NULL,
                target_id INTEGER NOT NULL,
                kind TEXT NOT NULL,
                PRIMARY KEY (owner_id, target_id, kind)
            );
            CREATE TABLE IF NOT EXISTS chat_messages (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                from_id INTEGER NOT NULL,
                to_id INTEGER,
                text TEXT NOT NULL,
                created_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS presence (
                account_id INTEGER PRIMARY KEY,
                online INTEGER NOT NULL DEFAULT 1,
                area TEXT NOT NULL DEFAULT 'global',
                updated_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS maps (
                map_id TEXT PRIMARY KEY,
                display_name TEXT NOT NULL,
                kind TEXT NOT NULL,
                faction TEXT NOT NULL DEFAULT '',
                description TEXT NOT NULL DEFAULT ''
            );
            CREATE TABLE IF NOT EXISTS steam_personas (
                steam_id TEXT PRIMARY KEY,
                persona TEXT NOT NULL,
                default_device_id TEXT NOT NULL,
                rank_level INTEGER NOT NULL DEFAULT 0,
                system_rank_tag TEXT NOT NULL DEFAULT ''
            );
            CREATE TABLE IF NOT EXISTS steam_sessions (
                device_id TEXT PRIMARY KEY,
                steam_id TEXT NOT NULL,
                persona TEXT NOT NULL,
                claimed_at REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS hardware_profiles (
                account_id INTEGER PRIMARY KEY,
                fingerprint TEXT NOT NULL DEFAULT '',
                cpu_name TEXT NOT NULL DEFAULT '',
                gpu_name TEXT NOT NULL DEFAULT '',
                ram_mb INTEGER NOT NULL DEFAULT 0,
                displays_json TEXT NOT NULL DEFAULT '[]',
                cpu_rank INTEGER NOT NULL DEFAULT 5,
                gpu_rank INTEGER NOT NULL DEFAULT 5,
                ram_rank INTEGER NOT NULL DEFAULT 5,
                display_rank INTEGER NOT NULL DEFAULT 5,
                catalog_average REAL NOT NULL DEFAULT 5,
                peer_rank INTEGER NOT NULL DEFAULT 5,
                overall REAL NOT NULL DEFAULT 5,
                tag TEXT NOT NULL DEFAULT '',
                updated_at REAL NOT NULL,
                FOREIGN KEY(account_id) REFERENCES accounts(id)
            );
            """;

    private final InfraProperties props;
    private final RequestLog log;
    private final Path dbPath;
    private Connection conn;

    public Store(InfraProperties props, RequestLog log) {
        this.props = props;
        this.log = log;
        this.dbPath = Path.of(props.getDbPath()).toAbsolutePath();
        open();
        seedIfNeeded(false);
    }

    @jakarta.annotation.PreDestroy
    public synchronized void close() {
        closeQuietly();
    }

    public synchronized void resetAndReseed() {
        closeQuietly();
        try {
            Files.deleteIfExists(dbPath);
            Files.deleteIfExists(Path.of(dbPath + "-wal"));
            Files.deleteIfExists(Path.of(dbPath + "-shm"));
        } catch (Exception e) {
            throw new IllegalStateException("reset failed", e);
        }
        open();
        seedIfNeeded(true);
        log.console("Database reset and reseeded (Steam personas, maps, dummy history). Lobbies/clans/chat are empty.");
    }

    private void open() {
        try {
            Files.createDirectories(dbPath.getParent());
            conn = DriverManager.getConnection("jdbc:sqlite:" + dbPath);
            try (Statement st = conn.createStatement()) {
                st.execute("PRAGMA foreign_keys = ON");
                st.execute("PRAGMA journal_mode=WAL");
                st.execute("PRAGMA synchronous=NORMAL");
                st.execute("PRAGMA encoding = 'UTF-8'");
            }
            conn.setAutoCommit(false);
            try (Statement st = conn.createStatement()) {
                for (String statement : SCHEMA.split(";")) {
                    String sql = statement.trim();
                    if (!sql.isEmpty()) {
                        st.executeUpdate(sql);
                    }
                }
            }
            migrate();
            conn.commit();
        } catch (Exception e) {
            throw new IllegalStateException("sqlite open failed: " + dbPath, e);
        }
    }

    private void closeQuietly() {
        try {
            if (conn != null) {
                conn.close();
            }
        } catch (SQLException ignored) {
        }
        conn = null;
    }

    private void migrate() {
        ensureColumn("accounts", "steam_persona", "TEXT NOT NULL DEFAULT ''");
        ensureColumn("accounts", "emblem", "TEXT");
        ensureColumn("accounts", "speedrun_badge", "INTEGER NOT NULL DEFAULT 0");
        ensureColumn("accounts", "rank_level", "INTEGER NOT NULL DEFAULT 0");
        ensureColumn("accounts", "rank_variant", "TEXT NOT NULL DEFAULT 'a'");
        ensureColumn("accounts", "hide_system_rank", "INTEGER NOT NULL DEFAULT 1");
        ensureColumn("accounts", "matchmaking_area", "TEXT NOT NULL DEFAULT 'global'");
        ensureColumn("accounts", "seen_mp_first", "INTEGER NOT NULL DEFAULT 0");
        ensureColumn("accounts", "system_rank_tag", "TEXT NOT NULL DEFAULT ''");
        ensureColumn("match_history", "playlist", "TEXT NOT NULL DEFAULT 'skirmish'");
        ensureColumn("match_history", "map_id", "TEXT NOT NULL DEFAULT 'hilo_bay'");
        ensureColumn("replay_meta", "map_id", "TEXT NOT NULL DEFAULT 'hilo_bay'");
        ensureColumn("replay_meta", "playlist", "TEXT NOT NULL DEFAULT 'skirmish'");
        ensureColumn("chat_messages", "lobby_id", "TEXT");
        ensureColumn("chat_messages", "match_id", "TEXT");
        ensureColumn("chat_messages", "channel", "TEXT");
        exec("INSERT OR IGNORE INTO meta(key, value) VALUES ('expected_data_hash', ?)", props.getExpectedDataHash());
        exec("UPDATE meta SET value = ? WHERE key = 'expected_data_hash'", props.getExpectedDataHash());
        exec("INSERT OR IGNORE INTO meta(key, value) VALUES ('season', 'dev-season-1')");
        exec("INSERT OR IGNORE INTO meta(key, value) VALUES ('text_encoding', ?)", UnicodeText.ENCODING_NAME);
        exec("""
                CREATE TABLE IF NOT EXISTS hardware_profiles (
                    account_id INTEGER PRIMARY KEY,
                    fingerprint TEXT NOT NULL DEFAULT '',
                    cpu_name TEXT NOT NULL DEFAULT '',
                    gpu_name TEXT NOT NULL DEFAULT '',
                    ram_mb INTEGER NOT NULL DEFAULT 0,
                    displays_json TEXT NOT NULL DEFAULT '[]',
                    cpu_rank INTEGER NOT NULL DEFAULT 5,
                    gpu_rank INTEGER NOT NULL DEFAULT 5,
                    ram_rank INTEGER NOT NULL DEFAULT 5,
                    display_rank INTEGER NOT NULL DEFAULT 5,
                    catalog_average REAL NOT NULL DEFAULT 5,
                    peer_rank INTEGER NOT NULL DEFAULT 5,
                    overall REAL NOT NULL DEFAULT 5,
                    tag TEXT NOT NULL DEFAULT '',
                    updated_at REAL NOT NULL,
                    FOREIGN KEY(account_id) REFERENCES accounts(id)
                )""");
    }

    private void ensureColumn(String table, String name, String decl) {
        try (Statement st = conn.createStatement(); ResultSet rs = st.executeQuery("PRAGMA table_info(" + table + ")")) {
            while (rs.next()) {
                if (name.equals(rs.getString("name"))) {
                    return;
                }
            }
        } catch (SQLException e) {
            throw new IllegalStateException(e);
        }
        exec("ALTER TABLE " + table + " ADD COLUMN " + name + " " + decl);
    }

    public synchronized void seedIfNeeded(boolean force) {
        boolean initialized = !query("SELECT value FROM meta WHERE key = 'initialized'").isEmpty();
        if (!force && initialized) {
            ensureCatalogRows();
            return;
        }
        if (!force && accountCount() > 0) {
            exec("INSERT OR REPLACE INTO meta(key, value) VALUES ('initialized', ?)", String.valueOf(now()));
            ensureCatalogRows();
            return;
        }

        Map<String, Integer> ids = new LinkedHashMap<>();
        for (var p : SeedCatalog.PERSONAS) {
            int id = insertSeedAccount(p);
            ids.put(p.nickname().isBlank() ? p.persona() : p.nickname(), id);
        }
        String h = props.getExpectedDataHash();
        applyResult("m0001001", ids.get("EagleOne"), ids.get("DragonFire"), "rp-hilo-001", h, "ranked", "hilo_bay");
        applyResult("m0001002", ids.get("SilentOrbit"), ids.get("BayRunner"), "rp-hilo-002", h, "quick", "hilo_bay");
        applyResult("m0001003", ids.get("EventHorizon"), ids.get("AshLine"), "rp-hilo-003", h, "ranked", "hilo_bay");
        applyResult("m0001004", ids.get("EagleOne"), ids.get("SilentOrbit"), "rp-hilo-004", h, "skirmish", "hilo_bay");
        putReplay("m0001001", h, "rp-hilo-001", "hilo_bay", "ranked");
        putReplay("m0001002", h, "rp-hilo-002", "hilo_bay", "quick");
        putReplay("m0001003", h, "rp-hilo-003", "hilo_bay", "ranked");
        putReplay("m0001004", h, "rp-hilo-004", "hilo_bay", "skirmish");
        for (var p : SeedCatalog.PERSONAS) {
            String key = p.nickname().isBlank() ? p.persona() : p.nickname();
            setMmr(ids.get(key), p.mmr());
            setProfile(ids.get(key), null, p.emblem(), p.speedrunBadge(), p.rankLevel(), "a", null, null, null, p.systemRankTag());
            setPresence(ids.get(key), false, "global");
        }
        seedHardware(ids);
        ensureCatalogRows();
        exec("INSERT OR REPLACE INTO meta(key, value) VALUES ('initialized', ?)", String.valueOf(now()));
        log.console("Seeded " + ids.size() + " DevAccount personas, maps, and dummy history. No lobbies/clans/chat.");
    }

    private void ensureCatalogRows() {
        for (var m : SeedCatalog.MAPS) {
            exec("""
                    INSERT OR IGNORE INTO maps(map_id, display_name, kind, faction, description)
                    VALUES (?, ?, ?, ?, ?)""", m.mapId(), m.displayName(), m.kind(), m.faction(), m.description());
        }
        for (var p : SeedCatalog.PERSONAS) {
            exec("""
                    INSERT OR IGNORE INTO steam_personas(steam_id, persona, default_device_id, rank_level, system_rank_tag)
                    VALUES (?, ?, ?, ?, ?)""", p.steamId(), p.persona(), p.deviceId(), p.rankLevel(), p.systemRankTag());
        }
    }

    public synchronized String expectedDataHash() {
        var rows = query("SELECT value FROM meta WHERE key = 'expected_data_hash'");
        return rows.isEmpty() ? props.getExpectedDataHash() : str(rows.get(0).get("value"));
    }

    public synchronized String textEncoding() {
        var rows = query("SELECT value FROM meta WHERE key = 'text_encoding'");
        return rows.isEmpty() ? UnicodeText.ENCODING_NAME : str(rows.get(0).get("value"));
    }

    public synchronized int accountCount() {
        return num(query("SELECT COUNT(*) AS n FROM accounts").get(0).get("n"));
    }

    public synchronized Map<String, Object> publicAccount(Map<String, Object> account) {
        String nick = str(account.get("nickname")).strip();
        var mmr = getMmr(num(account.get("id")));
        var clan = clanFor(num(account.get("id")));
        Map<String, Object> out = new LinkedHashMap<>();
        int id = num(account.get("id"));
        out.put("userId", id);
        out.put("accountId", id);
        out.put("gameAccountId", "ga-%04d".formatted(id));
        out.put("deviceId", account.get("device_id"));
        out.put("steamId", account.get("steam_id"));
        out.put("steamPersona", str(account.get("steam_persona")));
        out.put("nickname", nick);
        out.put("needsGameNickname", nick.isEmpty());
        out.put("emblemSlot", account.get("emblem"));
        out.put("speedrunBadge", flag(account.get("speedrun_badge")));
        out.put("mmr", mmr.get("rating"));
        out.put("season", mmr.get("season"));
        out.put("rankLevel", num(account.get("rank_level")));
        out.put("rankVariant", str(account.get("rank_variant"), "a"));
        out.put("hideSystemRank", account.get("hide_system_rank") == null || flag(account.get("hide_system_rank")));
        out.put("matchmakingArea", str(account.get("matchmaking_area"), "global"));
        out.put("seenMpFirst", flag(account.get("seen_mp_first")));
        out.put("systemRankTag", str(account.get("system_rank_tag")));
        out.put("clanTag", clan == null ? "" : str(clan.get("tag")));
        Integer own = null;
        if (clan != null && num(clan.get("owner_id")) == id) {
            own = num(clan.get("id"));
        }
        out.put("ownClanId", own);
        return out;
    }

    public synchronized Map<String, Object> upsertAccount(String deviceId, String nickname, String steamId, String steamPersona) {
        List<Map<String, Object>> rows = List.of();
        if (steamId != null && !steamId.isBlank()) {
            rows = query("SELECT * FROM accounts WHERE steam_id = ?", steamId);
        }
        if (rows.isEmpty()) {
            rows = query("SELECT * FROM accounts WHERE device_id = ?", deviceId);
        }
        if (!rows.isEmpty()) {
            var account = rows.get(0);
            int id = num(account.get("id"));
            if (nickname != null && !nickname.isBlank()) {
                exec("UPDATE accounts SET nickname = ? WHERE id = ?", nickname, id);
                account.put("nickname", nickname);
            }
            if (steamPersona != null && !steamPersona.isBlank()) {
                exec("UPDATE accounts SET steam_persona = ? WHERE id = ?", steamPersona, id);
                account.put("steam_persona", steamPersona);
            }
            if (steamId != null && !steamId.isBlank() && (account.get("steam_id") == null || str(account.get("steam_id")).isBlank())) {
                exec("UPDATE accounts SET steam_id = ? WHERE id = ?", steamId, id);
                account.put("steam_id", steamId);
            }
            return account;
        }
        exec("""
                INSERT INTO accounts(device_id, steam_id, steam_persona, nickname, hide_system_rank, created_at)
                VALUES (?, ?, ?, ?, 0, ?)""", deviceId, steamId, steamPersona == null ? "" : steamPersona, nickname == null ? "" : nickname, now());
        var account = query("SELECT * FROM accounts WHERE device_id = ?", deviceId).get(0);
        exec("INSERT OR IGNORE INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')", num(account.get("id")));
        return account;
    }

    private int insertSeedAccount(SeedCatalog.Persona p) {
        exec("""
                INSERT INTO accounts(device_id, steam_id, steam_persona, nickname, emblem, speedrun_badge, hide_system_rank, created_at)
                VALUES (?, ?, ?, ?, ?, ?, 0, ?)""",
                p.deviceId(), p.steamId(), p.persona(), p.nickname(), p.emblem(), p.speedrunBadge() ? 1 : 0, now());
        var account = query("SELECT * FROM accounts WHERE device_id = ?", p.deviceId()).get(0);
        int id = num(account.get("id"));
        exec("INSERT INTO mmr(account_id, rating, season) VALUES (?, ?, 'dev-season-1')", id, p.mmr());
        return id;
    }

    public synchronized Map<String, Object> getAccount(int accountId) {
        var rows = query("SELECT * FROM accounts WHERE id = ?", accountId);
        return rows.isEmpty() ? null : rows.get(0);
    }

    public synchronized List<Map<String, Object>> listAccounts() {
        return query("SELECT * FROM accounts ORDER BY id");
    }

    public synchronized Map<String, Object> setProfile(
            int accountId, String nickname, String emblem, Boolean speedrunBadge, Integer rankLevel,
            String rankVariant, Boolean hideSystemRank, String matchmakingArea, Boolean seenMpFirst, String systemRankTag) {
        if (getAccount(accountId) == null) {
            return null;
        }
        if (nickname != null) {
            exec("UPDATE accounts SET nickname = ? WHERE id = ?", nickname.strip(), accountId);
        }
        if (emblem != null) {
            exec("UPDATE accounts SET emblem = ? WHERE id = ?", emblem, accountId);
        }
        if (speedrunBadge != null) {
            exec("UPDATE accounts SET speedrun_badge = ? WHERE id = ?", speedrunBadge ? 1 : 0, accountId);
        }
        if (rankLevel != null) {
            exec("UPDATE accounts SET rank_level = ? WHERE id = ?", Math.max(0, Math.min(11, rankLevel)), accountId);
        }
        if (rankVariant != null) {
            exec("UPDATE accounts SET rank_variant = ? WHERE id = ?", rankVariant, accountId);
        }
        if (hideSystemRank != null) {
            exec("UPDATE accounts SET hide_system_rank = ? WHERE id = ?", hideSystemRank ? 1 : 0, accountId);
        }
        if (matchmakingArea != null) {
            exec("UPDATE accounts SET matchmaking_area = ? WHERE id = ?", matchmakingArea, accountId);
        }
        if (seenMpFirst != null) {
            exec("UPDATE accounts SET seen_mp_first = ? WHERE id = ?", seenMpFirst ? 1 : 0, accountId);
        }
        if (systemRankTag != null) {
            exec("UPDATE accounts SET system_rank_tag = ? WHERE id = ?", systemRankTag, accountId);
        }
        return getAccount(accountId);
    }

    public synchronized Map<String, Object> rankHardware(
            int accountId,
            String cpu,
            String gpu,
            int ramMb,
            String fingerprint,
            String displays,
            Integer cpuRank,
            Integer gpuRank,
            Integer ramRank,
            Integer displayRank) {
        if (getAccount(accountId) == null) {
            return null;
        }
        int cpuScore = cpuRank == null ? HardwareRanker.catalogRank() : HardwareRanker.clampScore(cpuRank);
        int gpuScore = gpuRank == null ? HardwareRanker.catalogRank() : HardwareRanker.clampScore(gpuRank);
        int ramScore = ramRank == null ? HardwareRanker.catalogRank() : HardwareRanker.clampScore(ramRank);
        int displayScore = displayRank == null ? HardwareRanker.catalogRank() : HardwareRanker.clampScore(displayRank);
        double catalog = HardwareRanker.catalogAverage(cpuScore, gpuScore, ramScore, displayScore);
        String cpuName = cpu == null ? "" : cpu.trim();
        String gpuName = gpu == null ? "" : gpu.trim();
        String sizes = displays == null ? "" : displays.trim();
        String fp = fingerprint == null || fingerprint.isBlank()
                ? HardwareRanker.fingerprint(cpuName, gpuName, ramMb, parseDisplays(sizes))
                : fingerprint.trim();
        exec("""
                INSERT INTO hardware_profiles(
                    account_id, fingerprint, cpu_name, gpu_name, ram_mb, displays_json,
                    cpu_rank, gpu_rank, ram_rank, display_rank, catalog_average, peer_rank, overall, tag, updated_at)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 5, 5, '', ?)
                ON CONFLICT(account_id) DO UPDATE SET
                    fingerprint = excluded.fingerprint,
                    cpu_name = excluded.cpu_name,
                    gpu_name = excluded.gpu_name,
                    ram_mb = excluded.ram_mb,
                    displays_json = excluded.displays_json,
                    cpu_rank = excluded.cpu_rank,
                    gpu_rank = excluded.gpu_rank,
                    ram_rank = excluded.ram_rank,
                    display_rank = excluded.display_rank,
                    catalog_average = excluded.catalog_average,
                    updated_at = excluded.updated_at
                """, accountId, fp, cpuName, gpuName, ramMb, sizes, cpuScore, gpuScore, ramScore, displayScore, catalog, now());
        return applyPeerRank(accountId);
    }

    public synchronized Map<String, Object> applyPeerRank(int accountId) {
        var rows = query("SELECT account_id, catalog_average FROM hardware_profiles ORDER BY catalog_average ASC, account_id ASC");
        int index = 0;
        double catalog = 5;
        boolean found = false;
        for (int i = 0; i < rows.size(); i++) {
            if (num(rows.get(i).get("account_id")) == accountId) {
                index = i;
                catalog = numDouble(rows.get(i).get("catalog_average"));
                found = true;
                break;
            }
        }
        if (!found) {
            return null;
        }
        int peer = HardwareRanker.peerBand(index, rows.size(), catalog);
        double overall = HardwareRanker.blend(catalog, peer);
        String tag = HardwareRanker.tagFromOverall(overall);
        exec("UPDATE hardware_profiles SET peer_rank = ?, overall = ?, tag = ? WHERE account_id = ?",
                peer, overall, tag, accountId);
        exec("UPDATE accounts SET system_rank_tag = ? WHERE id = ?", tag, accountId);
        return hardwarePayload(accountId);
    }

    public synchronized Map<String, Object> hardwarePayload(int accountId) {
        var rows = query("SELECT * FROM hardware_profiles WHERE account_id = ?", accountId);
        if (rows.isEmpty()) {
            return null;
        }
        var row = rows.get(0);
        String tag = str(row.get("tag"));
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("accountId", accountId);
        out.put("fingerprint", str(row.get("fingerprint")));
        out.put("cpuName", str(row.get("cpu_name")));
        out.put("gpuName", str(row.get("gpu_name")));
        out.put("ramMegabytes", num(row.get("ram_mb")));
        out.put("displays", str(row.get("displays_json")));
        out.put("cpuRank", num(row.get("cpu_rank")));
        out.put("gpuRank", num(row.get("gpu_rank")));
        out.put("ramRank", num(row.get("ram_rank")));
        out.put("displayRank", num(row.get("display_rank")));
        out.put("catalogAverage", numDouble(row.get("catalog_average")));
        out.put("peerRank", num(row.get("peer_rank")));
        out.put("overall", numDouble(row.get("overall")));
        out.put("tag", tag);
        out.put("title", HardwareRanker.title(tag));
        out.put("systemRankTag", tag);
        return out;
    }

    private static List<int[]> parseDisplays(String text) {
        List<int[]> out = new ArrayList<>();
        if (text == null || text.isBlank()) {
            return out;
        }
        for (String part : text.split(",")) {
            String[] wh = part.trim().toLowerCase().split("x");
            if (wh.length != 2) {
                continue;
            }
            try {
                out.add(new int[]{Integer.parseInt(wh[0].trim()), Integer.parseInt(wh[1].trim())});
            } catch (NumberFormatException ignored) {
            }
        }
        return out;
    }

    public synchronized Map<String, Object> getMmr(int accountId) {
        var rows = query("SELECT * FROM mmr WHERE account_id = ?", accountId);
        if (!rows.isEmpty()) {
            return rows.get(0);
        }
        exec("INSERT INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')", accountId);
        return Map.of("account_id", accountId, "rating", 1000, "season", "dev-season-1");
    }

    public synchronized void setMmr(int accountId, int rating) {
        getMmr(accountId);
        exec("UPDATE mmr SET rating = ? WHERE account_id = ?", rating, accountId);
    }

    public synchronized List<Map<String, Object>> leaderboard() {
        var rows = query("""
                SELECT a.id, a.nickname, a.steam_persona, a.emblem, m.rating, m.season
                FROM mmr m JOIN accounts a ON a.id = m.account_id
                ORDER BY m.rating DESC LIMIT 20""");
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : rows) {
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("userId", num(r.get("id")));
            e.put("nickname", str(r.get("nickname")).isBlank() ? str(r.get("steam_persona")) : str(r.get("nickname")));
            e.put("steamPersona", str(r.get("steam_persona")));
            e.put("emblemSlot", r.get("emblem"));
            e.put("mmr", r.get("rating"));
            e.put("season", r.get("season"));
            out.add(e);
        }
        return out;
    }

    public synchronized void applyResult(String matchId, int winnerId, int loserId, String replayHash, String dataHash, String playlist, String mapId) {
        exec("""
                INSERT INTO match_history(match_id, playlist, map_id, winner_id, loser_id, replay_hash, data_hash, created_at)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?)""", matchId, playlist, mapId, winnerId, loserId, replayHash, dataHash, now());
        if ("ranked".equals(playlist)) {
            getMmr(winnerId);
            getMmr(loserId);
            exec("UPDATE mmr SET rating = rating + 25 WHERE account_id = ?", winnerId);
            exec("UPDATE mmr SET rating = MAX(0, rating - 25) WHERE account_id = ?", loserId);
        }
    }

    public synchronized List<Map<String, Object>> history(Integer accountId) {
        List<Map<String, Object>> rows = accountId == null
                ? query("SELECT * FROM match_history ORDER BY id DESC LIMIT 50")
                : query("SELECT * FROM match_history WHERE winner_id = ? OR loser_id = ? ORDER BY id DESC LIMIT 50", accountId, accountId);
        List<Map<String, Object>> out = new ArrayList<>();
        for (var row : rows) {
            var winner = getAccount(num(row.get("winner_id")));
            var loser = getAccount(num(row.get("loser_id")));
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("matchId", row.get("match_id"));
            e.put("playlist", row.get("playlist"));
            e.put("mapId", row.get("map_id"));
            e.put("winnerUserId", row.get("winner_id"));
            e.put("loserUserId", row.get("loser_id"));
            e.put("winnerNickname", displayName(winner));
            e.put("loserNickname", displayName(loser));
            e.put("replayHash", row.get("replay_hash"));
            e.put("dataHash", row.get("data_hash"));
            e.put("createdAt", row.get("created_at"));
            out.add(e);
        }
        return out;
    }

    public synchronized Map<String, Object> enqueue(int accountId, String name, String endpoint, String dataHash, String playlist) {
        String expected = expectedDataHash();
        if (dataHash != null && !dataHash.isBlank() && !dataHash.equals(expected)) {
            return Map.of("ok", false, "status", "rejected", "error", "data_hash_mismatch", "expectedDataHash", expected);
        }
        exec("DELETE FROM queue WHERE account_id = ?", accountId);
        var others = query("SELECT * FROM queue WHERE data_hash = ? AND playlist = ? LIMIT 1", expected, playlist);
        if (!others.isEmpty()) {
            var other = others.get(0);
            exec("DELETE FROM queue WHERE account_id = ?", other.get("account_id"));
            String matchId = "m%07d".formatted((int) (System.currentTimeMillis() % 10_000_000));
            int seed = 7 + (accountId % 100);
            exec("""
                    INSERT INTO matches(match_id, playlist, map_id, seed, host_id, guest_id, host_endpoint, guest_endpoint, status, created_at)
                    VALUES (?, ?, 'hilo_bay', ?, ?, ?, ?, ?, 'matched', ?)""",
                    matchId, playlist, seed, other.get("account_id"), accountId, str(other.get("endpoint")), endpoint, now());
            var found = getMatchFor(accountId);
            return found != null ? found : Map.of("ok", true, "status", "matched", "matchId", matchId);
        }
        exec("INSERT INTO queue(account_id, name, endpoint, data_hash, playlist, queued_at) VALUES (?, ?, ?, ?, ?, ?)",
                accountId, name, endpoint, expected, playlist, now());
        return Map.of("ok", true, "status", "queued");
    }

    public synchronized Map<String, Object> cancelQueue(int accountId) {
        exec("DELETE FROM queue WHERE account_id = ?", accountId);
        return Map.of("ok", true, "status", "idle");
    }

    public synchronized Map<String, Object> getMatchFor(int accountId) {
        var rows = query("SELECT * FROM matches WHERE (host_id = ? OR guest_id = ?) ORDER BY created_at DESC LIMIT 1", accountId, accountId);
        if (rows.isEmpty()) {
            if (!query("SELECT * FROM queue WHERE account_id = ?", accountId).isEmpty()) {
                return Map.of("ok", true, "status", "queued");
            }
            return null;
        }
        var m = rows.get(0);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("status", m.get("status"));
        out.put("matchId", m.get("match_id"));
        out.put("playlist", m.get("playlist"));
        out.put("mapId", m.get("map_id"));
        out.put("seed", m.get("seed"));
        out.put("hostUserId", m.get("host_id"));
        out.put("guestUserId", m.get("guest_id"));
        out.put("hostEndpoint", m.get("host_endpoint"));
        out.put("guestEndpoint", m.get("guest_endpoint"));
        out.put("hostPlayerId", 0);
        out.put("guestPlayerId", 1);
        return out;
    }

    public synchronized void addReport(Integer reporterId, Integer targetId, String reason) {
        exec("INSERT INTO reports(reporter_id, target_id, reason, created_at) VALUES (?, ?, ?, ?)", reporterId, targetId, reason, now());
    }

    public synchronized void putReplay(String matchId, String dataHash, String replayHash, String mapId, String playlist) {
        exec("""
                INSERT OR REPLACE INTO replay_meta(match_id, map_id, playlist, data_hash, replay_hash, uploaded_at)
                VALUES (?, ?, ?, ?, ?, ?)""", matchId, mapId, playlist, dataHash, replayHash, now());
    }

    public synchronized Map<String, Object> getReplay(String matchId) {
        var rows = query("SELECT * FROM replay_meta WHERE match_id = ?", matchId);
        return rows.isEmpty() ? null : rows.get(0);
    }

    public synchronized List<Map<String, Object>> listReplays() {
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : query("SELECT * FROM replay_meta ORDER BY uploaded_at DESC LIMIT 50")) {
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("matchId", r.get("match_id"));
            e.put("mapId", r.get("map_id"));
            e.put("playlist", r.get("playlist"));
            e.put("dataHash", r.get("data_hash"));
            e.put("replayHash", r.get("replay_hash"));
            e.put("uploadedAt", r.get("uploaded_at"));
            out.add(e);
        }
        return out;
    }

    public synchronized Map<String, Object> lobbyPayload(String lobbyId) {
        var rows = query("SELECT * FROM lobbies WHERE lobby_id = ?", lobbyId);
        if (rows.isEmpty()) {
            return null;
        }
        var lobby = rows.get(0);
        List<Map<String, Object>> slots = new ArrayList<>();
        for (var s : query("SELECT * FROM lobby_slots WHERE lobby_id = ? ORDER BY slot", lobbyId)) {
            Map<String, Object> acc = s.get("account_id") == null ? null : getAccount(num(s.get("account_id")));
            Map<String, Object> slot = new LinkedHashMap<>();
            slot.put("slot", s.get("slot"));
            slot.put("accountId", s.get("account_id"));
            slot.put("nickname", displayName(acc));
            slot.put("steamPersona", acc == null ? "" : str(acc.get("steam_persona")));
            slot.put("faction", s.get("faction"));
            slot.put("team", s.get("team"));
            slot.put("ready", flag(s.get("ready")));
            slot.put("empty", s.get("account_id") == null);
            slots.add(slot);
        }
        var host = getAccount(num(lobby.get("host_id")));
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("lobbyId", lobby.get("lobby_id"));
        out.put("name", lobby.get("name"));
        out.put("hostUserId", lobby.get("host_id"));
        out.put("hostNickname", displayName(host));
        out.put("mapId", lobby.get("map_id"));
        out.put("privacy", lobby.get("privacy"));
        out.put("maxPlayers", lobby.get("max_players"));
        out.put("unitCap", lobby.get("unit_cap"));
        out.put("gameSpeed", lobby.get("game_speed"));
        out.put("hasPassword", lobby.get("password") != null && !str(lobby.get("password")).isBlank());
        out.put("dataHash", lobby.get("data_hash"));
        out.put("status", lobby.get("status"));
        out.put("slots", slots);
        return out;
    }

    public synchronized List<Map<String, Object>> listLobbies(String privacy) {
        List<Map<String, Object>> ids = privacy == null || privacy.isBlank()
                ? query("SELECT lobby_id FROM lobbies WHERE status = 'open' ORDER BY created_at DESC")
                : query("SELECT lobby_id FROM lobbies WHERE status = 'open' AND privacy = ? ORDER BY created_at DESC", privacy);
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : ids) {
            var payload = lobbyPayload(str(r.get("lobby_id")));
            if (payload != null) {
                out.add(payload);
            }
        }
        return out;
    }

    public synchronized Map<String, Object> createLobby(
            int hostId, String name, String mapId, String privacy, int maxPlayers, int unitCap,
            double gameSpeed, String password, String dataHash, String hostFaction) {
        String expected = expectedDataHash();
        if (dataHash != null && !dataHash.isBlank() && !dataHash.equals(expected)) {
            return Map.of("ok", false, "error", "data_hash_mismatch", "expectedDataHash", expected);
        }
        String lobbyId = "L%07d".formatted((int) (System.currentTimeMillis() % 10_000_000));
        String map = (mapId == null || mapId.isBlank()) ? "hilo_bay" : mapId;
        int cap = playerSlotsFor(map);
        exec("""
                INSERT INTO lobbies(lobby_id, name, host_id, map_id, privacy, max_players, unit_cap, game_speed,
                password, data_hash, status, created_at)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 'open', ?)""",
                lobbyId, name == null || name.isBlank() ? "Custom match" : name, hostId, map,
                privacy == null ? "public" : privacy, cap, unitCap, gameSpeed, password, expected, now());
        for (int slot = 0; slot < cap; slot++) {
            exec("INSERT INTO lobby_slots(lobby_id, slot, account_id, faction, team, ready) VALUES (?, ?, ?, ?, ?, ?)",
                    lobbyId, slot, slot == 0 ? hostId : null, slot == 0 ? hostFaction : null, slot == 0 ? 0 : 1, slot == 0 ? 1 : 0);
        }
        Map<String, Object> payload = new LinkedHashMap<>();
        payload.put("ok", true);
        payload.putAll(lobbyPayload(lobbyId));
        return payload;
    }

    public synchronized Map<String, Object> joinLobby(String lobbyId, int accountId, String faction, String password) {
        var rows = query("SELECT * FROM lobbies WHERE lobby_id = ?", lobbyId);
        if (rows.isEmpty()) {
            return Map.of("ok", false, "error", "unknown_lobby");
        }
        var lobby = rows.get(0);
        if (!"open".equals(str(lobby.get("status")))) {
            return Map.of("ok", false, "error", "lobby_closed");
        }
        String need = str(lobby.get("password"));
        if (!need.isBlank() && !need.equals(password == null ? "" : password)) {
            return Map.of("ok", false, "error", "bad_password");
        }
        if (!query("SELECT slot FROM lobby_slots WHERE lobby_id = ? AND account_id = ?", lobbyId, accountId).isEmpty()) {
            Map<String, Object> already = new LinkedHashMap<>();
            already.put("ok", true);
            already.putAll(lobbyPayload(lobbyId));
            return already;
        }
        var empty = query("SELECT slot FROM lobby_slots WHERE lobby_id = ? AND account_id IS NULL ORDER BY slot LIMIT 1", lobbyId);
        if (empty.isEmpty()) {
            return Map.of("ok", false, "error", "lobby_full");
        }
        exec("UPDATE lobby_slots SET account_id = ?, faction = ?, ready = 0 WHERE lobby_id = ? AND slot = ?",
                accountId, faction, lobbyId, empty.get(0).get("slot"));
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.putAll(lobbyPayload(lobbyId));
        return out;
    }

    public synchronized Map<String, Object> leaveLobby(String lobbyId, int accountId) {
        var lobby = query("SELECT * FROM lobbies WHERE lobby_id = ?", lobbyId);
        if (lobby.isEmpty()) {
            return Map.of("ok", false, "error", "unknown_lobby");
        }
        if (num(lobby.get(0).get("host_id")) == accountId) {
            exec("DELETE FROM lobby_slots WHERE lobby_id = ?", lobbyId);
            exec("DELETE FROM lobbies WHERE lobby_id = ?", lobbyId);
            return Map.of("ok", true, "status", "disbanded");
        }
        exec("UPDATE lobby_slots SET account_id = NULL, faction = NULL, ready = 0 WHERE lobby_id = ? AND account_id = ?",
                lobbyId, accountId);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        var payload = lobbyPayload(lobbyId);
        if (payload != null) {
            out.putAll(payload);
        } else {
            out.put("status", "left");
        }
        return out;
    }

    public synchronized Map<String, Object> setReady(String lobbyId, int accountId, boolean ready, String faction) {
        exec("UPDATE lobby_slots SET ready = ? WHERE lobby_id = ? AND account_id = ?", ready ? 1 : 0, lobbyId, accountId);
        if (faction != null && !faction.isBlank()) {
            exec("UPDATE lobby_slots SET faction = ? WHERE lobby_id = ? AND account_id = ?", faction, lobbyId, accountId);
        }
        var payload = lobbyPayload(lobbyId);
        if (payload == null) {
            return Map.of("ok", false, "error", "unknown_lobby");
        }
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.putAll(payload);
        return out;
    }

    public synchronized Map<String, Object> setLobbyMap(String lobbyId, int hostId, String mapId) {
        var rows = query("SELECT * FROM lobbies WHERE lobby_id = ?", lobbyId);
        if (rows.isEmpty()) {
            return Map.of("ok", false, "error", "unknown_lobby");
        }
        if (num(rows.get(0).get("host_id")) != hostId) {
            return Map.of("ok", false, "error", "not_host");
        }
        if (query("SELECT map_id FROM maps WHERE map_id = ?", mapId).isEmpty()) {
            return Map.of("ok", false, "error", "unknown_map");
        }
        int cap = playerSlotsFor(mapId);
        var overflow = query(
                "SELECT slot FROM lobby_slots WHERE lobby_id = ? AND slot >= ? AND account_id IS NOT NULL",
                lobbyId, cap);
        if (!overflow.isEmpty()) {
            return Map.of("ok", false, "error", "map_too_small");
        }
        exec("UPDATE lobbies SET map_id = ?, max_players = ? WHERE lobby_id = ?", mapId, cap, lobbyId);
        resizeLobbySlots(lobbyId, cap);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.putAll(lobbyPayload(lobbyId));
        return out;
    }

    public synchronized Map<String, Object> startLobby(String lobbyId, int hostId, String dataHash) {
        String expected = expectedDataHash();
        if (dataHash != null && !dataHash.isBlank() && !dataHash.equals(expected)) {
            return Map.of("ok", false, "error", "data_hash_mismatch", "expectedDataHash", expected);
        }
        var rows = query("SELECT * FROM lobbies WHERE lobby_id = ?", lobbyId);
        if (rows.isEmpty()) {
            return Map.of("ok", false, "error", "unknown_lobby");
        }
        var lobby = rows.get(0);
        if (num(lobby.get("host_id")) != hostId) {
            return Map.of("ok", false, "error", "not_host");
        }
        var occupied = query("SELECT * FROM lobby_slots WHERE lobby_id = ? AND account_id IS NOT NULL", lobbyId);
        if (occupied.size() < 2) {
            return Map.of("ok", false, "error", "need_two_players");
        }
        for (var r : occupied) {
            if (!flag(r.get("ready"))) {
                return Map.of("ok", false, "error", "not_all_ready");
            }
        }
        exec("UPDATE lobbies SET status = 'started' WHERE lobby_id = ?", lobbyId);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("status", "started");
        out.putAll(lobbyPayload(lobbyId));
        return out;
    }

    public synchronized Map<String, Object> clanFor(int accountId) {
        var rows = query("""
                SELECT c.* FROM clans c JOIN clan_members m ON m.clan_id = c.id WHERE m.account_id = ?""", accountId);
        return rows.isEmpty() ? null : rows.get(0);
    }

    public synchronized List<Map<String, Object>> listClans() {
        return listClans(null);
    }

    public synchronized List<Map<String, Object>> listClans(Integer accountId) {
        purgeClanRequests();
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : query("SELECT * FROM clans ORDER BY id")) {
            Map<String, Object> e = new LinkedHashMap<>();
            int id = num(r.get("id"));
            int ownerId = num(r.get("owner_id"));
            e.put("id", id);
            e.put("ownerId", ownerId);
            e.put("name", r.get("name"));
            e.put("tag", r.get("tag"));
            e.put("isMine", accountId != null && ownerId == accountId);
            e.put("isMember", accountId != null && isClanMember(id, accountId));
            out.add(e);
        }
        return out;
    }

    public synchronized Map<String, Object> createClan(int ownerId, String name, String tag) {
        var existing = query("SELECT * FROM clans WHERE owner_id = ?", ownerId);
        if (!existing.isEmpty()) {
            Map<String, Object> out = new LinkedHashMap<>();
            out.put("ok", false);
            out.put("error", "already_owns_clan");
            out.putAll(existing.get(0));
            return out;
        }
        try {
            exec("INSERT INTO clans(name, tag, owner_id, created_at) VALUES (?, ?, ?, ?)",
                    name == null || name.isBlank() ? "Clan" : name.strip(), tag == null ? "" : tag.strip(), ownerId, now());
        } catch (RuntimeException e) {
            return Map.of("ok", false, "error", "clan_name_taken");
        }
        var clan = query("SELECT * FROM clans WHERE owner_id = ?", ownerId).get(0);
        exec("INSERT OR IGNORE INTO clan_members(clan_id, account_id) VALUES (?, ?)", clan.get("id"), ownerId);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("id", num(clan.get("id")));
        out.put("name", clan.get("name"));
        out.put("tag", clan.get("tag"));
        out.put("ownerId", num(clan.get("owner_id")));
        return out;
    }

    public synchronized Map<String, Object> deleteOwnClan(int ownerId) {
        var rows = query("SELECT * FROM clans WHERE owner_id = ?", ownerId);
        if (rows.isEmpty()) {
            return Map.of("ok", false, "error", "no_clan");
        }
        exec("DELETE FROM clan_requests WHERE clan_id = ?", rows.get(0).get("id"));
        exec("DELETE FROM clan_members WHERE clan_id = ?", rows.get(0).get("id"));
        exec("DELETE FROM clans WHERE id = ?", rows.get(0).get("id"));
        return Map.of("ok", true);
    }

    public synchronized Map<String, Object> requestJoinClan(int accountId, int clanId) {
        purgeClanRequests();
        var clan = query("SELECT * FROM clans WHERE id = ?", clanId);
        if (clan.isEmpty()) {
            return Map.of("ok", false, "error", "no_clan");
        }
        if (num(clan.get(0).get("owner_id")) == accountId) {
            return Map.of("ok", false, "error", "own_clan");
        }
        if (isClanMember(clanId, accountId)) {
            return Map.of("ok", false, "error", "already_member");
        }
        exec("INSERT OR REPLACE INTO clan_requests(clan_id, from_id, created_at) VALUES (?, ?, ?)", clanId, accountId, now());
        return Map.of("ok", true);
    }

    public synchronized List<Map<String, Object>> incomingClanRequests(int ownerId) {
        purgeClanRequests();
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : query("""
                SELECT r.from_id, r.clan_id, c.name AS clan_name, a.nickname, a.steam_persona
                FROM clan_requests r
                JOIN clans c ON c.id = r.clan_id
                JOIN accounts a ON a.id = r.from_id
                WHERE c.owner_id = ?
                ORDER BY r.created_at""", ownerId)) {
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("fromId", num(r.get("from_id")));
            e.put("clanId", num(r.get("clan_id")));
            e.put("clanName", r.get("clan_name"));
            e.put("fromName", str(r.get("nickname")).isBlank() ? str(r.get("steam_persona")) : str(r.get("nickname")));
            out.add(e);
        }
        return out;
    }

    public synchronized Map<String, Object> acceptClanRequest(int ownerId, int fromId) {
        purgeClanRequests();
        var rows = query("""
                SELECT r.clan_id FROM clan_requests r
                JOIN clans c ON c.id = r.clan_id
                WHERE c.owner_id = ? AND r.from_id = ?""", ownerId, fromId);
        if (rows.isEmpty()) {
            return Map.of("ok", false, "error", "no_request");
        }
        int clanId = num(rows.get(0).get("clan_id"));
        exec("INSERT OR IGNORE INTO clan_members(clan_id, account_id) VALUES (?, ?)", clanId, fromId);
        exec("DELETE FROM clan_requests WHERE clan_id = ? AND from_id = ?", clanId, fromId);
        return Map.of("ok", true);
    }

    public synchronized Map<String, Object> kickClanMember(int ownerId, int targetId) {
        var clan = query("SELECT * FROM clans WHERE owner_id = ?", ownerId);
        if (clan.isEmpty()) {
            return Map.of("ok", false, "error", "no_clan");
        }
        if (ownerId == targetId) {
            return Map.of("ok", false, "error", "cannot_kick_self");
        }
        exec("DELETE FROM clan_members WHERE clan_id = ? AND account_id = ?", clan.get(0).get("id"), targetId);
        return Map.of("ok", true);
    }

    public synchronized List<Map<String, Object>> clanMembers(int clanId) {
        var clan = query("SELECT * FROM clans WHERE id = ?", clanId);
        int ownerId = clan.isEmpty() ? 0 : num(clan.get(0).get("owner_id"));
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : query("""
                SELECT a.id, a.nickname, a.steam_persona
                FROM clan_members m JOIN accounts a ON a.id = m.account_id
                WHERE m.clan_id = ? ORDER BY a.id""", clanId)) {
            Map<String, Object> e = new LinkedHashMap<>();
            int accountId = num(r.get("id"));
            e.put("accountId", accountId);
            e.put("name", str(r.get("nickname")).isBlank() ? str(r.get("steam_persona")) : str(r.get("nickname")));
            e.put("isOwner", accountId == ownerId);
            out.add(e);
        }
        return out;
    }

    private boolean isClanMember(int clanId, int accountId) {
        return !query("SELECT 1 FROM clan_members WHERE clan_id = ? AND account_id = ?", clanId, accountId).isEmpty();
    }

    private void purgeClanRequests() {
        exec("DELETE FROM clan_requests WHERE created_at < ?", now() - 600.0);
    }

    public synchronized void setEdge(int ownerId, int targetId, String kind, boolean present) {
        if (present) {
            exec("INSERT OR IGNORE INTO social_edges(owner_id, target_id, kind) VALUES (?, ?, ?)", ownerId, targetId, kind);
        } else {
            exec("DELETE FROM social_edges WHERE owner_id = ? AND target_id = ? AND kind = ?", ownerId, targetId, kind);
        }
    }

    public synchronized boolean hasEdge(int ownerId, int targetId, String kind) {
        return !query("SELECT 1 FROM social_edges WHERE owner_id = ? AND target_id = ? AND kind = ?", ownerId, targetId, kind).isEmpty();
    }

    public synchronized void setPresence(int accountId, boolean online, String area) {
        exec("""
                INSERT INTO presence(account_id, online, area, updated_at) VALUES (?, ?, ?, ?)
                ON CONFLICT(account_id) DO UPDATE SET online = excluded.online, area = excluded.area, updated_at = excluded.updated_at""",
                accountId, online ? 1 : 0, area == null ? "global" : area, now());
    }

    public synchronized List<Map<String, Object>> commanders(int accountId, String filterName) {
        List<Map<String, Object>> out = new ArrayList<>();
        double cutoff = now() - 25;
        for (var account : listAccounts()) {
            if (num(account.get("id")) == accountId) {
                continue;
            }
            var pub = publicAccount(account);
            var presence = query("SELECT * FROM presence WHERE account_id = ?", account.get("id"));
            boolean online = false;
            if (!presence.isEmpty()) {
                var p = presence.get(0);
                online = flag(p.get("online")) && numDouble(p.get("updated_at")) >= cutoff;
            }
            Map<String, Object> row = new LinkedHashMap<>(pub);
            int id = num(account.get("id"));
            row.put("online", online);
            row.put("friend", hasEdge(accountId, id, "friend"));
            row.put("favorite", hasEdge(accountId, id, "favorite"));
            row.put("blocked", hasEdge(accountId, id, "block"));
            String kind = filterName == null ? "all" : filterName.toLowerCase();
            if ("friends".equals(kind) && !flag(row.get("friend"))) {
                continue;
            }
            if ("favorites".equals(kind) && !flag(row.get("favorite"))) {
                continue;
            }
            if ("blocked".equals(kind) && !flag(row.get("blocked"))) {
                continue;
            }
            if ("clan".equals(kind)) {
                var mine = clanFor(accountId);
                var theirs = clanFor(id);
                if (mine == null || theirs == null || num(mine.get("id")) != num(theirs.get("id"))) {
                    continue;
                }
            }
            out.add(row);
        }
        return out;
    }

    public synchronized Map<String, Object> addChat(int fromId, Integer toId, String lobbyId, String matchId, String channel, String text) {
        String clipped = UnicodeText.clipChat(text);
        String ch = channel;
        if (ch == null || ch.isBlank()) {
            if (lobbyId != null && !lobbyId.isBlank()) {
                ch = "lobby";
            } else if (matchId != null && !matchId.isBlank()) {
                ch = "match";
            } else if (toId != null) {
                ch = "dm";
            } else {
                ch = "global";
            }
        }
        exec("""
                INSERT INTO chat_messages(from_id, to_id, lobby_id, match_id, channel, text, created_at)
                VALUES (?, ?, ?, ?, ?, ?, ?)""", fromId, toId, blankToNull(lobbyId), blankToNull(matchId), ch, clipped, now());
        return Map.of("ok", true);
    }

    public synchronized List<Map<String, Object>> listChat(int accountId, Integer peerId, String lobbyId, String matchId, String channel) {
        List<Map<String, Object>> rows;
        if (lobbyId != null && !lobbyId.isBlank()) {
            rows = query("SELECT * FROM chat_messages WHERE lobby_id = ? ORDER BY id DESC LIMIT 40", lobbyId);
        } else if (matchId != null && !matchId.isBlank()) {
            rows = query("SELECT * FROM chat_messages WHERE match_id = ? ORDER BY id DESC LIMIT 40", matchId);
        } else if ("queue".equals(channel)) {
            rows = query("SELECT * FROM chat_messages WHERE channel = 'queue' ORDER BY id DESC LIMIT 40");
        } else if (peerId != null) {
            rows = query("""
                    SELECT * FROM chat_messages
                    WHERE (from_id = ? AND to_id = ?) OR (from_id = ? AND to_id = ?)
                    ORDER BY id DESC LIMIT 40""", accountId, peerId, peerId, accountId);
        } else {
            rows = query("""
                    SELECT * FROM chat_messages
                    WHERE to_id IS NULL AND lobby_id IS NULL AND match_id IS NULL
                      AND (channel IS NULL OR channel = 'global')
                    ORDER BY id DESC LIMIT 40""");
        }
        List<Map<String, Object>> messages = new ArrayList<>();
        for (int i = rows.size() - 1; i >= 0; i--) {
            var row = rows.get(i);
            var account = getAccount(num(row.get("from_id")));
            Map<String, Object> m = new LinkedHashMap<>();
            m.put("id", row.get("id"));
            m.put("fromId", row.get("from_id"));
            m.put("toId", row.get("to_id"));
            m.put("lobbyId", row.get("lobby_id"));
            m.put("matchId", row.get("match_id"));
            m.put("channel", row.get("channel"));
            m.put("fromName", displayName(account));
            m.put("text", row.get("text"));
            messages.add(m);
        }
        return messages;
    }

    public synchronized List<Map<String, Object>> listMaps() {
        List<Map<String, Object>> out = new ArrayList<>();
        for (var r : query("SELECT * FROM maps ORDER BY kind, map_id")) {
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("mapId", r.get("map_id"));
            e.put("displayName", r.get("display_name"));
            e.put("kind", r.get("kind"));
            e.put("faction", r.get("faction"));
            e.put("description", r.get("description"));
            out.add(e);
        }
        return out;
    }

    public synchronized List<Map<String, Object>> listPersonas() {
        List<Map<String, Object>> out = new ArrayList<>();
        for (var p : SeedCatalog.PERSONAS) {
            Map<String, Object> e = new LinkedHashMap<>();
            e.put("steamId", p.steamId());
            e.put("persona", p.persona());
            e.put("nickname", p.nickname());
            e.put("claimed", !query("SELECT 1 FROM steam_sessions WHERE steam_id = ?", p.steamId()).isEmpty());
            var sess = query("SELECT * FROM steam_sessions WHERE steam_id = ?", p.steamId());
            e.put("deviceId", sess.isEmpty() ? "" : sess.get(0).get("device_id"));
            out.add(e);
        }
        return out;
    }

    public synchronized List<Map<String, Object>> listSessions() {
        return query("SELECT * FROM steam_sessions ORDER BY claimed_at DESC");
    }

    public synchronized List<Map<String, Object>> listQueue() {
        return query("SELECT * FROM queue ORDER BY queued_at");
    }

    public synchronized List<Map<String, Object>> listMatches() {
        return query("SELECT * FROM matches ORDER BY created_at DESC LIMIT 40");
    }

    public synchronized List<Map<String, Object>> listChatRaw() {
        return query("SELECT * FROM chat_messages ORDER BY id DESC LIMIT 80");
    }

    public synchronized Map<String, Object> claimSteam(String deviceId, String steamId) {
        var existing = query("SELECT * FROM steam_sessions WHERE device_id = ?", deviceId);
        if (!existing.isEmpty() && (steamId == null || steamId.isBlank() || steamId.equals(str(existing.get(0).get("steam_id"))))) {
            return sessionPayload(existing.get(0), true);
        }
        SeedCatalog.Persona chosen = null;
        if (steamId != null && !steamId.isBlank()) {
            var taken = query("SELECT * FROM steam_sessions WHERE steam_id = ? AND device_id != ?", steamId, deviceId);
            if (!taken.isEmpty()) {
                return Map.of("ok", false, "error", "steam_in_use");
            }
            for (var p : SeedCatalog.PERSONAS) {
                if (p.steamId().equals(steamId)) {
                    chosen = p;
                    break;
                }
            }
            if (chosen == null) {
                return Map.of("ok", false, "error", "unknown_persona");
            }
        } else {
            for (var p : SeedCatalog.PERSONAS) {
                if (query("SELECT 1 FROM steam_sessions WHERE steam_id = ?", p.steamId()).isEmpty()) {
                    chosen = p;
                    break;
                }
            }
            if (chosen == null) {
                return Map.of("ok", false, "error", "all_claimed");
            }
        }
        exec("DELETE FROM steam_sessions WHERE device_id = ?", deviceId);
        exec("INSERT INTO steam_sessions(device_id, steam_id, persona, claimed_at) VALUES (?, ?, ?, ?)",
                deviceId, chosen.steamId(), chosen.persona(), now());
        log.console("Steam claimed " + chosen.persona() + " (" + chosen.steamId() + ") by " + deviceId);
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", true);
        out.put("steamId", chosen.steamId());
        out.put("persona", chosen.persona());
        out.put("deviceId", deviceId);
        out.put("ticket", "dev:" + chosen.steamId() + ":" + chosen.persona());
        out.put("nickname", chosen.nickname());
        return out;
    }

    public synchronized Map<String, Object> releaseSteam(String deviceId) {
        exec("DELETE FROM steam_sessions WHERE device_id = ?", deviceId);
        return Map.of("ok", true);
    }

    public synchronized Map<String, Object> dropSteamBySteamId(String steamId) {
        exec("DELETE FROM steam_sessions WHERE steam_id = ?", steamId);
        log.console("Dropped DevAccount session " + steamId);
        return Map.of("ok", true);
    }

    public synchronized Map<String, Object> queueDummy(String playlist) {
        String expected = expectedDataHash();
        for (var account : listAccounts()) {
            int id = num(account.get("id"));
            if (!query("SELECT 1 FROM steam_sessions WHERE steam_id = ?", str(account.get("steam_id"))).isEmpty()) {
                continue;
            }
            if (!query("SELECT 1 FROM queue WHERE account_id = ?", id).isEmpty()) {
                continue;
            }
            return enqueue(id, displayName(account), "dummy:0", expected, playlist == null ? "quick" : playlist);
        }
        return Map.of("ok", false, "error", "no_idle_dummy");
    }

    public synchronized void setAllPresence(boolean online) {
        for (var account : listAccounts()) {
            setPresence(num(account.get("id")), online, "global");
        }
        log.console("Presence of all accounts set online=" + online);
    }

    public synchronized void injectChat(String fromPersona, String text, String channel) {
        SeedCatalog.Persona p = SeedCatalog.PERSONAS.stream()
                .filter(x -> x.persona().equals(fromPersona) || x.nickname().equals(fromPersona))
                .findFirst()
                .orElse(SeedCatalog.PERSONAS.get(0));
        var acc = query("SELECT * FROM accounts WHERE steam_id = ?", p.steamId());
        if (acc.isEmpty()) {
            return;
        }
        String ch = channel == null || channel.isBlank() ? "global" : channel;
        addChat(num(acc.get(0).get("id")), null, null, null, ch, text);
        log.console("Injected chat from " + p.persona() + ": " + text);
    }

    private Map<String, Object> sessionPayload(Map<String, Object> row, boolean ok) {
        Map<String, Object> out = new LinkedHashMap<>();
        out.put("ok", ok);
        out.put("steamId", row.get("steam_id"));
        out.put("persona", row.get("persona"));
        out.put("deviceId", row.get("device_id"));
        out.put("ticket", "dev:" + row.get("steam_id") + ":" + row.get("persona"));
        return out;
    }

    private void resizeLobbySlots(String lobbyId, int cap) {
        exec("DELETE FROM lobby_slots WHERE lobby_id = ? AND slot >= ?", lobbyId, cap);
        var have = query("SELECT slot FROM lobby_slots WHERE lobby_id = ?", lobbyId);
        boolean[] present = new boolean[cap];
        for (var row : have) {
            int slot = num(row.get("slot"));
            if (slot >= 0 && slot < cap) {
                present[slot] = true;
            }
        }
        for (int slot = 0; slot < cap; slot++) {
            if (!present[slot]) {
                exec("INSERT INTO lobby_slots(lobby_id, slot, account_id, faction, team, ready) VALUES (?, ?, NULL, NULL, ?, 0)",
                        lobbyId, slot, slot == 0 ? 0 : 1);
            }
        }
    }

    static int playerSlotsFor(String mapId) {
        if (mapId == null) {
            return 8;
        }
        for (int n = 1; n <= 4; n++) {
            String token = n + "v" + n;
            if (mapId.toLowerCase().contains(token)) {
                return n * 2;
            }
        }
        return 8;
    }

    private static String displayName(Map<String, Object> account) {
        if (account == null) {
            return "";
        }
        String nick = str(account.get("nickname")).strip();
        if (nick.isEmpty()) {
            nick = str(account.get("steam_persona"));
        }
        String tag = str(account.get("system_rank_tag"));
        boolean hide = flag(account.get("hide_system_rank"));
        if (!hide && !tag.isBlank()) {
            return "[" + tag + "]" + nick;
        }
        return nick;
    }

    private void seedHardware(Map<String, Integer> ids) {
        for (var h : SeedCatalog.HARDWARE) {
            Integer id = ids.get(h.nickname());
            if (id == null) {
                continue;
            }
            rankHardware(
                    id,
                    h.cpu(),
                    h.gpu(),
                    h.ramMb(),
                    "",
                    h.displays(),
                    h.cpuRank(),
                    h.gpuRank(),
                    h.ramRank(),
                    h.displayRank());
        }
    }

    private static String blankToNull(String s) {
        return s == null || s.isBlank() ? null : s;
    }

    private static double now() {
        return System.currentTimeMillis() / 1000.0;
    }

    private static String str(Object o) {
        return o == null ? "" : String.valueOf(o);
    }

    private static String str(Object o, String fallback) {
        String s = str(o);
        return s.isBlank() ? fallback : s;
    }

    private static int num(Object o) {
        return o instanceof Number n ? n.intValue() : 0;
    }

    private static double numDouble(Object o) {
        return o instanceof Number n ? n.doubleValue() : 0;
    }

    private static boolean flag(Object o) {
        if (o instanceof Boolean b) {
            return b;
        }
        return o instanceof Number n && n.intValue() != 0;
    }

    private void exec(String sql, Object... args) {
        try (PreparedStatement ps = conn.prepareStatement(sql)) {
            bind(ps, args);
            ps.executeUpdate();
            conn.commit();
        } catch (SQLException e) {
            throw new RuntimeException(e);
        }
    }

    private List<Map<String, Object>> query(String sql, Object... args) {
        try (PreparedStatement ps = conn.prepareStatement(sql)) {
            bind(ps, args);
            try (ResultSet rs = ps.executeQuery()) {
                ResultSetMetaData md = rs.getMetaData();
                List<Map<String, Object>> rows = new ArrayList<>();
                while (rs.next()) {
                    Map<String, Object> row = new LinkedHashMap<>();
                    for (int i = 1; i <= md.getColumnCount(); i++) {
                        row.put(md.getColumnName(i), rs.getObject(i));
                    }
                    rows.add(row);
                }
                return rows;
            }
        } catch (SQLException e) {
            throw new RuntimeException(e);
        }
    }

    private static void bind(PreparedStatement ps, Object... args) throws SQLException {
        for (int i = 0; i < args.length; i++) {
            ps.setObject(i + 1, args[i]);
        }
    }
}
