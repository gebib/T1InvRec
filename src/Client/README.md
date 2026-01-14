# `Client` — MonoGame host

🎮 **The game loop.** Owns the window, input, content pipeline, and **composition root**: it constructs Sim, Render, Audio, UI, Net and ticks them in order.

|                          |                                             |
|--------------------------|---------------------------------------------|
| **Namespace / assembly** | `T1InvRec.Client`                           |
| **Depends on**           | Sim, Data, Render, Audio, Net, UI, UI.ImGui |
| **Used by**              | `App` only                                  |

```text
Client/
├── Game1.cs                 MonoGame Game subclass (composition root)
├── DisplayPolicy.cs         1920×1080 launch + minimum; window may grow / fullscreen
├── ClientViewMode.cs        Menu, Loading, Gameplay, Pause, Editor
├── Debug/                   typed overlay over DebugTerminalSession
├── Core/                    ClientGameLoop, CommandBus, SimSnapshotBridge
├── Input/                   GDD action map (InputMap) + RTS cursor stub
├── Saving/                  prefs, campaign progress, save service
├── Services/                LocalizationBootstrap
├── Configuration/           GameConfig
└── Content/                 MGCB: UiMain.spritefont (+ Content.mgcb)
```

**Why it exists:** MonoGame *must* live in one place. Keeping it here protects `Sim` from graphics APIs.

**Menus:** `UiRuntimeBootstrap` + `MenuHost` draw the screenshot chrome (Single Player / Multiplayer / Editor / Quit). Two game windows on one PC: start `tools_and_docs/T1_Infrastructure/run.cmd`, then launch `T1InvRec.App` twice (optional `--steam-id=76561198000000001` to pin a DevAccount persona). The **Editor** button still switches `ClientViewMode`. **Quit** is confirmation then process exit. Esc and the mouse back button (XButton1) are always Back, never quit. The mouse forward button (XButton2) restores the menu screen you just left. Pause overlay (Resume / Options / Save / Load / Surrender / Exit to menu) sits on gameplay.

**Display:** the OS window launches at **1920×1080** and may grow or go fullscreen, but cannot shrink below that (`DisplayPolicy` + SDL minimum). Menus, loading, pause, and the debug terminal live in a **centered 1920×1080 frame** that does not upscale — extra window space is empty margin. Click hit-testing uses the same `LetterboxMath` as drawing.

**Debug terminal:** `Ctrl+Shift+T` opens a typed overlay (Source Code Pro 18px / line height 1) on the bottom-center of the 1920×1080 frame — 90% width, nearly full height, wheel / PgUp / PgDn to scroll. Commands are registered on `DebugCommandRegistry` — not a switch in `Game1`. `quit` closes the overlay, never the process. `credits` opens the credits screen. Esc still closes via PT-03 `PauseOrBack`.

**Does not belong here:** simulation rules, JSON definitions, GDD docs.
