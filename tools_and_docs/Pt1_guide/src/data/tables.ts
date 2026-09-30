import type { InfoTable } from "../types";
import { tbl } from "./helpers";

export const TABLE_DECISIONS: InfoTable = tbl("Kickoff decisions (locked — do not reopen without updating this guide)", [
  "Topic",
  "Decision",
], [
  ["Lanes", "Only a1 / a2 / a3. a3_patch_and_feature is daily (newest). a2_minor collects finished features. a1_major is the last big stable. Merge a3 → a2 when a set is ready to collect, then a2 → a1 when it becomes the new stable."],
  ["Order", "This guide PT-00 → PT-21. Data before menus. PT-19–PT-21 are gameplay-fun / logistics / scale proofs added after the systems slice (do not uncheck PT-00–PT-18)."],
  ["Logistics fun", "In Prototype 1. Cargo is ISO shipping containers (not crates): truck hook-lift, parachute, or sea. NAAF/ACF: one transported resource + one battlefield effect; map-placed Oil Extraction Facilities (engineer capture → interval credits); depleting ore patches."],
  ["Unit cap", "Playable target is **8,000** living units at **60 FPS minimum** (ADR 0004). Not there yet. 8 players → **1,000 units per player** at that limit. Hard cap **10,000** — spawn/train refuse past this. No 50k simultaneous-unit goal (story 50,000 embryos and mega-ore 50,000 are unrelated)."],
  ["Engineer capture", "NAAF Combat Engineer and ACF Field Engineer capture any enemy-owned building and listed civilian/neutral structures (including Oil Extraction Facility). Houses stay garrison-only. UFO has no engineer in Prototype 1."],
  ["Ore patches", "Ore is a multi-tile patch. Harvesting depletes tiles and swaps them to a depleted-ground frame (new terrain tiles). Finite in Prototype 1."],
  ["Art", "Blender → isometric on the real pipeline (ugly OK). Missing a system is not OK."],
  ["Facings", "LOD 32 / 16 / 8. Author 32 dirs in Blender; derive 16 and 8."],
  ["NAAF T2", "Railgun Tank"],
  ["ACF T2", "Type-99 Dominator"],
  ["UFO T2", "Acquisition Skimmer"],
  ["Shared map", "Hilo Bay (skirmish, LAN, online)"],
  ["Emblems", "GDD story locks in play + debug unlock_campaigns"],
  ["Particle Accelerator", "Extra NAAF spine building (Antimatter prereq)"],
  ["Save", "Implement single-player save/load for the 6 missions"],
  ["3D listener", "Camera. World SFX 3D (zoom). Select/confirm barks 2D. Attack/death barks 3D at unit."],
  ["Walls", "One shared fully segmentable type (16 NESW tiles + destroyed)"],
  ["Fog", "Start fully fogged. No re-fog after reveal. Debug fog [isEnabled]."],
  ["Esc / mouse back", "Back only (Esc or mouse XButton1). Mouse forward (XButton2) restores the screen you just left. Quit only from a Quit button. Never Esc-to-quit."],
  ["Drawn formations", "Confirmed core tactic-assist pillar (GDD §2 / §9.1 / §12.5). 2+ selected + LMB drag paints a freehand ground band; units wait until mouse-up. A new stroke while older ghosts remain splits the selection evenly across every living line. Ctrl+LMB force-fires the clicked ground until a new order. Ghosts are faction-colored and disappear after 10 seconds."],
  ["Binds", "Every GDD default action id exists; unused (Cheer/C, …) are no-ops"],
  ["Languages", "Globe UI: en, zh-Hans, ru, de, es, pt-BR, fr, ja, ko, pl, it, tr, cs, uk. Extra OFL faces stay input fallbacks (chat/nicknames), not extra globe locales."],
]);

