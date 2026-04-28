using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     SpriteBatch wrapper for the 1920×1080 UI pass.
///     LinearClamp is the player-facing sampler for menus, HUD, world sprites, and tiles.
///     Coverage-AA font atlases stay sharp; 1×1 pixel fills stay razor-edged.
/// </summary>
public static class UiBatch {
    public static readonly SamplerState Sampler = SamplerState.LinearClamp;

    public static void Begin(SpriteBatch spriteBatch, Matrix transform, Effect? effect = null) {
        spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            Sampler,
            DepthStencilState.None,
            RasterizerState.CullNone,
            effect,
            transform);
    }

    public static void End(SpriteBatch spriteBatch) {
        spriteBatch.End();
    }
}
