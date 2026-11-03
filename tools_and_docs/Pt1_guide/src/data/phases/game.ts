import { PHASE_TINT } from "../../themes";
import type { Phase } from "../../types";
import { C, H, L, N, confirm, read, sub, todo } from "../helpers";

export const PHASE_PT07: Phase = {
  id: "pt07",
  num: "PT-07",
  title: "Simulation core",
  emoji: "⚙️",
  accent: PHASE_TINT.sim,
  summary:
    "Headless deterministic RTS brain. Same inputs + same data hash ⇒ same checksum. Tests before pretty pictures. This is a library: tests/T1InvRec.Tests can tick it with no window.",
  exitCriteria: [
    "Fixed tick loop, command queue, checksum, replay log.",
    "xUnit determinism + replay tests green.",
    "Debug commands: give / win exist once wired (studio profiler from PT-04).",
  ],
  subphases: [
    sub("pt07-core", "⏱️", "Tick, commands, checksum", [
      read(
        "pt07-r0",
        "Lockstep means every machine applies the same commands in the same order on the same tick.",
        C,
        "Do not send unit positions over the network. Send 'player 2 ordered unit 17 to move to cell 40,12 at tick 900'. A checksum of the Sim state every N ticks detects desync. A replay is just the command log plus the seed. Fixed timestep (e.g. 10 Hz sim, render interpolated) — never Mix Update with wall-clock randomness in Sim.",
      ),
      todo(
        "pt07-c1",
        "SimulationTickLoop + DeterministicRng + EntityId + SpatialGrid.",
        C,
        "No System.Random. No DateTime.Now in Sim. Entity ids are assigned in a defined order. Spatial grid is a coarse occupancy map for queries, not MonoGame.",
      ),
      todo(
        "pt07-c2",
        "GameCommand types: move, attack, harvest, build, train, deploy, sell, superweapon.",
        C,
        "Each command is a small struct: who, what, where. Invalid commands are dropped by the validator, not applied 'best effort'.",
      ),
      todo(
        "pt07-c3",
        "CommandValidator (fog-aware later; illegal commands dropped, not applied).",
        C,
      ),
      todo(
        "pt07-c4",
        "StateChecksum every N ticks; ReplayLog records all commands.",
        C,
        "Write a test: play a scripted command list twice, checksums match. Write a test: replay file reproduces the second run.",
      ),
    ]),
    sub("pt07-sys", "🧱", "Gameplay systems (spine)", [
      todo("pt07-s1", "Stores: units, buildings, projectiles, resources per player.", C),
      todo(
        "pt07-s2",
        "Economy + power (NAAF/ACF credits+ore+power; UFO ore/water/geo/specimens).",
        C,
        "Low power must slow or stop production the way the GDD says, even if numbers are temporary.",
      ),
      todo("pt07-s3", "Production queues, tech prereqs, MCV deploy.", C),
      todo("pt07-s4", "Combat + veterancy (simple is OK).", C, "Hit points, damage types lite, death. Veterancy can be a counter."),
      todo("pt07-s5", "Pathfinding grid + group move + water/cliff rules.", C),
      todo(
        "pt07-s6",
        "Fog of war: start fully fogged; revealed tiles stay revealed (no re-fog).",
        C,
        "Debug: fog [isEnabled]. Enemies in unrevealed cells are not selectable or attackable from the player's command set.",
      ),
      todo(
        "pt07-s7",
        "Shared segmentable walls (16 NESW connection mask, blocks pathing).",
        H,
        "When a wall piece is placed, neighbours update their frame index 0–15. Destroyed becomes a pile that does not connect.",
      ),
      todo("pt07-s8", "UFO logistics stubs that actually gate (hauler cycle, geo threshold for later uplink).", H),
      todo("pt07-s9", "MissionScriptSystem: objectives, win, lose, timers.", C),
      todo(
        "pt07-s10",
        "Single-player save/load of mid-mission Sim state (6 campaign missions).",
        C,
        "Serialize Sim + mission script + fog. Slots from pause menu. Not for MP. Debug save/load should hit the same path.",
      ),
    ]),
  ],
};

