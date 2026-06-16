# Noto Emoji (SIL OFL 1.1)

Monochrome `NotoEmoji-Regular.ttf` as the FontStashSharp fallback when a color face cannot paint a cluster.

Color emoji is `Fonts/NotoColorEmoji/Noto-COLRv1.ttf` (and the OS Segoe UI Emoji file on Windows), rasterized with Skia so palettes stay native. Last in the outline fallback chain so Latin / CJK / script faces win on shared code points.

