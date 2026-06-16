using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Chat;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Catalog sprites for chat. Untinted; fade is premul alpha only.
/// </summary>
public sealed class UiChatSmileys : IDisposable {
    public const string AtlasRelativePath = "UI/ChatSmileys/atlas.json";

    private readonly string _contentRoot;
    private UiAtlas? _atlas;
    private bool _tried;

    public UiChatSmileys(string contentRoot) {
        _contentRoot = contentRoot;
        ChatSmileyCatalog.Load(contentRoot);
    }

    public bool Contains(string glyph) {
        return ChatSmileyCatalog.Current.TryGetByGlyph(glyph, out _);
    }

    public float Measure(string glyph, int px) {
        return Contains(glyph) ? Math.Max(1, px) : 0f;
    }

    public bool TryDraw(SpriteBatch spriteBatch, string glyph, Vector2 position, int px, byte alpha) {
        if (px < 1 || alpha == 0 || !ChatSmileyCatalog.Current.TryGetByGlyph(glyph, out var item)) {
            return false;
        }

        var atlas = Atlas(spriteBatch.GraphicsDevice);
        if (atlas?.Texture is null || !atlas.TryGet(item.Id, out var frame)) {
            return false;
        }

        var dest = new Rectangle(
            (int)MathF.Round(position.X),
            (int)MathF.Round(position.Y),
            Math.Max(1, px),
            Math.Max(1, px));
        var tint = Color.White * (alpha / 255f);
        spriteBatch.Draw(atlas.Texture, dest, frame.Source, tint);
        return true;
    }

    public bool TryDrawId(SpriteBatch spriteBatch, string id, Rectangle dest, byte alpha = 255) {
        var atlas = Atlas(spriteBatch.GraphicsDevice);
        if (atlas?.Texture is null || !atlas.TryGet(id, out var frame)) {
            return false;
        }

        var tint = Color.White * (alpha / 255f);
        spriteBatch.Draw(atlas.Texture, UiSnap.Rect(dest), frame.Source, tint);
        return true;
    }

    private UiAtlas? Atlas(GraphicsDevice device) {
        if (_tried) {
            return _atlas;
        }

        _tried = true;
        var path = Path.Combine(_contentRoot, AtlasRelativePath.Replace('/', Path.DirectorySeparatorChar));
        _atlas = UiAtlas.Load(device, path);
        return _atlas;
    }

    public void Dispose() {
        _atlas?.Dispose();
        _atlas = null;
    }
}