export const PHASE_PT08: Phase = {
  id: "pt08",
  num: "PT-08",
  title: "Roster & tech trees in Sim",
  emoji: "🌳",
  accent: PHASE_TINT.sim,
  summary:
    "The freeze roster is playable in headless tests: T1 → tech building → T2 unit → start charging a superweapon for each faction.",
  exitCriteria: [
    "Each faction can be spawned in a headless test and build the full spine.",
    "Illegal build (missing prereq) is rejected.",
    "Both superweapons exist as buildings that charge.",
  ],
  subphases: [
    sub("pt08-naaf", "🛡️", "NAAF spine in Sim", [
      todo(
        "pt08-n1",
        "Place HQ, power, refinery, barracks, factory, radar, air, naval, repair, tech, Particle Accelerator.",
        C,
      ),
      todo(
        "pt08-n2",
        "Train Ranger, Sentinel, Strike Viper, Patrol Boat, Railgun Tank; harvest with Extractor.",
        C,
      ),
      todo(
        "pt08-n3",
        "Tech Lab + Particle Accelerator unlock Antimatter; Tech Lab unlocks Tempest + Railgun Tank.",
        C,
      ),
    ]),
    sub("pt08-acf", "🐉", "ACF spine in Sim", [
      todo(
        "pt08-a1",
        "Same gates with ACF names (Boot Camp, Arms Factory, Sub Pen, Airbase, Repair Bay, Type-99 Dominator).",
        C,
      ),
      todo("pt08-a2", "Tsar + Swarm Protocol charge rules (radius may be placeholder).", C),
    ]),
    sub("pt08-ufo", "👽", "UFO spine in Sim", [
      todo(
        "pt08-u1",
        "Driller deploy, geothermal power, ore + water loops, Assembly Plant, Replication Lab, Psionic Amplifier.",
        C,
      ),
      todo(
        "pt08-u2",
        "Warrior + Hunter Killer + Recon Saucer + Hydro Skimmer + Acquisition Skimmer.",
        C,
      ),
      todo("pt08-u3", "Gravity Invertor + Event Horizon as chargeable superweapons.", C),
      todo(
        "pt08-u4",
        "Keth-Voran can spawn as a scripted unit (defector beat), not a campaign select.",
        H,
      ),
    ]),
  ],
};

export const PHASE_PT09: Phase = {
  id: "pt09",
  num: "PT-09",
  title: "Maps, camera, fog, render boxes",
  emoji: "🗺️",
  accent: PHASE_TINT.graphics,
  summary:
    "Seven real maps (ugly OK). Camera, LOD facings (32/16/8), fog (no re-fog). Units can be boxes with a facing triangle until atlases land.",
  exitCriteria: [
    "hilo_bay + 6 campaign maps load.",
    "Fog starts full; revealed tiles stay revealed; minimap matches.",
    "Camera pan/zoom/follow/bookmarks work. Runtime picks LOD 32 / 16 / 8.",
  ],
  subphases: [
    sub("pt09-maps", "🧭", "Map runtime", [
      todo(
        "pt09-m1",
        "Load MapDef: size, tiles, height, water, spawns, resource nodes.",
        C,
        "Client Render reads the same MapDef the Sim uses for pathing. Do not keep two map formats.",
      ),
      todo("pt09-m2", "Author 6 campaign maps to GDD sizes — placeholder art.", C),
      todo("pt09-m3", "Author Hilo Bay as the shared skirmish/MP map.", C),
      todo("pt09-m4", "Shoreline / water passable rules for naval and UFO hydro.", H),
    ]),
    sub("pt09-cam", "🎥", "Camera & fog in client", [
      todo(
        "pt09-c1",
        "Isometric camera: RMB pan, arrows, wheel zoom, H/F/Space, bookmarks.",
        C,
        "Camera is Client/Render, not Sim. Bookmark keys store camera pose locally.",
      ),
      todo("pt09-c2", "Fog renderer + minimap fog (no re-fog after reveal).", C),
      todo("pt09-c3", "Box/capsule placeholders per unit/building with team color.", H),
      todo(
        "pt09-c4",
        "Facing LOD: 32 dirs zoomed in / few units; 16 mid; 8 zoomed out or crowded.",
        C,
        "Author 32 in Blender. Runtime picks a strip. Atlas json names idle_32 / idle_16 / idle_8 (or equivalent). Write a short ADR if names differ.",
      ),
      todo("pt09-c5", "Day/night shader stub (can be a tint). Full lighting is production.", L),
    ]),
  ],
};

