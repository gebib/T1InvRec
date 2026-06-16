# Noto Color Emoji (SIL OFL 1.1)

Vector COLRv1 `Noto-COLRv1.ttf` for chat / nicknames. Skia paints native emoji palettes (yellow faces, flags, etc.).

On Windows the client prefers the OS Segoe UI Emoji file when present, then this face. Monochrome `NotoEmoji-Regular.ttf` stays last in FontStashSharp for clusters the color face cannot paint.

Not added to the FontStashSharp fallback chain — outline rasterizers cannot keep COLR color.
