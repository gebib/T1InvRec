using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Input;

/*
 * File: src/Client/Input/RtsCursor.cs
 *
 * RA2-style custom cursor: select / move / attack / harvest / place / repair / sell.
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
    Sell
}

/// <summary>Draws the hardware-hidden cursor from atlas keys.</summary>
public sealed class RtsCursor {
    public RtsCursorKind Kind { get; set; } = RtsCursorKind.Default;

    public string? PlaceSpriteKey { get; set; }

    public void Draw(SpriteBatch batch, IReadOnlyDictionary<string, Texture2D> textures) {
        var mouse = DeviceInput.Mouse();
        if (Kind is RtsCursorKind.Place or RtsCursorKind.No
            && PlaceSpriteKey is not null
            && textures.TryGetValue(PlaceSpriteKey, out var building)) {
            var w = Math.Max(24, building.Width);
            var h = Math.Max(24, building.Height);
            var dest = new Rectangle(mouse.X - w / 2, mouse.Y - h + 8, w, h);
            batch.Draw(building, dest, Kind == RtsCursorKind.Place ? new Color(180, 255, 180, 220) : new Color(255, 80, 80, 200));
        }

        var key = "cursor_" + Kind.ToString().ToLowerInvariant();
        if (!textures.TryGetValue(key, out var tex)) {
            textures.TryGetValue("cursor_default", out tex);
        }

        if (tex is null) {
            return;
        }

        batch.Draw(tex, new Vector2(mouse.X, mouse.Y), Color.White);
    }
}
