package studio.desertcube.t1infra.hardware;

import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.ThreadLocalRandom;

/**
 * Hardware ladder shared with the game: 1 is best, 10 is least.
 * UH-L1 is the ceiling; LE-L5 is the floor.
 */
public final class HardwareRanker {
    public static final String[] BANDS = {"UH", "HE", "MR", "LE"};
    public static final int MIN = 1;
    public static final int MAX = 10;
    public static final int LEVELS = 5;
    public static final int LABELS = 20;

    private HardwareRanker() {
    }

    public static int clampScore(int score) {
        return Math.max(MIN, Math.min(MAX, score));
    }

    public static double clampOverall(double overall) {
        if (Double.isNaN(overall) || Double.isInfinite(overall)) {
            return 5;
        }
        return Math.max(MIN, Math.min(MAX, overall));
    }

    public static int catalogRank() {
        return ThreadLocalRandom.current().nextInt(MIN, MAX + 1);
    }

    public static double catalogAverage(int cpu, int gpu, int ram, int display) {
        return (clampScore(cpu) + clampScore(gpu) + clampScore(ram) + clampScore(display)) / 4.0;
    }

    public static int peerBand(int index, int count, double catalogAverage) {
        if (count <= 1) {
            return clampScore((int) Math.round(clampOverall(catalogAverage)));
        }
        int i = Math.max(0, Math.min(count - 1, index));
        return clampScore(1 + i * 9 / (count - 1));
    }

    public static double blend(double catalogAverage, int peerBand) {
        return (clampOverall(catalogAverage) + clampScore(peerBand)) / 2.0;
    }

    public static String tagFromOverall(double overall) {
        double t = (clampOverall(overall) - MIN) / (double) (MAX - MIN);
        int index = (int) Math.round(t * (LABELS - 1));
        index = Math.max(0, Math.min(LABELS - 1, index));
        return BANDS[index / LEVELS] + "-L" + (index % LEVELS + 1);
    }

    public static String title(String tag) {
        Parsed parsed = parse(tag);
        if (parsed == null) {
            return "";
        }
        return bandTitle(parsed.band) + " Level " + parsed.level;
    }

    public static String bandTitle(String band) {
        return switch (band) {
            case "HE" -> "High End";
            case "MR" -> "Mid Range";
            case "LE" -> "Low End";
            default -> "Ultra High End";
        };
    }

    public static String fingerprint(String cpu, String gpu, int ramMb, List<int[]> displays) {
        List<int[]> sorted = new ArrayList<>(displays == null ? List.of() : displays);
        sorted.sort(Comparator.comparingInt((int[] d) -> d[0]).thenComparingInt(d -> d[1]));
        StringBuilder sizes = new StringBuilder();
        for (int i = 0; i < sorted.size(); i++) {
            if (i > 0) {
                sizes.append(',');
            }
            sizes.append(sorted.get(i)[0]).append('x').append(sorted.get(i)[1]);
        }
        return (cpu == null ? "" : cpu.trim()).toUpperCase(Locale.ROOT)
                + "|" + (gpu == null ? "" : gpu.trim()).toUpperCase(Locale.ROOT)
                + "|" + Math.max(0, ramMb)
                + "|" + sizes;
    }

    public static Parsed parse(String tag) {
        if (tag == null || tag.isBlank()) {
            return null;
        }
        String raw = tag.trim();
        if (raw.startsWith("[") && raw.endsWith("]")) {
            raw = raw.substring(1, raw.length() - 1);
        }
        String[] parts = raw.split("-L");
        if (parts.length != 2) {
            return null;
        }
        String band = parts[0].trim().toUpperCase();
        boolean known = false;
        for (String b : BANDS) {
            if (b.equals(band)) {
                known = true;
                break;
            }
        }
        if (!known) {
            return null;
        }
        try {
            int level = Integer.parseInt(parts[1].trim());
            if (level < 1 || level > LEVELS) {
                return null;
            }
            return new Parsed(band, level);
        } catch (NumberFormatException e) {
            return null;
        }
    }

    public record Parsed(String band, int level) {
    }
}
