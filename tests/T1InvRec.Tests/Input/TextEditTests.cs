using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class TextEditTests {
    [Fact]
    public void Map_IsFrozenWindowsStyle() {
        Assert.Contains(TextEditMap.Bindings, b => b.Action == TextEditAction.MoveWordLeft && b.Key == "Left" && b.Ctrl && !b.Shift);
        Assert.Contains(TextEditMap.Bindings, b => b.Action == TextEditAction.SelectRight && b.Key == "Right" && b.Shift && !b.Ctrl);
        Assert.Contains(TextEditMap.Bindings, b => b.Action == TextEditAction.DeleteWordBack && b.Key == "Back" && b.Ctrl);
        Assert.Contains(TextEditMap.Bindings, b => b.Action == TextEditAction.SelectAll && b.Key == "A" && b.Ctrl);
        Assert.Contains(TextEditMap.Bindings, b => b.Action == TextEditAction.Paste && b.Key == "V" && b.Ctrl);
        Assert.Equal(TextEditAction.MoveWordLeft, TextEditMap.Match(["Left"], true, false, false));
        Assert.Equal(TextEditAction.SelectWordRight, TextEditMap.Match(["Right"], true, true, false));
        Assert.Equal(TextEditAction.MoveHome, TextEditMap.Match(["Home"], true, false, false));
        Assert.Equal(TextEditAction.SelectEnd, TextEditMap.Match(["End"], true, true, false));
        Assert.Equal(TextEditAction.MoveLeft, TextEditMap.Match(["Left"], false, false, false));
        Assert.Equal(TextEditAction.Undo, TextEditMap.Match(["Z"], true, false, false));
        Assert.Equal(TextEditAction.Redo, TextEditMap.Match(["Y"], true, false, false));
        Assert.Equal(TextEditAction.Redo, TextEditMap.Match(["Z"], true, true, false));
        Assert.Equal(TextEditAction.Undo, TextEditMap.Match(["Back"], false, false, true));
        Assert.Equal(TextEditAction.Copy, TextEditMap.Match(["Insert"], true, false, false));
        Assert.Equal(TextEditAction.Paste, TextEditMap.Match(["Insert"], false, true, false));
        Assert.Equal(TextEditAction.Cut, TextEditMap.Match(["Delete"], false, true, false));
        Assert.Null(TextEditMap.Match(["S"], false, false, false));
        Assert.True(TextEditMap.Mutates(TextEditAction.Backspace));
        Assert.True(TextEditMap.Mutates(TextEditAction.Paste));
        Assert.False(TextEditMap.Mutates(TextEditAction.MoveLeft));
        Assert.False(TextEditMap.Mutates(TextEditAction.Copy));
    }

    [Fact]
    public void FormatList_OneRowPerAction_JoinsAlternatesWithBar() {
        Assert.Equal("Ctrl+X | Shift+Delete", TextEditMap.FormatList(TextEditAction.Cut));
        Assert.Equal("Ctrl+C | Ctrl+Insert", TextEditMap.FormatList(TextEditAction.Copy));
        Assert.Equal("Ctrl+Z | Alt+Backspace", TextEditMap.FormatList(TextEditAction.Undo));
        var unique = TextEditMap.UniqueActions().ToList();
        Assert.Equal(unique.Count, unique.Distinct().Count());
        Assert.True(unique.Count < TextEditMap.Bindings.Count);
        Assert.Contains(TextEditAction.Cut, unique);
    }

    [Fact]
    public void WordJumpAndDelete_MatchNotepad() {
        var edit = new TextEditBuffer();
        edit.Insert("hello  world");
        edit.Apply(TextEditAction.MoveWordLeft);
        Assert.Equal(7, edit.Caret);
        edit.Apply(TextEditAction.MoveWordLeft);
        Assert.Equal(0, edit.Caret);
        edit.SetCaret(edit.Text.Length);
        edit.Apply(TextEditAction.DeleteWordBack);
        Assert.Equal("hello  ", edit.Text);
        edit.SetText("hello  world");
        edit.SetCaret(0);
        edit.Apply(TextEditAction.DeleteWordForward);
        Assert.Equal("world", edit.Text);
    }

    [Fact]
    public void Selection_ReplaceAndDelete() {
        var edit = new TextEditBuffer { MaxLength = 32 };
        edit.Insert("abcdef");
        edit.SetCaret(2);
        edit.Apply(TextEditAction.SelectRight);
        edit.Apply(TextEditAction.SelectRight);
        Assert.Equal("cd", edit.SelectedText);
        edit.Insert("X");
        Assert.Equal("abXef", edit.Text);
        edit.Apply(TextEditAction.SelectAll);
        edit.Apply(TextEditAction.Backspace);
        Assert.Equal("", edit.Text);
    }

    [Fact]
    public void CopyCutPaste_UsesClipboard() {
        TextClipboard.TryGetOs = null;
        TextClipboard.TrySetOs = null;
        TextClipboard.Set("");
        var edit = new TextEditBuffer();
        edit.Insert("one two");
        edit.SetCaret(0);
        edit.Apply(TextEditAction.SelectWordRight);
        edit.Apply(TextEditAction.Copy);
        Assert.Equal("one ", TextClipboard.Get());
        edit.Apply(TextEditAction.MoveEnd);
        edit.Apply(TextEditAction.Paste);
        Assert.Equal("one twoone ", edit.Text);
        edit.Apply(TextEditAction.SelectAll);
        edit.Apply(TextEditAction.Cut);
        Assert.Equal("", edit.Text);
        edit.Apply(TextEditAction.Paste);
        Assert.Equal("one twoone ", edit.Text);
    }

    [Fact]
    public void ShiftLeft_ExtendsThenBareLeft_CollapsesToStart() {
        var edit = new TextEditBuffer();
        edit.Insert("abcd");
        edit.Apply(TextEditAction.SelectLeft);
        edit.Apply(TextEditAction.SelectLeft);
        Assert.Equal("cd", edit.SelectedText);
        edit.Apply(TextEditAction.MoveLeft);
        Assert.False(edit.HasSelection);
        Assert.Equal(2, edit.Caret);
    }

    [Fact]
    public void Poller_FiresOnceThenRepeatsMoves() {
        var poller = new TextEditPoller();
        Assert.Equal([TextEditAction.MoveLeft], poller.Poll(["Left"], false, false, false, 0));
        Assert.Empty(poller.Poll(["Left"], false, false, false, 0.1f));
        var repeated = poller.Poll(["Left"], false, false, false, 0.4f);
        Assert.NotEmpty(repeated);
        Assert.All(repeated, action => Assert.Equal(TextEditAction.MoveLeft, action));
        var select = new TextEditPoller();
        Assert.Equal([TextEditAction.SelectAll], select.Poll(["A"], true, false, false, 0));
        Assert.Empty(select.Poll(["A"], true, false, false, 1f));
    }

    [Fact]
    public void Poller_HeldBackspace_DeletesContinuously() {
        var poller = new TextEditPoller();
        Assert.Equal([TextEditAction.Backspace], poller.Poll(["Back"], false, false, false, 0));
        Assert.Empty(poller.Poll(["Back"], false, false, false, 0.2f));
        var held = poller.Poll(["Back"], true, false, false, 0);
        Assert.Equal([TextEditAction.DeleteWordBack], held);
        var more = new TextEditPoller();
        more.Poll(["Back"], true, false, false, 0);
        var burst = more.Poll(["Back"], true, false, false, 0.55f);
        Assert.Contains(TextEditAction.DeleteWordBack, burst);
        Assert.True(burst.Count >= 1);
    }

    [Fact]
    public void UndoRedo_RestoresTypingRunThenCut() {
        TextClipboard.TryGetOs = null;
        TextClipboard.TrySetOs = null;
        TextClipboard.Set("");
        var edit = new TextEditBuffer();
        edit.Insert('h');
        edit.Insert('i');
        edit.Insert('!');
        Assert.Equal("hi!", edit.Text);
        edit.Apply(TextEditAction.Undo);
        Assert.Equal("", edit.Text);
        edit.Apply(TextEditAction.Redo);
        Assert.Equal("hi!", edit.Text);
        edit.Apply(TextEditAction.SelectAll);
        edit.Apply(TextEditAction.Cut);
        Assert.Equal("", edit.Text);
        edit.Apply(TextEditAction.Undo);
        Assert.Equal("hi!", edit.Text);
        edit.Apply(TextEditAction.Undo);
        Assert.Equal("", edit.Text);
        edit.Apply(TextEditAction.Redo);
        Assert.Equal("hi!", edit.Text);
    }

    [Fact]
    public void Undo_NewEditClearsRedo() {
        var edit = new TextEditBuffer();
        edit.Insert('a');
        edit.Apply(TextEditAction.Undo);
        edit.Insert('b');
        edit.Apply(TextEditAction.Redo);
        Assert.Equal("b", edit.Text);
    }

    [Fact]
    public void SetText_StartsANewUndoSession() {
        var edit = new TextEditBuffer();
        edit.Insert('a');
        edit.SetText("loaded");
        edit.Apply(TextEditAction.Undo);
        Assert.Equal("loaded", edit.Text);
        edit.Insert('x');
        edit.Apply(TextEditAction.Undo);
        Assert.Equal("loaded", edit.Text);
    }

    [Fact]
    public void Insert_KeepsNativeLettersForChatAndNicknames() {
        var edit = new TextEditBuffer { MaxLength = 32 };
        edit.Insert("ሰላም");
        edit.Insert("한글");
        edit.Insert("こんにちは");
        edit.Insert("مرحبا");
        Assert.Equal("ሰላም한글こんにちはمرحبا", edit.Text);
        Assert.DoesNotContain('\u0000', edit.Text);
    }

    [Fact]
    public void Insert_KeepsNewlinesAndSymbols_DropsOtherControls() {
        var edit = new TextEditBuffer();
        edit.Insert("a\r\nb\t★" + (char)7 + "c");
        Assert.Equal("a\nb ★c", edit.Text);
        var star = char.ConvertFromUtf32(0x2605);
        edit.Clear();
        edit.Insert(star);
        Assert.Equal(star, edit.Text);
        var emoji = char.ConvertFromUtf32(0x1F31F);
        edit.Clear();
        edit.MaxLength = 1;
        edit.Insert(emoji);
        Assert.Equal(emoji, edit.Text);
    }

    [Fact]
    public void Insert_DropsReplacementChar_KeepsEmoji() {
        var edit = new TextEditBuffer();
        edit.Insert("a\uFFFDb");
        Assert.Equal("ab", edit.Text);
        var emoji = char.ConvertFromUtf32(0x1F600);
        edit.Clear();
        edit.Insert(emoji);
        Assert.Equal(emoji, edit.Text);
        Assert.DoesNotContain('\uFFFD', edit.Text);
    }
}
