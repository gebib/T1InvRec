# `UI.ImGui` — editor & debug overlays

🛠️ **Developer tools only.** Map/scenario editors and in-match debug panels (ImGui.NET). Never ship this as the player menu path.

|                          |                                             |
|--------------------------|---------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI.ImGui`                         |
| **Depends on**           | Data, Sim, MonoGame, ImGui.NET              |
| **Used by**              | Client (Editor button / live `hp_debug` overlay) |

```text
UI.ImGui/
├── ImGuiHost.cs / ImGuiMonoGameRenderer.cs
├── MapEditor/
├── ScenarioEditor/
└── DebugOverlays/   entity inspector, fog, path, net, perf, replay timeline
```

**Why separate from `UI`?** Player UI must stay SpriteBatch + C# so we control look, i18n, and input. ImGui is a fast *tooling* layer that is allowed to be ugly and English-only.

## Live Performance Analytics Dashboard (`hp_debug`)

The paused **Editor** button (`ClientViewMode.Editor`) is **not** the in-match profiler. `hp_debug true` draws a floating ImGui window on top of the **running** RTS loop (menus, loading, or gameplay). Sim keeps ticking. Window **X** is the same as `hp_debug false`.

| Piece | Path |
|-------|------|
| Timing core (zero-alloc when off) | `src/Data/Debug/RtsProfiler.cs` |
| ImGui table + 300-frame plot | `DebugOverlays/PerformancePanel.cs` |
| Host (shared with editor) | `ImGuiHost.DrawLiveOverlay` |

Scopes: `using (RtsProfiler.Scope("Pathfinding"))`. Sim may call `Scope`; it must not reference this assembly. Full contract: GDD `a3` §7.1.