export const PHASE_PT10: Phase = {
  id: "pt10",
  num: "PT-10",
  title: "Offline skirmish loop",
  emoji: "🎮",
  accent: PHASE_TINT.sim,
  summary:
    "First complete match: menu → setup → play vs AI → victory/defeat → back to menu. All three factions. Do not copy the frozen patch skirmish demo — rebuild through this path.",
  exitCriteria: [
    "20-minute skirmish vs 1 AI is possible on Hilo Bay for each faction.",
    "Annihilation / Destroy HQ / Capture HQ each work at least once.",
    "HUD is bound to real Sim (fake provider removed).",
  ],
  subphases: [
    sub("pt10-ai", "🤖", "Skirmish AI", [
      todo(
        "pt10-a1",
        "AI spends, builds the spine, attacks. Brutal may still be dumb — it must play.",
        C,
        "AI is a command source on the same tick loop. It must not teleport units or edit HP directly.",
      ),
      todo("pt10-a2", "Difficulty scales resources/aggression per GDD table.", H),
    ]),
    sub("pt10-loop", "🔁", "Match loop", [
      todo(
        "pt10-l1",
        "Start match from skirmish UI: load map, spawn, tick Sim locally via CommandBus.",
        C,
      ),
      todo("pt10-l2", "Victory / defeat modal → continue to menu. Surrender from pause.", C),
      todo("pt10-l3", "All GDD default orders from PT-03 work in this match.", C),
      todo("pt10-l4", "Wire HUD view-model to SimSnapshotBridge.", C),
      confirm(
        "pt10-l5",
        "Drawn formation lines work in the match: 2+ selected + LMB drag paints (units wait until release); a new stroke while older ghosts remain splits the selection evenly across every living line; Ctrl+LMB force-fires the clicked ground until a new order; ghosts are faction-colored and vanish after 10s.",
        C,
        "GDD §12.5 core tactic-assist pillar. Do not replace this with a click-dump blob.",
      ),
    ]),
  ],
};

export const PHASE_PT11: Phase = {
  id: "pt11",
  num: "PT-11",
  title: "Campaign (2 missions × 3)",
  emoji: "📖",
  accent: PHASE_TINT.integrate,
  summary:
    "Six missions, real scripts. Completing M2 wins that faction's campaign. Completing all three plays credits. UFO includes a defector special beat.",
  exitCriteria: [
    "Each of the 6 missions is completable without cheats (debug win is extra, not the path).",
    "Progress persists across launches.",
    "Winning all three campaigns plays credits + GDD post-credits line.",
  ],
  subphases: [
    sub("pt11-script", "🎬", "Mission scripts", [
      todo(
        "pt11-s1",
        "NAAF M1 First Contact: deploy HQ, power, barracks, tutorial objectives from GDD (trimmed to spine units).",
        C,
      ),
      todo("pt11-s2", "NAAF M2 The Silence Breaks: urban/beach, primary + at least one secondary.", C),
      todo("pt11-s3", "ACF M1 Eastern Watch + M2 The Watchers (naval/fog flavour).", C),
      todo("pt11-s4", "UFO M1 Planetfall + M2 First Harvest (abduction / harvest objectives).", C),
      todo(
        "pt11-s5",
        "UFO defector beat: Keth-Voran scripted appearance or intel unlock inside M1 or M2.",
        C,
      ),
      todo("pt11-s6", "Intro/outro: black still + briefing text. CGI later.", N),
    ]),
    sub("pt11-flow", "🏁", "Win routing", [
      todo(
        "pt11-f1",
        "GDD story locks; debug unlock_campaigns bypass. M1 win unlocks M2. M2 marks campaign complete.",
        C,
      ),
      todo("pt11-f2", "Defeat → retry / menu. Does not unlock next.", C),
      todo("pt11-f3", "All 3 campaigns complete → credits routine automatically.", C),
      todo("pt11-f4", "CampaignProgressStore on disk.", C),
    ]),
  ],
};

