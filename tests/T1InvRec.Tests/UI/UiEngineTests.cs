using Microsoft.Xna.Framework;
using T1InvRec.Data.Localization;
using T1InvRec.Tests;
using T1InvRec.UI.Core;
using T1InvRec.UI.Menus;

namespace T1InvRec.Tests.UI;

public sealed class UiEngineTests {
    [Fact]
    public void ScrollThumb_HiddenWhenEverythingFits() {
        Assert.False(UiDraw.TryScrollThumb(new Rectangle(10, 20, 4, 100), 0, 8, 8, out _));
        Assert.False(UiDraw.TryScrollThumb(new Rectangle(10, 20, 4, 100), 0, 8, 3, out _));
    }

    [Fact]
    public void ScrollThumb_MovesFromTopToBottom() {
        var track = new Rectangle(10, 20, 12, 100);
        Assert.True(UiDraw.TryScrollThumb(track, 0, 4, 20, out var top));
        Assert.Equal(track.Y, top.Y);
        Assert.Equal(track.Width, top.Width);
        Assert.True(top.Height >= 16 && top.Height < track.Height);

        Assert.True(UiDraw.TryScrollThumb(track, 16, 4, 20, out var bottom));
        Assert.Equal(track.Bottom, bottom.Bottom);
        Assert.Equal(top.Height, bottom.Height);
    }

    [Fact]
    public void ScrollBar_ClickTrackJumpsAndDragMoves() {
        var track = new Rectangle(10, 20, 12, 100);
        Assert.True(UiDraw.TryScrollThumb(track, 0, 4, 20, out var thumb));
        var dragging = false;
        var grab = 0;
        var jumped = UiDraw.ScrollByPointer(
            track, 0, 4, 20, new Point(16, track.Bottom - 4), true, true, true, ref dragging, ref grab);
        Assert.True(dragging);
        Assert.True(jumped > 0);

        dragging = false;
        grab = 0;
        var held = UiDraw.ScrollByPointer(
            track, 0, 4, 20, new Point(16, thumb.Y + 4), true, true, true, ref dragging, ref grab);
        Assert.Equal(0, held);
        Assert.True(dragging);
        var dragged = UiDraw.ScrollByPointer(
            track, held, 4, 20, new Point(16, track.Bottom - 2), true, true, false, ref dragging, ref grab);
        Assert.True(dragged > held);
    }

    [Fact]
    public void Snap_RoundsToIntegerPixels() {
        var point = UiSnap.Point(new Vector2(10.4f, 11.6f));
        Assert.Equal(new Vector2(10f, 12f), point);
        var rect = UiSnap.Rect(new Rectangle(1, 2, 3, 4));
        Assert.Equal(new Rectangle(1, 2, 3, 4), rect);
    }

    [Fact]
    public void ControlTint_LockedWinsOverHover() {
        var state = UiControlTint.Resolve(locked: true, disabled: false, pressed: false, hover: true);
        Assert.Equal(UiControlState.Locked, state);
        Assert.Equal(UiControlTint.Locked, UiControlTint.For(state));
    }

    [Fact]
    public void ControlTint_FocusCountsAsHover() {
        var state = UiControlTint.Resolve(locked: false, disabled: false, pressed: false, hover: false, focused: true);
        Assert.Equal(UiControlState.Hover, state);
        Assert.Equal("hover", UiMenuFrame.ButtonFrameName(state));
    }

    [Fact]
    public void ControlTint_PressedWinsOverFocus() {
        var state = UiControlTint.Resolve(locked: false, disabled: false, pressed: true, hover: false, focused: true);
        Assert.Equal(UiControlState.Active, state);
        Assert.Equal("pressed", UiMenuFrame.ButtonFrameName(state));
    }

