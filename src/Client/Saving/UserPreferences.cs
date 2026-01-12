using T1InvRec.Data.Prefs;

namespace T1InvRec.Client.Saving;

/// <summary>Compatibility alias — prefs now live on <see cref="UserPreferencesStore" />.</summary>
public sealed class UserPreferences {
    public string SelectedLocale {
        get => Prefs.Locale;
        set => Prefs.Locale = value;
    }

    public UserPrefs Prefs { get; set; } = new();
}
