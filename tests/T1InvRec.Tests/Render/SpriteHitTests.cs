using Microsoft.Xna.Framework;
using T1InvRec.Render.Sprites;

namespace T1InvRec.Tests.Render;

public sealed class SpriteHitTests {
    [Fact]
    public void OpaqueAt_IgnoresTransparentPadding() {
        var alpha = new byte[16];
        alpha[5] = 255;
        var source = new Rectangle(0, 0, 4, 4);
        var origin = new Vector2(2, 4);
        var pos = new Vector2(100, 100);
        Assert.False(SpriteHitCache.OpaqueAt(alpha, 4, 4, source, pos, origin, 1f, 100, 100, flip: false));
        var dest = SpriteHitCache.DestRect(pos, origin, 4, 4, 1f);
        Assert.True(SpriteHitCache.OpaqueAt(alpha, 4, 4, source, pos, origin, 1f, dest.X + 1, dest.Y + 1, flip: false));
        Assert.False(SpriteHitCache.OpaqueAt(alpha, 4, 4, source, pos, origin, 1f, dest.X, dest.Y, flip: false));
    }

    [Fact]
    public void DestRect_PutsFeetOnWorldPosition() {
        var origin = WorldSprite.FootOrigin(128, 128);
        var dest = SpriteHitCache.DestRect(new Vector2(50, 80), origin, 128, 128, 1f);
        Assert.Equal(50 - 64, dest.X);
        Assert.Equal(80 - 120, dest.Y);
        Assert.Equal(128, dest.Width);
        Assert.Equal(128, dest.Height);
    }
}
