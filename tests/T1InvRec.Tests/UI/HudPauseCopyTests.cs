using T1InvRec.UI.HUD;
using T1InvRec.UI.Localization;

namespace T1InvRec.Tests.UI;

public sealed class HudPauseCopyTests {
    [Fact]
    public void Resolve_StandbyWinsOverLowPower() {
        Assert.Equal(HudPauseKind.Standby, HudPauseCopy.Resolve(standby: true, stalled: true, lowPower: true, noFund: true));
    }

    [Fact]
    public void Resolve_IdleCameo_HasNoBanner() {
        Assert.Equal(HudPauseKind.None, HudPauseCopy.Resolve(standby: false, stalled: false, lowPower: true, noFund: true));
    }

    [Fact]
    public void Resolve_ChargingOrProducing_LowPower() {
        Assert.Equal(HudPauseKind.LowPower, HudPauseCopy.Resolve(standby: false, stalled: true, lowPower: true, noFund: false));
    }

    [Fact]
    public void Resolve_StalledNoFund_WhenPowerIsFine() {
        Assert.Equal(HudPauseKind.NoFund, HudPauseCopy.Resolve(standby: false, stalled: true, lowPower: false, noFund: true));
    }

    [Fact]
    public void Resolve_LowPowerBeatsNoFund() {
        Assert.Equal(HudPauseKind.LowPower, HudPauseCopy.Resolve(standby: false, stalled: true, lowPower: true, noFund: true));
    }

    [Fact]
    public void Banner_UsesPausedLowPowerCopy() {
        var text = HudPauseCopy.Banner(HudPauseKind.LowPower);
        Assert.Contains("Paused!", text, StringComparison.Ordinal);
        Assert.Contains("Low power", text, StringComparison.Ordinal);
        Assert.Equal("Paused!\nNo fund", HudPauseCopy.Banner(HudPauseKind.NoFund));
        Assert.Equal(UiLocalizationBridge.Get("ui.hud.standby"), HudPauseCopy.Banner(HudPauseKind.Standby));
        Assert.Null(HudPauseCopy.Banner(HudPauseKind.None));
    }
}
