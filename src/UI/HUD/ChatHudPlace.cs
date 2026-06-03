using T1InvRec.UI.Core;

namespace T1InvRec.UI.HUD;

/// <summary>
///     Bottom-left of the world pane (left of the RA2 sidebar), in viewport pixels.
///     Grows with HUD <c>uiScale</c> and follows window resize.
/// </summary>
public static class ChatHudPlace {
    public const int MinWidthDesign = 360;
    public const int TabHeightDesign = 26;

    public static int Px(int design, float uiScale) {
        return Math.Max(1, (int)MathF.Round(design * Math.Max(0.5f, uiScale)));
    }

    public static int WorldWidth(int viewWidth, int sidebarWidth) {
        return Math.Max(64, viewWidth - Math.Max(0, sidebarWidth));
    }

    public static int Pad(float uiScale) {
        return Px(InGameChatController.BoxLeft, uiScale);
    }

    public static int Width(int viewWidth, int sidebarWidth, float uiScale) {
        var world = WorldWidth(viewWidth, sidebarWidth);
        var pad = Pad(uiScale);
        var min = Px(MinWidthDesign, uiScale);
        var want = (int)MathF.Round(world * InGameChatController.WidthOfScreen);
        return Math.Clamp(want, min, Math.Max(min, world - pad * 2));
    }

    public static int FieldHeight(float uiScale) {
        return Px(UiTheme.TextFieldHeight, uiScale);
    }

    public static float TypeScale(float uiScale) {
        return UiType.Caption * Math.Max(0.5f, uiScale);
    }
}
