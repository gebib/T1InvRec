import type { InfoTable } from "../types";
import { tbl } from "./helpers";

export const TABLE_DECISIONS: InfoTable = tbl("Kickoff decisions (locked — do not reopen without updating this guide)", [
  "Topic",
  "Decision",
], [
  ["Lanes", "Only a1 / a2 / a3. a3_patch_and_feature is daily (newest). a2_minor collects finished features. a1_major is the last big stable. Merge a3 → a2 when a set is ready to collect, then a2 → a1 when it becomes the new stable."],
  ["Order", "This guide PT-00 → PT-18. Data before menus. Menus still use production technique."],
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
  ["Drawn formations", "Confirmed core tactic-assist pillar (GDD §2 / §9.1 / §12.5). 2+ selected + LMB drag paints a freehand ground band; units wait until release; seated never leave; extra strokes peel farthest in-transit only. Keep it."],
  ["Binds", "Every GDD default action id exists; unused (Cheer/C, …) are no-ops"],
  ["Languages", "Globe UI: en, zh-Hans, ru, de, es, pt-BR, fr, ja, ko, pl, it, tr, cs, uk. Extra OFL faces stay input fallbacks (chat/nicknames), not extra globe locales."],
]);

export const TABLE_DONE_VS_LATER: InfoTable = tbl("What “prototype done” means vs production leftover", [
  "Must already work in Prototype 1",
  "Production later (not a missing system)",
], [
  ["Every menu and HUD widget; UI emits commands only", "Polished Ui_atlas / unit sprites"],
  ["Drawn formation lines: paint, exact FormUp slots, peel, fade ghosts", "Stipple art polish / extra ranks"],
  ["Tech-tree spine + both superweapons per faction", "Remaining units, buildings, specialists"],
  ["Two missions per faction; M2 win = campaign done", "Missions 3+ and Defector campaign maps"],
  ["GDD default bindings; remap-shaped action map", "Remap UI, DualShock, analog"],
  ["IPlatformServices + DevAccount + LAN + T1_Infrastructure", "Real platform SDK SDK"],
  ["Systems exist; ugly and slow is OK", "Optimizations, 50k cap, CGI"],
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
  ["50k unit stress, Linux/mac ship QA, CGI", "Polish / production"],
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
  ["atl_resource_nodes.png", "ore, oil, water, geo"],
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

export const TABLE_DEBUG: InfoTable = tbl("Debug terminal — minimum command set", ["Group", "Commands"], [
  ["Core", "help, clear, quit (closes terminal not app), version, data_hash, unlock_campaigns [on|off]"],
  ["God", "god [isEnabled], give <resource> <intNumber>, spawn <defId> [intNumber]"],
  ["Fog", "fog [isEnabled]"],
  ["Outcome", "win, lose, end_mission"],
  ["Time", "game_speed <intSpeed>, day_night_speed <intSpeed>, freeze_hour <intHour>, pause [isEnabled]"],
  ["AI", "ai [isEnabled]"],
  ["Net", "net <mode>"],
  ["Save", "save [slot], load [slot]"],
  ["Render", "render <mode>, tile_grid [isEnabled]"],
  ["Audio", "audio <mode> [bus]"],
]);

export const TABLE_INPUT: InfoTable = tbl("GDD default binds that must exist as action ids", ["Cluster", "Examples"], [
  ["Mouse", "LMB select; empty drag = box; 2+ selected drag = formation paint (§12.5); click = command; RMB pan (hold+drag speed); wheel zoom"],
  ["Camera", "Arrows pan, H home base, F follow, Space action, Ctrl+F1–F12 bookmarks"],
  ["Selection", "T / TT type, Y veterancy, P / PP all, N/M next-prev, Ctrl+1–9 groups"],
  ["Orders", "S stop, G guard, Z waypoints, X scatter, D deploy, attack-move / force / crush"],
  ["Build / economy", "Q W E R tabs, K repair, L sell"],
  ["Meta", "Tab diplomacy, Enter chat, Backspace team chat, Cheer/C (no-op is OK)"],
  ["Frozen shell", "Esc / mouse back = Back (never quit); mouse forward = history; Enter / middle-click confirm; ` terminal (not Ctrl+Shift+T)"],
]);
