using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Input;

/*
 * File: src/Client/Input/RtsCursor.cs
 *
 * Custom mouse from the Pt1 cursor atlas. Pointers hot-spot on the tip;
 * command glyphs hot-spot in the centre.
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
    Pan,
    Deploy,
    Friendly,
    Box,
    Guard
}

/// <summary>Draws the hardware-hidden cursor from atlas keys.</summary>
public sealed class RtsCursor {
    public static readonly string[] TextureStems = [
        "default", "select", "move", "attack", "harvest", "no", "place", "repair", "sell",
        "pan", "deploy", "friendly", "box", "guard"
    ];

    public RtsCursorKind Kind { get; set; } = RtsCursorKind.Default;

    public string? PlaceSpriteKey { get; set; }

    /// <summary>HUD uiScale. Pointers stay readable without covering the map.</summary>
    public float Scale { get; set; } = 1f;

    public static bool IsPointer(RtsCursorKind kind) {
        return kind is RtsCursorKind.Default or RtsCursorKind.Select;
    }

    public static Point Hotspot(RtsCursorKind kind, int width, int height) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        return IsPointer(kind)
            ? new Point(2, 2)
            : new Point(w / 2, h / 2);
    }

    public void Draw(SpriteBatch batch, IReadOnlyDictionary<string, Texture2D> textures) {
        var key = "cursor_" + Kind.ToString().ToLowerInvariant();
        if (!textures.TryGetValue(key, out var tex)) {
            textures.TryGetValue("cursor_default", out tex);
        }

        if (tex is null) {
            return;
        }

        var mouse = DeviceInput.Mouse();
        var x = mouse.X;
        var y = mouse.Y;
        var hot = Hotspot(Kind, tex.Width, tex.Height);
        var scale = Math.Clamp(Scale, 0.9f, 1.4f);
        batch.Draw(
            tex,
            new Vector2(x, y),
            null,
            Color.White,
            0f,
            new Vector2(hot.X, hot.Y),
            scale,
            SpriteEffects.None,
            0f);
    }
}
