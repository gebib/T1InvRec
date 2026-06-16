using T1InvRec.Data.Chat;
using T1InvRec.Tests;
using T1InvRec.UI.HUD;

namespace T1InvRec.Tests.UI;

public sealed class InGameChatTests {
    [Fact]
    public void Submit_ClosesComposer_AndKeepsHoldUntilReleased() {
        var chat = new InGameChatController();
        chat.OpenAll();
        Assert.True(chat.Open);
        chat.Field.BeginEdit();
        chat.Field.Text = "hello all";
        chat.Field.AcceptChar('\n');
        Assert.False(chat.Open);
        Assert.True(chat.HoldClosed);
        Assert.Equal("", chat.Field.Text);
        Assert.False(chat.Field.Visible);
        chat.ReleaseHoldClosed();
        Assert.False(chat.HoldClosed);
    }

    [Fact]
    public void IdleOverlay_IsAllChatOnly() {
        var chat = new InGameChatController();
        chat.Receive(ChatChannel.All, "public");
        chat.Receive(ChatChannel.Team, "tactics");
        chat.Receive(ChatChannel.Friends, "whisper");
        Assert.Equal(3, chat.Lines.Count);
        Assert.Equal([ChatChannel.All, ChatChannel.Team, ChatChannel.Friends], chat.EntryChannels);
        Assert.False(chat.IsUnread(ChatChannel.All));
        Assert.True(chat.IsUnread(ChatChannel.Team));
        Assert.True(chat.IsUnread(ChatChannel.Friends));
    }

    [Fact]
    public void PrivateTab_StopsBlinking_OnceOpened() {
        var chat = new InGameChatController();
        chat.Receive(ChatChannel.Team, "hold the line");
        Assert.True(chat.IsUnread(ChatChannel.Team));
        chat.OpenAll();
        Assert.True(chat.IsUnread(ChatChannel.Team));
        chat.OpenTeam();
        Assert.False(chat.IsUnread(ChatChannel.Team));
        Assert.True(chat.Open);
        Assert.Equal(ChatChannel.Team, chat.Channel);
    }

    [Fact]
    public void AllTab_Blinks_WhenAPublicLineArrivesOnAnotherTab() {
        var chat = new InGameChatController();
        chat.OpenTeam();
        chat.Receive(ChatChannel.All, "gg");
        Assert.True(chat.IsUnread(ChatChannel.All));
        chat.OpenAll();
        Assert.False(chat.IsUnread(ChatChannel.All));
    }

    [Fact]
    public void OpenWindow_PutsABlankLineBetweenPosts() {
        Assert.Equal(["a", "", "b"], InGameChatController.SeparatePosts([["a"], ["b"]]));
        Assert.Equal(["wrap", "more", "", "next"], InGameChatController.SeparatePosts([["wrap", "more"], ["next"]]));
        Assert.Equal(["only"], InGameChatController.SeparatePosts([["only"]]));
        Assert.Equal(
            ["18:01 Name: longest wrap", "still going"],
            InGameChatController.KeepNewestHeads([["old"], ["18:01 Name: longest wrap", "still going", "tail"]], 2));
        Assert.Equal(
            ["older name", "new"],
            InGameChatController.KeepNewestHeads([["older name", "older body"], ["new"]], 2));
    }

    [Fact]
    public void OpenWhileAlreadyOpen_DoesNotWipeTheComposer() {
        var chat = new InGameChatController();
        chat.OpenAll();
        chat.Field.Text = "still typing";
        chat.OpenTeam();
        Assert.Equal("still typing", chat.Field.Text);
        Assert.Equal(ChatChannel.Team, chat.Channel);
    }

    [Fact]
    public void Composer_WrapsAndGrowsUntilTheLimit() {
        var chat = new InGameChatController();
        Assert.True(chat.Field.Wrap);
        Assert.True(chat.Field.MaxLines > 1);
        Assert.Equal(1, chat.Field.MinLines);
        Assert.Equal(InGameChatController.MaxInputLength, chat.Field.MaxLength);
        Assert.True(chat.Field.ExpandSmileys);
    }

    [Fact]
    public void Composer_TypedEmoticonBecomesSmiley() {
        ChatSmileyCatalog.Load(TestPaths.ContentRoot);
        var chat = new InGameChatController();
        chat.OpenAll();
        chat.Field.BeginEdit(gateChars: false);
        chat.Field.AcceptString(":)");
        Assert.Equal("😊", chat.Field.Text);
    }
}
