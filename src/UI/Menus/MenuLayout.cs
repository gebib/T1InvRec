using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Menus;

public static class MenuLayout {
    public static Rectangle CenterColumn(int y, int width = UiTheme.ButtonWidth, int height = UiTheme.ButtonHeight) {
        return new Rectangle((UiContext.DesignWidth - width) / 2, y, width, height);
    }

    public static Rectangle MainButtons(int index) {
        var width = UiTheme.AtlasButtonWidth;
        var height = UiTheme.AtlasButtonHeight;
        var x = (UiContext.DesignWidth - width) / 2;
        var y = 620 + index * (height + UiTheme.ButtonGap);
        return new Rectangle(x, y, width, height);
    }

    public static int FooterButtonY(int height = 48) {
        return UiContext.DesignHeight - UiTheme.FooterHeight - height - 16;
    }

    public static void Wire(UiButton button, string text, string hint, Action click) {
        button.Text = text;
        button.Hint = hint;
        button.Clicked += click;
    }

    public static void UpdateAll(IEnumerable<UiElement> elements, UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        foreach (var element in elements) {
            element.Update(context, input, previous);
        }
    }

    public static void DrawAll(IEnumerable<UiElement> elements, UiContext context) {
        foreach (var element in elements) {
            element.Draw(context);
        }
    }
}
