# `content/` — shipped game data & art

📦 **What the running game loads.** Authoring masters do **not** live here (`source_assets/` is gitignored).

```text
content/
├── T1InvRec/     ✅ committed runtime tree (maps, JSON, sprites, audio, locales)
├── raw/           pipeline-ready inputs (small refs only)
├── processed/     regenerated intermediates (gitignored except .gitkeep)
└── mgcb/          optional shared MGCB includes
```

| Path | Role | In git? |
|------|------|---------|
| `content/T1InvRec/` | Shipped pack | Yes |
| `src/Client/Content/` | MGCB UI font | Yes |
| `source_assets/` | PSD / Blend / WAV masters | No |

```text
T1InvRec/
├── Audio/          music, SFX, ambience  (+ ATTRIBUTION)
├── Cutscenes/
├── Data/           balance, factions, tech, missions JSON
├── Environment/    terrain, props, foliage
├── Factions/       NAAF, ACF, UFO_Kethrani sprites/audio/UI
├── Fonts/
├── Localization/   {locale}/strings.json
├── Maps/           Campaign, Skirmish, MP, Tutorial, Special
├── UI/             cursors, HUD, menus, icons
└── VFX/
```

**MGCB vs copy-to-output:** UI `SpriteFont` goes through MGCB. Most of `content/T1InvRec/` is **copied** next to the exe (see `Client.csproj` / `App.csproj`). Validate JSON on **`patch`** with:

```powershell
dotnet run --project tools_and_docs/Cli -- validate
```

Faction **folder** codes: `NAAF`, `ACF`, `UFO_Kethrani` (display name Keth'rani is UI-only).
