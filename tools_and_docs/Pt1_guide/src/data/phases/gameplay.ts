import { PHASE_TINT } from "../../themes";
import type { Phase } from "../../types";
import { C, H, confirm, read, sub, todo } from "../helpers";
import {
  TABLE_ALREADY_PROVED,
  TABLE_CONTAINER_ARRIVAL,
  TABLE_LOGISTICS_ROSTER,
  TABLE_ORE_PATCHES,
  TABLE_PERF_BUDGETS,
  TABLE_SCALE_LADDER,
  TABLE_SUPPLY_EFFECTS,
} from "../tables";

/**
 * Gameplay-core-fun proofs added after the systems slice.
 * PT-00–PT-18 stay as they were (do not uncheck). Gaps that belonged
 * in earlier phases land here as new TODOs.
 */
export const PHASE_PT19: Phase = {
  id: "pt19",
  num: "PT-19",
  title: "Logistics warfare slice",
  emoji: "🚛",
  accent: PHASE_TINT.sim,
  summary:
    "The missing fun hypothesis: physical supply (ISO containers) creates strategy, not chores. Ugly vertical slice: trucks, parachute, sea, engineers, capturable oil, depleting ore. Do not rebuild menus, campaigns, or lockstep — reuse PT-00–PT-18.",
  exitCriteria: [
    "One interceptable ISO-container resource with one obvious battlefield effect.",
    "Engineers capture oil facilities and enemy buildings; captured oil pays interval credits.",
    "Ore patches shrink visually as they are harvested.",
    "Player sets routes and priorities; automation assigns vehicles.",
    "Overlays let a tester diagnose a supply failure in a few seconds without selecting every truck.",
    "Destroying a convoy or stealing cargo changes combat soon enough to feel consequential.",
  ],
  subphases: [
    sub(
      "pt19-contract",
      "📜",
      "What this phase proves (and what not to redo)",
      [
        read(
          "pt19-r0",
          "PT-00–PT-18 already proved systems exist. This phase proves logistics is fun and legible.",
          C,
          "Do not reopen finished phase gates. Harvesters-to-refinery is classic gather — it is not interceptable logistics. GDD §4.7 (oil / shipping containers) is the pillar: ISO boxes via truck, parachute, or sea. Success is: players willingly change military plans because of supply.",
        ),
        confirm(
          "pt19-c0",
          "Reuse Sim commands, checksum, HUD, Hilo Bay, and DevAccount/LAN. No second sim.",
          C,
        ),
        read(
          "pt19-r1",
          "Playable target is 8,000 at 60 FPS (ADR 0004). Hard cap 10,000 (`max_unit_limit_10k` default true).",
          C,
          "First prove hundreds or a few thousand. Ugly placeholders are required. A successful result is not 'trucks move resources'.",
        ),
      ],
      { tables: [TABLE_ALREADY_PROVED] },
    ),
    sub(
      "pt19-loop",
      "🔁",
      "Minimum logistics loop",
      [
        read(
          "pt19-l0",
          "Build one ugly slice: one map, two players, one depot, one transport, one combat unit, one escort or raider.",
          C,
          "NAAF/ACF: shipping containers (not crates) via Container Truck first; parachute and sea also in this phase. Map-placed Oil Extraction Facility + engineers. Skip air+naval combat fleets until this loop is fun. UFO water-hauler can wait unless it answers the same questions faster.",
        ),
        todo(
          "pt19-l1",
          "One produced / delivered resource that moves as cargo inside an ISO shipping container.",
          C,
          "Not a magic HUD trickle. Not a wooden crate. Killing the truck or stealing the box stops the cargo. Depot / drop zone / dock is the source or sink.",
        ),
        todo(
          "pt19-l2",
          "Pick one battlefield consequence for shortage and wire it in Sim.",
          C,
          "Start with one row from the table (ammo cannot fire, or fuel slows/stops, are the clearest). Do not implement every resource type yet. Playtests decide which consequences feel like decisions vs punishment.",
        ),
        todo(
          "pt19-l3",
          "Automatic delivery with player-set routes and priorities (assisted model).",
          C,
          "Player is a commander: priorities, routes, escorts, stockpiles, risk. Automation assigns individual trucks. Not a dispatcher for thousands of vehicles. Manual and fully automatic stay available as debug/compare modes for PT-20.",
        ),
        todo(
          "pt19-l4",
          "Convoy destruction, cargo loss, and cargo capture / theft.",
          C,
          "Raider or combat unit can intercept. Stolen ISO container must be hook-liftable by an enemy truck (usable or at least denied). Destroying infrastructure (depot, bridge, dock, road tile) must force reroute or starve.",
        ),
        todo(
          "pt19-l5",
          "Forward depot / stockpile the player can place or designate.",
          H,
          "Enough to test 'push supply closer' vs 'guard the long corridor'. Ugly building or zone marker is OK.",
        ),
      ],
      { tables: [TABLE_SUPPLY_EFFECTS, TABLE_CONTAINER_ARRIVAL] },
    ),
    sub(
      "pt19-units",
      "🪖",
      "Units, capture, ore patches (additions — do not uncheck PT-00–PT-18)",
      [
        read(
          "pt19-u0",
          "Spine stays one-unit-per-gate. These extras exist so the logistics loop is playable.",
          C,
          "Do not reopen PT-05–PT-14. Train engineers and trucks from existing barracks/factory. Ugly placeholders OK. GDD names: Combat Engineer, Field Engineer, Container Truck, Oil Extraction Facility.",
        ),
        todo(
          "pt19-u1",
          "NAAF Combat Engineer + ACF Field Engineer (repair + capture channel).",
          C,
          "Capture: any enemy-owned player building, and listed civilian/neutral structures including Oil Extraction Facility. Houses stay garrison-only. Channel interrupted by damage/move/death. UFO has no engineer in this slice.",
        ),
        todo(
          "pt19-u2",
          "NAAF and ACF Container Truck: hook-lift one ISO container (drop/pick, no crane).",
          C,
          "NAAF visual: 8×8 olive HEMTT-style + tan box (tools_and_docs/docs/gdd/assets/NAAF_supply_truck.jpg). ACF: industrial equivalent. Pintle MG only. Built at Armor Forge / Arms Factory.",
        ),
        todo(
          "pt19-u3",
          "ISO shipping-container world object (replaces crates everywhere).",
          C,
          "States: on ground, on truck, under parachute, on pier/ship. Options label 'Supply Containers Appear'. Prefs key may stay SupplyCrates for save compat.",
        ),
        todo(
          "pt19-u4",
          "Parachute arrival: container descends onto a drop zone; trucks collect it.",
          C,
          "Ugly chute sprite is enough. Shootable while descending. Does not require the full Sky-Lifter roster.",
        ),
        todo(
          "pt19-u5",
          "Sea arrival: placeholder ship unloads containers at a dock or beach.",
          C,
          "Ugly hull. Pier raid / steal. Truck hauls inland. One dock on the test map is enough.",
        ),
        todo(
          "pt19-u6",
          "Map-placed Oil Extraction Facility: engineer capture → interval credit trickle.",
          C,
          "Not player-built. Default ~+200 credits/minute in ticks. Recapture, sell, or destroy stops it. Place at least one on the PT-19 test map (Hilo Bay or debug map).",
        ),
        todo(
          "pt19-u7",
          "Ore as multi-tile patches that deplete and change terrain color.",
          C,
          "Harvester works one tile at a time. Remaining 0 → swap to depleted/stripped tile (new frames: bearing, partial, depleted). Finite. All factions' harvesters. This is a gap that belonged with PT-07 economy — do it here, do not uncheck PT-07.",
        ),
        todo(
          "pt19-u8",
          "Capture cursor (or reuse Repair) + HUD feedback while channeling.",
          H,
        ),
      ],
      { tables: [TABLE_LOGISTICS_ROSTER, TABLE_ORE_PATCHES] },
    ),
    sub(
      "pt19-read",
      "🗺️",
      "Supply readability (information design)",
      [
        read(
          "pt19-i0",
          "If the player cannot diagnose a supply failure in a few seconds, more simulation will make the game worse.",
          C,
        ),
        todo(
          "pt19-i1",
          "Overlays: supply flow / route direction, stockpile levels, unfulfilled demand.",
          C,
          "Must answer without selecting every vehicle: where produced, stored, requested, consumed; which route is blocked or slow.",
        ),
        todo(
          "pt19-i2",
          "Overlays: convoy status, recent losses / interception points, time-until-starvation for a force.",
          C,
          "Alerts must be filterable. Alert overload is a fail. Debug commands may toggle overlays.",
        ),
        todo(
          "pt19-i3",
          "Throughput / congestion readable on the route (not only in a spreadsheet).",
          H,
        ),
        todo(
          "pt19-i4",
          "Failed delivery explains why (blocked, destroyed, stolen, no path, depot down) in HUD or log.",
          C,
        ),
      ],
    ),
  ],
};

