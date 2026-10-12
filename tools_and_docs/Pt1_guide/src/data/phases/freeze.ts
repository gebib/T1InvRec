import { PHASE_TINT } from "../../themes";
import type { Phase } from "../../types";
import { C, H, N, confirm, read, sub, todo } from "../helpers";
import {
  TABLE_ACF,
  TABLE_ACF_ART,
  TABLE_AUDIO,
  TABLE_CAMPAIGN,
  TABLE_CURSORS,
  TABLE_DECISIONS,
  TABLE_DONE_VS_LATER,
  TABLE_DROP_ROOT,
  TABLE_HUD,
  TABLE_NAAF,
  TABLE_NAAF_ART,
  TABLE_OUT,
  TABLE_TERRAIN,
  TABLE_UFO,
  TABLE_UFO_ART,
  TABLE_UI_MENUS,
  TABLE_VFX,
  TABLE_WALL,
} from "../tables";

export const PHASE_PT00: Phase = {
  id: "pt00",
  num: "PT-00",
  title: "Scope freeze",
  emoji: "🧊",
  accent: PHASE_TINT.foundation,
  summary:
    "Read and agree the contract before any prototype code. This web app is the only Prototype 1 roadmap. GDD a5 is full production — do not use it as the daily order. Tick Read/Confirm rows after you absorb them. Do-this rows are the few actions this freeze actually needs.",
  exitCriteria: [
    "You agree the tables in this phase are the prototype contract.",
    "Daily work is on a3_patch_and_feature (newest). Collect onto a2_minor, then combine into a1_major when that set is the new stable.",
    "Nothing later expands catalog (extra missions, factions, languages) without updating this freeze first.",
  ],
  subphases: [
    sub(
      "pt00-contract",
      "📜",
      "What we are building",
      [
        read(
          "pt00-c1",
          "This web app is the only prototype roadmap.",
          C,
          "GDD a5 (P00–P24) is the full production plan to release. Prototype 1 is the slice in this app (PT-00–PT-21). PT-00–PT-18 is the systems slice (menus, HUD, spine, 6 missions, speedrun, LAN/studio). PT-19–PT-21 prove logistics warfare is fun, readable, and measurable at the **8,000 playable / 10,000 hard** unit caps (ADR 0004) — added after the systems slice so finished gates stay ticked. Do not recreate the repo: solution, stub modules, GDD, T1_Infrastructure, and this guide already exist. After PT-21, leftover is atlas/audio polish, remaining catalog, remaining missions, remap UI, real platform SDK, 8k @ 60 FPS polish, CGI — not missing systems.",
        ),
        read(
          "pt00-c2",
          "Game lanes: only a1 / a2 / a3. a3 daily; a2 collects; a1 is last big stable.",
          C,
          "There are only three branches. a3_patch_and_feature is where new work lands (game, Pt1_guide, T1_Infrastructure, docs). a2_minor collects finished features from a3. a1_major is the last big stable version — merge a2 into it when that collector is ready to become the new stable.",
        ),
        read(
          "pt00-c3",
          "Menus and HUD use production technique even with placeholder art.",
          C,
          "Screen stack, view-models, string table, command intents. The UI never writes into Sim stores. Placeholder Blender isometric art is OK. You will swap a polished Ui_atlas later without rewriting screens.",
        ),
        confirm(
          "pt00-c4",
          "Scratch Python and one-off generators live only in tools_and_docs/tmp/.",
          N,
          "That folder is gitignored except README.md. Do not put canonical GDD, shipped content, or code the game must compile there.",
        ),
        confirm(
          "pt00-c5",
          "Kickoff decisions in the table below are locked.",
          C,
          "If you change one, change this guide in the same change. Agents must not guess these. This app replaced the old standalone brief / asset-drop markdown files.",
        ),
      ],
      {
        intro:
          "Studio HTTP is tools_and_docs/T1_Infrastructure (same git, not the game, not in T1InvRec.sln). Steam stays in src/Platform (DevAccount now). The client must not care whether the host is local or production.",
        ascii: [
          "  a1_major                      last big stable version",
          "  a2_minor                      collector of finished features from a3",
          "  a3_patch_and_feature          ◄── YOU ARE HERE (newest work)",
          "",
          "  tools_and_docs/",
          "    docs/                 GDD a0–a5, ADRs, overview",
          "    T1_Infrastructure/    studio HTTP + SQLite (not the game)",
          "    Pt1_guide/            THIS web app — the prototype contract",
          "    Pipeline/             asset import (not runtime)",
          "",
          "  production later ──► swap Ui_atlas + remaining units/missions + polish audio + 8k 60fps",
        ].join("\n"),
        tables: [TABLE_DONE_VS_LATER, TABLE_DECISIONS],
      },
    ),
    sub(
      "pt00-content",
      "📦",
      "Content freeze",
      [
        confirm(
          "pt00-f1",
          "Three factions / three campaign emblems only: NAAF, ACF, UFO (Keth'rani).",
          C,
          "No fourth emblem. Survival and co-op may appear as locked rows with a reason, not as missing screens.",
        ),
        confirm(
          "pt00-f2",
          "Exactly the first two GDD missions per faction. Winning both = that campaign is won.",
          C,
          "When all three campaigns are complete, credits and the GDD post-credits line run. Speedrun uses only these two missions per faction (and a 3-faction route).",
        ),
        confirm(
          "pt00-f3",
          "Defector is not a 4th emblem. Fold Keth-Voran into UFO M1 or M2 as a scripted special.",
          C,
        ),
        confirm(
          "pt00-f4",
          "Fourteen UI languages on the globe. English remains the development default and missing-key fallback.",
          C,
          "en, zh-Hans, ru, de, es, pt-BR, fr, ja, ko, pl, it, tr, cs, uk. Every label still has an English key. Arabic, Amharic, and other shipped OFL faces stay chat/nickname fallbacks — not extra globe locales. Do not add more languages without updating this freeze.",
        ),
        confirm(
          "pt00-f5",
          "Six campaign maps + Hilo Bay. Placeholder terrain OK; real map format required.",
          C,
        ),
        confirm(
          "pt00-f6",
          "Placeholder sprites / SFX / VFX OK. Missing a system is not OK. Missing a polish pass is OK.",
          C,
        ),
      ],
      { tables: [TABLE_CAMPAIGN, TABLE_OUT] },
    ),
    sub(
      "pt00-roster",
      "🪖",
      "Tech-tree spine",
      [
        confirm(
          "pt00-r1",
          "Spine = one of each gate + both superweapons per faction.",
          C,
          "Gates: HQ/MCV, power, economy, barracks, factory, radar, air, naval, repair, tech (T2), plus both superweapons. One trainable unit per production building plus harvester/MCV. PT-19 adds Combat Engineer / Field Engineer, Container Truck, capturable oil, and depleting ore patches — those are logistics-slice extras, not a reason to uncheck this gate.",
        ),
        confirm(
          "pt00-r2",
          "T2 locked: NAAF Railgun Tank, ACF Type-99 Dominator, UFO Acquisition Skimmer.",
          H,
        ),
        confirm(
          "pt00-r3",
          "One shared fully segmentable wall type (16 NESW tiles + destroyed).",
          N,
          "Not three faction walls. Auto-tile from a 16-bit NESW connection mask. Construction can reuse the generic build overlay.",
        ),
        confirm(
          "pt00-r4",
          "Skip country specialists and extra T2 variants.",
          N,
        ),
        confirm(
          "pt00-r5",
          "UFO economy is ore / water / geothermal / specimens — not fake credits.",
          C,
        ),
        confirm(
          "pt00-r6",
          "NAAF Particle Accelerator is an extra spine building (Antimatter prereq).",
          C,
        ),
      ],
      {
        intro:
          "One of each production/economy gate is the cheapest way to implement the real tech tree. Extra units are production.",
        tables: [TABLE_NAAF, TABLE_ACF, TABLE_UFO],
      },
    ),
    sub(
      "pt00-assets",
      "🎨",
      "Assets to prepare (drop pack)",
      [
        read(
          "pt00-a0",
          "You prepare files; we implement against these names.",
          C,
          "Ugly / low-effort Blender isometric is OK. A missing file the loader expects is not OK. Packed atlas PNG + json, or a folder of PNGs we will pack. Units: 32 facings, 1–2 frames per anim is enough. Buildings: one iso facing. Naming follows GDD a4 (atl_, T_Icon_, S_SFX_). Faction folders: NAAF, ACF, UFO_Kethrani.",
        ),
        todo(
          "pt00-a1",
          "Create the drop folders (runtime + optional masters).",
          H,
          "Runtime: content/T1InvRec/UI, Environment, Factions/{NAAF,ACF,UFO_Kethrani}/Sprites, VFX, Audio, Maps. Masters: source_assets/blender, ui_ref, audio_masters. Layout screenshots: source_assets/ui_ref/ (menu_main, campaigns, skirmish, mp, options, hud_naaf/acf/ufo, pause, command_card).",
        ),
        todo(
          "pt00-a2",
          "Drop menu + HUD + cursor placeholders listed in the tables.",
          H,
          "Does not have to be pretty. Every row still needs a file. HUD icons/portraits: one pair per spine entity including Particle Accelerator, Railgun Tank, Type-99 Dominator, Acquisition Skimmer, Keth-Voran, wall.",
        ),
        todo(
          "pt00-a3",
          "Drop terrain tiles, neutrals, wall 16-tile set, and map paints or .map stubs.",
          H,
          "If .map format is not frozen yet, a top-down PNG paint plus size note is enough; we convert in PT-02/PT-09. Include Hilo Bay.",
        ),
        todo(
          "pt00-a4",
          "Drop spine building and unit atlases (or 1×1 placeholders with the final names).",
          C,
          "Mobile: idle, move, attack or work, death; harvesters harvest; MCV/Driller packed+deploy. Buildings: construct, idle, damaged, destroyed; SW buildings charge pulse. Author 32 dirs for units.",
        ),
        todo(
          "pt00-a5",
          "Drop distinct superweapon VFX + the handful of audio files.",
          H,
          "Six SW looks must be distinguishable. Audio: menu + match loop (can be the same), UI clicks, HUD pings, 3D fire/explosion/harvest, six SW SFX, select bark 2D and attack bark 3D per faction.",
        ),
      ],
      {
        tables: [
          TABLE_DROP_ROOT,
          TABLE_UI_MENUS,
          TABLE_HUD,
          TABLE_CURSORS,
          TABLE_TERRAIN,
          TABLE_WALL,
          TABLE_NAAF_ART,
          TABLE_ACF_ART,
          TABLE_UFO_ART,
          TABLE_VFX,
          TABLE_AUDIO,
        ],
      },
    ),
    sub(
      "pt00-session",
      "🚪",
      "First time you open the project",
      [
        read(
          "pt00-s0",
          "Day-one order: confirm lane → copy backend.json → build → test → start Infrastructure → run App.",
          C,
          "The shell runs if studio HTTP is down (shows unreachable). Infrastructure is required to see Connected. Start it with tools_and_docs/T1_Infrastructure/run.cmd.",
        ),
        todo(
          "pt00-s1",
          "Confirm git branch is a3_patch_and_feature.",
          C,
          "In a terminal: git branch. New work stays on a3_patch_and_feature. Collect onto a2_minor when a feature set is ready; combine into a1_major when that set should become the new stable.",
        ),
        todo(
          "pt00-s2",
          "Copy config/platform/backend.json.example → backend.json (once per machine).",
          C,
          "The copy is gitignored. Leave BaseUrl http://127.0.0.1:5055 for this PC. Use the host LAN IP only when a second PC is the studio host (PT-15).",
        ),
        todo(
          "pt00-s3",
          "build T1InvRec.sln then run the test project.",
          C,
          "Tests are headless xUnit. They do not need Infrastructure. Expect green on stubs. They do not prove menus or a match.",
        ),
        todo(
          "pt00-s4",
          "Start T1_Infrastructure with run.cmd (or the Rider config). It boots the API immediately.",
          H,
          "Java 21 + Maven. Default listen 0.0.0.0:5055. Main menu should show Studio services: connected. If Infrastructure is off, unreachable is OK.",
        ),
      ],
    ),
  ],
};

