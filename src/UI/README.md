# `UI` — player-facing menus & HUD chrome

🧭 **Everything a player clicks that is not the isometric world.** Custom MonoGame SpriteBatch UI — no third-party UI framework.

|                          |                                            |
|--------------------------|--------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI`                              |
| **Depends on**           | Data (localization)                        |
| **Used by**              | Client (`UiRuntimeBootstrap` from `Game1`) |

```text
UI/
├── Core/            UiContext, screens, letterbox 1920×1080 canvas
├── Widgets/         button, label, panel, text, checkbox, dropdown, flags
├── Screens/         MainMenu, Skirmish, Settings, Pause, …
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
| Layout in **1920×1080** design space | Stretch widgets with the window (letterbox instead) |

World overlays (minimap, selection, health bars) → `src/Render/`.  
Editor / debug → `src/UI.ImGui/`.

**Workflow:** edit `Screens/` + `Widgets/` → `dotnet build` (MGCB font) → `dotnet run`.
