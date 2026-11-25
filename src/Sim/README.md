# `Sim` — deterministic simulation

⚙️ **Authoritative game brain.** Units, buildings, combat, economy, pathfinding, fog, AI, replay. Runs in **fixed ticks**. Same inputs + same data hash ⇒ same checksum (required for lockstep and replays).

| | |
|---|---|
| **Namespace / assembly** | `T1InvRec.Sim` |
| **Depends on** | `Data` **only** |
| **Used by** | Client, Net, tests, `Cli` replay (`patch`) |

```text
Sim/
├── Core/         tick loop, RNG, entity IDs, checksum, spatial grid (wired collision broad-phase)
├── Commands/     GameCommand queue + validation
├── Stores/       UnitStore, BuildingStore, TacticalMarkStore
├── Combat/       damage, veterancy
├── Economy/      resources, power (stub)
├── Production/   build / train queues
├── Pathfinding/  grid + path requests
├── FogOfWar/     fog grid
├── AI/           skirmish AI
├── Logistics/    faction logistics stubs
├── Missions/     mission script stub
├── Tech/         tech tree stub
├── Snapshots/    read-only view for Render / Audio / HUD
└── Replay/       command log + playback
```

**🚫 Forbidden references:** MonoGame, `UI`, ImGui, Steam, sockets, file pickers.

**Perf scopes:** `Simulation.Step` wraps `RtsProfiler.Scope("AI"|"Pathfinding"|"Collision"|"Combat")` from `Data.Debug` only. That is allowed. Do not take an ImGui dependency to “see” timings — the studio profiler draws in the client. Live isolate switches are `SimPerfCuts` (same assembly): a cut skips that work and never throws.

**Unit store:** `UnitStore` refuses spawn past 10,000 while `UnitCaps.EnforceHard` is true (debug `max_unit_limit_10k`, default on). Production and debug spawn use `TryCreate`.

**How others use it:** Client feeds validated commands each tick → Sim.Step → SnapshotBuilder → Client interpolates unit XY for draw/input → Render/Audio/HUD. Net replicates the **same commands** to every peer’s Sim. Tick rate stays 10 Hz.

**Does not belong here:** drawing, sound, menus, Steam APIs.
