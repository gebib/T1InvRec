using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/*
 * File: src/UI/Core/UiHoverSfx.cs
 *
 * Menu hover tick plays once per control until a different control is hovered.
 * Leaving empty space and returning to the same control does not replay.
 * A click or screen change holds the tick until the pointer moves (so a new
 * screen's button under a still cursor does not chirp after the click).
 */

/// <summary>Latches the last hover-tick identity so re-entering the same item is silent.</summary>
public sealed class UiHoverSfx {
    private object? _latched;
    private bool _holdUntilMove;
    private Point _holdAt;

    public bool ShouldPlay(object? identity) => ShouldPlay(identity, default);

    public bool ShouldPlay(object? identity, Point pointer) {
        if (_holdUntilMove) {
            var dist = Math.Abs(pointer.X - _holdAt.X) + Math.Abs(pointer.Y - _holdAt.Y);
            if (dist < UiNav.PointerArmPixels) {
                return false;
            }

            _holdUntilMove = false;
        }

        if (identity is null || Equals(_latched, identity)) {
            return false;
        }

        _latched = identity;
        return true;
    }

    public void SuppressUntilPointerMoves(Point pointer) {
        _holdUntilMove = true;
        _holdAt = pointer;
    }

    public void Reset() {
        _latched = null;
        _holdUntilMove = false;
    }
}
