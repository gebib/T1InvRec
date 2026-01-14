# Orbitron (player UI)

Matt McInerney, SIL Open Font License 1.1. See `OFL.txt`.

Used for all player-facing menus and HUD **Latin** text. Default face is **Orbitron Bold** (`Orbitron-Bold.ttf`); Medium stays in this folder unused. Glyphs are rasterized at integer pixel sizes through FontStashSharp (`UiTypeface`). Tracking (Figma 10%), line height (Figma 23/14), and named sizes live in `src/UI/Core/UiType.cs`. Missing scripts fall through SIL OFL companions: Exo 2 (Cyrillic + Latin-extended), Noto Sans SC (Simplified Chinese), Noto Sans JP (Japanese UI), Noto Sans KR (Korean UI), Noto Sans Arabic, Noto Sans Ethiopic (Amharic). Arabic and Ethiopic are input fallbacks only — not globe locales. Typed chat and nicknames use the same stack. The debug terminal keeps Source Code Pro.
