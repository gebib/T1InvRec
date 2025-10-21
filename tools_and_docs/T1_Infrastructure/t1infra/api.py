from __future__ import annotations

from typing import Any

from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field

from t1infra import __version__
from t1infra.db import Store

store = Store()

app = FastAPI(
    title="T1 Infrastructure",
    description="Simulated Studio services for T1InvRec development. Same HTTP contracts the shipped game will call.",
    version=__version__,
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


class ProfileIn(BaseModel):
    nickname: str = Field(min_length=1, max_length=32)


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


class ReportIn(BaseModel):
    reporterId: int | None = None
    targetId: int | None = None
    reason: str = ""


class ReplayIn(BaseModel):
    matchId: str
    dataHash: str = ""
    replayHash: str = ""


@app.get("/v1/health")
def health() -> dict[str, Any]:
    return {
        "ok": True,
        "service": "T1_Infrastructure",
        "mode": "simulated-studio",
        "version": __version__,
    }


@app.get("/v1/version")
def version() -> dict[str, Any]:
    return {"ok": True, "version": __version__, "api": "v1"}


@app.post("/v1/auth")
def auth(body: AuthIn) -> dict[str, Any]:
    steam_id = f"fake-{body.steamTicket[:8]}" if body.steamTicket else None
    account = store.upsert_account(body.deviceId, body.nickname, steam_id)
    return {
        "ok": True,
        "token": f"dev-{account['id']}-{account['device_id']}",
        "accountId": account["id"],
        "nickname": account["nickname"],
    }


@app.get("/v1/profile/{account_id}")
def get_profile(account_id: int) -> dict[str, Any]:
    account = store.get_account(account_id)
    if not account:
        raise HTTPException(404, "unknown account")
    mmr = store.get_mmr(account_id)
    return {
        "userId": account["id"],
        "nickname": account["nickname"],
        "steamId": account["steam_id"],
        "mmr": mmr["rating"],
        "season": mmr["season"],
        "emblemSlot": None,
        "speedrunBadge": None,
    }


@app.put("/v1/profile/{account_id}")
def put_profile(account_id: int, body: ProfileIn) -> dict[str, Any]:
    account = store.set_nickname(account_id, body.nickname)
    if not account:
        raise HTTPException(404, "unknown account")
    return get_profile(account_id)


@app.get("/v1/ranking/{account_id}")
def ranking(account_id: int) -> dict[str, Any]:
    if not store.get_account(account_id):
        raise HTTPException(404, "unknown account")
    mmr = store.get_mmr(account_id)
    return {"userId": account_id, "mmr": mmr["rating"], "season": mmr["season"]}


@app.post("/v1/ranked/queue")
def queue(body: QueueIn) -> dict[str, Any]:
    return store.enqueue(body.userId, body.name, body.endpoint, body.dataHash, body.playlist)


@app.get("/v1/ranked/queue/{account_id}")
def queue_status(account_id: int) -> dict[str, Any]:
    found = store.get_match_for(account_id)
    return found or {"status": "idle"}


@app.post("/v1/ranked/result")
def result(body: ResultIn) -> dict[str, Any]:
    store.apply_result(body.matchId, body.winnerUserId, body.loserUserId, body.replayHash, body.dataHash)
    return {"ok": True}


@app.get("/v1/ranked/history")
def history() -> list[dict[str, Any]]:
    return store.history()


@app.post("/v1/moderation/report")
def report(body: ReportIn) -> dict[str, Any]:
    store.add_report(body.reporterId, body.targetId, body.reason)
    return {"ok": True}


@app.post("/v1/replays/metadata")
def replay_put(body: ReplayIn) -> dict[str, Any]:
    store.put_replay(body.matchId, body.dataHash, body.replayHash)
    return {"ok": True}


@app.get("/v1/replays/metadata/{match_id}")
def replay_get(match_id: str) -> dict[str, Any]:
    found = store.get_replay(match_id)
    if not found:
        raise HTTPException(404, "no metadata")
    return {
        "matchId": found["match_id"],
        "dataHash": found["data_hash"],
        "replayHash": found["replay_hash"],
    }
