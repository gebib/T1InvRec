using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Menus;

public enum MatchKind {
    Campaign,
    Skirmish,
    Speedrun,
    Lan,
    Custom,
    Quick,
    Replay
}

public enum MatchSlotKind {
    Closed,
    Open,
    Human,
    Ai
}

public enum VictoryCondition {
    Annihilation,
    CaptureHq,
    DestroyHq
}

public enum AiDifficulty {
    CannonFodder,
    FreshMeat,
    Competent,
    Dangerous,
    Ruthless,
    Unhinged,
    ExtinctionEvent
}

public static class AiDifficultyCatalog {
    public static IReadOnlyList<AiDifficulty> All { get; } = Enum.GetValues<AiDifficulty>();

    public static string NameKey(AiDifficulty difficulty) {
        return difficulty switch {
            AiDifficulty.CannonFodder => "ui.skirmish.difficulty.cannon_fodder",
            AiDifficulty.FreshMeat => "ui.skirmish.difficulty.fresh_meat",
            AiDifficulty.Competent => "ui.skirmish.difficulty.competent",
            AiDifficulty.Dangerous => "ui.skirmish.difficulty.dangerous",
            AiDifficulty.Ruthless => "ui.skirmish.difficulty.ruthless",
            AiDifficulty.Unhinged => "ui.skirmish.difficulty.unhinged",
            AiDifficulty.ExtinctionEvent => "ui.skirmish.difficulty.extinction_event",
            _ => "ui.skirmish.difficulty.competent"
        };
    }

    /// <summary>Player-column index for a non-host skirmish slot: 0 Open, 1..7 AI difficulties.</summary>
    public static int PlayerColumnIndex(MatchPlayerSlot slot) {
        if (slot.Kind != MatchSlotKind.Ai) {
            return 0;
        }

        return 1 + Math.Clamp((int)slot.Difficulty, 0, All.Count - 1);
    }

    public static void ApplyPlayerColumn(MatchPlayerSlot slot, int index) {
        if (index <= 0) {
            slot.Kind = MatchSlotKind.Open;
            return;
        }

        slot.Kind = MatchSlotKind.Ai;
        slot.Difficulty = (AiDifficulty)Math.Clamp(index - 1, 0, All.Count - 1);
    }

    /// <summary>Terminal / overlay level: 0 Cannon Fodder … 6 Extinction Event. 7 is the same as 6.</summary>
    public const int MaxLevel = 7;

    public static AiDifficulty FromLevel(int level) {
        return (AiDifficulty)Math.Clamp(level, 0, All.Count - 1);
    }

    public static int ClampLevel(int level) {
        return Math.Clamp(level, 0, MaxLevel);
    }

    public static bool TryParseLevel(string? token, out int level) {
        level = 0;
        if (string.IsNullOrWhiteSpace(token)
            || !int.TryParse(token.Trim(), out var parsed)
            || parsed < 0
            || parsed > MaxLevel) {
            return false;
        }

        level = parsed;
        return true;
    }

    public static string DisplayName(AiDifficulty difficulty) {
        return difficulty switch {
            AiDifficulty.CannonFodder => "Cannon Fodder",
            AiDifficulty.FreshMeat => "Fresh Meat",
            AiDifficulty.Competent => "Competent",
            AiDifficulty.Dangerous => "Dangerous",
            AiDifficulty.Ruthless => "Ruthless",
            AiDifficulty.Unhinged => "Unhinged",
            AiDifficulty.ExtinctionEvent => "Extinction Event",
            _ => "Competent"
        };
    }

    public static string DebugLabel(int level) {
        var clamped = ClampLevel(level);
        return clamped + " " + DisplayName(FromLevel(clamped));
    }

    /// <summary>Uses the stored level for this launch; when cycling, advances to the next difficulty.</summary>
    public static AiDifficulty TakeForLaunch(DebugRuntimeState runtime) {
        var ordinal = Math.Clamp(runtime.AutoSkirmishDifficulty, 0, All.Count - 1);
        var difficulty = (AiDifficulty)ordinal;
        if (runtime.AutoSkirmishCycleDifficulty) {
            runtime.AutoSkirmishDifficulty = (ordinal + 1) % All.Count;
        }

        return difficulty;
    }
}

public sealed class MatchPlayerSlot {
    public MatchSlotKind Kind { get; set; } = MatchSlotKind.Closed;
    public FactionId Faction { get; set; } = FactionId.NAAF;
    public int Team { get; set; } = 1;
    public int Position { get; set; }
    public int ColorIndex { get; set; }
    public AiDifficulty Difficulty { get; set; } = AiDifficulty.Competent;
    public bool Ready { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>
///     Setup recorded by skirmish / lobby screens. Starting the sim is PT-10.
/// </summary>
public sealed class MatchSetup {
    public const int MaxSlots = 8;

    public MatchKind Kind { get; set; } = MatchKind.Skirmish;
    public string MapId { get; set; } = SkirmishMapCatalog.DefaultId;
    public int PlayerSlots { get; set; } = MaxSlots;
    public string MissionId { get; set; } = "";
    public VictoryCondition Victory { get; set; } = VictoryCondition.Annihilation;
    public float GameSpeed { get; set; } = 1f;
    public bool FogOfWar { get; set; } = true;
    public bool Speedrun { get; set; }
    public string Privacy { get; set; } = "public";
    public List<MatchPlayerSlot> Slots { get; set; } = [];

    public static MatchSetup DefaultSkirmish() {
        var setup = new MatchSetup {
            Kind = MatchKind.Skirmish,
            MapId = SkirmishMapCatalog.DefaultId
        };
        setup.Slots.Add(new MatchPlayerSlot {
            Kind = MatchSlotKind.Human,
            Faction = FactionId.NAAF,
            Team = 1,
            Position = 0,
            ColorIndex = SlotPalette.DefaultIndex(FactionId.NAAF),
            Name = "Player"
        });
        setup.Slots.Add(new MatchPlayerSlot {
            Kind = MatchSlotKind.Ai,
            Faction = FactionId.ACF,
            Team = 2,
            Position = 1,
            ColorIndex = SlotPalette.DefaultIndex(FactionId.ACF),
            Difficulty = AiDifficulty.Competent,
            Name = "CPU"
        });
        SkirmishMapCatalog.Apply(setup, SkirmishMapCatalog.Default());
        return setup;
    }

    public void ResizeSlots(int playerSlots) {
        PlayerSlots = Math.Clamp(playerSlots, 2, MaxSlots);
        while (Slots.Count < PlayerSlots) {
            Slots.Add(new MatchPlayerSlot {
                Kind = MatchSlotKind.Open,
                Faction = FactionId.None,
                Team = 0,
                Position = -1,
                ColorIndex = -1
            });
        }

        if (Slots.Count > PlayerSlots) {
            Slots.RemoveRange(PlayerSlots, Slots.Count - PlayerSlots);
        }

        if (Slots.Count > 0) {
            Slots[0].Kind = MatchSlotKind.Human;
        }
    }

    public static MatchSetup Campaign(string missionId, string mapId, FactionId faction, bool speedrun) {
        var setup = DefaultSkirmish();
        setup.Kind = speedrun ? MatchKind.Speedrun : MatchKind.Campaign;
        setup.MissionId = missionId;
        setup.MapId = mapId;
        setup.Speedrun = speedrun;
        setup.Slots[0].Faction = faction;
        setup.Slots[1].Faction = OpponentOf(faction);
        return setup;
    }

    public static FactionId OpponentOf(FactionId faction) {
        return faction == FactionId.NAAF ? FactionId.ACF : FactionId.NAAF;
    }
}