export const TABLE_DONE_VS_LATER: InfoTable = tbl("What “prototype done” means vs production leftover", [
  "Must already work in Prototype 1",
  "Production later (not a missing system)",
], [
  ["Every menu and HUD widget; UI emits commands only", "Polished Ui_atlas / unit sprites"],
  ["Drawn formation lines: LMB-drag paint, wait-until-release FormUp, equal split across living ghosts, 10s fade", "Stipple art polish / extra ranks"],
  ["Tech-tree spine + both superweapons per faction", "Remaining units, buildings, specialists"],
  ["Two missions per faction; M2 win = campaign done", "Missions 3+ and Defector campaign maps"],
  ["GDD default bindings; remap-shaped action map", "Remap UI, DualShock, analog"],
  ["IPlatformServices + DevAccount + LAN + T1_Infrastructure", "Real platform SDK SDK"],
  ["Logistics warfare is fun and legible (PT-19–PT-20): containers, trucks, capture oil, depleting ore", "Every resource type / air+naval fleet / full catalog"],
  ["Scale ladder + budgets + one late spectator (PT-21); 8k @ 60 FPS is the ship goal, 10k hard cap (ADR 0004)", "Linux/mac ship QA, CGI, atlas polish"],
  ["Systems exist; ugly art is OK", "Atlas polish, remaining missions, real platform SDK"],
]);

export const TABLE_CAMPAIGN: InfoTable = tbl("Campaign slice (first two missions only)", [
  "Faction",
  "M1",
  "M2",
  "Win for this prototype",
], [
  ["NAAF", "First Contact — 128×128 jungle + volcanic edge", "The Silence Breaks — 192×192 urban Hilo + beach", "M1 then M2 → NAAF campaign complete"],
  ["ACF", "Eastern Watch — small naval / Vladivostok docks", "The Watchers — medium ocean + fog", "M1 then M2 → ACF campaign complete"],
  ["UFO", "Planetfall — medium volcanic summit", "First Harvest — medium suburban abduction", "M1 then M2 → UFO campaign complete (+ Keth-Voran beat inside)"],
  ["Shared MP / skirmish", "Hilo Bay", "—", "Same map for skirmish, LAN, and online"],
]);

export const TABLE_OUT: InfoTable = tbl("Explicitly out of Prototype 1", ["Out", "Why"], [
  ["Missions 3+ / Defector campaign maps", "Production content fill"],
  ["Full catalogs & national specialists", "Spine roster only"],
  ["Key remap UI, DualShock/Xbox, analog", "Architecture now; bindings UI later"],
  ["Survival mode, co-op campaign", "Menu row may exist as locked"],
  ["Linux/mac ship QA, CGI, remaining catalog", "8k @ 60 FPS and the 10k hard cap are the unit-count contract (ADR 0004), not leftover scope"],
  ["Mods", "Out of slice"],
]);

export const TABLE_NAAF: InfoTable = tbl("NAAF spine", ["Role", "Building / unit"], [
  ["HQ / MCV", "Forward Modular Build Platform"],
  ["Power", "Power Plant"],
  ["Economy", "Refinery + Resource Extractor"],
  ["Barracks", "Training Facility → Ranger Squad"],
  ["Factory", "Armor Forge → Sentinel Tank"],
  ["Radar", "Radar Station"],
  ["Air", "Airfield → Strike Viper"],
  ["Naval", "Naval Yard → Patrol Boat"],
  ["Repair", "Repair Row (T2)"],
  ["Tech / T2", "Tech Lab → Railgun Tank"],
  ["SW prereq", "Particle Accelerator (extra building)"],
  ["Superweapons", "Antimatter Annihilator + Tempest Generator"],
]);

export const TABLE_ACF: InfoTable = tbl("ACF spine", ["Role", "Building / unit"], [
  ["HQ / MCV", "Construction & Command Center"],
  ["Power", "Generator"],
  ["Economy", "Ore Collector + Ore Truck"],
  ["Barracks", "Boot Camp → Red Guard Platoon"],
  ["Factory", "Arms Factory → Iron Tank"],
  ["Radar", "Radar Station"],
  ["Air", "Airbase → Swift Interceptor"],
  ["Naval", "Submarine Pen → Attack Speedboat"],
  ["Repair", "Repair Bay"],
  ["Tech / T2", "Tech Lab → Type-99 Dominator"],
  ["Superweapons", "Tsar Devastator + Swarm Protocol"],
]);

