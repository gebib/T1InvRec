# `UI` — player-facing menus & HUD chrome

🧭 **Everything a player clicks that is not the isometric world.** Custom MonoGame SpriteBatch UI — no third-party UI framework.

|                          |                                            |
|--------------------------|--------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI`                              |
| **Depends on**           | Data (localization)                        |
| **Used by**              | Client (`UiRuntimeBootstrap` from `Game1`) |

```text
UI/
├── Core/            UiContext, CodeFont (terminal), screens, centered 1920×1080 canvas
├── Widgets/         button, label, panel, text, checkbox, dropdown, flags
├── Screens/         MainMenu, Loading/Pause chrome (`ShellOverlays`), Skirmish, Settings, …
├── Menus/           controllers (navigation intents)
├── HUD/             in-match chrome + chat controller
├── Lobby/           lobby controller
├── Multiplayer/     hub / LAN / ranked / custom (UI only)
├── Campaign/        briefing controller
├── Replays/         browser / viewer controllers
├── Settings/        settings controller
├── Localization/    UiLocalizationBridge
├── ViewModels/      HUD VM (no raw Sim)
└── Infrastructure/  bootstrap + navigation
```

**Rules**

| Do                                   | Don’t                                               |
|--------------------------------------|-----------------------------------------------------|
| Bind to **view models**              | Touch Sim stores                                    |
| Emit **command intents** via Client  | Mutate units from a click handler                   |
| Layout in a **centered 1920×1080** frame (never upscale) | Stretch widgets with the window |

World overlays (minimap, selection, health bars) → `src/Render/`.  
Editor / debug → `src/UI.ImGui/`. The always-on **debug terminal** is Client overlay + `T1InvRec.Data.Debug` registry.

**Workflow:** edit `Screens/` + `Widgets/` → `dotnet build` (MGCB font) → `dotnet run`.
