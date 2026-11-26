import { PHASE_TINT } from "../../themes";
import type { Phase } from "../../types";
import { C, H, L, N, confirm, read, sub, todo } from "../helpers";
import { TABLE_DEBUG, TABLE_INPUT } from "../tables";

export const PHASE_PT02: Phase = {
  id: "pt02",
  num: "PT-02",
  title: "Data definitions",
  emoji: "📋",
  accent: PHASE_TINT.ecs,
  summary:
    "First real implementation. Stub C# types already exist (empty TODO classes in src/Data). Fill them and add JSON under content/T1InvRec/Data/. Adding a unit later should be JSON + sprites, not new C# types.",
  exitCriteria: [
    "All spine buildings/units load and fail validation if a prereq is missing.",
    "data_hash is stable for the same JSON.",
    "English strings cover every menu label you will show in PT-05.",
  ],
  subphases: [
    sub("pt02-schema", "🧩", "Schemas & loader", [
      read(
        "pt02-s0",
        "Think of defs as the spreadsheet the whole game reads.",
        C,
        "A UnitDef is one row: id, faction, costs, weapon id, build-from building id, spritesheet id. The loader reads JSON into those types at boot. If a Ranger points at a missing weapon, validation fails before a match starts. You are filling types that already exist as empty classes — do not invent a parallel data model.",
      ),
      todo(
        "pt02-s1",
        "Fill stub types: UnitDef, BuildingDef, WeaponDef, FactionDef, TechTreeDef, MissionDef, MapDef.",
        C,
        "src/Data/Definitions. Each type needs the fields the spine requires (ids, costs, power, prereqs, weapons, objectives). Keep them data-only: no MonoGame types. Strings for asset ids, not Texture2D.",
      ),
      todo(
        "pt02-s2",
        "DefinitionValidator rejects broken refs, missing fields, bad faction folders.",
        C,
        "Write tests that feed a JSON pack with a missing prereq and assert failure. Valid pack must load. Faction folder codes are NAAF, ACF, UFO_Kethrani.",
      ),
      todo(
        "pt02-s3",
        "DataHashService + SimulationHashService print at boot; tests assert stability.",
        H,
        "Same JSON must always produce the same hash. Multiplayer will refuse to queue if two PCs disagree. Print the hash in the log so you can compare machines.",
      ),
    ]),
    sub("pt02-content", "📁", "Prototype pack under content/T1InvRec/", [
      todo(
        "pt02-c1",
        "JSON for 3 factions' spine buildings, units, weapons, tech prereqs, both superweapons.",
        C,
        "Include Particle Accelerator, Railgun Tank, Type-99 Dominator, Acquisition Skimmer, shared wall, Keth-Voran. UFO resources are ore/water/geo/specimens, not credits. One file-per-entity or grouped JSON is fine as long as the loader is the only reader.",
      ),
      todo(
        "pt02-c2",
        "Six MissionDef files with objectives, win, briefing string ids.",
        C,
        "NAAF First Contact / The Silence Breaks, ACF Eastern Watch / The Watchers, UFO Planetfall / First Harvest. Briefing text can be placeholder English.",
      ),
      todo(
        "pt02-c3",
        "MapDef stubs for those 6 + Hilo Bay (spawns, resources, water tiles).",
        C,
        "Real format, ugly tiles. Sizes: NAAF M1 128², NAAF M2 192²; others medium/small as freeze table. If tile painting is later, still emit a loadable stub with spawns.",
      ),
      todo(
        "pt02-c4",
          "English strings.json for menus, HUD, briefings, alerts. Fill every globe locale from LocaleCatalog.",
          H,
          "content/T1InvRec/Localization/{locale}/strings.json. English is default and fallback. Globe locales: en, zh-Hans, ru, de, es, pt-BR, fr, ja, ko, pl, it, tr, cs, uk. Every PT-05/06 label needs a key so UI never hard-codes English.",
      ),
      todo(
        "pt02-c5",
        "Placeholder art entries referenced by defs so loaders do not 404.",
        N,
        "Colored boxes or 1×1 PNGs with the final filenames from PT-00 asset tables. Swap later without changing JSON ids.",
      ),
    ]),
  ],
};

