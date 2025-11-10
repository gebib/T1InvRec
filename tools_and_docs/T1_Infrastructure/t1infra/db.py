from __future__ import annotations

import sqlite3
import threading
import time
from pathlib import Path
from typing import Any

from t1infra.paths import DB_PATH, EXPECTED_DATA_HASH, ensure_dirs

_SCHEMA = """
CREATE TABLE IF NOT EXISTS meta (
    key TEXT PRIMARY KEY,
    value TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS accounts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL UNIQUE,
    steam_id TEXT UNIQUE,
    steam_persona TEXT NOT NULL DEFAULT '',
    nickname TEXT NOT NULL DEFAULT '',
    emblem TEXT,
    speedrun_badge INTEGER NOT NULL DEFAULT 0,
    created_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS mmr (
    account_id INTEGER PRIMARY KEY,
    rating INTEGER NOT NULL DEFAULT 1000,
    season TEXT NOT NULL DEFAULT 'dev-season-1',
    FOREIGN KEY(account_id) REFERENCES accounts(id)
);

CREATE TABLE IF NOT EXISTS match_history (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    match_id TEXT NOT NULL,
    playlist TEXT NOT NULL DEFAULT 'skirmish',
    map_id TEXT NOT NULL DEFAULT 'hilo_bay',
    winner_id INTEGER NOT NULL,
    loser_id INTEGER NOT NULL,
    replay_hash TEXT,
    data_hash TEXT,
    created_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS queue (
    account_id INTEGER PRIMARY KEY,
    name TEXT NOT NULL,
    endpoint TEXT,
    data_hash TEXT,
    playlist TEXT NOT NULL DEFAULT 'quick',
    queued_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS matches (
    match_id TEXT PRIMARY KEY,
    playlist TEXT NOT NULL,
    map_id TEXT NOT NULL,
    seed INTEGER NOT NULL,
    host_id INTEGER NOT NULL,
    guest_id INTEGER NOT NULL,
    host_endpoint TEXT,
    guest_endpoint TEXT,
    status TEXT NOT NULL,
    created_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS reports (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    reporter_id INTEGER,
    target_id INTEGER,
    reason TEXT,
    created_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS replay_meta (
    match_id TEXT PRIMARY KEY,
    map_id TEXT NOT NULL DEFAULT 'hilo_bay',
    playlist TEXT NOT NULL DEFAULT 'skirmish',
    data_hash TEXT,
    replay_hash TEXT,
    uploaded_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS lobbies (
    lobby_id TEXT PRIMARY KEY,
    name TEXT NOT NULL,
    host_id INTEGER NOT NULL,
    map_id TEXT NOT NULL,
    privacy TEXT NOT NULL DEFAULT 'public',
    max_players INTEGER NOT NULL DEFAULT 8,
    unit_cap INTEGER NOT NULL DEFAULT 1000,
    game_speed REAL NOT NULL DEFAULT 1.0,
    password TEXT,
    data_hash TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'open',
    created_at REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS lobby_slots (
    lobby_id TEXT NOT NULL,
    slot INTEGER NOT NULL,
    account_id INTEGER,
    faction TEXT,
    team INTEGER NOT NULL DEFAULT 0,
    ready INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (lobby_id, slot),
    FOREIGN KEY(lobby_id) REFERENCES lobbies(lobby_id)
);
"""


