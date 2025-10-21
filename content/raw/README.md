# `content/raw/` — pipeline inputs

Inbox **before** assets become the shipped pack. Keep this small in git (references, not 4K WAVs).

| Subfolder (typical) | Goes to |
|---------------------|---------|
| sprites / textures | MGCB or `content/T1InvRec/Factions/` |
| audio | `content/T1InvRec/Audio/` |
| fonts | MGCB `UiMain.spritefont` / `Fonts/` |
| maps | `content/T1InvRec/Maps/` |
| data | `content/T1InvRec/Data/` |

Large downloads may be gitignored (`content/raw/audio_dl/`). Processed output → `content/processed/` (regenerate, don’t hand-edit).