export const PHASE_PT03: Phase = {
  id: "pt03",
  num: "PT-03",
  title: "Input architecture",
  emoji: "⌨️",
  accent: PHASE_TINT.ui,
  summary:
    "Full GDD default keyboard/mouse map behind an action map. Remap UI is production — action names must already exist so remap is data later, not a rewrite.",
  exitCriteria: [
    "Every GDD §9 binding has an action id and a default chord.",
    "Contexts: Menu, Gameplay, Pause, Terminal, Text — Esc and grave/`~` obey the stack.",
    "No raw Key.Escape checks scattered in screens (go through the map).",
  ],
  subphases: [
    sub(
      "pt03-map",
      "🗺️",
      "Action map + contexts",
      [
        read(
          "pt03-r0",
          "An action map is a translation table: physical key → named game action.",
          C,
          "Screens subscribe to PauseOrBack, not Keys.Escape. Later, remap UI edits a JSON layout. Unused GDD binds (Cheer) still have ids that do nothing. That is cheaper than adding them in production with a refactor.",
        ),
        todo(
          "pt03-a1",
          "Introduce InputAction ids (Select, Command, Pan, PauseOrBack, ToggleTerminal, …).",
          C,
          "Cover every cluster in the table. Include Cheer as a no-op. Store defaults in a JSON file next to other config so the shape exists even without a remap screen.",
        ),
        todo(
          "pt03-a2",
          "Context stack: Menu / Gameplay / Pause / Terminal. Top context wins.",
          C,
          "When the studio profiler is open it eats keys except those the panel defines. Gameplay does not also pause while the panel is open.",
        ),
        todo(
          "pt03-a3",
          "Esc / mouse back: close the studio profiler if open; else pause in gameplay; else Back on menus. Mouse forward restores the menu screen you just left. Never quit the app.",
          C,
          "Quit is a button on the main menu. Today's shell may exit on Esc — replace that. Credits skip with Esc is Back (leave credits), not process exit.",
        ),
        todo(
          "pt03-a4",
          "Grave / ~, Ctrl+grave, or Ctrl+Alt+T toggles the studio profiler in every context, including menus and mid-match. Ctrl+Shift+T is the frozen reopen-tab chord, not the profiler.",
          C,
        ),
        todo(
          "pt03-a5",
          "Persist default layout file shape (JSON).",
          H,
          "Load it at boot. If the file is missing, write defaults. Do not ship a remap UI.",
        ),
        confirm(
          "pt03-a6",
          "Do not ship remap UI, DualShock/Xbox, or analog camera in Prototype 1.",
          L,
        ),
        confirm(
          "pt03-a7",
          "LMB: empty / 1-unit drag = box select (pick on release); click = command. MMB-drag = lasso select (1px lime tight dashes like the box; the loop closes with a chord on release only). With 2+ selected, LMB-drag paints a formation (wait until release); a second stroke before the last ghost dies splits the selection evenly across every living line. Ctrl+LMB force-fires the clicked ground until a new order.",
          C,
          "Locked GDD §2 pillar / §9.1 / §12.5. Drawn formations are the core tactic-assist system — not a debug overlay. Keep them.",
        ),
      ],
      {
        ascii: [
          "  [` / ~ / Ctrl+` / Ctrl+Alt+T] ── always ──► Studio profiler",
          "  [Esc]",
          "     if Profiler open ──► close Profiler",
          "     else if Gameplay ──► Pause menu",
          "     else if Pause    ──► resume",
          "     else             ──► Menu Back (never quit the app)",
        ].join("\n"),
        tables: [TABLE_INPUT],
      },
    ),
  ],
};

