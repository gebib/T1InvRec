# `content/T1InvRec/` — the data pack

This folder **is** the game’s content root (`config/appsettings.json` → `Paths.ContentRoot`).

If it is missing or the hash changes, clients should refuse to lockstep together.

| Subfolder       | What you put here                                              |
|-----------------|----------------------------------------------------------------|
| `Data/`         | Unit/building/weapon/faction/map JSON the `Data` project loads |
| `Maps/`         | Playable layouts (`test_arena`, skirmish, …)                   |
| `Factions/`     | Per-faction sprites / VO / UI chrome                           |
| `Localization/` | One folder per locale — see its README                         |
| `Fonts/`        | Orbitron + script fallbacks (player UI, SIL OFL; chat/nicknames included); Source Code Pro (debug terminal) |
| `Audio/`        | OGG/WAV the Audio module plays                                 |
| `UI/`           | Menu textures (not C# widgets — those are `src/UI/`)           |

**Change workflow:** edit JSON → `validate` CLI → play. Balance files that affect checksum belong in changelog notes.
