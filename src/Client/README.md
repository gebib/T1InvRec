# `Client` — MonoGame host

🎮 **The game loop.** Owns the window, input, content pipeline, and **composition root**: it constructs Sim, Render, Audio, UI, Net and ticks them in order.

|                          |                                             |
|--------------------------|---------------------------------------------|
| **Namespace / assembly** | `T1InvRec.Client`                           |
| **Depends on**           | Sim, Data, Render, Audio, Net, UI, UI.ImGui |
| **Used by**              | `App` only                                  |

```text
Client/
├── Game1.cs                 MonoGame Game subclass
├── DisplayPolicy.cs         1920×1080 windowed launch; back buffer = client size
├── ClientViewMode.cs        menu vs in-match vs editor
├── Core/                    ClientGameLoop, CommandBus, SimSnapshotBridge
├── Input/                   GDD action map (InputMap) + RTS cursor stub
├── Saving/                  prefs, campaign progress stubs, save service
├── Services/                LocalizationBootstrap
├── Configuration/           GameConfig
└── Content/                 MGCB: UiMain.spritefont (+ Content.mgcb)
```

**Why it exists:** MonoGame *must* live in one place. Keeping it here protects `Sim` from graphics APIs.

**Display:** menus use a **fixed 1920×1080 design canvas** (letterboxed, centered). The OS window may resize/maximize; `DisplayPolicy` keeps the back buffer 1:1 with the client area so the GPU does
not stretch the UI.

**Does not belong here:** simulation rules, JSON definitions, GDD docs.