export const PHASE_PT20: Phase = {
  id: "pt20",
  num: "PT-20",
  title: "Fun experiments",
  emoji: "🧪",
  accent: PHASE_TINT.integrate,
  summary:
    "Playtests, not extra roster. Pass/fail is whether logistics competes with attacking the army, and whether testers see the supply problem without a tutorial.",
  exitCriteria: [
    "Experiment A: testers scout, escort, ambush, or reroute without being told to.",
    "Experiment B: assisted automation keeps agency without truck-micro chores.",
    "Experiment F: a tester finds the failed route and acts in seconds.",
    "Raiding logistics is viable but not strictly better than fighting the army.",
  ],
  subphases: [
    sub("pt20-a", "🛤️", "Experiment A — corridor", [
      todo(
        "pt20-a1",
        "Scripted two-force map with a vulnerable supply corridor (can be Hilo Bay variant or a tiny debug map).",
        C,
        "Ugly is required. Goal: players naturally scout, escort, ambush, reroute, and plant a forward depot.",
      ),
      todo(
        "pt20-a2",
        "Playtest Experiment A. Record whether plans changed because of supply.",
        C,
        "Pass: consequential logistics decisions without being instructed. Fail: trucks are flavor while deathballs ignore them.",
      ),
    ]),
    sub("pt20-b", "🎛️", "Experiment B — automation level", [
      todo(
        "pt20-b1",
        "Same scenario under manual, assisted, and automatic delivery (debug or options toggle).",
        C,
        "Manual = player creates every shipment. Assisted = system generates deliveries; player owns priorities/routes. Automatic = network runs; player intervenes strategically.",
      ),
      todo(
        "pt20-b2",
        "Playtest Experiment B. Keep the model where the player stays a commander.",
        C,
        "Pass: strategic agency, routine shipments manageable. Likely keeper: assisted. Document if manual or full-auto wins instead.",
      ),
    ]),
    sub("pt20-f", "👁️", "Experiment F — readability", [
      todo(
        "pt20-f1",
        "Give a tester an undersupplied army without explaining why.",
        C,
        "Pass: they identify the failed route and take a useful action quickly (reroute, escort, raid, depot). Fail: they spam-select trucks or ignore supply.",
      ),
    ]),
    sub("pt20-combat", "⚔️", "Combat × logistics", [
      todo(
        "pt20-x1",
        "Tiny combat loop covering ambush, escort mix, scouting, alt routes, forward depots, steal cargo, cut off a formation, retreat before empty.",
        C,
        "Ask: does attacking logistics compete with attacking the army? If killing combat units is almost always better, logistics is decorative. If logistics attacks are always better, direct combat died.",
      ),
      todo(
        "pt20-x2",
        "Write the playtest notes (what worked, what felt punitive, which shortage effect to keep).",
        H,
        "This is the decision input for the PT-21 report. Scratch notes in tools_and_docs/tmp/ are OK until the report lands.",
      ),
    ]),
  ],
};

