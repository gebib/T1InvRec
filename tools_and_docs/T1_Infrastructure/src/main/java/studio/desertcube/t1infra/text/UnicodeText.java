package studio.desertcube.t1infra.text;

import java.nio.charset.StandardCharsets;
import java.text.BreakIterator;

/**
 * utf8mb4-equivalent helpers for SQLite TEXT (UTF-8, including 4-byte emoji).
 * Clips on grapheme clusters so surrogate pairs and ZWJ sequences stay intact.
 */
public final class UnicodeText {
    public static final int CHAT_MAX_GRAPHEMES = 512;
    public static final int CHAT_MAX_UTF8_BYTES = 2048;
    public static final String ENCODING_NAME = "utf8mb4";

    private UnicodeText() {
    }

    public static String sanitize(String text) {
        if (text == null || text.isEmpty()) {
            return "";
        }
        StringBuilder out = new StringBuilder(text.length());
        int i = 0;
        while (i < text.length()) {
            int cp = text.codePointAt(i);
            if (cp >= Character.MIN_SURROGATE && cp <= Character.MAX_SURROGATE) {
                out.append('\uFFFD');
            } else {
                out.appendCodePoint(cp);
            }
            i += Character.charCount(cp);
        }
        return out.toString();
    }

    public static String clipGraphemes(String text, int maxGraphemes) {
        if (text == null || text.isEmpty() || maxGraphemes <= 0) {
            return "";
        }
        BreakIterator it = BreakIterator.getCharacterInstance();
        it.setText(text);
        int start = it.first();
        int end = it.next();
        int n = 0;
        int keep = 0;
        while (end != BreakIterator.DONE && n < maxGraphemes) {
            keep = end;
            n++;
            start = end;
            end = it.next();
        }
        if (end == BreakIterator.DONE && n <= maxGraphemes) {
            return text;
        }
        return text.substring(0, keep);
    }

    public static String clipUtf8Bytes(String text, int maxBytes) {
        if (text == null || text.isEmpty() || maxBytes <= 0) {
            return "";
        }
        byte[] all = text.getBytes(StandardCharsets.UTF_8);
        if (all.length <= maxBytes) {
            return text;
        }
        BreakIterator it = BreakIterator.getCharacterInstance();
        it.setText(text);
        int start = it.first();
        int end = it.next();
        int keep = 0;
        while (end != BreakIterator.DONE) {
            int bytes = text.substring(0, end).getBytes(StandardCharsets.UTF_8).length;
            if (bytes > maxBytes) {
                break;
            }
            keep = end;
            start = end;
            end = it.next();
        }
        return text.substring(0, keep);
    }

    public static String clipChat(String text) {
        return clipUtf8Bytes(clipGraphemes(sanitize(text), CHAT_MAX_GRAPHEMES), CHAT_MAX_UTF8_BYTES);
    }
}