export const PHASE_PT12: Phase = {
  id: "pt12",
  num: "PT-12",
  title: "Spatial audio",
  emoji: "🔊",
  accent: PHASE_TINT.graphics,
  summary:
    "Few clips, correct world. Camera listener + zoom attenuation. Playlist polish is production.",
  exitCriteria: [
    "Listener stays on the camera. Zoom in/out changes 3D loudness.",
    "World SFX 3D. Select/confirm barks 2D. Attack/death barks 3D at the unit.",
    "Menu vs in-game buses (mute or duck music on pause).",
  ],
  subphases: [
    sub("pt12-3d", "📡", "3D bus", [
      read(
        "pt12-r0",
        "The listener is the 'ear' in the world. We locked it to the camera.",
        C,
        "When you zoom out, distant explosions get quieter. World SFX (gun, boom, harvest, superweapons) are 3D around the camera. Select/confirm barks are 2D UI. Attack/death barks play at the unit's position in 3D. Do not follow the selected unit with the listener.",
      ),
      todo(
        "pt12-a1",
        "AudioManager: 2D UI bus + 3D world bus. Listener on camera; zoom scales 3D attenuation.",
        C,
      ),
      todo(
        "pt12-a2",
        "Placeholder SFX: fire, explosion, harvest, build, UI click, six distinct superweapon fires.",
        C,
      ),
      todo(
        "pt12-a3",
        "Select/confirm barks 2D (one per faction). Attack/death barks 3D at the unit.",
        C,
      ),
      todo("pt12-a4", "One looping music track for menu and one in-game (may be the same file).", N),
    ]),
  ],
};

export const PHASE_PT13: Phase = {
  id: "pt13",
  num: "PT-13",
  title: "Superweapons & placeholder VFX",
  emoji: "☢️",
  accent: PHASE_TINT.graphics,
  summary:
    "If it explodes in the GDD, you hear it and you see something — even a scaling sphere and a flash.",
  exitCriteria: [
    "All six superweapons (2 × 3 factions) can be built, charged, fired in skirmish.",
    "Each has a distinct placeholder VFX + SFX.",
  ],
  subphases: [
    sub("pt13-sw", "💥", "Fire & feedback", [
      todo("pt13-w1", "NAAF Antimatter + Tempest: charge, fire, radius, friendly-fire as GDD-lite.", C),
      todo("pt13-w2", "ACF Tsar + Swarm Protocol.", C),
      todo(
        "pt13-w3",
        "UFO Gravity Invertor + Event Horizon (teleport/drop into water can be simplified but visible).",
        C,
      ),
      todo(
        "pt13-w4",
        "Placeholder anim on the building (pulse) and on the blast (sphere/tornado/drones/wormhole disc).",
        C,
      ),
      todo("pt13-w5", "Alert toast + minimap ping when fired.", H),
    ]),
  ],
};

export const PHASE_PT14: Phase = {
  id: "pt14",
  num: "PT-14",
  title: "Speedrun, credits, persistence",
  emoji: "⏱️",
  accent: PHASE_TINT.integrate,
  summary:
    "Speedrun uses only the two missions per faction. Credits and post-game always run the real routine. Mid-mission SP save is in scope (locked decision).",
  exitCriteria: [
    "Speedrun mode times M1→M2 per faction and a full 3-faction route.",
    "Local best times saved. Online badge/leaderboard talks to backend when present.",
    "Credits skippable; post-credits text shows. SP save/load works for the 6 missions.",
  ],
  subphases: [
    sub("pt14-sr", "🏃", "Speedrun", [
      todo(
        "pt14-s1",
        "Speedrun flag: HUD timer, no pause-exploit (document the rule), same two missions.",
        C,
      ),
      todo("pt14-s2", "Per-faction and all-campaign routes.", H),
      todo("pt14-s3", "Submit time to Backend when logged in; otherwise local only.", H),
    ]),
    sub("pt14-save", "💾", "Saves", [
      todo("pt14-v1", "Campaign flags, speedrun PBs, settings, default input layout file.", C),
      todo(
        "pt14-v2",
        "Mid-mission save/load (SP only) for the 6 missions — required, not a locked stub.",
        C,
        "This was locked at kickoff. Pause Save/Load must work in campaign. Multiplayer does not save mid-match.",
      ),
    ]),
  ],
};
