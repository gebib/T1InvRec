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
}
