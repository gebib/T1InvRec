from __future__ import annotations

from typing import Any

from fastapi import FastAPI, HTTPException, Query
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field

from t1infra import __version__
from t1infra.db import Store
from t1infra.paths import EXPECTED_DATA_HASH
from t1infra.seed import seed

store = Store()
seed(store)

app = FastAPI(
    title="T1 Infrastructure",
    description="Studio HTTP for T1InvRec. DevAccount tickets only — not platform SDK. Never ticks Sim.",
    version=__version__,
    docs_url=None,
    redoc_url=None,
    openapi_url=None,
)
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)


class AuthIn(BaseModel):
    deviceId: str = Field(min_length=1)
    nickname: str | None = None
    steamTicket: str | None = None
    steamId: str | None = None
    steamPersona: str | None = None


class ProfileIn(BaseModel):
    nickname: str | None = Field(default=None, min_length=1, max_length=32)
    emblemSlot: str | None = None
    speedrunBadge: bool | None = None


class QueueIn(BaseModel):
    userId: int
    name: str = ""
    endpoint: str = ""
    dataHash: str = ""
    playlist: str = "quick"


class ResultIn(BaseModel):
    matchId: str
    winnerUserId: int
    loserUserId: int
    replayHash: str = ""
    dataHash: str = ""
    playlist: str = "ranked"
    mapId: str = "hilo_bay"


class ReportIn(BaseModel):
    reporterId: int | None = None
    targetId: int | None = None
    reason: str = ""


class ReplayIn(BaseModel):
    matchId: str
    dataHash: str = ""
    replayHash: str = ""
    mapId: str = "hilo_bay"
    playlist: str = "skirmish"


class LobbyCreateIn(BaseModel):
    userId: int
    name: str = "Custom match"
    mapId: str = "hilo_bay"
    privacy: str = "public"
    maxPlayers: int = 8
    unitCap: int = 1000
    gameSpeed: float = 1.0
    password: str | None = None
    dataHash: str = ""
    faction: str | None = None


class LobbyJoinIn(BaseModel):
    userId: int
    faction: str | None = None
    password: str | None = None


class LobbyReadyIn(BaseModel):
    userId: int
    ready: bool = True
    faction: str | None = None


class LobbyStartIn(BaseModel):
    userId: int
    dataHash: str = ""


def _parse_ticket(body: AuthIn) -> tuple[str | None, str | None]:
    """Mock Steam session ticket. Real platform SDK stays in T1InvRec.Platform (DevAccount now)."""
    steam_id = body.steamId
    persona = body.steamPersona
    ticket = (body.steamTicket or "").strip()
    if ticket.startswith("dev:"):
        parts = ticket.split(":")
        if len(parts) >= 2 and parts[1]:
            steam_id = steam_id or parts[1]
        if len(parts) >= 3 and parts[2]:
            persona = persona or parts[2]
    elif ticket and not steam_id:
        steam_id = f"fake-{ticket[:12]}"
    return steam_id, persona


def _require_account(account_id: int) -> dict[str, Any]:
    account = store.get_account(account_id)
    if not account:
        raise HTTPException(404, "unknown account")
    return account


@app.get("/v1/health")
def health() -> dict[str, Any]:
    return {
        "ok": True,
        "service": "T1_Infrastructure",
        "mode": "studio-http",
        "version": __version__,
        "accounts": store.account_count(),
        "expectedDataHash": store.expected_data_hash(),
        "steam": "ticket-mock-only",
    }


@app.get("/v1/version")
def version() -> dict[str, Any]:
    return {
        "ok": True,
        "version": __version__,
        "api": "v1",
        "expectedDataHash": store.expected_data_hash(),
    }


@app.post("/v1/auth")
def auth(body: AuthIn) -> dict[str, Any]:
    steam_id, persona = _parse_ticket(body)
    account = store.upsert_account(
        body.deviceId,
        nickname=body.nickname,
        steam_id=steam_id,
        steam_persona=persona,
    )
    public = store.public_account(account)
    return {
        "ok": True,
        "token": f"dev-{account['id']}-{account['device_id']}",
        "accountId": account["id"],
        **public,
    }


@app.get("/v1/profile/{account_id}")
def get_profile(account_id: int) -> dict[str, Any]:
    return store.public_account(_require_account(account_id))


@app.put("/v1/profile/{account_id}")
def put_profile(account_id: int, body: ProfileIn) -> dict[str, Any]:
    _require_account(account_id)
    if body.emblemSlot is not None and body.emblemSlot not in ("NAAF", "ACF", "UFO"):
        raise HTTPException(400, "emblemSlot must be NAAF, ACF, or UFO")
    account = store.set_profile(
        account_id,
        nickname=body.nickname,
        emblem=body.emblemSlot,
        speedrun_badge=body.speedrunBadge,
    )
    assert account
    return store.public_account(account)