export const TABLE_UFO: InfoTable = tbl("UFO (Keth'rani) spine — same gates, different economy", ["Role", "Building / unit"], [
  ["HQ / MCV", "Expedition Driller → Geothermal Outpost Core"],
  ["Power", "Drill + Geothermal Extraction Rig"],
  ["Economy", "Ore Harmonizer + Pulse Harvester; Water Processor + Hydro Hauler"],
  ["Infantry", "Replication Lab → Keth'rani Warrior"],
  ["Factory", "Assembly Plant → Hunter Killer"],
  ["Radar", "Radar Station"],
  ["Air", "Recon Saucer (from Assembly Plant)"],
  ["Naval", "Hydro Skimmer"],
  ["Repair", "Nanite Foundry"],
  ["Tech / T2", "Psionic Amplifier → Acquisition Skimmer"],
  ["Superweapons", "Gravity Invertor Field + Event Horizon Weapon"],
  ["Walls (all factions)", "One shared segmentable wall (16 NESW + destroyed)"],
  ["Defector special", "Keth-Voran scripted beat inside UFO M1/M2 — not a 4th emblem"],
]);

export const TABLE_DROP_ROOT: InfoTable = tbl("Where files go", ["Kind", "Folder", "Git?"], [
  ["Runtime (game loads these names)", "content/T1InvRec/…", "Yes — placeholders OK"],
  ["Masters (Blend, PSD, WAV, Figma)", "source_assets/…", "No (gitignored)"],
  ["Optional layout screenshots", "content/raw/ui_ref/ or source_assets/ui_ref/", "raw can be committed if small"],
]);

export const TABLE_UI_MENUS: InfoTable = tbl("A. Menus — content/T1InvRec/UI/Menus/", ["File", "What"], [
  ["atl_ui_menu_bg.png (+ json)", "Main-menu background (still or short loop)"],
  ["T_Emblem_NAAF / ACF / UFO.png", "Eagle, dragon, eye — also Locked / Complete states"],
  ["atl_ui_buttons.png", "normal / hover / pressed / disabled / locked"],
  ["atl_ui_panels.png", "Letterbox / panel chrome, 1920×1080 design"],
  ["atl_ui_options.png", "Options / credits / intel pads"],
  ["atl_ui_mp.png", "Lobby slots, ready, privacy chrome"],
  ["atl_ui_locked_row.png", "Survival / co-op locked row"],
]);

export const TABLE_HUD: InfoTable = tbl("B. HUD — content/T1InvRec/UI/HUD/ + Icons / Portraits", ["File", "What"], [
  ["T_Icon_Res_Credits / Ore / Water / Specimens / Geo.png", "Faction-aware resources"],
  ["T_Icon_Power.png (+ optional Low)", "Power meter"],
  ["atl_ui_minimap_frame.png", "Minimap chrome"],
  ["atl_ui_command_card.png", "QWER card + tabs"],
  ["atl_ui_selection.png", "Selection panel"],
  ["atl_ui_sw_slot.png", "Superweapon charge / ready"],
  ["atl_ui_toast.png", "Alert toast"],
  ["atl_ui_pause.png", "Pause / diplomacy / chat"],
  ["T_Overlay_SelectRing.png / Health.png", "World overlays (Render, not UI widgets)"],
  ["T_Icon_* and T_Portrait_* per spine entity", "One each; include Particle Accelerator, Railgun, Dominator, Skimmer, Keth-Voran, wall"],
]);

export const TABLE_CURSORS: InfoTable = tbl("C. Cursors — content/T1InvRec/UI/Cursors/", ["File"], [
  ["T_Cursor_Default / Select / Move / Attack / Harvest / Repair / Sell / Pan / Deploy / Blocked.png"],
]);

