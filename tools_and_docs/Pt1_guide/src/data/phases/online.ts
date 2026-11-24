import { PHASE_TINT } from "../../themes";
import type { Phase } from "../../types";
import { C, H, L, read, sub, todo } from "../helpers";

export const PHASE_PT15: Phase = {
  id: "pt15",
  num: "PT-15",
  title: "Backend on another computer",
  emoji: "🖥️",
  accent: PHASE_TINT.net,
  summary:
    "Finished online shape: T1_Infrastructure (or production) on a second PC. The game must not care that it is 'only' your LAN — APIs are the real ones.",
  exitCriteria: [
    "T1_Infrastructure runs on PC B; game on PC A points at it.",
    "Auth, profile, ranking, match history, replay metadata, queue, moderation stubs all respond.",
    "Every online menu shows live data or an honest error.",
  ],
  subphases: [
    sub(
      "pt15-host",
      "🔌",
      "Host process",
      [
        read(
          "pt15-r0",
          "The studio process is HTTP only. It never ticks Sim.",
          C,
          "Matches stay lockstep between game clients. Backend stores accounts, MMR, history, queue, replay metadata, hardware rank. Steam is still DevAccount in the game.",
        ),
        todo(
          "pt15-h1",
          "T1_Infrastructure listens on 0.0.0.0 (LAN). Firewall notes in its README.",
          C,
          "Allow TCP 5055. Game backend.json on PC A uses PC B's LAN IP, not 127.0.0.1.",
        ),
        todo("pt15-h2", "Client BackendApiClient uses config URL. No hardcoded localhost-only.", C),
        todo("pt15-h3", "Health endpoint; menu shows Connected / Degraded / Offline.", C),
      ],
      {
        ascii: [
          "  PC B  tools_and_docs/T1_Infrastructure  :5055",
          "           ▲  HTTP  (auth, profile, mmr, history, queue, replays, hardware rank)",
          "  PC A  T1InvRec.App ── src/Backend (BackendApiClient)",
          "           │",
          "           └── lockstep still P2P/LAN (Net) — backend never steps Sim",
        ].join("\n"),
      },
    ),
    sub("pt15-api", "📬", "APIs (real contracts)", [
      todo("pt15-a1", "Auth: device/dev login (Steam ticket mocked until Steam adapter is live).", C),
      todo("pt15-a2", "Profile: nickname, emblem, speedrun badge slot, hardware rank tag.", C),
      todo("pt15-a3", "Ranking: MMR get/set, dummy season.", C),
      todo("pt15-a4", "Matchmaking queue for Quick Match + Ranked (same job, different playlist id).", C),
      todo("pt15-a5", "Match history + replay metadata upload after a match.", C),
      todo("pt15-a6", "Moderation stub (report no-op with 200) so the client path exists.", L),
      todo("pt15-a7", "Version + data_hash gate: mismatch = cannot queue.", C),
      read(
        "pt15-r-hw",
        "Hardware system rank (GDD a0 §17.14): not military rank, not MMR.",
        C,
        "Boot probes CPU/GPU/RAM/displays. Unchanged fingerprint uses local cache. Else POST /v1/hardware/catalog-scores then POST /v1/hardware/rank. Prefix [UH-L5] on callsigns unless Settings GAME / first MP screen hides it. Resolution dropdown uses collected displays. Catalog scores in PT-1 are a dummy.",
      ),
    ]),
  ],
};

export const PHASE_PT16: Phase = {
  id: "pt16",
  num: "PT-16",
  title: "LAN lockstep",
  emoji: "🔗",
  accent: PHASE_TINT.net,
  summary:
    "Two clients, one match, same checksum. This is the multiplayer, not a polish pass.",
  exitCriteria: [
    "2 PCs: host/join LAN, play a skirmish to completion.",
    "Replay file from either machine replays identically.",
    "Forced desync is detected and shown.",
  ],
  subphases: [
    sub("pt16-net", "📡", "Lockstep session", [
      read(
        "pt16-r0",
        "Each peer runs the same Sim. The network carries commands and checksums, not unit positions.",
        C,
        "Handshake agrees version, data_hash, map, seed. A delay buffer waits a few ticks so late commands still land in the same slot. If checksums disagree, show a desync modal and dump files under desync-reports/.",
      ),
      todo("pt16-n1", "LanTransport: discover, host, join, direct IP.", C),
      todo("pt16-n2", "Pre-match handshake: version, data_hash, map, seed, mods=none.", C),
      todo("pt16-n3", "Command delay buffer; checksum every N ticks.", C),
      todo("pt16-n4", "Desync modal + dump under desync-reports/.", C),
      todo("pt16-n5", "Disconnect / host-left / forfeit rules.", H),
      todo("pt16-n6", "Ready check, factions, colors, AI fill slots.", H),
      todo("pt16-n7", "In-game chat + minimap ping over the command/chat channel.", H),
    ]),
  ],
};

