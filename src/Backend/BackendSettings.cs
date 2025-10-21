using System.Text.Json.Serialization;

namespace T1InvRec.Backend;

/// <summary>
///     Where the game looks for studio HTTP services. Same shape for T1_Infrastructure (dev) and production.
/// </summary>
public sealed class BackendSettings {
    [JsonPropertyName("BaseUrl")] public string BaseUrl { get; set; } = "http://127.0.0.1:5055";

    [JsonPropertyName("TimeoutSeconds")] public int TimeoutSeconds { get; set; } = 3;
}
