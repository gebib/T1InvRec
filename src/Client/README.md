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
├── Debug/                   studio profiler wiring over DebugTerminalSession
├── Core/                    ClientGameLoop, CommandBus, SimSnapshotBridge
├── Input/                   GDD action map (InputMap) + RTS cursor stub
├── Saving/                  prefs, campaign progress, save service, hardware profile cache
├── Services/                LocalizationBootstrap
├── Configuration/           GameConfig
└── Content/                 MGCB: UiMain.spritefont (+ Content.mgcb)
```

**Why it exists:** MonoGame *must* live in one place. Keeping it here protects `Sim` from graphics APIs.

**Menus:** `UiRuntimeBootstrap` + `MenuHost` draw the screenshot chrome (Single Player / Multiplayer / Editor / Quit). Two game windows on one PC: start `tools_and_docs/T1_Infrastructure/run.cmd`, then launch `T1InvRec.App` twice (optional `--steam-id=76561198000000001` to pin a DevAccount persona). The **Editor** button still switches `ClientViewMode`. **Quit** is confirmation then process exit. Esc and the mouse back button (XButton1) are always Back, never quit. The mouse forward button (XButton2) restores the menu screen you just left. Enter / middle-click confirm the focused control. Keyboard and wheel freeze hover (last-input-wins). Pause overlay (Resume / Options / Save / Load / Surrender / Exit to menu) sits on gameplay. Shortcut tables: [src/UI/README.md](../UI/README.md) and GDD `a0` §9.3–9.5.

**In-match mouse:** empty or 1-unit **LMB-drag** is the axis-aligned box (pick on **release**). **MMB-drag** paints a freehand lasso (1px lime tight dashes like the box; the loop closes on **release** only). 2+ selected + LMB-drag paints a formation line. Menu middle-click still confirms the focused control.

**Display:** the OS window launches at **1920×1080** and may grow or go fullscreen, but cannot shrink below that (`DisplayPolicy` + SDL minimum). After boot it syncs to the **display the window is on** (`SDL_GetWindowDisplayIndex` + bounds / desktop mode): Settings lists presets and modes that fit that monitor, and a new install (or a saved size that no longer fits) uses that monitor’s native max. `set_default_window_size [hd | 2k | widthxheight]` sets the windowed size (applied immediately, persisted as the next-launch default). Drag-resize is not remembered. Menus, loading, and pause live in a **centered 1920×1080 frame** that does not upscale — extra window space is empty margin. HUD and world sprites stay **1:1 design pixels** (never grow with 1440p / 4K / 5120×2160). Extra pixels show more of the map. Click hit-testing uses the same `LetterboxMath` as drawing.

**Hardware rank:** on boot `SystemHardwareProbe` reads CPU / GPU / RAM / displays. Snapshot + tag cache in `config/platform/hardware_profile.json`. After studio auth, the client ranks the machine (`POST /v1/hardware/catalog-scores`, `POST /v1/hardware/rank`) unless the fingerprint is unchanged. This is **not** military rank and **not** Sim state. Player spec: GDD `a0` §17.14. Disclosure: `tools_and_docs/docs/agreements/end-user-agreement-notes.md`.

**Studio profiler:** compiled in when MSBuild `T1DevTools` is true (Debug default; Release default off — see root README). Debug boot prints a **vitals** block to the IDE terminal (display the window is on, resolution, hashes, GPU/CPU/RAM, studio URL, unit caps) then normal logs. Menu hover is not logged. Grave / `~`, Ctrl+grave, or Ctrl+Alt+T opens the ImGui studio panel (left command rail + live metrics / output log). **Ctrl+Shift+T is not this** (that chord reopens a custom-match chat tab). Commands are registered on `DebugCommandRegistry` — not a switch in `Game1`. `quit` closes the panel, never the process. `credits` opens the credits screen. Esc still closes via `PauseOrBack`. If the window is not the OS foreground, `InputListen` drops all device input. **Game speed** and **frame cap** in the profiler do not change sim tick rate (10 Hz); unit walking is smoothed by interpolating draw between ticks.

**Live profiler vs SpriteBatch telemetry:** `debug_hud [isEnabled]` is the SpriteBatch overlay from boot (FPS, GC, unit counts). `~` turns on `RtsProfiler` and the ImGui **Studio Profiler** on the **running** match — it does not switch to Editor mode and does not pause Sim. Window X / `~` / Esc hides it. The dashboard’s **System cuts** (green/red) isolate AI, pathfinding, collision, and spatial queries without crashing. See GDD `a3` §7.1 and `src/UI.ImGui/README.md`.

**Unit cap:** product hard cap is 10,000 living units (ADR 0004). `max_unit_limit_10k [isEnabled]` (default **true**) enforces it. `max_unit_limit_10k false` lets `spawn_infantry` / `spawn_vehicle` / train go past 10k for this process.

**Does not belong here:** simulation rules, JSON definitions, GDD docs.
