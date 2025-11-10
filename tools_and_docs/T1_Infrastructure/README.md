# T1_Infrastructure

Studio HTTP + SQLite for **T1InvRec**. This is **not the game**. Same git as `T1InvRec`, not in `T1InvRec.sln`, not in the Steam build.

The game’s `src/Backend` is an HTTP **client**. Point it here while developing; point a shipped build at the production host. Same `/v1` routes either way.

This process **never ticks Sim**. Matches stay lockstep between game clients (LAN / DevAccount / later platform SDK).

## Steam

**Real platform SDK is not required here.** ADR 0003 / PT-00: identity, friends, and P2P stay in `src/Platform` (DevAccount now, platform SDK at ship).

This service only:

- accepts a **mocked Steam session ticket**
- maps it to an internal `GameAccountID`
- stores the Steam 64-bit id, the Steam persona (store nickname), and a separate **in-game multiplayer nickname**

Ticket format the game will send from DevAccount:

```text
dev:<steamId>:<steamPersona>
```

Example: `dev:76561198000000001:NovaPrime`

First-time multiplayer: Steam persona exists, `nickname` is empty, `needsGameNickname` is `true` until `PUT /v1/profile/{id}`. Dummy player `NewPilot` is already in that state.

## One command

```powershell
cd tools_and_docs\T1_Infrastructure
python run.py
```

That creates the venv if needed, seeds dummy data **only if the SQLite file is new**, and serves **`http://0.0.0.0:5055`**. Nickname, MMR, history, lobbies, and queue changes from game clients stay on disk across restarts. The only wipe is `python run.py reset`.

| Command | What |
|---------|------|
| `python run.py` / `python run.py start` | Boot the studio server (foreground) |
| `python run.py stop` | Kill it |
| `python run.py status` | Health + dummy account count |
| `python run.py reset` | Wipe SQLite and reseed (stop first) |

Python **3.11+**. Rider run config **T1_Infrastructure** is this same `run.py`.

Firewall: allow **TCP 5055**. On a second PC, the game’s `backend.json` uses this machine’s LAN IP, not `127.0.0.1`.

## What gets created

| Piece | How |
|-------|-----|
| Server | uvicorn FastAPI on `0.0.0.0:5055` |
| Database | `data/t1infra.sqlite3` (gitignored) |
| Dummy data | 8 DevAccount accounts, MMR, Hilo Bay history, replays, two custom lobbies |

No Docker/VM. This process **is** the studio host. Production later swaps the same routes onto a real cluster (ADR 0003: SQLite now).

## HTTP contract (`/v1`)

| Method | Path | Purpose |
|--------|------|---------|
| GET | `/v1/health` | Liveness, account count, expected `dataHash` |
| GET | `/v1/version` | API version + hash gate |
| POST | `/v1/auth` | Mock Steam ticket → `accountId` + token |
| GET/PUT | `/v1/profile/{id}` | Game nickname, emblem, speedrun badge |
| GET | `/v1/ranking/{id}` | Season MMR |
| GET | `/v1/ranking` | Leaderboard |
| POST | `/v1/ranked/queue` | Enqueue `quick` or `ranked` (hash gate) |
| GET | `/v1/ranked/queue/{id}` | Queue / match status |
| POST | `/v1/ranked/result` | Result + dummy MMR bump (ranked only) |
| GET | `/v1/ranked/history` | Optional `?accountId=` |
| GET/POST | `/v1/lobbies` | Custom Games browser / create |
| POST | `/v1/lobbies/{id}/join\|leave\|ready\|start` | Lobby; start is host-only + hash gate |
| POST | `/v1/moderation/report` | Accepts a report, 200 |
| GET/POST | `/v1/replays/metadata` | Replay hash index |

Hash gate: client `dataHash` must equal the PT-02 frozen pack hash (`EXPECTED_DATA_HASH` in `t1infra/paths.py`). Mismatch → HTTP 409. Changing Data JSON or Maps changes the hash; update that constant after you recompute it.

## Dummy accounts (seeded)

| Steam persona | Game nick | SteamID (fake) | Emblem | Notes |
|---------------|-----------|----------------|--------|--------|
| NovaPrime | EagleOne | `76561198000000001` | NAAF | |
| RedStar_88 | DragonFire | `…0002` | ACF | In the public Hilo Bay lobby |
| KethWatcher | SilentOrbit | `…0003` | UFO | |
| HiloLocal | BayRunner | `…0004` | NAAF | Speedrun badge |
| MaunaScout | AshLine | `…0005` | ACF | |
| VortexNine | EventHorizon | `…0006` | UFO | Speedrun badge; friends lobby host |
| WS_L5_Host | WorkStation | `…0007` | NAAF | Public lobby host |
| NewPilot | *(empty)* | `…0008` | — | First-time MP nickname |

Auth as EagleOne:

```json
{ "deviceId": "dev-pc-nova", "steamTicket": "dev:76561198000000001:NovaPrime" }
```

## Game config

Copy `config/platform/backend.json.example` → `backend.json`:

```json
{
  "BaseUrl": "http://127.0.0.1:5055",
  "TimeoutSeconds": 3
}
```

## What this is not

- Not platform SDK, Steam Cloud, or Steam Networking
- Not the RTS simulation
- Not a project inside `T1InvRec.sln`
- Not the production ranked cluster (same routes; different host later)
