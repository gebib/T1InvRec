using System.Security.Cryptography;
using System.Text;

namespace T1InvRec.Data.Hashing;

/// <summary>
///     Canonical SHA-256 of the data pack (Data JSON + Maps). Same files ⇒ same hash on every machine.
/// </summary>
public sealed class DataHashService {
    public string Compute(string contentRoot) {
        using var sha = SHA256.Create();
        foreach (var file in EnumeratePackFiles(contentRoot).OrderBy(f => f.Relative, StringComparer.Ordinal)) {
            var chunk = Encoding.UTF8.GetBytes(file.Relative + "\n" + NormalizeText(File.ReadAllText(file.FullPath)) + "\n");
            sha.TransformBlock(chunk, 0, chunk.Length, null, 0);
        }

        sha.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
    }

    internal static IEnumerable<(string Relative, string FullPath)> EnumeratePackFiles(string contentRoot) {
        var data = Path.Combine(contentRoot, "Data");
        var maps = Path.Combine(contentRoot, "Maps");
        foreach (var path in Directory.EnumerateFiles(data, "*.json", SearchOption.AllDirectories)) {
            yield return (ToRelative(contentRoot, path), path);
        }

        if (Directory.Exists(maps)) {
            foreach (var path in Directory.EnumerateFiles(maps, "*.map", SearchOption.AllDirectories)) {
                yield return (ToRelative(contentRoot, path), path);
            }
        }
    }

    private static string ToRelative(string contentRoot, string fullPath) {
        return Path.GetRelativePath(contentRoot, fullPath).Replace('\\', '/');
    }

    internal static string NormalizeText(string text) {
        if (text.Length > 0 && text[0] == '\uFEFF') {
            text = text[1..];
        }

        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }
}