export const PHASE_PT01: Phase = {
  id: "pt01",
  num: "PT-01",
  title: "Foundation on a3_patch_and_feature",
  emoji: "🏗️",
  accent: PHASE_TINT.foundation,
  summary:
    "Forked from major (clean boilerplate, not the patch skirmish demo). Verify the foundation. Do not rebuild it. Studio HTTP is tools_and_docs/T1_Infrastructure.",
  exitCriteria: [
    "Solution builds on a3_patch_and_feature from Rider (or build T1InvRec.sln).",
    "Game reads studio URL from backend.json and talks to T1_Infrastructure (or reports unreachable).",
    "No Backend.Host in the game solution. No dependency on the frozen patch skirmish demo.",
  ],
  subphases: [
    sub("pt01-branch", "🌿", "Branch hygiene", [
      confirm(
        "pt01-b1",
        "HEAD is a3_patch_and_feature (daily / newest).",
        C,
        "Already true after the kickoff squash. Tick after you run git branch and see * a3_patch_and_feature.",
      ),
      confirm(
        "pt01-b2",
        "Root README 'This branch' describes Prototype 1 + this guide, not the old patch demo.",
        H,
      ),
      confirm(
        "pt01-b3",
        "Only a1_major / a2_minor / a3_patch_and_feature exist. Merge a3 → a2 when a set is ready; a2 → a1 when it becomes the new stable.",
        H,
      ),
    ]),
    sub(
      "pt01-host",
      "🖥️",
      "Point the game at T1_Infrastructure",
      [
        confirm(
          "pt01-h1",
          "T1InvRec.sln has HTTP client only (src/Backend). No Backend.Host project.",
          C,
          "Already true. The Python process is not a C# project in the game solution.",
        ),
        todo(
          "pt01-h2",
          "backend.json exists and points at T1_Infrastructure.",
          C,
          "Copy from backend.json.example if missing. Env T1INVREC_BACKEND_URL also works. Do not commit backend.json.",
        ),
        confirm(
          "pt01-h3",
          "The shell still opens when studio HTTP is down (status: unreachable).",
          H,
          "Already wired. Kill Infrastructure, launch App, confirm the menu does not crash.",
        ),
        todo(
          "pt01-h4",
          "Once: run.cmd, confirm menu shows Studio services: connected.",
          H,
          "tools_and_docs/T1_Infrastructure/run.cmd. platform SDK is not this process — identity/friends/P2P stay in src/Platform.",
        ),
      ],
      {
        intro:
          "Same git as the game; independently runnable. Do not fake Steam here.",
      },
    ),
    sub("pt01-redlines", "🚫", "Architecture red lines (never violate)", [
      read(
        "pt01-r1",
        "Sim has zero MonoGame / UI / ImGui / online platform references.",
        C,
        "The simulation is a headless C# library. Tests run it without opening a window. If you need a texture name, Sim stores a string id, not a Texture2D.",
      ),
      read(
        "pt01-r2",
        "UI emits command intents only — never mutates Sim stores.",
        C,
        "Clicking Attack does not set unit.Target in the UI. It enqueues a GameCommand. The Sim applies it on the tick. Same path in single-player (AI commands) and multiplayer (networked commands).",
      ),
      read(
        "pt01-r3",
        "Single-player is lockstep with AI (same path as multiplayer).",
        C,
        "Do not write a second 'offline' simulation. The AI is another command source on the same tick loop.",
      ),
      read(
        "pt01-r4",
        "Platform / Backend are adapters. Sim does not know if the lobby is fake, LAN, or Steam.",
        C,
        "No if (IsMock) in Sim. Swap DevAccount for platform SDK later by changing the adapter, not the match code.",
      ),
    ]),
  ],
};
