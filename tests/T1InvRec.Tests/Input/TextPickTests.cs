using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class TextPickTests {
    [Fact]
    public void DragSelection_CopiesAcrossLines() {
        var doc = new TextPickDocument();
        doc.SetLines(["alpha", "beta", "gamma"]);
        doc.SetCaret(0, 1);
        doc.SetCaret(1, 3, extend: true);
        Assert.Equal("lpha\nbet", doc.SelectedText());
        TextClipboard.TryGetOs = null;
        TextClipboard.TrySetOs = null;
        doc.CopySelectionOrLine(-1);
        Assert.Equal("lpha\nbet", TextClipboard.Get());
    }

    [Fact]
    public void SelectWordAndLine() {
        var doc = new TextPickDocument();
        doc.SetLines(["hello world"]);
        doc.SelectWord(0, 7);
        Assert.Equal("world", doc.SelectedText());
        doc.SelectLine(0);
        Assert.Equal("hello world", doc.SelectedText());
        doc.SelectAll();
        Assert.Equal("hello world", doc.SelectedText());
    }

    [Fact]
    public void CopyHoveredLine_WhenNothingSelected() {
        TextClipboard.TryGetOs = null;
        TextClipboard.TrySetOs = null;
        TextClipboard.Set("");
        var doc = new TextPickDocument();
        doc.SetLines(["one", "two"]);
        Assert.True(doc.TryApply(TextEditAction.Copy, hoverLine: 1));
        Assert.Equal("two", TextClipboard.Get());
    }

    [Fact]
    public void ShiftArrows_ExtendWhenArmed() {
        var doc = new TextPickDocument();
        doc.SetLines(["abcd"]);
        doc.SetCaret(0, 4);
        doc.TryApply(TextEditAction.SelectLeft);
        doc.TryApply(TextEditAction.SelectLeft);
        Assert.Equal("cd", doc.SelectedText());
    }
}