export const PHASE_PT04: Phase = {
  id: "pt04",
  num: "PT-04",
  title: "Client shell & studio profiler",
  emoji: "🖥️",
  accent: PHASE_TINT.ui,
  summary:
    "One exe, view modes, and a studio profiler that works even before the world exists. Expand commands as systems come online; register them from modules, do not hard-code a giant switch in Game1.",
  exitCriteria: [
    "App boots to main menu (placeholder art OK).",
    "Grave / ~ / Ctrl+grave / Ctrl+Alt+T opens the studio profiler; help lists commands; Esc closes it.",
    "Profiler still works after entering a match.",
  ],
  subphases: [
    sub("pt04-shell", "🚀", "Client view modes", [
      todo(
        "pt04-s1",
        "ClientViewMode: Menu, Loading, Gameplay, Pause, Editor (ImGui optional).",
        C,
        "Shell already has MainMenu + Editor. Extend Game1; do not throw it away. Pause is a mode on top of Gameplay, not a separate world.",
      ),
      todo(
        "pt04-s2",
        "Loading screen hook (black panel + text is enough).",
        N,
        "You will use this when maps take more than a frame to load. Wire the hook now so PT-09/10 do not invent a second loading path.",
      ),
      todo(
        "pt04-s3",
        "Letterbox / 1080p and 1440p scale smoke test.",
        H,
        "Design space is 1920×1080. On other resolutions, letterbox or scale uniformly. Click hit-testing must match what you see.",
      ),
    ]),
    sub("pt04-term", "💻", "Studio profiler (always available)", [
      todo(
        "pt04-t1",
        "Studio panel: left command rail, live metrics, output log; does not pause Sim unless a command says so.",
        C,
        "Developer controls drawn over the game. quit closes the panel, not the process.",
      ),
      todo(
        "pt04-t2",
        "Built-ins: help, clear, quit, version, data_hash, unlock_campaigns.",
        C,
        "unlock_campaigns bypasses GDD emblem locks for testing. help lists commands under [PLAYER] (ships with the game) and [DEVELOPER] (testing only), each with usage and a short description.",
      ),
      todo(
        "pt04-t3",
        "Register module commands as those systems exist (table).",
        H,
        "When fog exists, Fog Of War turns the overlay on or off. Unknown names print an error. No crash. Commands that need a match say so if used on the menu. Render: Debug Hud is the SpriteBatch telemetry overlay from boot; ~ opens the live ImGui Studio Profiler (does not pause the match). Window X hides it. set_default_window_size [hd | 2k | widthxheight] sets the OS game window size (applied now, persisted as the next-launch default; drag-resize is not remembered). Scale: max_unit_limit_10k [isEnabled] (default true) enforces the 10,000 living-unit hard cap. reset [game] [debug] [profiler] [all] deletes those local saves. Studio-only: ai_can_bookmark [isEnabled] lets AI plant tactical marks near the human HQ (including under fog); off by default.",
      ),
      todo(
        "pt04-t4",
        "Unknown command prints an error; no crash.",
        N,
      ),
    ], { tables: [TABLE_DEBUG] }),
  ],
};

