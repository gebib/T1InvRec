# `UI.ImGui` — editor & debug overlays

🛠️ **Developer tools only.** Map/scenario editors and in-match debug panels (ImGui.NET). Never ship this as the player menu path.

|                          |                                             |
|--------------------------|---------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI.ImGui`                         |
| **Depends on**           | Data, Sim, MonoGame, ImGui.NET              |
| **Used by**              | Client (Editor button / `EnableImGuiDebug`) |

```text
UI.ImGui/
├── ImGuiHost.cs / ImGuiMonoGameRenderer.cs
├── MapEditor/
├── ScenarioEditor/
└── DebugOverlays/   entity inspector, fog, path, net, perf, replay timeline
```

**Why separate from `UI`?** Player UI must stay SpriteBatch + C# so we control look, i18n, and input. ImGui is a fast *tooling* layer that is allowed to be ugly and English-only.