    [Fact]
    public void TableGrid_LobbyLayout_DoesNotAllocateWhenRowCountChanges() {
        var grid = new UiTableGrid(448, 168, 204, 44, 8, 260, 80, 72, 200, 148);
        grid.SetHeader(0, "Player");
        grid.SetVisibleRows(8);
        _ = grid.Cell(0, 0);
        _ = grid.Row(1);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 2; i <= 8; i++) {
            grid.SetVisibleRows(i);
            _ = grid.Header(0);
            _ = grid.Cell(i - 1, 4);
            _ = grid.Row(i - 1);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated < 64, $"layout allocated {allocated} bytes");
        Assert.Equal(8, grid.VisibleRows);
        Assert.Equal(760, grid.Width);
    }

    [Fact]
    public void TableGrid_CellsSitInParentRelativeColumns() {
        var grid = new UiTableGrid(100, 10, 40, 20, 2, 50, 50);
        var parent = new UiPanel { LocalBounds = new Rectangle(0, 0, 1920, 1080) };
        parent.AddChild(grid);
        Assert.Equal(100, grid.WorldBounds.X);
        Assert.Equal(104, grid.Cell(0, 0).X);
        Assert.Equal(154, grid.Cell(0, 1).X);
    }

    [Fact]
    public void Typeface_PixelSize_IsIntegerAndClamped() {
        Assert.Equal(14, UiTypeface.PixelSize(0.45f));
        Assert.Equal(14, UiTypeface.PixelSize(0.5f));
        Assert.Equal(16, UiTypeface.PixelSize(UiType.Small));
        Assert.Equal(18, UiTypeface.PixelSize(UiType.Body));
        Assert.Equal(20, UiTypeface.PixelSize(UiType.Callout));
        Assert.Equal(24, UiTypeface.PixelSize(UiType.Label));
        Assert.Equal(28, UiTypeface.PixelSize(UiType.Title));
        Assert.Equal(14, UiTypeface.PixelSize(0.1f));
        Assert.Equal(72, UiTypeface.PixelSize(10f));
        Assert.Equal(30, UiTypeface.PixelSize(UiType.Label, UiType.Cyrillic.SizeEm));
        Assert.Equal(28, UiTypeface.PixelSize(UiType.Label, UiType.Cjk.SizeEm));
        Assert.Equal(1f, UiTypeface.ScriptSize("Single Player"));
        Assert.Equal(UiType.Cyrillic.SizeEm, UiTypeface.ScriptSize("Одиночная игра"));
        Assert.Equal(UiType.Cjk.SizeEm, UiTypeface.ScriptSize("单人游戏"));
        Assert.Equal(UiType.Cyrillic.TrackingEm, UiTypeface.Tune("Русский").TrackingEm);
        Assert.Equal(UiType.Cjk.TrackingEm, UiTypeface.Tune("简体中文").TrackingEm);
        Assert.Equal(UiType.Cyrillic.LineHeightEm, UiTypeface.Tune("Русский").LineHeightEm);
        Assert.Equal(UiType.Cjk.LineHeightEm, UiTypeface.Tune("简体中文").LineHeightEm);
        Assert.Equal(UiType.TrackingEm, UiTypeface.Tune("Single Player").TrackingEm);
    }

    [Fact]
    public void Typeface_TrackingAndLineBox_FollowEmKnobs() {
        Assert.Equal((int)UiType.ReferenceSize, UiTypeface.PixelSize(1f));
        Assert.Equal(UiType.SampleSize, UiTypeface.PixelSize(UiType.Caption));
        Assert.Equal(UiType.SampleLineHeight, UiTypeface.LineBox(UiType.Caption), 3);
        Assert.Equal(UiType.SampleSize * UiType.TrackingEm, UiTypeface.TrackingPixels(UiType.Caption), 3);
        Assert.Equal(UiTypeface.PixelSize(1f) * UiType.TrackingEm, UiTypeface.TrackingPixels(1f), 3);
        Assert.Equal(UiTypeface.PixelSize(1f) * UiType.LineHeightEm, UiTypeface.LineBox(1f), 3);
        Assert.Equal(
            UiTypeface.PixelSize(UiType.Label, UiType.Cyrillic.SizeEm) * UiType.Cyrillic.TrackingEm,
            UiTypeface.TrackingPixels(UiType.Label, "Одиночная игра"),
            3);
        Assert.Equal(
            UiTypeface.PixelSize(UiType.Label, UiType.Cjk.SizeEm) * UiType.Cjk.LineHeightEm,
            UiTypeface.LineBox(UiType.Label, "单人游戏"),
            3);
    }

    [Fact]
    public void Typeface_ControlInk_IsTighterThanLineBoxAndCentersCapsBelowLineBox() {
        using var face = UiTypeface.Load();
        const string caps = "PLAY";
        var line = UiTypeface.LineBox(UiType.Label, caps);
        face.ControlInkVertical(UiType.Label, caps, out var top, out var bottom);
        face.InkVertical(UiType.Label, caps, out var probeTop, out var probeBottom);
        Assert.True(bottom - top < line, $"control ink {bottom - top} vs line box {line}");
        var controlY = UiDraw.AlignInk(0f, UiTheme.ButtonHeight, top, bottom);
        var lineBoxY = (UiTheme.ButtonHeight - line) * 0.5f;
        Assert.True(controlY > lineBoxY, $"caps draw {controlY} should drop below line-box {lineBoxY}");
        Assert.True((top + bottom) * 0.5f < (probeTop + probeBottom) * 0.5f);
    }

    [Fact]
    public void Typeface_Measure_InsertsTrackingBetweenGlyphs() {
        using var face = UiTypeface.Load();
        const string sample = "WAVE";
        var tight = face.Font(UiType.Caption).MeasureString(sample).X;
        var spaced = face.Measure(sample, UiType.Caption).X;
        var gaps = sample.Length - 1;
        Assert.True(spaced > tight);
        Assert.Equal(tight + gaps * UiTypeface.TrackingPixels(UiType.Caption), spaced, 1);
    }

    [Fact]
    public void Typeface_FallbackFonts_AreShippedNextToOrbitron() {
        var root = TestPaths.ContentRoot;
        Assert.True(File.Exists(Path.Combine(root, "Fonts", "Orbitron", "Orbitron-Bold.ttf")));
        foreach (var relative in UiTypeface.FallbackRelativePaths) {
            var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), path);
        }
    }

    [Fact]
    public void Typeface_Measure_CyrillicAndSimplifiedChinese_AreNotEmpty() {
        using var face = UiTypeface.Load();
        var latin = face.Measure("Single Player", UiType.Label).X;
        var russian = face.Measure("Одиночная игра", UiType.Label).X;
        var chinese = face.Measure("单人游戏", UiType.Label).X;
        var japanese = face.Measure("シングルプレイヤー", UiType.Label).X;
        var korean = face.Measure("싱글 플레이", UiType.Label).X;
        var polish = face.Measure("Gra jednoosobowa", UiType.Label).X;
        var ukrainian = face.Measure("Одиночна гра", UiType.Label).X;
        Assert.True(latin > 40, $"latin {latin}");
        Assert.True(russian > 40, $"russian {russian}");
        Assert.True(chinese > 40, $"chinese {chinese}");
        Assert.True(japanese > 40, $"japanese {japanese}");
        Assert.True(korean > 40, $"korean {korean}");
        Assert.True(polish > 40, $"polish {polish}");
        Assert.True(ukrainian > 40, $"ukrainian {ukrainian}");
        Assert.True(face.Measure("Русский", UiType.Caption).X > 20);
        Assert.True(face.Measure("简体中文", UiType.Caption).X > 20);
        var jp = face.Measure("こんにちは", UiType.Caption).X;
        var kr = face.Measure("한글", UiType.Caption).X;
        var ar = face.Measure("مرحبا", UiType.Caption).X;
        var am = face.Measure("ሰላም", UiType.Caption).X;
        Assert.True(jp > 20, $"jp {jp}");
        Assert.True(kr > 20, $"kr {kr}");
        Assert.True(ar > 12, $"ar {ar}");
        Assert.True(am > 12, $"am {am}");
        Assert.True(face.Measure("Γεια", UiType.Caption).X > 12);
        Assert.True(face.Measure("שלום", UiType.Caption).X > 12);
        Assert.True(face.Measure("สวัสดี", UiType.Caption).X > 12);
        Assert.True(face.Measure("नमस्ते", UiType.Caption).X > 12);
        var emoji = char.ConvertFromUtf32(0x1F31F);
        Assert.True(face.Measure(emoji, UiType.Caption).X > 8, "Noto Emoji fallback must draw 4-byte emoji");
        Assert.Equal(UiScript.Emoji, UiTypeface.ScriptOf(emoji));
        Assert.Equal(UiScript.Extended, UiTypeface.ScriptOf("Γεια"));
        Assert.Equal(UiScript.Extended, UiTypeface.ScriptOf("สวัสดี"));
        Assert.Equal(UiScript.Japanese, UiTypeface.ScriptOf("こんにちは"));
        Assert.Equal(UiScript.Hangul, UiTypeface.ScriptOf("한글"));
        Assert.Equal(UiScript.Arabic, UiTypeface.ScriptOf("مرحبا"));
        Assert.Equal(UiScript.Ethiopic, UiTypeface.ScriptOf("ሰላም"));
    }

    [Fact]
    public void Typeface_FaceGroups_AreSharedUntilALocaleOverrides() {
        var previous = UiType.ActiveLocale;
        try {
            UiType.ActiveLocale = "en";
            Assert.Equal(UiType.Face.Orbitron.TrackingEm, UiTypeface.Tune("Single Player").TrackingEm);
            UiType.ActiveLocale = "pl";
            Assert.Equal(UiType.Face.Orbitron.TrackingEm, UiTypeface.Tune("Gra jednoosobowa").TrackingEm);
            UiType.ActiveLocale = "ru";
            Assert.Equal(UiType.Face.Exo2.SizeEm, UiTypeface.Tune("Одиночная игра").SizeEm);
            UiType.ActiveLocale = "uk";
            Assert.Equal(UiType.Face.Exo2.SizeEm, UiTypeface.Tune("Одиночна гра").SizeEm);
            UiType.ActiveLocale = "ja";
            Assert.Equal(UiScript.Japanese, UiTypeface.ScriptOf("戦闘"));
            Assert.Equal(UiType.Face.NotoSansJp.TrackingEm, UiTypeface.Tune("シングルプレイヤー").TrackingEm);
            UiType.ActiveLocale = "ko";
            Assert.Equal(UiType.Face.NotoSansKr.TrackingEm, UiTypeface.Tune("싱글 플레이").TrackingEm);
            UiType.ActiveLocale = "zh-Hans";
            Assert.Equal(UiType.Face.NotoSansSc.TrackingEm, UiTypeface.Tune("单人游戏").TrackingEm);
        } finally {
            UiType.ActiveLocale = previous;
        }
    }

    [Fact]
    public void LocaleDropdown_StaysInsideThe1920x1080Plate() {
        var globe = MenuChrome.GlobeBounds;
        var list = UiLocalePicker.ListBounds();
        Assert.True(globe.Right <= UiContext.DesignWidth);
        Assert.True(globe.Bottom <= UiContext.DesignHeight);
        Assert.True(list.X >= UiLocalePicker.PlatePad);
        Assert.True(list.Y >= UiLocalePicker.PlatePad);
        Assert.True(list.Right <= UiContext.DesignWidth - UiLocalePicker.PlatePad);
        Assert.True(list.Bottom <= UiContext.DesignHeight - UiTheme.FooterHeight);
        Assert.Equal(LocaleCatalog.All.Count * UiLocalePicker.RowHeight, list.Height);
        Assert.Equal(globe.Right, list.Right);
        Assert.True(list.Width >= UiLocalePicker.MeasureListWidth(null));
    }

    [Fact]
    public void ShippedTypefaces_IncludeAnOflLicenseFile() {
        var fonts = Path.Combine(TestPaths.ContentRoot, "Fonts");
        var faces = Directory.GetDirectories(fonts)
            .Where(dir => Directory.GetFiles(dir, "*.ttf").Length > 0)
            .ToArray();
        Assert.True(faces.Length >= 8, $"expected bundled faces, got {faces.Length}");
        foreach (var dir in faces) {
            var ofl = Directory.GetFiles(dir, "OFL.txt").Concat(Directory.GetFiles(dir, "LICENSE.md")).Any();
            Assert.True(ofl, $"missing SIL OFL file next to {dir}");
        }
    }

    [Fact]
    public void PaintRuns_KeepLatinSeparateFromEmojiAndSymbols() {
        var star = char.ConvertFromUtf32(0x1F31F);
        var runs = UiPaintRuns.Of("Hi " + star + " ∑");
        Assert.Contains(runs, r => r.Script == UiScript.Latin && r.Text.Contains("Hi", StringComparison.Ordinal));
        Assert.Contains(runs, r => r.Script == UiScript.Emoji);
        Assert.Contains(runs, r => r.Script == UiScript.Symbols);
        Assert.Equal(UiScript.Latin, UiTypeface.ScriptOf("Hi " + star));
        Assert.Equal(UiScript.Emoji, UiTypeface.ScriptOf(star));
        Assert.Equal(UiScript.Symbols, UiTypeface.ScriptOf("∑∞"));
        Assert.True(UiTypeface.PixelSize(UiType.Caption, UiType.Face.Symbols.SizeEm)
                    > UiTypeface.PixelSize(UiType.Caption));
        Assert.True(UiTypeface.PixelSize(UiType.Caption, UiType.Face.Emoji.SizeEm)
                    > UiTypeface.PixelSize(UiType.Caption));
        Assert.Equal(
            UiTypeface.LineBox(UiType.Caption),
            UiTypeface.LineBox(UiType.Caption, star),
            1);
        Assert.True(UiColorEmoji.FontFileExists(TestPaths.ContentRoot));
        Assert.True(
            UiColorEmoji.SampleHasChromaticInk("😀", 64, TestPaths.ContentRoot),
            "color emoji face must keep native palette (not grey outlines)");
        Assert.True(
            UiColorEmoji.SampleOpaqueToneCount("😀", 64, TestPaths.ContentRoot) >= 24,
            "COLR faces should paint lighting, not a flat fill");
    }
}