export const PHASE_PT05: Phase = {
  id: "pt05",
  num: "PT-05",
  title: "Menu system",
  emoji: "🎛️",
  accent: PHASE_TINT.ui,
  summary:
    "Production technique, placeholder atlas. Every button either works or is visibly locked. Online screens are real flows against the backend (show connection state if the other PC is not up).",
  exitCriteria: [
    "Full navigation: Main → every child → Back, without dead ends.",
    "Campaign shows 3 emblems only.",
    "Multiplayer hub exposes Quick Match, Custom Games, LAN, Replays, Profile/Ranked.",
    "Credits screen runs end-to-end (debug command until campaign exists).",
  ],
  subphases: [
    sub(
      "pt05-main",
      "🏠",
      "Main menu & chrome",
      [
        read(
          "pt05-r0",
          "A screen stack is a list of full-screen pages. Back pops. Focus is which button is highlighted.",
          C,
          "Replace today's stub MainMenuScreen (welcome / Editor / flags). Widgets are reusable (button, list, emblem). Labels come from strings.json, never string literals. Layout follows your Figma/screenshots in source_assets/ui_ref/.",
        ),
        todo(
          "pt05-m1",
          "Screen stack + focus + keyboard/mouse-first button widgets (gamepad-ready, not required).",
          C,
          "Last-input-wins: keyboard and wheel freeze hover; mouse re-arms on click or ~8px move. Enter / middle-click confirm the focused control (Enter does not repeat). Wheel notches = arrows. Esc / mouse back never quit. Full chords: GDD a0 §9.3.",
        ),
        todo(
          "pt05-m2",
          "Main: Campaigns, Skirmish, Multiplayer, Options, Credits, Intel Archive.",
          C,
          "Plus an explicit Quit button. Esc is Back, not quit.",
        ),
        todo(
          "pt05-m3",
          "Placeholder holographic-Hawaii background (color/loop OK).",
          H,
        ),
        todo(
          "pt05-m4",
          "Ambient menu audio hook (one loop + optional radio-chatter).",
          N,
        ),
        todo(
          "pt05-m5",
          "All labels from the English string table.",
          H,
        ),
      ],
      {
        ascii: [
          "MAIN",
          " ├─ CAMPAIGNS ── 3 emblems (NAAF / ACF / UFO) + lock/progress",
          " ├─ SKIRMISH ── map, factions, AI, difficulty, speed, start",
          " ├─ MULTIPLAYER",
          " │    ├─ Quick Match",
          " │    ├─ Custom Games",
          " │    ├─ LAN",
          " │    ├─ Replays",
          " │    └─ Profile / Ranked",
          " ├─ OPTIONS ── graphics, audio, controls (view defaults; remap later)",
          " ├─ CREDITS",
          " ├─ INTEL ARCHIVE ── stub entries OK, unlock hooks real",
          " └─ QUIT ── confirmation, then exit process",
        ].join("\n"),
      },
    ),
    sub("pt05-campaign-ui", "🎖️", "Campaign select", [
      todo("pt05-c1", "Three emblems. No Defector slot.", C),
      todo(
        "pt05-c2",
        "GDD story locks in play; debug unlock_campaigns bypasses them.",
        C,
        "ACF/UFO locked until story beats. M2 locked until M1 won. Campaign-complete mark after M2. Persist flags on disk (full save system can wait until PT-14, but the flags must survive a restart).",
      ),
      todo(
        "pt05-c3",
        "Briefing screen (title, objectives, Start) using MissionDef text.",
        C,
      ),
      todo(
        "pt05-c4",
        "Speedrun entry from campaign or main (same two missions, timer on).",
        H,
        "The timer and rules are PT-14; the menu entry and flag must exist so you do not add a second campaign flow later.",
      ),
    ]),
    sub("pt05-skirmish-ui", "⚔️", "Skirmish setup", [
      todo("pt05-k1", "Map list includes Hilo Bay.", C),
      todo(
        "pt05-k2",
        "Slots: human + AI, faction, team, color, difficulty (Easy–Brutal).",
        C,
        "This screen only records a MatchSetup object. Starting the match is PT-10. You can disable Start until Sim exists, but the controls should work.",
      ),
      todo("pt05-k3", "Victory condition picker (Annihilation / Capture HQ / Destroy HQ).", H),
      todo("pt05-k4", "Game speed picker (SP only).", N),
    ]),
    sub("pt05-mp-ui", "🌐", "Online & LAN menus (screens now, live in PT-15–17)", [
      todo("pt05-o1", "Multiplayer hub with all GDD online children.", C),
      todo("pt05-o2", "LAN: host / browse / direct IP / player slots / ready / start.", C),
      todo("pt05-o3", "Custom Games: create/browse, map, factions, privacy, version/hash line.", C),
      todo("pt05-o4", "Quick Match: queue, cancel, found-match, fail if backend down.", C),
      todo("pt05-o5", "Ranked / Profile: nickname, dummy MMR, history, season, hardware rank prefix — Backend APIs.", C),
      todo("pt05-o6", "Replays: list local, watch, metadata from backend when online.", H),
      todo(
        "pt05-o7",
        "Survival / Co-op: visible LOCKED with a reason (not silently missing).",
        L,
      ),
    ]),
    sub("pt05-options", "⚙️", "Options & credits", [
      todo(
        "pt05-p1",
        "Graphics / audio / controls screens. Controls shows GDD defaults (read-only OK). GAME: System Rank Prefix On/Off (GDD a0 §17.14).",
        C,
      ),
      todo("pt05-p2", "Save user prefs (volume, resolution, fog, language from LocaleCatalog).", H),
      todo(
        "pt05-p3",
        "Credits: scroll, studio, post-credits line from GDD, skip with Esc/click.",
        C,
      ),
      todo("pt05-p4", "Intel Archive: list + locked pads; unlock when campaign flags say so.", N),
    ]),
  ],
};

