namespace T1InvRec.UI.HUD;

/// <summary>
///     Live tail until the player scrolls or selects, then freeze until they hit the bottom
///     or sit idle for <see cref="ResumeAfterSeconds"/>.
/// </summary>
public sealed class ChatFeedFollow {
    public const float ResumeAfterSeconds = 60f;

    private float _lastInteract = float.NaN;

    public bool Pinned { get; private set; }

    public static int LiveStart(int lineCount, int visible) {
        return Math.Max(0, lineCount - Math.Max(1, visible));
    }

    public int Apply(int viewStart, int lineCount, int visible, bool interacted, bool hold, float now) {
        var live = LiveStart(lineCount, visible);
        viewStart = Math.Clamp(viewStart, 0, live);
        if (interacted) {
            _lastInteract = now;
            Pinned = viewStart < live || hold;
        }

        if (Pinned && !float.IsNaN(_lastInteract) && now - _lastInteract >= ResumeAfterSeconds) {
            Pinned = false;
        }

        return Pinned ? viewStart : live;
    }

    public void Reset() {
        Pinned = false;
        _lastInteract = float.NaN;
    }
}
