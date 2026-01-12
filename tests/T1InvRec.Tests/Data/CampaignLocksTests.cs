using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;

namespace T1InvRec.Tests.Data;

public sealed class CampaignLocksTests {
    [Fact]
    public void Naaf_IsUnlocked_ByDefault() {
        var flags = new CampaignFlags();
        Assert.True(CampaignLocks.FactionUnlocked(flags, FactionId.NAAF));
        Assert.False(CampaignLocks.FactionUnlocked(flags, FactionId.ACF));
        Assert.False(CampaignLocks.FactionUnlocked(flags, FactionId.UFO_Kethrani));
        Assert.True(CampaignLocks.MissionUnlocked(flags, FactionId.NAAF, 1));
        Assert.False(CampaignLocks.MissionUnlocked(flags, FactionId.NAAF, 2));
        Assert.False(CampaignLocks.SpeedrunUnlocked(flags));
        Assert.Equal(0, CampaignLocks.CompletionPercent(flags));
    }

    [Fact]
    public void Story_UnlocksNextFactionAfterCampaignComplete() {
        var flags = new CampaignFlags();
        flags.MarkWon(FactionId.NAAF, 2);
        Assert.True(CampaignLocks.FactionUnlocked(flags, FactionId.ACF));
        Assert.False(CampaignLocks.FactionUnlocked(flags, FactionId.UFO_Kethrani));
        Assert.True(CampaignLocks.MissionUnlocked(flags, FactionId.NAAF, 2));
        Assert.True(CampaignLocks.SpeedrunUnlocked(flags));
        Assert.Equal(33, CampaignLocks.CompletionPercent(flags));

        flags.MarkWon(FactionId.ACF, 2);
        Assert.True(CampaignLocks.FactionUnlocked(flags, FactionId.UFO_Kethrani));
        Assert.True(CampaignLocks.CampaignComplete(flags, FactionId.ACF));
    }

    [Fact]
    public void UnlockAll_BypassesStoryLocks() {
        var flags = new CampaignFlags { UnlockAll = true };
        Assert.True(CampaignLocks.FactionUnlocked(flags, FactionId.UFO_Kethrani));
        Assert.True(CampaignLocks.MissionUnlocked(flags, FactionId.ACF, 2));
        Assert.True(CampaignLocks.SpeedrunUnlocked(flags));
    }

    [Fact]
    public void PlayableEmblems_AreThreeFactions() {
        Assert.Equal(3, CampaignLocks.PlayableEmblems.Length);
        Assert.DoesNotContain(FactionId.Common, CampaignLocks.PlayableEmblems);
    }
}