export const TABLE_TERRAIN: InfoTable = tbl("D. Terrain & maps", ["File", "Notes"], [
  ["Environment/Terrain/atl_terrain_prototype.png", "jungle, volcanic, urban, beach, ocean, dock, suburban — passable + blocked"],
  ["atl_resource_nodes.png", "ore patches (bearing / partial / depleted), oil facility, water, geo"],
  ["atl_props_neutral.png", "comm tower, house, hospital, garrison, dock"],
  ["Maps/Campaign/naaf_m01_first_contact.map", "128² jungle + volcanic"],
  ["Maps/Campaign/naaf_m02_silence_breaks.map", "192² urban Hilo + beach"],
  ["Maps/Campaign/acf_m01_eastern_watch.map", "Small naval / docks"],
  ["Maps/Campaign/acf_m02_the_watchers.map", "Medium ocean + fog"],
  ["Maps/Campaign/ufo_m01_planetfall.map", "Medium volcanic summit"],
  ["Maps/Campaign/ufo_m02_first_harvest.map", "Medium suburban"],
  ["Maps/Skirmish/hilo_bay.map", "Shared MP / skirmish"],
]);

export const TABLE_WALL: InfoTable = tbl("E. Walls — Environment/Walls/", ["File", "Frames"], [
  ["atl_building_wall_common.png", "wall_00 … wall_15 (NESW bitmask) + wall_destroyed"],
]);

export const TABLE_NAAF_ART: InfoTable = tbl("F. NAAF buildings + units (atlases)", ["Buildings (Factions/NAAF/Sprites/Buildings/)", "Units (…/Units/)"], [
  [
    "hq, power_plant, refinery, training_facility, armor_forge, radar, airfield, naval_yard, repair_row, tech_lab, particle_accelerator, antimatter, tempest",
    "mcv, extractor, ranger_squad, sentinel_tank, strike_viper, patrol_boat, railgun_tank",
  ],
]);

export const TABLE_ACF_ART: InfoTable = tbl("F. ACF buildings + units", ["Buildings", "Units"], [
  [
    "ccc, generator, ore_collector, boot_camp, arms_factory, radar, airbase, sub_pen, repair_bay, tech_lab, tsar, swarm",
    "ore_truck, red_guard, iron_tank, swift_interceptor, attack_speedboat, type99_dominator",
  ],
]);

export const TABLE_UFO_ART: InfoTable = tbl("F. UFO buildings + units", ["Buildings", "Units"], [
  [
    "geo_core, geo_rig, ore_harmonizer, water_processor, replication_lab, assembly_plant, radar, nanite_foundry, psionic_amp, gravity_invertor, event_horizon",
    "driller, pulse_harvester, hydro_hauler, warrior, hunter_killer, recon_saucer, hydro_skimmer, acquisition_skimmer, keth_voran",
  ],
]);

export const TABLE_VFX: InfoTable = tbl("G. VFX — content/T1InvRec/VFX/", ["File", "Notes"], [
  ["atl_fx_projectile_smallarms / cannon / missile / beam.png", "One cheap sprite per family"],
  ["atl_fx_muzzle / explosion / build / death.png", "Generic"],
  ["atl_fx_sw_antimatter / tempest / tsar / swarm / gravity / event_horizon.png", "Must be visually distinct"],
]);

export const TABLE_AUDIO: InfoTable = tbl("H. Audio — content/T1InvRec/Audio/", ["File", "Bus"], [
  ["Music/mus_menu_loop.ogg", "2D"],
  ["Music/mus_match_loop.ogg", "2D (may copy menu)"],
  ["SFX/S_SFX_UI_Click / Back / Error.ogg", "2D"],
  ["SFX/S_SFX_HUD_Build / UnitReady / UnderAttack.ogg", "2D HUD"],
  ["SFX/S_SFX_Weapon_Fire / Explosion / Harvest.ogg", "3D"],
  ["SFX/S_SFX_SW_Antimatter / Tempest / Tsar / Swarm / Gravity / EventHorizon.ogg", "3D"],
  ["VO/S_VO_NAAF|ACF|UFO_Select.ogg", "2D select/confirm"],
  ["VO/S_VO_NAAF|ACF|UFO_Attack.ogg", "3D at unit"],
]);

