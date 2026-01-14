# Rebuild content/T1InvRec/Fonts/ui_glyphset.json from localization + LocaleCatalog native names.
# Optionally patch Client UiMain.spritefont CharacterRegions for the YaHei fallback
# (Hangul is skipped — live UI is FontStashSharp + Noto Sans KR).
from __future__ import annotations

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOC = ROOT / "content" / "T1InvRec" / "Localization"
GLYPHSET = ROOT / "content" / "T1InvRec" / "Fonts" / "ui_glyphset.json"
SPRITEFONT = ROOT / "src" / "Client" / "Content" / "UI" / "UiMain.spritefont"
CATALOG = ROOT / "src" / "Data" / "Localization" / "LocaleCatalog.cs"

ALWAYS = set(range(9, 14)) | set(range(32, 127))


def is_hangul(codepoint: int) -> bool:
    return (
        0x1100 <= codepoint <= 0x11FF
        or 0x3130 <= codepoint <= 0x318F
        or 0xA960 <= codepoint <= 0xA97F
        or 0xAC00 <= codepoint <= 0xD7AF
        or 0xD7B0 <= codepoint <= 0xD7FF
    )


def collect_localization() -> set[int]:
    points: set[int] = set(ALWAYS)
    for path in LOC.glob("*/strings.json"):
        text = path.read_text(encoding="utf-8")
        for ch in text:
            points.add(ord(ch))
    catalog = CATALOG.read_text(encoding="utf-8")
    for match in re.finditer(r'NativeName\s*=\s*"([^"]*)"', catalog):
        for ch in match.group(1):
            points.add(ord(ch))
    # Drop JSON syntax noise we do not draw (still keep letters from values).
    return {p for p in points if p == 9 or p == 10 or p == 13 or p >= 32}


def ranges_of(codepoints: list[int]) -> list[tuple[int, int]]:
    if not codepoints:
        return []
    ranges: list[tuple[int, int]] = []
    start = prev = codepoints[0]
    for point in codepoints[1:]:
        if point == prev + 1:
            prev = point
            continue
        ranges.append((start, prev))
        start = prev = point
    ranges.append((start, prev))
    return ranges


def write_glyphset(points: set[int]) -> None:
    ordered = sorted(points)
    payload = {
        "source": "content/T1InvRec/Localization + LocaleCatalog.NativeName",
        "codepoints": ordered,
    }
    GLYPHSET.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    print(f"wrote {GLYPHSET} ({len(ordered)} codepoints)")


def write_spritefont(points: set[int]) -> None:
    fallback = sorted(p for p in points if not is_hangul(p))
    regions = "\n".join(
        "            <CharacterRegion>\n"
        f"                <Start>&#{start};</Start>\n"
        f"                <End>&#{end};</End>\n"
        "            </CharacterRegion>"
        for start, end in ranges_of(fallback)
    )
    text = SPRITEFONT.read_text(encoding="utf-8")
    pattern = re.compile(
        r"(            <!-- AUTO-GENERATED: begin ui_glyphset -->\n)(.*?)(            <!-- AUTO-GENERATED: end ui_glyphset -->)",
        re.S,
    )
    if not pattern.search(text):
        raise SystemExit("UiMain.spritefont is missing AUTO-GENERATED glyphset markers")
    replacement = r"\1" + regions + "\n" + r"\3"
    SPRITEFONT.write_text(pattern.sub(replacement, text, count=1), encoding="utf-8")
    print(f"patched {SPRITEFONT} ({len(fallback)} YaHei-safe codepoints, Hangul skipped)")


def main() -> None:
    points = collect_localization()
    write_glyphset(points)
    write_spritefont(points)


if __name__ == "__main__":
    main()
