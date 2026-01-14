# `UI` — player-facing menus & HUD chrome

🧭 **Everything a player clicks that is not the isometric world.** Custom MonoGame SpriteBatch UI — no third-party UI framework.

|                          |                                            |
|--------------------------|--------------------------------------------|
| **Namespace / assembly** | `T1InvRec.UI`                              |
| **Depends on**           | Data (localization, campaign flags, match setup) |
| **Used by**              | Client (`UiRuntimeBootstrap` from `Game1`) |

```text
UI/
├── Core/            UiManager, UiElement tree, snap/pixel/tint, table grid, screen stack
├── Shaders/         UiSdf.fx (MSDF path; compiled via Client Content)
├── Widgets/         atlas button (single-source tint), slider, cycle field, text field, focus list, label
├── Screens/         Main, Single Player, Campaign, Skirmish, MP children, Options, Credits, Intel, Pause
├── Menus/           chrome, holographic background, audio hook
├── HUD/             in-match chrome + chat controller (PT-06)
├── Lobby/           lobby controller
├── Multiplayer/     hub controllers (screens own the flows)
├── Campaign/        briefing controller
├── Replays/         browser / viewer controllers
├── Settings/        settings controller
├── Localization/    UiLocalizationBridge
├── ViewModels/      HUD VM (no raw Sim)
└── Infrastructure/  bootstrap, MenuHost, studio HTTP interface
```

**Rules**

| Do                                   | Don’t                                               |
|--------------------------------------|-----------------------------------------------------|
| Bind to **view models** / `MenuHost` | Touch Sim stores                                    |
| Emit **command intents** via Client  | Mutate units from a click handler                   |
| Layout in a **centered 1920×1080** floating plate (never upscale). Full-window environment (still / later 3D) sits behind it at native pixels. | Stretch widgets or the placeholder still with the window |
| Draw solids from the **1×1 white texel**; snap positions to integers; **LinearClamp** for the UI pass (coverage-AA Orbitron / Source Code Pro). Native photos use **PointClamp** at 1:1. | Pre-rendered PNG fills, GPU-scaling a SpriteFont atlas, stretching UI frames off their source size |
| Blit `atl_ui_buttons` idle frame + **state tint**, overlay **string-table** labels | Hard-code English or blit the full mockup PNG as the live background |

World overlays (minimap, selection, health bars) → `src/Render/`.  
Editor / debug → `src/UI.ImGui/`. The always-on **debug terminal** is Client overlay + `T1InvRec.Data.Debug` registry.

**Menus (PT-05):** production-shaped widgets. Swap `content/T1InvRec/UI/Menus/atl_ui_*.png` later; labels stay from `strings.json`. Language is a flag button in the header (dropdown of native names). Esc is Back. Quit is the confirmation button only. `credits` in the debug terminal opens the credits screen.

**Workflow:** edit `Screens/` + `Widgets/` → `dotnet build` (MGCB font) → `dotnet run`.
