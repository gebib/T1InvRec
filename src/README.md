# `src/` — runtime game code

Everything that **runs as the game** lives here: the exe, the MonoGame host, simulation, rendering, UI, net, platform adapters.

Folder names are **short** for scanning. C# **namespaces and assembly names** stay `T1InvRec.*` (folder `Sim` → `T1InvRec.Sim`).

```text
src/
├── App            🚀  exe entry (dotnet run this)
├── Client         🎮  MonoGame loop + wiring
├── Sim            ⚙️  authoritative ticks (no graphics)
├── Data           📋  defs, loaders, locales API
├── Render         🖼️  draw the world
├── Audio          🔊  music / SFX / voice
├── UI             🧭  player menus + HUD chrome
├── UI.ImGui       🛠️  editor / debug (live `t1_profiler` overlay)
├── Net            📡  lockstep commands
├── Platform       🔌  online / LAN interfaces
├── Backend        🌐  HTTP client for studio services
```

| Rule | Why |
|------|-----|
| **Sim has zero MonoGame / UI / Steam refs** | Same binary can lockstep, replay, and run in tests |
| **UI never mutates Sim** | Clicks become *commands* via Client |
| **Render reads snapshots only** | Presentation cannot desync multiplayer |
| **Net sends commands, not positions** | Deterministic lockstep |

Open **any** child folder’s `README.md` for that module’s purpose, dependents, and layout.

**Does not belong here:** tests → `tests/` · shipped art/data → `content/` · GDD/tools/studio HTTP sim → `tools_and_docs/`
