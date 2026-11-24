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
Editor / debug → `src/UI.ImGui/`. The always-on **studio profiler** is ImGui + `T1InvRec.Data.Debug` registry.

**Menus (PT-05):** production-shaped widgets. Swap `content/T1InvRec/UI/Menus/atl_ui_*.png` later; labels stay from `strings.json`. Language is a flag button in the header (dropdown of native names). Quit is the confirmation button only. `credits` in the studio profiler opens the credits screen. Multiplayer callsigns may show a hardware rank prefix (`[UH-L5]`, GDD `a0` §17.14); Settings → GAME → System Rank Prefix hides it. First MP visit also shows the hardware readout.

**How interaction works.** Keyboard, mouse, and wheel share one focus (last-input-wins). Keyboard and wheel freeze hover so an idle cursor cannot steal highlight; mouse hover returns on click or after ~8px of movement. Enter and **middle mouse** confirm the **focused** control (Enter does not key-repeat). Left click confirms under the pointer. Esc and mouse back (XButton1) are always Back — they never quit. Mouse forward (XButton2) restores the previous menu. If the game window is not the OS foreground window, all input is ignored. Hold-repeat for arrows / Tab / Page Up-Down / Ctrl+Tab: **0.22s** delay, then **0.04s**. Wheel notches are the same as arrows (horizontal default is inverted vs Windows; Options can invert either wheel).

Full product tables: GDD [`a0` §9.3–9.5](../../tools_and_docs/docs/gdd/GddMD/a0_T1InvRec_GDD_V0.md). Technical notes: [`a3` §6.3](../../tools_and_docs/docs/gdd/GddMD/a3_GameArchitecture.md). Layouts: `DefaultMenuLayout`, `TextEditMap`, `DefaultInputLayout`.

### Frozen menu / shell shortcuts

| Input | What it does |
|-------|----------------|
| Left click | Activate the control under the pointer |
| Middle click | Same as Enter on the **focused** control |
| Vertical wheel | Step lists / cycle fields / globe (same as Down / Up) |
| Horizontal wheel | Same as Right / Left; does not close an open dropdown |
| Esc / mouse back (XButton1) | Back: close overlay → previous menu → unpause. Never quit |
| Mouse forward (XButton2) | Restore the menu / pause screen you just left |
| Enter | Confirm focused control (no key-repeat) |
| Tab / Shift+Tab | Next / previous focus (hold-repeats) |
| Arrow keys | Spatial focus / list step (hold-repeats) |
| Home / End | First / last focusable, or first / last dropdown row |
| Page Up / Page Down | Page the list (hold-repeats) |
| Ctrl+Tab / Ctrl+Shift+Tab | Next / previous page tab (Settings, Speedrun wall, custom-match chat). Ignores hover, focus, and open lists |
| Ctrl+W | Close current custom-match chat tab |
| Ctrl+Shift+T | Reopen last closed custom-match chat tab (**not** the studio profiler) |
| F5 | Refresh custom-match lobby list |
| Ctrl+N | Create a custom match |
| Grave / `~` / Ctrl+grave / Ctrl+Alt+T | Toggle studio profiler |

Bound but not yet driving widgets: F2, Alt+Down, Shift+Space, Ctrl+Home / Ctrl+End, menu Delete.

### Frozen text-edit shortcuts (fields, chat, terminal line)

Tab still leaves the field. Arrows / Home / End / Delete stay in the field while it is focused.

| Input | What it does |
|-------|----------------|
| Left / Right, Ctrl+Left / Ctrl+Right | Caret; by word |
| Home / End | Line start / end |
| Shift + moves | Extend selection |
| Ctrl+A | Select all |
| Ctrl+C / Ctrl+Insert | Copy |
| Ctrl+X / Shift+Delete | Cut |
| Ctrl+V / Shift+Insert | Paste (OS clipboard) |
| Ctrl+Z / Alt+Backspace | Undo |
| Ctrl+Y / Ctrl+Shift+Z | Redo |
| Backspace / Delete | Delete backward / forward |
| Ctrl+Backspace / Ctrl+Delete | Delete word |

**Workflow:** edit `Screens/` + `Widgets/` → `dotnet build` (MGCB font) → `dotnet run`.