class Store:
    def __init__(self, path: Path | None = None) -> None:
        ensure_dirs()
        self.path = path or DB_PATH
        self._lock = threading.Lock()
        self._open()

    def _open(self) -> None:
        self._conn = sqlite3.connect(self.path, check_same_thread=False)
        self._conn.row_factory = sqlite3.Row
        self._conn.execute("PRAGMA foreign_keys = ON")
        self._conn.execute("PRAGMA journal_mode=WAL")
        self._conn.execute("PRAGMA synchronous=NORMAL")
        self._conn.executescript(_SCHEMA)
        self._migrate()
        self._conn.commit()

    def close(self) -> None:
        with self._lock:
            self._conn.close()

    def reset(self) -> None:
        with self._lock:
            self._conn.close()
        if self.path.exists():
            self.path.unlink()
        for suffix in ("-wal", "-shm"):
            extra = Path(str(self.path) + suffix)
            extra.unlink(missing_ok=True)
        self._open()

    def _migrate(self) -> None:
        self._ensure_column("accounts", "steam_persona", "TEXT NOT NULL DEFAULT ''")
        self._ensure_column("accounts", "emblem", "TEXT")
        self._ensure_column("accounts", "speedrun_badge", "INTEGER NOT NULL DEFAULT 0")
        self._ensure_column("match_history", "playlist", "TEXT NOT NULL DEFAULT 'skirmish'")
        self._ensure_column("match_history", "map_id", "TEXT NOT NULL DEFAULT 'hilo_bay'")
        self._ensure_column("replay_meta", "map_id", "TEXT NOT NULL DEFAULT 'hilo_bay'")
        self._ensure_column("replay_meta", "playlist", "TEXT NOT NULL DEFAULT 'skirmish'")
        self._q(
            "INSERT OR IGNORE INTO meta(key, value) VALUES ('expected_data_hash', ?)",
            (EXPECTED_DATA_HASH,),
        )
        self._q(
            "UPDATE meta SET value = ? WHERE key = 'expected_data_hash'",
            (EXPECTED_DATA_HASH,),
        )
        self._q("INSERT OR IGNORE INTO meta(key, value) VALUES ('season', 'dev-season-1')")

    def _ensure_column(self, table: str, name: str, decl: str) -> None:
        cols = {r[1] for r in self._conn.execute(f"PRAGMA table_info({table})").fetchall()}
        if name not in cols:
            self._conn.execute(f"ALTER TABLE {table} ADD COLUMN {name} {decl}")

    def _q(self, sql: str, args: tuple[Any, ...] = ()) -> list[sqlite3.Row]:
        with self._lock:
            cur = self._conn.execute(sql, args)
            rows = cur.fetchall()
            self._conn.commit()
            return rows

    def expected_data_hash(self) -> str:
        rows = self._q("SELECT value FROM meta WHERE key = 'expected_data_hash'")
        return rows[0]["value"] if rows else EXPECTED_DATA_HASH

    def account_count(self) -> int:
        return int(self._q("SELECT COUNT(*) AS n FROM accounts")[0]["n"])

    def is_initialized(self) -> bool:
        rows = self._q("SELECT value FROM meta WHERE key = 'initialized'")
        return bool(rows)

    def mark_initialized(self) -> None:
        self._q("INSERT OR REPLACE INTO meta(key, value) VALUES ('initialized', ?)", (str(time.time()),))

    def public_account(self, account: dict[str, Any]) -> dict[str, Any]:
        nick = (account.get("nickname") or "").strip()
        mmr = self.get_mmr(account["id"])
        return {
            "userId": account["id"],
            "gameAccountId": f"ga-{account['id']:04d}",
            "deviceId": account["device_id"],
            "steamId": account.get("steam_id"),
            "steamPersona": account.get("steam_persona") or "",
            "nickname": nick,
            "needsGameNickname": nick == "",
            "emblemSlot": account.get("emblem"),
            "speedrunBadge": bool(account.get("speedrun_badge")),
            "mmr": mmr["rating"],
            "season": mmr["season"],
        }

    def upsert_account(
        self,
        device_id: str,
        *,
        nickname: str | None = None,
        steam_id: str | None = None,
        steam_persona: str | None = None,
    ) -> dict[str, Any]:
        now = time.time()
        rows: list[sqlite3.Row] = []
        if steam_id:
            rows = self._q("SELECT * FROM accounts WHERE steam_id = ?", (steam_id,))
        if not rows:
            rows = self._q("SELECT * FROM accounts WHERE device_id = ?", (device_id,))
        if rows:
            account = dict(rows[0])
            if nickname:
                self._q("UPDATE accounts SET nickname = ? WHERE id = ?", (nickname, account["id"]))
                account["nickname"] = nickname
            if steam_persona:
                self._q("UPDATE accounts SET steam_persona = ? WHERE id = ?", (steam_persona, account["id"]))
                account["steam_persona"] = steam_persona
            if steam_id and not account.get("steam_id"):
                self._q("UPDATE accounts SET steam_id = ? WHERE id = ?", (steam_id, account["id"]))
                account["steam_id"] = steam_id
            return account
        name = nickname or ""
        persona = steam_persona or ""
        self._q(
            """INSERT INTO accounts(device_id, steam_id, steam_persona, nickname, created_at)
               VALUES (?, ?, ?, ?, ?)""",
            (device_id, steam_id, persona, name, now),
        )
        account = dict(self._q("SELECT * FROM accounts WHERE device_id = ?", (device_id,))[0])
        self._q(
            "INSERT OR IGNORE INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')",
            (account["id"],),
        )
        return account

    def insert_seed_account(
        self,
        device_id: str,
        steam_id: str,
        steam_persona: str,
        nickname: str,
        emblem: str | None,
        mmr: int,
        speedrun_badge: bool,
    ) -> dict[str, Any]:
        now = time.time()
        self._q(
            """INSERT INTO accounts(device_id, steam_id, steam_persona, nickname, emblem, speedrun_badge, created_at)
               VALUES (?, ?, ?, ?, ?, ?, ?)""",
            (device_id, steam_id, steam_persona, nickname, emblem, 1 if speedrun_badge else 0, now),
        )
        account = dict(self._q("SELECT * FROM accounts WHERE device_id = ?", (device_id,))[0])
        self._q(
            "INSERT INTO mmr(account_id, rating, season) VALUES (?, ?, 'dev-season-1')",
            (account["id"], mmr),
        )
        return account

    def set_mmr(self, account_id: int, rating: int) -> None:
        self.get_mmr(account_id)
        self._q("UPDATE mmr SET rating = ? WHERE account_id = ?", (rating, account_id))

    def get_account(self, account_id: int) -> dict[str, Any] | None:
        rows = self._q("SELECT * FROM accounts WHERE id = ?", (account_id,))
        return dict(rows[0]) if rows else None

    def list_accounts(self) -> list[dict[str, Any]]:
        return [dict(r) for r in self._q("SELECT * FROM accounts ORDER BY id")]

    def set_profile(
        self,
        account_id: int,
        *,
        nickname: str | None = None,
        emblem: str | None = None,
        speedrun_badge: bool | None = None,
    ) -> dict[str, Any] | None:
        account = self.get_account(account_id)
        if not account:
            return None
        if nickname is not None:
            self._q("UPDATE accounts SET nickname = ? WHERE id = ?", (nickname.strip(), account_id))
        if emblem is not None:
            self._q("UPDATE accounts SET emblem = ? WHERE id = ?", (emblem, account_id))
        if speedrun_badge is not None:
            self._q("UPDATE accounts SET speedrun_badge = ? WHERE id = ?", (1 if speedrun_badge else 0, account_id))
        return self.get_account(account_id)

    def get_mmr(self, account_id: int) -> dict[str, Any]:
        rows = self._q("SELECT * FROM mmr WHERE account_id = ?", (account_id,))
        if rows:
            return dict(rows[0])
        self._q("INSERT INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')", (account_id,))
        return {"account_id": account_id, "rating": 1000, "season": "dev-season-1"}

    def leaderboard(self, limit: int = 20) -> list[dict[str, Any]]:
        rows = self._q(
            """SELECT a.id, a.nickname, a.steam_persona, a.emblem, m.rating, m.season
               FROM mmr m JOIN accounts a ON a.id = m.account_id
               ORDER BY m.rating DESC LIMIT ?""",
            (limit,),
        )
        return [
            {
                "userId": r["id"],
                "nickname": r["nickname"] or r["steam_persona"],
                "steamPersona": r["steam_persona"],
                "emblemSlot": r["emblem"],
                "mmr": r["rating"],
                "season": r["season"],
            }
            for r in rows
        ]

    def apply_result(
        self,
        match_id: str,
        winner_id: int,
        loser_id: int,
        replay_hash: str,
        data_hash: str,
        playlist: str = "ranked",
        map_id: str = "hilo_bay",
    ) -> None:
        now = time.time()
        self._q(
            """INSERT INTO match_history(match_id, playlist, map_id, winner_id, loser_id, replay_hash, data_hash, created_at)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?)""",
            (match_id, playlist, map_id, winner_id, loser_id, replay_hash, data_hash, now),
        )
        if playlist == "ranked":
            self.get_mmr(winner_id)
            self.get_mmr(loser_id)
            self._q("UPDATE mmr SET rating = rating + 25 WHERE account_id = ?", (winner_id,))
            self._q("UPDATE mmr SET rating = MAX(0, rating - 25) WHERE account_id = ?", (loser_id,))

    def history(self, account_id: int | None = None, limit: int = 50) -> list[dict[str, Any]]:
        if account_id is None:
            rows = self._q("SELECT * FROM match_history ORDER BY id DESC LIMIT ?", (limit,))
        else:
            rows = self._q(
                """SELECT * FROM match_history WHERE winner_id = ? OR loser_id = ?
                   ORDER BY id DESC LIMIT ?""",
                (account_id, account_id, limit),
            )
        out = []
        for r in rows:
            row = dict(r)
            winner = self.get_account(row["winner_id"])
            loser = self.get_account(row["loser_id"])
            out.append(
                {
                    "matchId": row["match_id"],
                    "playlist": row["playlist"],
                    "mapId": row["map_id"],
                    "winnerUserId": row["winner_id"],
                    "loserUserId": row["loser_id"],
                    "winnerNickname": (winner or {}).get("nickname") or (winner or {}).get("steam_persona"),
                    "loserNickname": (loser or {}).get("nickname") or (loser or {}).get("steam_persona"),
                    "replayHash": row["replay_hash"],
                    "dataHash": row["data_hash"],
                    "createdAt": row["created_at"],
                }
            )
        return out

    def enqueue(self, account_id: int, name: str, endpoint: str, data_hash: str, playlist: str) -> dict[str, Any]:
        expected = self.expected_data_hash()
        if data_hash != expected:
            return {"ok": False, "status": "rejected", "error": "data_hash_mismatch", "expectedDataHash": expected}
        self._q("DELETE FROM queue WHERE account_id = ?", (account_id,))
        others = self._q(
            "SELECT * FROM queue WHERE data_hash = ? AND playlist = ? LIMIT 1",
            (data_hash, playlist),
        )
        if others:
            other = dict(others[0])
            self._q("DELETE FROM queue WHERE account_id = ?", (other["account_id"],))
            match_id = f"m{int(time.time() * 1000) % 10_000_000:07d}"
            seed = 7 + (account_id % 100)
            now = time.time()
            self._q(
                """INSERT INTO matches(match_id, playlist, map_id, seed, host_id, guest_id,
                   host_endpoint, guest_endpoint, status, created_at)
                   VALUES (?, ?, 'hilo_bay', ?, ?, ?, ?, ?, 'matched', ?)""",
                (match_id, playlist, seed, other["account_id"], account_id, other.get("endpoint") or "", endpoint, now),
            )
            return self.get_match_for(account_id) or {"ok": True, "status": "matched", "matchId": match_id}
        self._q(
            "INSERT INTO queue(account_id, name, endpoint, data_hash, playlist, queued_at) VALUES (?, ?, ?, ?, ?, ?)",
            (account_id, name, endpoint, data_hash, playlist, time.time()),
        )
        return {"ok": True, "status": "queued"}

    def get_match_for(self, account_id: int) -> dict[str, Any] | None:
        rows = self._q(
            "SELECT * FROM matches WHERE (host_id = ? OR guest_id = ?) ORDER BY created_at DESC LIMIT 1",
            (account_id, account_id),
        )
        if not rows:
            queued = self._q("SELECT * FROM queue WHERE account_id = ?", (account_id,))
            if queued:
                return {"ok": True, "status": "queued"}
            return None
        m = dict(rows[0])
        return {
            "ok": True,
            "status": m["status"],
            "matchId": m["match_id"],
            "playlist": m["playlist"],
            "mapId": m["map_id"],
            "seed": m["seed"],
            "hostUserId": m["host_id"],
            "guestUserId": m["guest_id"],
            "hostEndpoint": m["host_endpoint"],
            "guestEndpoint": m["guest_endpoint"],
            "hostPlayerId": 0,
            "guestPlayerId": 1,
        }

    def add_report(self, reporter_id: int | None, target_id: int | None, reason: str) -> None:
        self._q(
            "INSERT INTO reports(reporter_id, target_id, reason, created_at) VALUES (?, ?, ?, ?)",
            (reporter_id, target_id, reason, time.time()),
        )

    def put_replay(self, match_id: str, data_hash: str, replay_hash: str, map_id: str = "hilo_bay", playlist: str = "skirmish") -> None:
        self._q(
            """INSERT OR REPLACE INTO replay_meta(match_id, map_id, playlist, data_hash, replay_hash, uploaded_at)
               VALUES (?, ?, ?, ?, ?, ?)""",
            (match_id, map_id, playlist, data_hash, replay_hash, time.time()),
        )

    def get_replay(self, match_id: str) -> dict[str, Any] | None:
        rows = self._q("SELECT * FROM replay_meta WHERE match_id = ?", (match_id,))
        return dict(rows[0]) if rows else None

    def list_replays(self, limit: int = 50) -> list[dict[str, Any]]:
        rows = self._q("SELECT * FROM replay_meta ORDER BY uploaded_at DESC LIMIT ?", (limit,))
        return [
            {
                "matchId": r["match_id"],
                "mapId": r["map_id"],
                "playlist": r["playlist"],
                "dataHash": r["data_hash"],
                "replayHash": r["replay_hash"],
                "uploadedAt": r["uploaded_at"],
            }
            for r in rows
        ]

    def _lobby_payload(self, lobby_id: str) -> dict[str, Any] | None:
        rows = self._q("SELECT * FROM lobbies WHERE lobby_id = ?", (lobby_id,))
        if not rows:
            return None
        lobby = dict(rows[0])
        slots = []
        for s in self._q("SELECT * FROM lobby_slots WHERE lobby_id = ? ORDER BY slot", (lobby_id,)):
            acc = self.get_account(s["account_id"]) if s["account_id"] else None
            slots.append(
                {
                    "slot": s["slot"],
                    "accountId": s["account_id"],
                    "nickname": (acc or {}).get("nickname") or (acc or {}).get("steam_persona"),
                    "steamPersona": (acc or {}).get("steam_persona"),
                    "faction": s["faction"],
                    "team": s["team"],
                    "ready": bool(s["ready"]),
                    "empty": s["account_id"] is None,
                }
            )
        host = self.get_account(lobby["host_id"])
        return {
            "lobbyId": lobby["lobby_id"],
            "name": lobby["name"],
            "hostUserId": lobby["host_id"],
            "hostNickname": (host or {}).get("nickname") or (host or {}).get("steam_persona"),
            "mapId": lobby["map_id"],
            "privacy": lobby["privacy"],
            "maxPlayers": lobby["max_players"],
            "unitCap": lobby["unit_cap"],
            "gameSpeed": lobby["game_speed"],
            "hasPassword": bool(lobby["password"]),
            "dataHash": lobby["data_hash"],
            "status": lobby["status"],
            "slots": slots,
        }

    def list_lobbies(self, privacy: str | None = None) -> list[dict[str, Any]]:
        if privacy:
            rows = self._q("SELECT lobby_id FROM lobbies WHERE status = 'open' AND privacy = ? ORDER BY created_at DESC", (privacy,))
        else:
            rows = self._q("SELECT lobby_id FROM lobbies WHERE status = 'open' ORDER BY created_at DESC")
        out = []
        for r in rows:
            payload = self._lobby_payload(r["lobby_id"])
            if payload:
                out.append(payload)
        return out

    def create_lobby(
        self,
        host_id: int,
        name: str,
        map_id: str = "hilo_bay",
        privacy: str = "public",
        max_players: int = 8,
        unit_cap: int = 1000,
        game_speed: float = 1.0,
        password: str | None = None,
        data_hash: str = "",
        host_faction: str | None = None,
    ) -> dict[str, Any]:
        expected = self.expected_data_hash()
        if data_hash and data_hash != expected:
            return {"ok": False, "error": "data_hash_mismatch", "expectedDataHash": expected}
        lobby_id = f"L{int(time.time() * 1000) % 10_000_000:07d}"
        self._q(
            """INSERT INTO lobbies(lobby_id, name, host_id, map_id, privacy, max_players, unit_cap, game_speed,
               password, data_hash, status, created_at)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 'open', ?)""",
            (lobby_id, name, host_id, map_id, privacy, max_players, unit_cap, game_speed, password, expected, time.time()),
        )
        for slot in range(max_players):
            self._q(
                "INSERT INTO lobby_slots(lobby_id, slot, account_id, faction, team, ready) VALUES (?, ?, ?, ?, ?, ?)",
                (lobby_id, slot, host_id if slot == 0 else None, host_faction if slot == 0 else None, 0 if slot == 0 else 1, 1 if slot == 0 else 0),
            )
        return {"ok": True, **(self._lobby_payload(lobby_id) or {})}

    def join_lobby(self, lobby_id: str, account_id: int, faction: str | None = None, password: str | None = None) -> dict[str, Any]:
        rows = self._q("SELECT * FROM lobbies WHERE lobby_id = ?", (lobby_id,))
        if not rows:
            return {"ok": False, "error": "unknown_lobby"}
        lobby = dict(rows[0])
        if lobby["status"] != "open":
            return {"ok": False, "error": "lobby_closed"}
        if lobby["password"] and lobby["password"] != (password or ""):
            return {"ok": False, "error": "bad_password"}
        existing = self._q("SELECT slot FROM lobby_slots WHERE lobby_id = ? AND account_id = ?", (lobby_id, account_id))
        if existing:
            return {"ok": True, **(self._lobby_payload(lobby_id) or {})}
        empty = self._q(
            "SELECT slot FROM lobby_slots WHERE lobby_id = ? AND account_id IS NULL ORDER BY slot LIMIT 1",
            (lobby_id,),
        )
        if not empty:
            return {"ok": False, "error": "lobby_full"}
        slot = empty[0]["slot"]
        self._q(
            "UPDATE lobby_slots SET account_id = ?, faction = ?, ready = 0 WHERE lobby_id = ? AND slot = ?",
            (account_id, faction, lobby_id, slot),
        )
        return {"ok": True, **(self._lobby_payload(lobby_id) or {})}

    def leave_lobby(self, lobby_id: str, account_id: int) -> dict[str, Any]:
        lobby = self._q("SELECT * FROM lobbies WHERE lobby_id = ?", (lobby_id,))
        if not lobby:
            return {"ok": False, "error": "unknown_lobby"}
        if lobby[0]["host_id"] == account_id:
            self._q("DELETE FROM lobby_slots WHERE lobby_id = ?", (lobby_id,))
            self._q("DELETE FROM lobbies WHERE lobby_id = ?", (lobby_id,))
            return {"ok": True, "status": "disbanded"}
        self._q(
            "UPDATE lobby_slots SET account_id = NULL, faction = NULL, ready = 0 WHERE lobby_id = ? AND account_id = ?",
            (lobby_id, account_id),
        )
        return {"ok": True, **(self._lobby_payload(lobby_id) or {"status": "left"})}

    def set_ready(self, lobby_id: str, account_id: int, ready: bool, faction: str | None = None) -> dict[str, Any]:
        self._q(
            "UPDATE lobby_slots SET ready = ? WHERE lobby_id = ? AND account_id = ?",
            (1 if ready else 0, lobby_id, account_id),
        )
        if faction:
            self._q(
                "UPDATE lobby_slots SET faction = ? WHERE lobby_id = ? AND account_id = ?",
                (faction, lobby_id, account_id),
            )
        payload = self._lobby_payload(lobby_id)
        if not payload:
            return {"ok": False, "error": "unknown_lobby"}
        return {"ok": True, **payload}

    def start_lobby(self, lobby_id: str, host_id: int, data_hash: str) -> dict[str, Any]:
        expected = self.expected_data_hash()
        if data_hash != expected:
            return {"ok": False, "error": "data_hash_mismatch", "expectedDataHash": expected}
        rows = self._q("SELECT * FROM lobbies WHERE lobby_id = ?", (lobby_id,))
        if not rows:
            return {"ok": False, "error": "unknown_lobby"}
        lobby = dict(rows[0])
        if lobby["host_id"] != host_id:
            return {"ok": False, "error": "not_host"}
        occupied = self._q("SELECT * FROM lobby_slots WHERE lobby_id = ? AND account_id IS NOT NULL", (lobby_id,))
        if len(occupied) < 2:
            return {"ok": False, "error": "need_two_players"}
        if any(not r["ready"] for r in occupied):
            return {"ok": False, "error": "not_all_ready"}
        self._q("UPDATE lobbies SET status = 'started' WHERE lobby_id = ?", (lobby_id,))
        payload = self._lobby_payload(lobby_id)
        return {"ok": True, "status": "started", **(payload or {})}

    def insert_seed_lobby(
        self,
        lobby_id: str,
        name: str,
        host_id: int,
        map_id: str,
        privacy: str,
        slots: list[dict[str, Any]],
        max_players: int = 8,
    ) -> None:
        self._q(
            """INSERT INTO lobbies(lobby_id, name, host_id, map_id, privacy, max_players, unit_cap, game_speed,
               password, data_hash, status, created_at)
               VALUES (?, ?, ?, ?, ?, ?, 1000, 1.0, NULL, ?, 'open', ?)""",
            (lobby_id, name, host_id, map_id, privacy, max_players, EXPECTED_DATA_HASH, time.time()),
        )
        occupied = {s["slot"]: s for s in slots}
        for slot in range(max_players):
            spec = occupied.get(slot)
            self._q(
                "INSERT INTO lobby_slots(lobby_id, slot, account_id, faction, team, ready) VALUES (?, ?, ?, ?, ?, ?)",
                (
                    lobby_id,
                    slot,
                    spec["account_id"] if spec else None,
                    spec.get("faction") if spec else None,
                    spec.get("team", 0) if spec else (0 if slot % 2 == 0 else 1),
                    1 if spec and spec.get("ready") else 0,
                ),
            )