@app.get("/v1/ranking/{account_id}")
def ranking(account_id: int) -> dict[str, Any]:
    _require_account(account_id)
    mmr = store.get_mmr(account_id)
    return {"userId": account_id, "mmr": mmr["rating"], "season": mmr["season"]}


@app.get("/v1/ranking")
def leaderboard() -> dict[str, Any]:
    return {"ok": True, "season": "dev-season-1", "entries": store.leaderboard()}


@app.post("/v1/ranked/queue")
def queue(body: QueueIn) -> dict[str, Any]:
    _require_account(body.userId)
    result = store.enqueue(body.userId, body.name, body.endpoint, body.dataHash, body.playlist)
    if result.get("error") == "data_hash_mismatch":
        raise HTTPException(409, result)
    return result


@app.get("/v1/ranked/queue/{account_id}")
def queue_status(account_id: int) -> dict[str, Any]:
    found = store.get_match_for(account_id)
    return found or {"ok": True, "status": "idle"}


@app.post("/v1/ranked/result")
def result(body: ResultIn) -> dict[str, Any]:
    store.apply_result(
        body.matchId,
        body.winnerUserId,
        body.loserUserId,
        body.replayHash,
        body.dataHash,
        body.playlist,
        body.mapId,
    )
    return {"ok": True}


@app.get("/v1/ranked/history")
def history(accountId: int | None = Query(default=None)) -> list[dict[str, Any]]:
    return store.history(accountId)


@app.post("/v1/moderation/report")
def report(body: ReportIn) -> dict[str, Any]:
    store.add_report(body.reporterId, body.targetId, body.reason)
    return {"ok": True}


@app.post("/v1/replays/metadata")
def replay_put(body: ReplayIn) -> dict[str, Any]:
    store.put_replay(body.matchId, body.dataHash, body.replayHash, body.mapId, body.playlist)
    return {"ok": True}


@app.get("/v1/replays/metadata")
def replay_list() -> dict[str, Any]:
    return {"ok": True, "replays": store.list_replays()}


@app.get("/v1/replays/metadata/{match_id}")
def replay_get(match_id: str) -> dict[str, Any]:
    found = store.get_replay(match_id)
    if not found:
        raise HTTPException(404, "no metadata")
    return {
        "matchId": found["match_id"],
        "mapId": found["map_id"],
        "playlist": found["playlist"],
        "dataHash": found["data_hash"],
        "replayHash": found["replay_hash"],
    }


@app.get("/v1/lobbies")
def lobbies(privacy: str | None = Query(default=None)) -> dict[str, Any]:
    return {"ok": True, "lobbies": store.list_lobbies(privacy)}


@app.post("/v1/lobbies")
def lobby_create(body: LobbyCreateIn) -> dict[str, Any]:
    _require_account(body.userId)
    result = store.create_lobby(
        body.userId,
        body.name,
        body.mapId,
        body.privacy,
        body.maxPlayers,
        body.unitCap,
        body.gameSpeed,
        body.password,
        body.dataHash,
        body.faction,
    )
    if not result.get("ok", True) and result.get("error") == "data_hash_mismatch":
        raise HTTPException(409, result)
    return result


@app.get("/v1/lobbies/{lobby_id}")
def lobby_get(lobby_id: str) -> dict[str, Any]:
    payload = store._lobby_payload(lobby_id)
    if not payload:
        raise HTTPException(404, "unknown lobby")
    return {"ok": True, **payload}


@app.post("/v1/lobbies/{lobby_id}/join")
def lobby_join(lobby_id: str, body: LobbyJoinIn) -> dict[str, Any]:
    _require_account(body.userId)
    result = store.join_lobby(lobby_id, body.userId, body.faction, body.password)
    if not result.get("ok"):
        raise HTTPException(400, result)
    return result


@app.post("/v1/lobbies/{lobby_id}/leave")
def lobby_leave(lobby_id: str, body: LobbyJoinIn) -> dict[str, Any]:
    result = store.leave_lobby(lobby_id, body.userId)
    if not result.get("ok"):
        raise HTTPException(400, result)
    return result


@app.post("/v1/lobbies/{lobby_id}/ready")
def lobby_ready(lobby_id: str, body: LobbyReadyIn) -> dict[str, Any]:
    result = store.set_ready(lobby_id, body.userId, body.ready, body.faction)
    if not result.get("ok"):
        raise HTTPException(400, result)
    return result


@app.post("/v1/lobbies/{lobby_id}/start")
def lobby_start(lobby_id: str, body: LobbyStartIn) -> dict[str, Any]:
    result = store.start_lobby(lobby_id, body.userId, body.dataHash or EXPECTED_DATA_HASH)
    if not result.get("ok"):
        code = 409 if result.get("error") == "data_hash_mismatch" else 400
        raise HTTPException(code, result)
    return result
