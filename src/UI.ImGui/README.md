# `UI.ImGui` — editor & debug overlays

🛠️ **Editor + debug.** Map/scenario editors **ship**. The in-match `t1_profiler` dashboard compiles out of Release (`T1DevTools` off). Never use ImGui as the player menu path.

|                          |                                             |
|--------------------------|---------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI.ImGui`                         |
| **Depends on**           | Data, Sim, MonoGame, ImGui.NET              |
| **Used by**              | Client (Editor button / live `t1_profiler` overlay) |

```text
UI.ImGui/
├── ImGuiHost.cs / ImGuiMonoGameRenderer.cs
├── MapEditor/
├── ScenarioEditor/
└── DebugOverlays/   entity inspector, fog, path, net, perf, replay timeline
```

**Why separate from `UI`?** Player UI must stay SpriteBatch + C# so we control look, i18n, and input. ImGui is a fast *tooling* layer that is allowed to be ugly and English-only.

## Live Performance Analytics Dashboard (`t1_profiler`)

The paused **Editor** button (`ClientViewMode.Editor`) is **not** the in-match profiler. `t1_profiler true` draws a floating ImGui window on top of the **running** RTS loop (menus, loading, or gameplay). Sim keeps ticking. Window **X** is the same as `t1_profiler false`.

The dashboard has a **System cuts** table (green = running, red = bypassed): AI, pathfinding, collision, spatial queries. Cuts skip work only — they do not crash. Multithreading is shown as N/A (lockstep is one thread). Same flags persist and also exist as terminal `turn_off_*` commands. Living-unit hard cap is terminal `max_unit_limit_10k` (default on), not an ImGui cut.

| Piece | Path |
|-------|------|
| Timing core (zero-alloc when off) | `src/Data/Debug/RtsProfiler.cs` |
| ImGui table + 300-frame plot | `DebugOverlays/PerformancePanel.cs` |
| Host (shared with editor) | `ImGuiHost.DrawLiveOverlay` |

Scopes: `using (RtsProfiler.Scope("Pathfinding"))`. Sim may call `Scope`; it must not reference this assembly. Full contract: GDD `a3` §7.1.