export const TABLE_DEBUG: InfoTable = tbl("Debug terminal — minimum command set", ["Lane", "Group", "Commands"], [
  ["Player", "Core", "help, clear, quit (closes terminal not app), version, credits"],
  ["Player", "Terminal", "term_alpha, term_bg, term_frame, term_input, term_output, term_error, term_command, term_reset, term_size"],
  ["Player", "Menu", "show_keys [isEnabled]"],
  ["Developer", "Core", "data_hash, unlock_campaigns [on|off]"],
  ["Developer", "God", "god [isEnabled], give <resource> <intNumber>, give_fund [toAi=false], disable_cooldown [isEnabled], spawn <defId> [intNumber]"],
  ["Developer", "Fog", "fog [isEnabled]"],
  ["Developer", "Outcome", "win, lose, end_mission"],
  ["Developer", "Time", "game_speed <intSpeed>, day_night_speed <intSpeed>, freeze_hour <intHour>, pause [isEnabled]"],
  ["Developer", "AI", "ai [isEnabled]"],
  ["Developer", "Net", "net <mode>"],
  ["Developer", "Save", "save [slot], load [slot]"],
  ["Developer", "Render", "render <mode>, tile_grid [isEnabled], collision_box [isEnabled], debug_hud [isEnabled], t1_profiler [isEnabled], pan_unbound [isEnabled], set_default_window_size [hd | 2k | widthxheight]"],
  ["Developer", "Audio", "audio <mode> [bus]"],
  ["Developer", "DEBUG", "start_skirmish, auto_skirmish, list_maps, spawn_infantry, spawn_vehicle, max_unit_limit_10k [isEnabled]"],
]);

export const TABLE_INPUT: InfoTable = tbl("GDD default binds that must exist as action ids", ["Cluster", "Examples"], [
  ["Mouse", "LMB select; empty drag = box; 2+ selected LMB-drag = formation paint (§12.5); click = command; Ctrl+LMB = force-fire ground; RMB pan (hold+drag speed); wheel zoom"],
  ["Camera", "Arrows pan, H home base, F follow, Space action, Ctrl+F1–F12 bookmarks"],
  ["Selection", "T / TT type, Y veterancy, P / PP all, N/M next-prev, Ctrl+1–9 groups"],
  ["Orders", "S stop, G guard, Z waypoints, X scatter, D deploy, attack-move / force / crush"],
  ["Build / economy", "Q W E R tabs, K repair, L sell"],
  ["Meta", "Tab diplomacy, Enter chat, Backspace team chat, Cheer/C (no-op is OK)"],
  ["Frozen shell", "Esc / mouse back = Back (never quit); mouse forward = history; Enter / middle-click confirm; ` terminal (not Ctrl+Shift+T)"],
]);

export const TABLE_CONTAINER_ARRIVAL: InfoTable = tbl("How shipping containers arrive (all three in Prototype 1)", [
  "Mode",
  "What to implement",
], [
  ["Ground — Container Truck", "8×8 hook-lift. Drop/pick one ISO container, no crane. NAAF: olive HEMTT-style + tan box (GDD assets/NAAF_supply_truck.jpg). ACF: industrial equivalent."],
  ["Air — parachute", "Container entity descends under a chute onto a drop zone or open ground. Vulnerable in air and on the ground. Trucks hook afterward."],
  ["Sea — ship", "Ugly placeholder ship reaches a dock/beach and unloads containers onto the pier. Trucks haul inland. Dock raid = steal."],
]);

export const TABLE_LOGISTICS_ROSTER: InfoTable = tbl("PT-19 extras — not a second spine (keep PT-00–PT-18 ticks)", [
  "Piece",
  "Prototype need",
], [
  ["ISO shipping container", "World cargo object (ground / truck / chute / pier). Replaces crates everywhere."],
  ["NAAF Combat Engineer", "Training Facility. Repair + capture any enemy building or listed civilian/neutral (oil facility)."],
  ["ACF Field Engineer", "Boot Camp. Same capture/repair role."],
  ["NAAF / ACF Container Truck", "Armor Forge / Arms Factory. Hook-lift one container. Pintle MG only."],
  ["Oil Extraction Facility", "Pre-placed on the test map. Engineer capture → interval credits (~+200/min). Not player-built."],
  ["Ore patches", "Multi-tile. Harvest depletes the tile and swaps to a depleted-ground tile (new terrain frames)."],
  ["Drop zone / dock", "Where parachute and sea cargo land so trucks have a job."],
  ["Ranger / tank / harvester / HQ", "Already in the spine. Reuse. Do not rebuild menus."],
]);

