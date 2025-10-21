# `source_assets/` — authoring masters

🎨 **PSD, Blender, WAV, Aseprite** — the files artists actually edit.

- **Gitignored** (`source_assets/**/*` except `.gitkeep`) so the repo stays cloneable.
- Export *game-ready* files into `content/raw/` then the shipped tree.
- Do not reference this path from C#; the exe never sees it.
