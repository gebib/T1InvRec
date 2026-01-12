using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Campaign;

/// <summary>
///     Story unlock flags that survive a restart. Full save games wait until PT-14.
/// </summary>
public sealed class CampaignFlags {
    public bool UnlockAll { get; set; }
    public bool NaafM1 { get; set; }
    public bool NaafM2 { get; set; }
    public bool AcfM1 { get; set; }
    public bool AcfM2 { get; set; }
    public bool UfoM1 { get; set; }
    public bool UfoM2 { get; set; }
    public bool SpeedrunOptIn { get; set; }
    public bool UnlockSpeedrun { get; set; }

    public bool Won(FactionId faction, int missionIndex) {
        return (faction, missionIndex) switch {
            (FactionId.NAAF, 1) => NaafM1,
            (FactionId.NAAF, 2) => NaafM2,
            (FactionId.ACF, 1) => AcfM1,
            (FactionId.ACF, 2) => AcfM2,
            (FactionId.UFO_Kethrani, 1) => UfoM1,
            (FactionId.UFO_Kethrani, 2) => UfoM2,
            _ => false
        };
    }

    public void MarkWon(FactionId faction, int missionIndex) {
        switch (faction, missionIndex) {
            case (FactionId.NAAF, 1):
                NaafM1 = true;
                break;
            case (FactionId.NAAF, 2):
                NaafM1 = true;
                NaafM2 = true;
                break;
            case (FactionId.ACF, 1):
                AcfM1 = true;
                break;
            case (FactionId.ACF, 2):
                AcfM1 = true;
                AcfM2 = true;
                break;
            case (FactionId.UFO_Kethrani, 1):
                UfoM1 = true;
                break;
            case (FactionId.UFO_Kethrani, 2):
                UfoM1 = true;
                UfoM2 = true;
                break;
        }
    }

    public CampaignFlags Clone() {
        return new CampaignFlags {
            UnlockAll = UnlockAll,
            NaafM1 = NaafM1,
            NaafM2 = NaafM2,
            AcfM1 = AcfM1,
            AcfM2 = AcfM2,
            UfoM1 = UfoM1,
            UfoM2 = UfoM2,
            SpeedrunOptIn = SpeedrunOptIn,
            UnlockSpeedrun = UnlockSpeedrun
        };
    }
}