export const PHASE_PT06: Phase = {
  id: "pt06",
  num: "PT-06",
  title: "HUD",
  emoji: "📡",
  accent: PHASE_TINT.ui,
  summary:
    "In-match chrome from Figma, driven by view-models. Fake data is allowed until Sim is wired — the widget set must not change later, only the data source.",
  exitCriteria: [
    "HUD layout matches Figma well enough at 1080p/1440p.",
    "Faction-aware resources (credits vs ore/water/specimens/geo).",
    "Build/command card uses QWER tabs and emits commands.",
    "Pause overlay uses the input stack from PT-03.",
  ],
  subphases: [
    sub("pt06-vm", "🔌", "View-model wall", [
      read(
        "pt06-r0",
        "A view-model is a plain C# object the UI binds to. It is not the Sim.",
        C,
        "GameHudViewModel exposes numbers and strings: credits, power, selected unit name. First, a fake provider fills it with constants so you can layout widgets. Later, SimSnapshotBridge copies from the last Sim snapshot. Widgets do not change. Never pass Sim entity classes into SpriteBatch UI code.",
      ),
      todo(
        "pt06-v1",
        "GameHudViewModel: resources, power, selection, queues, objectives, alerts — no raw Sim types in UI.",
        C,
      ),
      todo(
        "pt06-v2",
        "Drive HUD from a fake provider, then swap to SimSnapshotBridge without rewriting widgets.",
        C,
        "You can open a dummy gameplay view from a debug command to look at the HUD before PT-10.",
      ),
    ]),
    sub("pt06-widgets", "🖼️", "HUD widgets", [
      todo("pt06-w1", "Resource bar (faction-aware).", C, "NAAF/ACF: credits (and ore if shown). UFO: ore, water, specimens, geo."),
      todo("pt06-w2", "Power meter (low-power warning).", C),
      todo("pt06-w3", "Minimap frame (fog texture can be solid until PT-09).", C),
      todo(
        "pt06-w4",
        "Selection panel + command card / build menu (Q W E R).",
        C,
        "Tabs are structure / armory / infantry / units as in the GDD. Clicking a build button enqueues a command intent, it does not spawn a building in the UI.",
      ),
      todo("pt06-w5", "Objectives ticker + alert toasts (under attack, unit ready, superweapon).", C),
      todo("pt06-w6", "Superweapon charge slots.", H),
      todo("pt06-w7", "Diplomacy overlay (Tab) — ally / war; functional vs AI slots.", H),
      todo("pt06-w8", "Chat (Enter / Backspace) — local stub until MP; same widget.", H),
      todo(
        "pt06-w9",
        "Pause menu: resume, settings, save, load, surrender, exit to menu.",
        C,
        "No Esc-to-quit. Save/load can no-op until PT-07/14 but the buttons exist (disabled with a reason if needed).",
      ),
      todo("pt06-w10", "Sell / repair modes (L / K) with cursor change.", H),
    ]),
  ],
};
