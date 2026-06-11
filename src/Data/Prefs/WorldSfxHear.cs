namespace T1InvRec.Data.Prefs;

/// <summary>
///     Camera-framed world SFX. Classic RTS: on-screen stays loud, off-screen
///     keeps playing across about a viewport and a half, then fades out.
///     Not a hard cut at the pixel edge.
/// </summary>
public static class WorldSfxHear {
    /// <summary>Gain at the frame edge (still nearly full).</summary>
    public const float EdgeGain = 0.92f;
    /// <summary>Half-screens past the frame before mute. 4 ≈ two viewports off-screen.</summary>
    public const float HearPastEdge = 4f;
    public const float MuteBelow = 0.02f;
    /// <summary>Far mix at mute distance. Low enough to stay “air,” not a telephone.</summary>
    public const float MaxMuffle = 0.38f;

    /// <summary>Box radius in half-screens: 0 center, 1 any frame edge, 3 one viewport past an edge.</summary>
    public static float HalfScreens(float screenX, float screenY, int viewportWidth, int viewportHeight) {
        if (viewportWidth <= 0 || viewportHeight <= 0) {
            return float.PositiveInfinity;
        }

        var dx = MathF.Abs(screenX - viewportWidth * 0.5f) / (viewportWidth * 0.5f);
        var dy = MathF.Abs(screenY - viewportHeight * 0.5f) / (viewportHeight * 0.5f);
        return MathF.Max(dx, dy);
    }

    public static float Gain(float screenX, float screenY, int viewportWidth, int viewportHeight) {
        var r = HalfScreens(screenX, screenY, viewportWidth, viewportHeight);
        if (float.IsInfinity(r)) {
            return 0f;
        }

        if (r <= 1f) {
            return 1f - (1f - EdgeGain) * r;
        }

        var outside = (r - 1f) / HearPastEdge;
        if (outside >= 1f) {
            return 0f;
        }

        var t = 1f - outside;
        return EdgeGain * t * t;
    }

    /// <summary>
    ///     0 at the look-at point, a hint at the frame edge, up to
    ///     <see cref="MaxMuffle"/> at mute distance. Air absorption, not a telephone.
    /// </summary>
    public static float Muffle(float screenX, float screenY, int viewportWidth, int viewportHeight) {
        var r = HalfScreens(screenX, screenY, viewportWidth, viewportHeight);
        if (float.IsInfinity(r)) {
            return MaxMuffle;
        }

        var t = Math.Clamp(r / (1f + HearPastEdge), 0f, 1f);
        return t * MaxMuffle;
    }

    public static bool InRange(float screenX, float screenY, int viewportWidth, int viewportHeight) {
        return Gain(screenX, screenY, viewportWidth, viewportHeight) >= MuteBelow;
    }

    /// <summary>Stereo pan. Frame edge is ~0.7, hard left/right only well off-screen.</summary>
    public static float Pan(float screenX, int viewportWidth) {
        if (viewportWidth <= 0) {
            return 0f;
        }

        var ndx = (screenX - viewportWidth * 0.5f) / (viewportWidth * 0.5f);
        return Math.Clamp(ndx * 0.7f, -1f, 1f);
    }
}
