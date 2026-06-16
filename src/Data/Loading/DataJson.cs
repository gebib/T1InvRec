using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace T1InvRec.Data.Loading;

internal static class DataJson {
    public static readonly JsonSerializerOptions Options = new() {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static T Required<T>(string path) {
        var json = File.ReadAllText(path, Encoding.UTF8);
        var value = JsonSerializer.Deserialize<T>(json, Options);
        if (value is null) {
            throw new InvalidDataException($"Failed to deserialize {path}");
        }

        return value;
    }
}
