# `Backend` — studio HTTP client (game side)

🌐 **Calls** auth / profile / ranked / history / queue / hardware rank over HTTP. Does **not** host those services and does **not** step Sim.

|                          |                                   |
|--------------------------|-----------------------------------|
| **Namespace / assembly** | `T1InvRec.Backend`                |
| **Depends on**           | Platform                          |
| **Used by**              | Client (menus, post-match submit) |

The **server** is not this project. While developing, run **`tools_and_docs/T1_Infrastructure`** (same git repo, Java Spring Boot + JavaFX admin). At ship, the real studio deployment. This project is only
the client.

```text
Backend/
├── BackendSettings.cs
├── BackendConfigLoader.cs
├── Api/BackendApiClient.cs
└── Api/                    Auth, Ranking, Profile, MatchHistory, Replays, Moderation (typed facades)
```

**Config:** `config/platform/backend.json` (copy from `.example`). Override with env `T1INVREC_BACKEND_URL`.

If the process at that URL is down, the game still opens. Online screens must show Connected / Unreachable — never crash. Hardware rank then stays on the last local cache (or pending until the host is up).

Hardware routes (studio host): `POST /v1/hardware/catalog-scores`, `POST /v1/hardware/rank`, `GET /v1/hardware/{accountId}`. Player spec: GDD `a0` §17.14.

**Why not inside Net?** Lockstep is peer-to-peer. Ranked MMR and accounts are a **central** service — different trust model, different failure mode.

**Why not inside this solution as Backend.Host?** The shipped game must not contain the studio server. Dev uses `tools_and_docs/T1_Infrastructure` so the client path is identical to release.
