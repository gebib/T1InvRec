using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Social;

namespace T1InvRec.Tests.UI;

public sealed class SocialSessionTests {
    [Fact]
    public void ListPeople_FavoritesFirstThenOnline() {
        var session = new SocialSession();
        session.Apply([
            Row(1, "Zed", friend: true, favorite: false, online: true),
            Row(2, "Ann", friend: true, favorite: true, online: false),
            Row(3, "Bo", friend: true, favorite: false, online: false),
            Row(4, "Star", friend: false, favorite: true, online: true),
            Row(5, "Nope", friend: false, favorite: false, online: true)
        ], selfId: 9);

        var names = session.ListPeople().Select(p => p.Name).ToArray();
        Assert.Equal(["Star", "Ann", "Zed", "Bo"], names);
        Assert.Equal("Zed", session.FindByName("zed")?.Name);
        Assert.Equal("Nope", session.FindByName("nope")?.Name);
        Assert.Null(session.FindByName("Missing"));
    }

    [Fact]
    public void NameBounds_FindsCallsignInsideLine() {
        Assert.True(SocialNick.TryNameBounds(
            null!,
            new Microsoft.Xna.Framework.Vector2(100, 40),
            "Ada: hello there",
            "Ada",
            1f,
            20,
            out var bounds));
        Assert.Equal(100, bounds.X);
        Assert.True(bounds.Width >= 10);
        Assert.Equal(20, bounds.Height);
    }

    [Fact]
    public void Unread_CountsOnlyWhenNotViewing() {
        var session = new SocialSession();
        session.NoteMessages(4, 3, viewing: false);
        Assert.Equal(3, session.UnreadFor(4));
        Assert.Equal(3, session.UnreadTotal);

        session.NoteMessages(4, 5, viewing: true);
        Assert.Equal(0, session.UnreadFor(4));
        Assert.Equal(0, session.UnreadTotal);

        session.NoteMessages(4, 6, viewing: false);
        Assert.Equal(1, session.UnreadFor(4));
    }

    [Fact]
    public void WhisperTabs_OpenMinimizeCloseAndReopen() {
        var session = new SocialSession();
        session.OpenWhisper(11);
        session.OpenWhisper(12);
        Assert.True(session.WhisperVisible);
        Assert.Equal(12, session.ActivePeer);
        Assert.Equal(2, session.Tabs.Count);

        session.Minimize();
        Assert.False(session.WhisperVisible);
        Assert.True(session.HasTabs);

        session.Restore();
        Assert.True(session.WhisperVisible);

        session.CloseTabAt(session.ActiveTab);
        Assert.Equal(11, session.ActivePeer);
        session.CloseTabAt(0);
        Assert.False(session.HasTabs);
        Assert.False(session.WhisperVisible);

        Assert.True(session.ReopenClosedTab());
        Assert.Equal(11, session.ActivePeer);
    }

    [Fact]
    public void FriendsButton_SitsLeftOfGlobe_WithoutOverlap() {
        Assert.True(MenuChrome.FriendsBounds.Right <= MenuChrome.GlobeBounds.X);
        Assert.Equal(MenuChrome.GlobeBounds.Y, MenuChrome.FriendsBounds.Y);
        Assert.Equal(MenuChrome.GlobeBounds.Height, MenuChrome.FriendsBounds.Height);
        Assert.False(MenuChrome.GlobeBounds.Intersects(MenuChrome.FriendsBounds));
        Assert.True(MenuChrome.HitsHeaderButton(new Microsoft.Xna.Framework.Point(1800, 20)));
        Assert.True(MenuChrome.HitsHeaderButton(new Microsoft.Xna.Framework.Point(1850, 20)));
        Assert.False(MenuChrome.HitsHeaderButton(new Microsoft.Xna.Framework.Point(100, 20)));
    }

    private static MenuCommanderRow Row(
        int id,
        string name,
        bool friend = false,
        bool favorite = false,
        bool online = false) {
        return new MenuCommanderRow {
            AccountId = id,
            Name = name,
            Friend = friend,
            Favorite = favorite,
            Online = online
        };
    }
}
