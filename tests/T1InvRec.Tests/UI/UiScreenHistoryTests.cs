using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiScreenHistoryTests {
    [Fact]
    public void BackThenForward_RestoresTheLeftScreen() {
        var screens = new UiScreenManager();
        var root = new StubScreen("root");
        var child = new StubScreen("child");
        screens.SetScreen(root);
        screens.Push(child);
        Assert.Same(child, screens.ActiveScreen);
        Assert.True(screens.TryPop());
        Assert.Same(root, screens.ActiveScreen);
        Assert.True(screens.CanGoForward);
        Assert.True(screens.TryForward());
        Assert.Same(child, screens.ActiveScreen);
        Assert.False(screens.CanGoForward);
    }

    [Fact]
    public void NewPush_ClearsForward() {
        var screens = new UiScreenManager();
        screens.SetScreen(new StubScreen("root"));
        screens.Push(new StubScreen("a"));
        screens.TryPop();
        Assert.True(screens.CanGoForward);
        screens.Push(new StubScreen("b"));
        Assert.False(screens.CanGoForward);
        Assert.False(screens.TryForward());
    }

    [Fact]
    public void BackOnRoot_DoesNothing() {
        var screens = new UiScreenManager();
        var root = new StubScreen("root");
        screens.SetScreen(root);
        Assert.False(screens.TryPop());
        Assert.Same(root, screens.ActiveScreen);
    }

    [Fact]
    public void PushSameScreen_DoesNotDuplicate() {
        var screens = new UiScreenManager();
        var root = new StubScreen("root");
        var child = new StubScreen("child");
        screens.SetScreen(root);
        screens.Push(child);
        screens.Push(child);
        Assert.Same(child, screens.ActiveScreen);
        Assert.Equal(2, screens.Depth);
        Assert.True(screens.TryPop());
        Assert.Same(root, screens.ActiveScreen);
    }

    private sealed class StubScreen : UiScreen {
        public StubScreen(string name) {
            Name = name;
        }

        public string Name { get; }

        public override void OnEnter() {
        }

        public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        }

        public override void Draw(UiContext context) {
        }
    }
}
