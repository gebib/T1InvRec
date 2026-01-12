using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Recursive UI node. <see cref="LocalBounds"/> is always relative to the parent;
///     the root (no parent) is in 1920×1080 design space. Children arrays are pre-sized
///     so AddChild during screen setup is the only growth — per-frame Update/Draw does not allocate.
/// </summary>
public abstract class UiElement {
    private UiElement[] _children = [];
    private int _childCount;

    public bool Visible { get; set; } = true;
    public UiElement? Parent { get; private set; }
    public Rectangle LocalBounds { get; set; }
    public int ChildCount => _childCount;

    public Rectangle WorldBounds {
        get {
            if (Parent is null) {
                return LocalBounds;
            }

            var parent = Parent.WorldBounds;
            return new Rectangle(
                parent.X + LocalBounds.X,
                parent.Y + LocalBounds.Y,
                LocalBounds.Width,
                LocalBounds.Height);
        }
    }

    public void EnsureChildCapacity(int capacity) {
        if (_children.Length >= capacity) {
            return;
        }

        var next = Math.Max(capacity, _children.Length == 0 ? 8 : _children.Length * 2);
        Array.Resize(ref _children, next);
    }

    public void AddChild(UiElement child) {
        if (child.Parent is not null) {
            throw new InvalidOperationException("UI child already has a parent.");
        }

        EnsureChildCapacity(_childCount + 1);
        _children[_childCount++] = child;
        child.Parent = this;
    }

    public UiElement ChildAt(int index) {
        return _children[index];
    }

    public void ClearChildren() {
        for (var i = 0; i < _childCount; i++) {
            _children[i].Parent = null;
            _children[i] = null!;
        }

        _childCount = 0;
    }

    public void UpdateTree(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            return;
        }

        Update(context, input, previousInput);
        for (var i = 0; i < _childCount; i++) {
            _children[i].UpdateTree(context, input, previousInput);
        }
    }

    public void DrawTree(UiContext context) {
        if (!Visible) {
            return;
        }

        Draw(context);
        for (var i = 0; i < _childCount; i++) {
            _children[i].DrawTree(context);
        }
    }

    public abstract void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput);

    public abstract void Draw(UiContext context);
}
