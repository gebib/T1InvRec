namespace T1InvRec.UI.Core;

/// <summary>
///     Pixel-width clip with two dots (not three) when a name will not fit.
/// </summary>
public static class UiTextFit {
    public const string Dots = "..";

    public static string Clip(string text, float maxWidth, Func<string, float> width) {
        text ??= "";
        if (maxWidth <= 0f) {
            return "";
        }

        if (width(text) <= maxWidth) {
            return text;
        }

        var dotsW = width(Dots);
        if (dotsW >= maxWidth) {
            return Dots;
        }

        var n = text.Length;
        while (n > 0 && width(text[..n]) + dotsW > maxWidth) {
            n--;
        }

        return n == 0 ? Dots : text[..n] + Dots;
    }
}
