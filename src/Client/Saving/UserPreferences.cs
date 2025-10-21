namespace T1InvRec.Client.Saving;

/// <summary>
///     Persisted player preferences (language, audio, graphics).
/// </summary>
public sealed class UserPreferences {
    /// <summary>BCP 47 locale code — see <c>LocaleCatalog</c> in T1InvRec.Data.</summary>
    public string SelectedLocale { get; set; } = "en";

    // TODO: Persist via settings save file per GDD and a3_GameArchitecture.md.
}
