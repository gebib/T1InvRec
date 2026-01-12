using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Campaign;

/// <summary>
///     GDD story locks. <see cref="CampaignFlags.UnlockAll" /> (debug <c>unlock-campaigns</c>) bypasses them.
///     NAAF is always playable. ACF unlocks after the NAAF campaign. UFO unlocks after the ACF campaign.
///     Mission 2 of a faction waits until that faction's mission 1 is won.
/// </summary>
public static class CampaignLocks {
    public static readonly FactionId[] PlayableEmblems = [
        FactionId.NAAF,
        FactionId.ACF,
        FactionId.UFO_Kethrani
    ];

    public static bool FactionUnlocked(CampaignFlags flags, FactionId faction) {
        if (flags.UnlockAll) {
            return true;
        }

        return faction switch {
            FactionId.NAAF => true,
            FactionId.ACF => flags.Won(FactionId.NAAF, 2),
            FactionId.UFO_Kethrani => flags.Won(FactionId.ACF, 2),
            _ => false
        };
    }

    public static bool MissionUnlocked(CampaignFlags flags, FactionId faction, int missionIndex) {
        if (!FactionUnlocked(flags, faction)) {
            return false;
        }

        if (missionIndex <= 1) {
            return true;
        }

        return flags.UnlockAll || flags.Won(faction, missionIndex - 1);
    }

    public static bool CampaignComplete(CampaignFlags flags, FactionId faction) {
        return flags.Won(faction, 2);
    }

    public static bool SpeedrunUnlocked(CampaignFlags flags) {
        return flags.UnlockAll
               || flags.UnlockSpeedrun
               || flags.Won(FactionId.NAAF, 1)
               || flags.Won(FactionId.ACF, 1)
               || flags.Won(FactionId.UFO_Kethrani, 1);
    }

    public static int CompletionPercent(CampaignFlags flags) {
        var won = 0;
        foreach (var faction in PlayableEmblems) {
            if (flags.Won(faction, 1)) {
                won++;
            }

            if (flags.Won(faction, 2)) {
                won++;
            }
        }

        return (int)Math.Round(won * 100.0 / 6.0);
    }

    public static string EmblemAssetStem(FactionId faction) {
        return faction switch {
            FactionId.NAAF => "T_Emblem_NAAF",
            FactionId.ACF => "T_Emblem_ACF",
            FactionId.UFO_Kethrani => "T_Emblem_UFO",
            _ => "T_Emblem_NAAF"
        };
    }

    public static string NameKey(FactionId faction) {
        return faction switch {
            FactionId.NAAF => "faction.naaf.name",
            FactionId.ACF => "faction.acf.name",
            FactionId.UFO_Kethrani => "faction.ufo.name",
            _ => "faction.naaf.name"
        };
    }

    public static string FullNameKey(FactionId faction) {
        return faction switch {
            FactionId.NAAF => "faction.naaf.full",
            FactionId.ACF => "faction.acf.full",
            FactionId.UFO_Kethrani => "faction.ufo.full",
            _ => "faction.naaf.full"
        };
    }
}
