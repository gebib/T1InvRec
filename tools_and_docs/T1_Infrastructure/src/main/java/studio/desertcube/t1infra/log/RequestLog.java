package studio.desertcube.t1infra.log;

import org.springframework.stereotype.Component;

import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.CopyOnWriteArrayList;

@Component
public class RequestLog {
    public record Entry(long atMs, String method, String path, int status, long durationMs, String note) {
        public String atIso() {
            return Instant.ofEpochMilli(atMs).toString();
        }
    }

    private final CopyOnWriteArrayList<Entry> entries = new CopyOnWriteArrayList<>();
    private final CopyOnWriteArrayList<String> console = new CopyOnWriteArrayList<>();
    private static final int MAX = 400;

    public void http(String method, String path, int status, long durationMs, String note) {
        entries.add(new Entry(System.currentTimeMillis(), method, path, status, durationMs, note == null ? "" : note));
        trim(entries);
    }

    public void console(String line) {
        console.add(Instant.now() + "  " + line);
        trim(console);
    }

    public List<Entry> snapshotHttp() {
        return new ArrayList<>(entries);
    }

    public List<String> snapshotConsole() {
        return new ArrayList<>(console);
    }

    public void clearHttp() {
        entries.clear();
    }

    public void clearConsole() {
        console.clear();
    }

    private static void trim(CopyOnWriteArrayList<?> list) {
        while (list.size() > MAX) {
            list.remove(0);
        }
    }
}
