using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

public sealed class AtlasFrame {
    public required string Name { get; init; }
    public required Rectangle Source { get; init; }
}

public sealed class UiAtlas : IDisposable {
    private readonly Dictionary<string, AtlasFrame> _frames = new(StringComparer.OrdinalIgnoreCase);

    public Texture2D? Texture { get; private set; }

    public bool TryGet(string name, out AtlasFrame frame) {
        return _frames.TryGetValue(name, out frame!);
    }

    public void Draw(SpriteBatch spriteBatch, string frameName, Rectangle dest, Color? color = null) {
        if (Texture is null || !_frames.TryGetValue(frameName, out var frame)) {
            return;
        }

        spriteBatch.Draw(Texture, UiSnap.Rect(dest), frame.Source, color ?? Color.White);
    }

    public static UiAtlas Load(GraphicsDevice device, string jsonPath) {
        var atlas = new UiAtlas();
        if (!File.Exists(jsonPath)) {
            return atlas;
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        var root = doc.RootElement;
        var image = root.TryGetProperty("image", out var imageEl) ? imageEl.GetString() ?? "" : "";
        var pngPath = Path.Combine(Path.GetDirectoryName(jsonPath)!, image);
        if (File.Exists(pngPath)) {
            atlas.Texture = Texture2D.FromFile(device, pngPath);
        }

        if (!root.TryGetProperty("frames", out var frames)) {
            return atlas;
        }

        foreach (var property in frames.EnumerateObject()) {
            var f = property.Value;
            atlas._frames[property.Name] = new AtlasFrame {
                Name = property.Name,
                Source = new Rectangle(
                    f.GetProperty("x").GetInt32(),
                    f.GetProperty("y").GetInt32(),
                    f.GetProperty("w").GetInt32(),
                    f.GetProperty("h").GetInt32())
            };
        }

        return atlas;
    }

    public void Dispose() {
        Texture?.Dispose();
    }
}
