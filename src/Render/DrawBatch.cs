using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.Render;

/// <summary>
///     Default GPU state for every player-facing world / HUD sprite pass.
///     LinearClamp is the only sampler — PointClamp makes scaled trees, units, and tiles stair-step.
///     PNGs are straight alpha, so the default blend is NonPremultiplied.
/// </summary>
public static class DrawBatch {
    public static readonly SamplerState Sampler = SamplerState.LinearClamp;

    public static void Begin(SpriteBatch spriteBatch, BlendState? blend = null, Matrix? transform = null, Effect? effect = null) {
        spriteBatch.Begin(
            SpriteSortMode.Deferred,
            blend ?? BlendState.NonPremultiplied,
            Sampler,
            DepthStencilState.None,
            RasterizerState.CullNone,
            effect,
            transform ?? Matrix.Identity);
    }
}
