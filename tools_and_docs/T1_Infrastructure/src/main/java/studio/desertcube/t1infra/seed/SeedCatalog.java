package studio.desertcube.t1infra.seed;

import java.util.List;

public final class SeedCatalog {
    public record Persona(
            String deviceId,
            String steamId,
            String persona,
            String nickname,
            String emblem,
            int mmr,
            boolean speedrunBadge,
            int rankLevel,
            String systemRankTag
    ) {
    }

    public record MapInfo(String mapId, String displayName, String kind, String faction, String description) {
    }

    public static final List<Persona> PERSONAS = List.of(
            new Persona("dev-pc-nova", "76561198000000001", "NovaPrime", "EagleOne", "NAAF", 1240, false, 4, ""),
            new Persona("dev-pc-redstar", "76561198000000002", "RedStar_88", "DragonFire", "ACF", 1180, false, 3, ""),
            new Persona("dev-pc-keth", "76561198000000003", "KethWatcher", "SilentOrbit", "UFO", 1310, false, 6, ""),
            new Persona("dev-pc-hilo", "76561198000000004", "HiloLocal", "BayRunner", "NAAF", 1050, true, 2, ""),
            new Persona("dev-pc-mauna", "76561198000000005", "MaunaScout", "AshLine", "ACF", 990, false, 1, ""),
            new Persona("dev-pc-vortex", "76561198000000006", "VortexNine", "EventHorizon", "UFO", 1420, true, 10, ""),
            new Persona("dev-pc-wsl5", "76561198000000007", "WS_L5_Host", "WorkStation", "NAAF", 1100, false, 5, "UH-L5"),
            new Persona("dev-pc-newpilot", "76561198000000008", "NewPilot", "", null, 1000, false, 0, "")
    );

    public static final List<MapInfo> MAPS = List.of(
            new MapInfo("hilo_bay", "Hilo Bay", "skirmish", "", "Shared campaign / matchmaking terrain for Prototype 1."),
            new MapInfo("Sk_1v1_hilo", "Sk_1v1_hilo", "skirmish", "", "Test 1v1 (2 players)."),
            new MapInfo("Sk_1v1_dunes", "Sk_1v1_dunes", "skirmish", "", "Test 1v1 (2 players)."),
            new MapInfo("Sk_2v2_ridge", "Sk_2v2_ridge", "skirmish", "", "Test 2v2 (4 players)."),
            new MapInfo("Sk_2v2_harbor", "Sk_2v2_harbor", "skirmish", "", "Test 2v2 (4 players)."),
            new MapInfo("Sk_3v3_delta", "Sk_3v3_delta", "skirmish", "", "Test 3v3 (6 players)."),
            new MapInfo("Sk_3v3_basin", "Sk_3v3_basin", "skirmish", "", "Test 3v3 (6 players)."),
            new MapInfo("Sk_4v4_atoll", "Sk_4v4_atoll", "skirmish", "", "Test 4v4 (8 players)."),
            new MapInfo("Sk_4v4_isthmus", "Sk_4v4_isthmus", "skirmish", "", "Test 4v4 (8 players)."),
            new MapInfo("naaf_m01_first_contact", "First Contact", "campaign", "NAAF", "NAAF campaign mission 1."),
            new MapInfo("naaf_m02_silence_breaks", "Silence Breaks", "campaign", "NAAF", "NAAF campaign mission 2."),
            new MapInfo("acf_m01_eastern_watch", "Eastern Watch", "campaign", "ACF", "ACF campaign mission 1."),
            new MapInfo("acf_m02_the_watchers", "The Watchers", "campaign", "ACF", "ACF campaign mission 2."),
            new MapInfo("ufo_m01_planetfall", "Planetfall", "campaign", "UFO", "Kethrani campaign mission 1."),
            new MapInfo("ufo_m02_first_harvest", "First Harvest", "campaign", "UFO", "Kethrani campaign mission 2.")
    );

    public record HardwareSeed(
            String nickname,
            String cpu,
            String gpu,
            int ramMb,
            String displays,
            int cpuRank,
            int gpuRank,
            int ramRank,
            int displayRank
    ) {
    }

    public static final List<HardwareSeed> HARDWARE = List.of(
            new HardwareSeed("EagleOne", "Intel Core i7-12700K", "NVIDIA GeForce RTX 3070", 32768, "2560x1440", 2, 3, 3, 3),
            new HardwareSeed("DragonFire", "AMD Ryzen 5 5600X", "AMD Radeon RX 6600", 16384, "1920x1080", 4, 5, 5, 6),
            new HardwareSeed("SilentOrbit", "Intel Core i9-13900K", "NVIDIA GeForce RTX 4080", 65536, "3840x2160", 1, 1, 1, 1),
            new HardwareSeed("BayRunner", "Intel Core i5-10400", "NVIDIA GeForce GTX 1660", 16384, "1920x1080", 6, 7, 5, 6),
            new HardwareSeed("AshLine", "AMD Ryzen 7 5800X3D", "NVIDIA GeForce RTX 3080", 32768, "2560x1440", 3, 2, 3, 3),
            new HardwareSeed("EventHorizon", "AMD Ryzen 9 7950X", "NVIDIA GeForce RTX 4090", 65536, "3840x2160,1920x1080", 1, 1, 1, 1),
            new HardwareSeed("WorkStation", "Intel Xeon E5-1650", "AMD Radeon RX 5600 XT", 32768, "1920x1080", 2, 3, 3, 4),
            new HardwareSeed("NewPilot", "Intel Core i3-10100", "NVIDIA GeForce GTX 1050", 8192, "1920x1080", 8, 9, 8, 6)
    );

    private SeedCatalog() {
    }
}
