using Microsoft.Xna.Framework;
using T1InvRec.Render.Camera;

namespace T1InvRec.Render.Selection;

/*
 * File: src/Render/Selection/MinimapSpace.cs
 *
 * Letterbox the scrollable map rectangle into the HUD minimap so the
 * camera frame keeps the same aspect as the game window.
 */

/// <summary>Map-screen ↔ minimap pixel mapping (preserves map aspect).</summary>
public readonly struct MinimapSpace {
    public Rectangle Dest { get; init; }
    public Rectangle Fitted { get; init; }
    public Vector2 MapMin { get; init; }
    public Vector2 MapMax { get; init; }

    public static MinimapSpace From(Rectangle dest, int mapWidth, int mapHeight, bool panUnbound = false) {
        return From(dest, IsometricCamera.CameraPanBounds(mapWidth, mapHeight, panUnbound));
    }

    public static MinimapSpace From(Rectangle dest, (Vector2 Min, Vector2 Max) bounds) {
        var mw = Math.Max(1f, bounds.Max.X - bounds.Min.X);
        var mh = Math.Max(1f, bounds.Max.Y - bounds.Min.Y);
        var scale = Math.Min(dest.Width / mw, dest.Height / mh);
        var w = Math.Max(1, (int)MathF.Round(mw * scale));
        var h = Math.Max(1, (int)MathF.Round(mh * scale));
        return new MinimapSpace {
            Dest = dest,
            Fitted = new Rectangle(
                dest.X + (dest.Width - w) / 2,
                dest.Y + (dest.Height - h) / 2,
                w,
                h),
            MapMin = bounds.Min,
            MapMax = bounds.Max
        };
    }

    public Vector2 ToMinimap(Vector2 mapScreen) {
        var span = MapMax - MapMin;
        var u = span.X <= 0 ? 0 : (mapScreen.X - MapMin.X) / span.X;
        var v = span.Y <= 0 ? 0 : (mapScreen.Y - MapMin.Y) / span.Y;
        return new Vector2(Fitted.X + u * Fitted.Width, Fitted.Y + v * Fitted.Height);
    }

    public Vector2 ToMapScreen(float destU, float destV) {
        var px = Dest.X + destU * Dest.Width;
        var py = Dest.Y + destV * Dest.Height;
        var u = Fitted.Width <= 0 ? 0 : (px - Fitted.X) / (float)Fitted.Width;
        var v = Fitted.Height <= 0 ? 0 : (py - Fitted.Y) / (float)Fitted.Height;
        u = Math.Clamp(u, 0f, 1f);
        v = Math.Clamp(v, 0f, 1f);
        return new Vector2(
            MapMin.X + u * (MapMax.X - MapMin.X),
            MapMin.Y + v * (MapMax.Y - MapMin.Y));
    }

    public (int TileX, int TileY) TileAt(float destU, float destV) {
        var map = ToMapScreen(destU, destV);
        var tile = IsometricCamera.ScreenPointToTileF(map.X, map.Y);
        return ((int)MathF.Floor(tile.X), (int)MathF.Floor(tile.Y));
    }
}
