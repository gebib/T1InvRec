# Fonts (commercially free)

Every typeface **the game ships and draws** is SIL Open Font License 1.1 — free for commercial use, bundling, and embedding. Each face folder has `OFL.txt` or `LICENSE.md`.

| Face | File | Used for | License |
|------|------|----------|---------|
| Orbitron Bold | `Orbitron/Orbitron-Bold.ttf` | Player UI Latin (en, de, es, pt-BR, fr, it, pl, tr, cs) | SIL OFL 1.1 |
| Exo 2 Bold | `Exo2/Exo2-Bold.ttf` | Russian / Ukrainian UI; Latin-extended fallback glyphs | SIL OFL 1.1 |
| Noto Sans SC Bold | `NotoSansSC/NotoSansSC-Bold.ttf` | Simplified Chinese UI | SIL OFL 1.1 |
| Noto Sans JP Bold | `NotoSansJP/NotoSansJP-Bold.ttf` | Japanese UI + input | SIL OFL 1.1 |
| Noto Sans KR Bold | `NotoSansKR/NotoSansKR-Bold.ttf` | Korean UI + input | SIL OFL 1.1 |
| Noto Sans Arabic Bold | `NotoSansArabic/NotoSansArabic-Bold.ttf` | Chat / nicknames only | SIL OFL 1.1 |
| Noto Sans Ethiopic Bold | `NotoSansEthiopic/NotoSansEthiopic-Bold.ttf` | Chat / nicknames only | SIL OFL 1.1 |
| Source Code Pro Regular | `SourceCodePro/SourceCodePro-Regular.ttf` | Debug terminal only | SIL OFL 1.1 |

Live drawing is FontStashSharp (`UiTypeface`). Metrics: `src/UI/Core/UiType.cs` — **Face** groups, then optional **Locale** overrides.

`src/Client/Content/UI/UiMain.spritefont` names Microsoft YaHei so MGCB can rasterize a **fallback** bitmap on a Windows build machine. The game never loads the YaHei TTF; menus use the OFL stack above. Do not add proprietary faces (Arial, Segoe, YaHei as a runtime TTF, etc.).
