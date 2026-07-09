using T1InvRec.UI.Localization;

namespace T1InvRec.UI.HUD;

public enum HudPauseKind {
    None,
    Standby,
    LowPower,
    NoFund
}

/// <summary>Sidebar cameo overlay copy for a stalled or held job.</summary>
public static class HudPauseCopy {
    public static HudPauseKind Resolve(bool standby, bool stalled, bool lowPower, bool noFund) {
        if (standby) {
            return HudPauseKind.Standby;
        }

        if (!stalled) {
            return HudPauseKind.None;
        }

        if (lowPower) {
            return HudPauseKind.LowPower;
        }

        if (noFund) {
            return HudPauseKind.NoFund;
        }

        return HudPauseKind.None;
    }

    public static string? Banner(HudPauseKind kind) {
        return kind switch {
            HudPauseKind.Standby => UiLocalizationBridge.Get("ui.hud.standby"),
            HudPauseKind.LowPower => UiLocalizationBridge.Get("ui.hud.paused_low_power"),
            HudPauseKind.NoFund => UiLocalizationBridge.Get("ui.hud.paused_no_fund"),
            _ => null
        };
    }
}
