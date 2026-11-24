package studio.desertcube.t1infra.db;

import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import studio.desertcube.t1infra.config.InfraProperties;
import studio.desertcube.t1infra.log.RequestLog;

import java.nio.file.Path;
import java.util.Map;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

class StoreTest {
    @TempDir
    Path tmp;

    private Store store;

    @AfterEach
    void tearDown() {
        if (store != null) {
            store.close();
        }
    }

    @Test
    void twoQueuedPlayersMatch_andLobbiesStayEmptyUntilCreated() {
        InfraProperties props = new InfraProperties();
        props.setDbPath(tmp.resolve("t1.sqlite3").toString());
        store = new Store(props, new RequestLog());
        assertTrue(store.listLobbies(null).isEmpty());
        assertEquals(8, store.accountCount());

        String hash = store.expectedDataHash();
        Map<String, Object> a = store.enqueue(1, "A", "127.0.0.1:1", hash, "quick-1v1");
        assertEquals("queued", a.get("status"));
        Map<String, Object> b = store.enqueue(2, "B", "127.0.0.1:2", hash, "quick-1v1");
        assertEquals("matched", b.get("status"));

        Map<String, Object> lobby = store.createLobby(1, "Test", "hilo_bay", "public", 8, 1000, 1.0, null, hash, "NAAF");
        assertEquals(Boolean.TRUE, lobby.get("ok"));
        assertEquals(1, store.listLobbies(null).size());
    }

    @Test
    void hardwareRank_AssignsTagAndStoresFingerprint() {
        InfraProperties props = new InfraProperties();
        props.setDbPath(tmp.resolve("t1-hw.sqlite3").toString());
        store = new Store(props, new RequestLog());
        Map<String, Object> ranked = store.rankHardware(
                1, "Intel Core i9", "RTX 4090", 65536, "CPU|GPU|65536|3840x2160", "3840x2160", 1, 1, 1, 1);
        assertEquals(Boolean.TRUE, ranked.get("ok"));
        assertEquals("UH-L1", ranked.get("tag"));
        assertEquals(1, ranked.get("cpuRank"));
        Map<String, Object> account = store.getAccount(1);
        assertEquals("UH-L1", account.get("system_rank_tag"));
    }

    @Test
    void chatRoundTrip_keepsFourByteEmoji() {
        InfraProperties props = new InfraProperties();
        props.setDbPath(tmp.resolve("t1-utf8.sqlite3").toString());
        store = new Store(props, new RequestLog());
        String star = new String(Character.toChars(0x1F31F));
        store.addChat(1, null, null, null, "global", star + star);
        var rows = store.listChat(1, null, null, null, "global");
        assertEquals(1, rows.size());
        assertEquals(star + star, rows.get(0).get("text"));
        assertEquals("utf8mb4", store.textEncoding());
    }
}