export const PHASE_PT17: Phase = {
  id: "pt17",
  num: "PT-17",
  title: "Online modes (finished shape)",
  emoji: "🌐",
  accent: PHASE_TINT.net,
  summary:
    "Every online menu does what it will do at ship, against your second-PC backend. Steam can still be DevAccount as long as UI and Net session are the real ones.",
  exitCriteria: [
    "Quick Match, Custom Games, Ranked, Replays, Profile all complete a happy path.",
    "Game code does not branch 'if mock'. Adapters do.",
    "A match found via backend still runs lockstep between peers (backend never simulates units).",
  ],
  subphases: [
    sub("pt17-plat", "🪪", "Platform adapter", [
      todo(
        "pt17-p1",
        "IPlatformServices / ILobbyService / INetworkTransport implemented for DevAccount + LAN.",
        C,
      ),
      todo(
        "pt17-p2",
        "Steam adapter can wait, but the interface is the production one (no throw-away lobby types).",
        C,
      ),
      todo(
        "pt17-p3",
        "Friend-invite hook may be stubbed if DevAccount; Custom Games still lists lobbies from backend.",
        H,
      ),
    ]),
    sub("pt17-modes", "🎯", "Mode happy paths", [
      todo("pt17-m1", "Quick Match: queue on PC A+B → found → lockstep skirmish → results to history.", C),
      todo("pt17-m2", "Custom Games: create lobby, browse, join, kick, start, hash gate.", C),
      todo("pt17-m3", "Ranked: queue playlist, MMR updates on the backend after match (numbers may be fake).", C),
      todo("pt17-m4", "Profile screen reflects backend nickname, MMR, speedrun badge, history.", C),
      todo("pt17-m5", "Replays: save command log, list, watch locally; upload metadata when online.", C),
      todo("pt17-m6", "Post-game stats screen (kills, time, winner) for SP and MP.", H),
    ]),
  ],
};

export const PHASE_PT18: Phase = {
  id: "pt18",
  num: "PT-18",
  title: "Prototype acceptance",
  emoji: "✅",
  accent: PHASE_TINT.validate,
  summary:
    "Systems-slice acceptance (menus, HUD, spine, 6 missions, speedrun, LAN/studio). Gameplay-fun / logistics / 8k-scale proofs continue in PT-19–PT-21 — do not uncheck this gate for those. After PT-21, leftover is atlas, remaining catalog/missions, remap, real platform SDK, 8k @ 60 FPS polish, CGI.",
  exitCriteria: [
    "Walk the acceptance table without a 'we'll add that system later'.",
    "Known issues for this slice are optimization/art only. Logistics fun and the 8k playable-cap proof are PT-19–PT-21, not a hole here.",
  ],
  subphases: [
    sub(
      "pt18-accept",
      "🧪",
      "Acceptance table",
      [
        todo("pt18-a1", "Menus: every entry works or is locked with a reason. 3 emblems only.", C),
        todo("pt18-a2", "HUD + full GDD default input in a live match.", C),
        todo("pt18-a3", "Skirmish vs AI, all 3 factions, Hilo Bay.", C),
        todo("pt18-a4", "6 campaign missions + credits after all 3 campaigns.", C),
        todo("pt18-a5", "Speedrun on the two-mission routes.", C),
        todo("pt18-a6", "LAN 2P lockstep + desync detect + replay.", C),
        todo("pt18-a7", "T1_Infrastructure on second PC; Quick Match, Custom, Ranked, Profile, Replays.", C),
        todo("pt18-a8", "Superweapons: see + hear placeholder VFX/SFX. Spatial distance works.", C),
        todo(
          "pt18-a9",
          "Studio profiler anytime. Esc closes the profiler or goes Back; never quits the app. Quit is a button.",
          C,
        ),
        todo(
          "pt18-a10",
          "Fourteen globe locales. Placeholder atlas. Spine roster only. SP save/load. Documented.",
          H,
        ),
      ],
      {
        tables: [
          {
            caption: "Production leftover (intentional)",
            headers: ["Later", "Not a prototype hole"],
            rows: [
              ["Polished Ui_atlas / unit sprites / music playlist", "Swap assets"],
              ["Remaining units, buildings, specialists", "Add JSON + art"],
              ["Missions 3+ and Defector campaign maps", "Add MissionDef + maps"],
              ["Key remap + DualShock/analog", "Fill InputAction bindings UI"],
              ["Real platform SDK instead of DevAccount", "Swap Platform adapter"],
              ["Logistics fun, overlays, playtests A/B/F, combat×supply", "PT-19–PT-20 (new; do not uncheck this gate)"],
              ["Lockstep replay/impairment proofs, 1 spectator, scale ladder 1k–8k–10k, decision report", "PT-21 (ADR 0004; 8k @ 60 FPS is the ship goal)"],
              ["Linux/mac ship QA, CGI, remaining catalog", "After PT-21; unit caps stay 8k playable / 10k hard"],
            ],
          },
        ],
      },
    ),
  ],
};
