using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace T1InvRec.Backend.Api;

/// <summary>
///     HTTP client for studio services (T1_Infrastructure in development, production host at ship).
///     Never hosts Sim. Unreachable backend must not prevent the game from opening.
/// </summary>
public sealed class BackendApiClient : IDisposable {
    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly HttpClient _http;

    public BackendApiClient(BackendSettings settings) {
        Settings = settings;
        BaseUrl = settings.BaseUrl.TrimEnd('/');
        _http = new HttpClient {
            BaseAddress = new Uri(BaseUrl + "/"),
            Timeout = TimeSpan.FromSeconds(Math.Max(1, settings.TimeoutSeconds))
        };
        _http.DefaultRequestHeaders.AcceptCharset.Add(new StringWithQualityHeaderValue("utf-8"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public BackendSettings Settings { get; }
    public string BaseUrl { get; }
    public BackendReachability Reachability { get; private set; } = BackendReachability.Unknown;
    public string? LastError { get; private set; }

    /// <summary>One-line status for menus / logs. Never throws.</summary>
    public string StatusLine => Reachability switch {
        BackendReachability.Connected => $"Studio services: connected  ({BaseUrl})",
        BackendReachability.Unreachable => $"Studio services: unreachable  ({BaseUrl}) — {LastError}",
        _ => $"Studio services: not probed yet  ({BaseUrl})"
    };

    public void Dispose() {
        _http.Dispose();
    }

    public static BackendApiClient FromConfig() {
        return new BackendApiClient(BackendConfigLoader.Load());
    }

    public async Task<bool> ProbeHealthAsync(CancellationToken cancellationToken = default) {
        try {
            using var response = await _http.GetAsync("v1/health", cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) {
                Reachability = BackendReachability.Unreachable;
                LastError = $"HTTP {(int)response.StatusCode}";
                return false;
            }

            Reachability = BackendReachability.Connected;
            LastError = null;
            return true;
        } catch (Exception ex) {
            Reachability = BackendReachability.Unreachable;
            LastError = ex.GetBaseException().Message;
            return false;
        }
    }

    public async Task<JsonElement?> GetJsonAsync(string relativeUrl, CancellationToken cancellationToken = default) {
        try {
            using var response = await _http.GetAsync(relativeUrl.TrimStart('/'), cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) {
                LastError = $"HTTP {(int)response.StatusCode} {relativeUrl}";
                return null;
            }

            return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken).ConfigureAwait(false);
        } catch (Exception ex) {
            LastError = ex.GetBaseException().Message;
            return null;
        }
    }

    public async Task<JsonElement?> PutJsonAsync(string relativeUrl, object body, CancellationToken cancellationToken = default) {
        try {
            using var response = await _http.PutAsJsonAsync(relativeUrl.TrimStart('/'), body, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) {
                LastError = $"HTTP {(int)response.StatusCode} {relativeUrl}";
                return null;
            }

            return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken).ConfigureAwait(false);
        } catch (Exception ex) {
            LastError = ex.GetBaseException().Message;
            return null;
        }
    }

    public async Task<JsonElement?> PostJsonAsync(string relativeUrl, object body, CancellationToken cancellationToken = default) {
        try {
            using var response = await _http.PostAsJsonAsync(relativeUrl.TrimStart('/'), body, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) {
                LastError = $"HTTP {(int)response.StatusCode} {relativeUrl}";
                return null;
            }

            return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken).ConfigureAwait(false);
        } catch (Exception ex) {
            LastError = ex.GetBaseException().Message;
            return null;
        }
    }
}
