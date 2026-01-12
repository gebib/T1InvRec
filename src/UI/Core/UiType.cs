namespace T1InvRec.UI.Core;

/// <summary>
///     Orbitron metrics. Change the numbers here; every <see cref="UiTypeface"/> draw/measure
///     and named widget scale reads them.
///     Defaults match the Figma lobby (chat sample: Bold 14 / line 23 / letter-spacing 10%).
/// </summary>
public static class UiType {
    /// <summary>Figma chat sample size. Captions and clamped small scales land here.</summary>
    public const float SampleSize = 14f;

    /// <summary>Figma chat sample line height at <see cref="SampleSize"/>.</summary>
    public const float SampleLineHeight = 23f;

    /// <summary>
    ///     Pixel size at scale 1.0. Screen calls pass a scale relative to this.
    ///     24px is a typical UI title; buttons use <see cref="Label"/>.
    /// </summary>
    public const float ReferenceSize = 24f;

    /// <summary>Never rasterize below the Figma chat size — Orbitron falls apart smaller.</summary>
    public const int MinPixels = (int)SampleSize;

    public const int MaxPixels = 72;

    /// <summary>
    ///     Extra letter-spacing as a fraction of raster size. Figma's "Letter spacing 10%" is 0.10em
    ///     (10% of font size, ~1.4px at 14px).
    /// </summary>
    public const float TrackingEm = 0.10f;

    /// <summary>
    ///     Line box as a multiple of raster size. Figma chat is 23 / 14 ≈ 1.64.
    /// </summary>
    public const float LineHeightEm = SampleLineHeight / SampleSize;

    /// <summary>Named scales relative to <see cref="ReferenceSize"/>. Every player-facing string uses one of these (Bold + 10% tracking + 23/14 leading at that size).</summary>
    public const float Caption = SampleSize / ReferenceSize; // 14px — Figma chat / lists

    public const float Small = 16f / ReferenceSize; // 16px

    public const float Body = 18f / ReferenceSize; // 18px

    public const float Callout = 20f / ReferenceSize; // 20px — section headers

    public const float Label = 1f; // 24px — primary buttons

    public const float Title = 28f / ReferenceSize; // 28px

    public const float Display = 32f / ReferenceSize; // 32px
}
