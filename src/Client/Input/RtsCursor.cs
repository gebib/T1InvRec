using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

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

    public void Draw(SpriteBatch batch, IReadOnlyDictionary<string, Texture2D> textures) {
        var mouse = Mouse.GetState();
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
