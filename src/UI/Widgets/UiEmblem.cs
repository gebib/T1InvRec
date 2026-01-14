using Microsoft.Xna.Framework;
using T1InvRec.Data.Enums;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Faction emblem with locked / hover / selected states. Hover uses an orange breathing glow;
///     a click uses the faction color. Locked art stays hoverable.
/// </summary>
public sealed class UiEmblem : IUiFocusTarget {
    public Rectangle Bounds { get; set; }
    public FactionId Faction { get; set; }
    public bool Locked { get; set; }
    public bool Complete { get; set; }
    public bool Selected { get; set; }
    public bool Hovered { get; private set; }
    public bool Focused { get; set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Bounds.Width > 0;
    public bool CaptureHorizontalArrows => false;

    public void Update(UiInputSnapshot input) {
        Hovered = Bounds.Contains(input.DesignPosition);
    }

    public bool Clicked(UiInputSnapshot input, UiInputSnapshot previous) {
        return Hovered && input.PrimaryPressed(previous);
    }

    public bool Activated(UiInputSnapshot input, UiInputSnapshot previous) {
        return Clicked(input, previous) || Focused && input.ActivatePressed(previous);
    }

    public void Draw(UiContext context) {
        var tex = context.MenuContent?.Emblem(Faction, Locked, Complete);
        if (tex is not null) {
            context.SpriteBatch.Draw(tex, Bounds, Color.White);
        } else {
            UiDraw.Panel(context, Bounds, UiTheme.PanelSolid, UiTheme.Border);
            UiDraw.TextCentered(context, Faction.ToString(), Bounds, UiTheme.Text, UiType.Body);
        }

        if (Locked && context.MenuContent?.TryGet("lockedLock", out var pad) == true) {
            context.SpriteBatch.Draw(pad, new Rectangle(Bounds.Right - 56, Bounds.Bottom - 56, 48, 48), Color.White);
        } else if (Locked) {
            UiDraw.Padlock(context, new Rectangle(Bounds.Right - 48, Bounds.Bottom - 48, 32, 36), UiTheme.Red);
        }

        if (Hovered || Focused) {
            UiDraw.BreathingGlow(context, UiDraw.Inflate(Bounds, 10, 10), UiTheme.Orange, context.MenuTime);
            UiDraw.CornerBrackets(context, UiDraw.Inflate(Bounds, 12, 12), UiTheme.Orange, 28, 3);
        } else if (Selected) {
            UiDraw.GlowBorder(context, UiDraw.Inflate(Bounds, 8, 8), FactionGlow(Faction), 3);
        }
    }

    public static Color FactionGlow(FactionId faction) {
        return faction switch {
            FactionId.NAAF => UiTheme.Naaf,
            FactionId.ACF => UiTheme.Acf,
            _ => UiTheme.Kethrani
        };
    }

    public static Rectangle RowBounds(int index, int y = 280, int size = 280, int gap = 80) {
        var start = (UiContext.DesignWidth - (size * 3 + gap * 2)) / 2;
        return new Rectangle(start + index * (size + gap), y, size, size);
    }
}
