using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     SpriteBatch wrapper for the 1920×1080 UI pass.
///     LinearClamp is required so coverage-AA font atlases (Orbitron / Source Code Pro) stay sharp.
///     1×1 pixel fills and integer-snapped borders stay razor-edged under linear sampling.
///     Native-resolution photographs use a separate PointClamp begin/end.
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