export const TABLE_ORE_PATCHES: InfoTable = tbl("Ore patches (all factions)", [
  "Rule",
  "Detail",
], [
  ["Shape", "A cluster of adjacent ore tiles, not one magic node."],
  ["Harvest", "Extractor / Ore Truck / Pulse Harvester works one tile at a time."],
  ["Depletion", "When a tile's remaining hits 0, swap the terrain frame (ore → partial → depleted color)."],
  ["Finite", "Prototype patches do not regen. Public-driller regen is later."],
  ["Not a convoy", "Harvesters remain gatherers. Interceptable cargo is containers."],
]);

export const TABLE_ALREADY_PROVED: InfoTable = tbl("Already in PT-00–PT-18 — confirm, do not rebuild", [
  "Proof",
  "Where",
], [
  ["Headless Sim, fixed tick, command log, state checksum, replay file", "PT-07"],
  ["LAN 2P lockstep, delay buffer, desync dump", "PT-16"],
  ["Studio host: queue, custom, ranked, profile, replays", "PT-15–PT-17"],
  ["Spine roster, 6 missions, speedrun, save/load, HUD, 14 locales", "PT-05–PT-14"],
  ["Drawn formations, group move, flow fields (CPU), harvesters-to-refinery", "Sim / match — gatherers are not interceptable convoys. PT-19 turns ore nodes into depleting patches."],
  ["GPU instancing types exist, not wired to the live SpriteBatch path", "Render/Instancing — wire in PT-21 when counts demand it"],
]);

export const TABLE_SUPPLY_EFFECTS: InfoTable = tbl("First logistics experiment — one resource, one effect", [
  "Resource state",
  "Possible consequence (pick one to start)",
], [
  ["Fuel shortage", "Units slow, stop, or cannot sprint / long move"],
  ["Ammunition shortage", "Reduced fire rate or cannot attack"],
  ["Repair-material shortage", "Damaged units cannot recover"],
  ["Construction shortage", "Production and building pause"],
  ["Food/manpower shortage", "Reinforcement or production efficiency falls"],
]);

export const TABLE_SCALE_LADDER: InfoTable = tbl("Scale ladder (fun first, then measure)", [
  "Stage",
  "Count",
  "Question",
], [
  ["Mechanical", "50–200", "Is the logistics loop understandable?"],
  ["Tactical", "500–2,000", "Do interception and escort decisions work?"],
  ["Operational / playable target", "8,000", "Locked (ADR 0004). 60 FPS minimum at this count. 8 players → 1,000 units each. First measured OK-playability count after the 2026-08-30 scale pass; FPS is still below the goal."],
  ["Hard cap", "10,000", "Intentional product limit. Spawn and train refuse. Measure that the match stays sane; do not raise this."],
]);

export const TABLE_PERF_BUDGETS: InfoTable = tbl("Measure sim separately from render", [
  "Subsystem",
  "What to measure",
], [
  ["Unit simulation", "Time per tick and allocations per tick"],
  ["Pathfinding", "Requests, nodes expanded, queue latency, cache hits"],
  ["Logistics", "Demand↔supply matching and route-update cost"],
  ["Combat", "Target searches, projectiles, damage events"],
  ["Spatial queries", "Query count, candidates, time"],
  ["Networking", "Command bandwidth, checksum cost, snapshot size"],
  ["Rendering", "Visible sprites, draw calls, batching, overdraw, animation"],
  ["How to watch live", "`t1_profiler true` — ImGui hierarchical dashboard on the running match (does not pause). `debug_hud true` — SpriteBatch FPS/GC overlay. See GDD a3 §7.1."],
]);
