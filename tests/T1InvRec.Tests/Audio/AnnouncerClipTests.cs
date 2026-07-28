using T1InvRec.Audio;
using T1InvRec.Data.Enums;

namespace T1InvRec.Tests.Audio;

public sealed class AnnouncerClipTests {
    [Fact]
    public void DetectedClip_UsesLocalFactionVoice() {
        Assert.Equal("sw_detected_tempest_naaf", AudioManager.DetectedClip("sw_detected_tempest", FactionId.NAAF));
        Assert.Equal("sw_detected_tsar_acf", AudioManager.DetectedClip("sw_detected_tsar", FactionId.ACF));
        Assert.Equal(
            "sw_detected_horizon_ufo",
            AudioManager.DetectedClip("sw_detected_horizon", FactionId.UFO_Kethrani));
        Assert.Equal(
            "construction_complete",
            AudioManager.DetectedClip("sw_detected_tempest", FactionId.NAAF, _ => false));
    }

    [Fact]
    public void TrainingAndInsufficientFunds_AreOrderAcks_ReadyLinesAreNot() {
        Assert.True(AudioManager.IsOrderAck("training"));
        Assert.True(AudioManager.IsOrderAck("not_enough_resources"));
        Assert.False(AudioManager.IsOrderAck("unit_ready"));
        Assert.False(AudioManager.IsOrderAck("construction_complete"));
        Assert.False(AudioManager.IsOrderAck("battle_control_online"));
    }
}
