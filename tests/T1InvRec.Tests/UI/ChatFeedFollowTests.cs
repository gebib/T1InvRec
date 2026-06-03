using T1InvRec.UI.HUD;

namespace T1InvRec.Tests.UI;

public sealed class ChatFeedFollowTests {
    [Fact]
    public void Live_StaysOnNewest_WhenLinesArrive() {
        var follow = new ChatFeedFollow();
        Assert.Equal(5, follow.Apply(0, 10, 5, interacted: false, hold: false, now: 0f));
        Assert.Equal(8, follow.Apply(5, 13, 5, interacted: false, hold: false, now: 1f));
        Assert.False(follow.Pinned);
    }

    [Fact]
    public void ScrollUp_PinsUntilIdleMinute() {
        var follow = new ChatFeedFollow();
        Assert.Equal(3, follow.Apply(3, 20, 5, interacted: true, hold: false, now: 10f));
        Assert.True(follow.Pinned);
        Assert.Equal(3, follow.Apply(3, 40, 5, interacted: false, hold: false, now: 40f));
        Assert.Equal(35, follow.Apply(3, 40, 5, interacted: false, hold: false, now: 70.1f));
        Assert.False(follow.Pinned);
    }

    [Fact]
    public void ScrollBackToLive_Unpins() {
        var follow = new ChatFeedFollow();
        follow.Apply(2, 20, 5, interacted: true, hold: false, now: 0f);
        Assert.Equal(15, follow.Apply(15, 20, 5, interacted: true, hold: false, now: 1f));
        Assert.False(follow.Pinned);
        Assert.Equal(16, follow.Apply(15, 21, 5, interacted: false, hold: false, now: 2f));
    }

    [Fact]
    public void SelectingAtBottom_PinsUntilIdleMinute() {
        var follow = new ChatFeedFollow();
        Assert.Equal(5, follow.Apply(5, 10, 5, interacted: true, hold: true, now: 0f));
        Assert.True(follow.Pinned);
        Assert.Equal(5, follow.Apply(5, 12, 5, interacted: false, hold: true, now: 30f));
        Assert.Equal(7, follow.Apply(5, 12, 5, interacted: false, hold: true, now: 60.1f));
        Assert.False(follow.Pinned);
    }
}