export const PHASE_PT21: Phase = {
  id: "pt21",
  num: "PT-21",
  title: "Proof: lockstep, scale, decision report",
  emoji: "📐",
  accent: PHASE_TINT.validate,
  summary:
    "Gaps that belonged in PT-07/PT-16 plus the scale ladder. Do not replace existing checksum/replay/LAN — extend them. Playable target is 8k @ 60 FPS; hard cap is 10k (ADR 0004).",
  exitCriteria: [
    "Recorded match replays at different render speeds with matching checkpoint hashes (and on a second machine if two PCs are available).",
    "Network impairment: latency/jitter/loss — match stays synced or fails with a clear desync; reconnect or documented gap.",
    "One late-joining spectator proved; 30 spectators are out.",
    "Scale ladder recorded at 1k / 2k / 4k / 8k / 10k; cost curve and bottleneck written down. Pass includes 60 FPS at 8k and refuse-past-10k while max_unit_limit_10k is true (ADR 0004).",
    "Decision report: fun, clarity, control, interaction, determinism, performance, networking, scope.",
  ],
  subphases: [
    sub(
      "pt21-c",
      "📼",
      "Experiment C — deterministic replay",
      [
        confirm(
          "pt21-c0",
          "PT-07 already has checksum + replay log + xUnit replay tests. Do not write a second ReplayLog.",
          C,
        ),
        todo(
          "pt21-c1",
          "Replay a recorded match at more than one render frame rate; checkpoint hashes match the whole match.",
          C,
          "Sim tick must be independent of render. Strongest proof: same command stream, same hashes, multiple machines.",
        ),
        todo(
          "pt21-c2",
          "Automated cross-machine (or two-process) determinism test in CI or a documented two-PC procedure.",
          C,
        ),
        todo(
          "pt21-c3",
          "Confirm fixed-point / stable iteration / seeded RNG / deterministic path and targeting tie-breakers still hold under logistics + combat.",
          H,
        ),
      ],
    ),
    sub(
      "pt21-d",
      "📉",
      "Experiment D — network impairment",
      [
        confirm(
          "pt21-d0",
          "PT-16 already has delay buffer, checksum, desync modal. Extend; do not fork Net.",
          C,
        ),
        todo(
          "pt21-d1",
          "Debug or tool: simulated latency, jitter, and packet loss on LAN/lockstep.",
          C,
          "Pass: stay synchronized, input delay tolerable, or fail loudly with dump. Measure acceptable delay under realistic RTT.",
        ),
        todo(
          "pt21-d2",
          "Disconnect + reconnect or catch-up: document time and payload size, or mark as known gap with a reason.",
          H,
          "Vision asks: can disconnected players reconnect? How long does recovery take? One honest documented answer beats a fake reconnect.",
        ),
        todo(
          "pt21-d3",
          "Measure command size, checksum cost, snapshot size, replay file size on a 45-min-class scripted match (can be sped-up ticks).",
          H,
        ),
      ],
    ),
    sub(
      "pt21-spec",
      "👀",
      "One late spectator",
      [
        todo(
          "pt21-s1",
          "One spectator joins an ongoing match without harming active players' lockstep.",
          C,
          "Prove one late join. Do not build 30-spectator CDN. Decide: commands, snapshots, or both. Hidden info / observer fog is in scope enough to not cheat the players. Rewind can wait.",
        ),
      ],
    ),
    sub(
      "pt21-e",
      "📊",
      "Experiment E — scale ladder + path/congestion",
      [
        read(
          "pt21-e0",
          "Playable target is 8,000 at 60 FPS. Hard cap is 10,000 (`max_unit_limit_10k` default true). Do not assume more simulated units than a human can command.",
          C,
        ),
        todo(
          "pt21-e1",
          "Keep the scripted ladder. Rungs are 1k / 2k / 4k / 8k / 10k.",
          C,
          "Pass: 8k select+move at 60 FPS; 10k refuses further spawn while max_unit_limit_10k is true. Write the cost curve (sim vs path vs collision vs combat vs render). InstancedSpriteRenderer is already the live unit path. Measure with the studio profiler (~); debug_hud is FPS/GC only.",
        ),
        todo(
          "pt21-e2",
          "At each rung: selection/orders, formations, clutter, congestion, route recalc, alerts, camera, sim ms/tick.",
          C,
        ),
        todo(
          "pt21-e3",
          "Path/congestion as gameplay: shared formation/convoy paths, hierarchical work, spread reroutes across ticks, chokepoints readable not babysat.",
          H,
          "Destroy a bridge/road/depot and confirm reroute. Local steering must stay deterministic.",
        ),
        todo(
          "pt21-e4",
          "Write budgets: tick rate, max CPU ms/tick, memory per unit, GC, max path work/tick, whether off-screen units need a cheaper representation. Capture hierarchical ms from the studio profiler (60-frame avg + 120-frame peak) plus debug_hud GC.",
          C,
        ),
      ],
      { tables: [TABLE_SCALE_LADDER, TABLE_PERF_BUDGETS] },
    ),
    sub(
      "pt21-report",
      "📝",
      "Decision report",
      [
        todo(
          "pt21-p1",
          "Write tools_and_docs/docs/decisions/00xx-prototype1-gameplay-fun.md (or next ADR number): fun, clarity, control, interaction, determinism, performance, networking, scope.",
          C,
          "Key output is not a polished demo. Back claims with measurements and playtests. Say which systems stay simple and which need investment. Say whether logistics warfare remains compelling at thousands of units.",
        ),
      ],
    ),
  ],
};
