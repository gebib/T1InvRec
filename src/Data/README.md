# `Data` — definitions & loading

📋 **Static truth** the Sim (and UI) read: unit/building/weapon/faction defs, maps, missions, localization tables, content hashes.

|                          |                                                |
|--------------------------|------------------------------------------------|
| **Namespace / assembly** | `T1InvRec.Data`                                |
| **Depends on**           | (none in `src/`)                               |
| **Used by**              | almost every module |

```text
Data/
├── World/          meters, bounds, tile/nav/fixed conversions
├── Definitions/    UnitDef, BuildingDef, WeaponDef, MapDef, …
├── Enums/          FactionId, …
├── Loading/        DataLoader, DefinitionRegistry, LocalizationLoader
├── Localization/   ILocalizationService, LocaleCatalog, SpriteFontPolicy
├── Hashing/        data pack + sim hash helpers
├── Input/          GDD action map, frozen menu/text chords, context stack (no MonoGame)
├── Debug/          command registry + studio session + RtsProfiler (no MonoGame)
├── Layout/         1920×1080 menu frame; resolution list is the window’s display (not every GPU mode)
├── Hardware/       UH/HE/MR/LE system-rank ladder + callsign prefix (not military rank)
├── Validation/     DefinitionValidator
└── Schemas/        JSON schema notes (see README there)
```

**On disk:** shipped JSON/maps/locales live under `content/T1InvRec/`. This project is the **C# shape + loaders**, not the files themselves.

Boot prints `data_hash` and `simulation_hash` (see `Game1`). Tests: `DataValidationTests`, `DataHashTests`, `DebugTerminalTests`, `RtsProfilerTests`, `LetterboxMathTests`. Input layouts (gameplay remap shape, frozen menu chords, frozen text-edit) live in `Input/` — see GDD `a0` §9.

**`RtsProfiler`:** pooled hierarchical wall-clock (studio profiler). Sim and Client wrap `using (RtsProfiler.Scope("…"))`. When tracking is off, a scope is a bool check (no GC). The ImGui window lives in `UI.ImGui` and compiles out of Release (`T1DevTools` / `DevToolsBuild.Enabled`). Scopes stay in every build.

**Unit caps:** `Gameplay/UnitCaps.cs` — playable 8,000 @ 60 FPS, hard 10,000 (ADR 0004). Debug `max_unit_limit_10k [isEnabled]` (default **true**) is `UnitCaps.EnforceHard`. Off lifts the cap for this process only.

**Hardware rank:** `Hardware/` formats `[UH-L5]`-style prefixes. Client probes the machine; studio HTTP ranks it. Spec: GDD `a0` §17.14.

**Why separate from Sim?** So tools can validate a data pack without spinning a full match, and so UI can look up strings without referencing Sim internals.
