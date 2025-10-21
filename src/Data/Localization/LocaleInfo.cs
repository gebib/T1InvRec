namespace T1InvRec.Data.Localization;

/// <summary>
///     Describes a supported game locale for UI and player-facing text.
/// </summary>
public sealed class LocaleInfo {
    public required string Code { get; init; }
    public required string EnglishName { get; init; }
    public required string NativeName { get; init; }

    /// <summary>Short label for T1InvRec.UI buttons (must fit current bitmap font).</summary>
    public required string ButtonLabel { get; init; }

    public required string FlagEmoji { get; init; }
}
