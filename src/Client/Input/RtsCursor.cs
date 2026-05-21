using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Input;

/*
 * File: src/Client/Input/RtsCursor.cs
 *
 * RA2-style custom cursor: select / move / attack / harvest / place / repair / sell / pan.
 */

public enum RtsCursorKind {
    Default,
    Select,
    Move,
    Attack,
    Harvest,
    No,
    Place,
    Repair,
    Sell,
    Pan
}

/// <summary>Draws the hardware-hidden cursor from atlas keys.</summary>
public sealed class RtsCursor {
    public static readonly string[] TextureStems = [
        "default", "select", "move", "attack", "harvest", "no", "place", "repair", "sell", "pan"
    ];

    public RtsCursorKind Kind { get; set; } = RtsCursorKind.Default;

    public string? PlaceSpriteKey { get; set; }

    public static Point Hotspot(RtsCursorKind kind, int width, int height) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        return kind switch {
            RtsCursorKind.Default or RtsCursorKind.Select => new Point(Math.Max(1, w / 16), Math.Max(1, h / 16)),
            RtsCursorKind.Move => new Point(w / 2, (int)(h * 0.70f)),
            _ => new Point(w / 2, h / 2)
        };
    }

    public void Draw(SpriteBatch batch, IReadOnlyDictionary<string, Texture2D> textures) {
        var mouse = DeviceInput.Mouse();
        var key = "cursor_" + Kind.ToString().ToLowerInvariant();
        if (!textures.TryGetValue(key, out var tex)) {
            textures.TryGetValue("cursor_default", out tex);
        }

        if (tex is null) {
            return;
        }

        var hot = Hotspot(Kind, tex.Width, tex.Height);
        batch.Draw(tex, new Vector2(mouse.X - hot.X, mouse.Y - hot.Y), Color.White);
    }
}
