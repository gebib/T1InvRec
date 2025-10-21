from __future__ import annotations

import sqlite3
import threading
import time
from pathlib import Path
from typing import Any

from t1infra.paths import DB_PATH, ensure_dirs

_SCHEMA = """
CREATE TABLE IF NOT EXISTS accounts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL UNIQUE,
    nickname TEXT NOT NULL,
    steam_id TEXT,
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
    data_hash TEXT,
    replay_hash TEXT,
    uploaded_at REAL NOT NULL
);
"""


class Store:
    def __init__(self, path: Path | None = None) -> None:
        ensure_dirs()
        self.path = path or DB_PATH
        self._lock = threading.Lock()
        self._conn = sqlite3.connect(self.path, check_same_thread=False)
        self._conn.row_factory = sqlite3.Row
        self._conn.execute("PRAGMA foreign_keys = ON")
        self._conn.executescript(_SCHEMA)
        self._conn.commit()

    def close(self) -> None:
        with self._lock:
            self._conn.close()

    def reset(self) -> None:
        with self._lock:
            self._conn.close()
        if self.path.exists():
            self.path.unlink()
        self._conn = sqlite3.connect(self.path, check_same_thread=False)
        self._conn.row_factory = sqlite3.Row
        self._conn.execute("PRAGMA foreign_keys = ON")
        self._conn.executescript(_SCHEMA)
        self._conn.commit()

    def _q(self, sql: str, args: tuple[Any, ...] = ()) -> list[sqlite3.Row]:
        with self._lock:
            cur = self._conn.execute(sql, args)
            rows = cur.fetchall()
            self._conn.commit()
            return rows

    def upsert_account(self, device_id: str, nickname: str | None, steam_id: str | None) -> dict[str, Any]:
        rows = self._q("SELECT * FROM accounts WHERE device_id = ?", (device_id,))
        now = time.time()
        if rows:
            account = dict(rows[0])
            if nickname:
                self._q("UPDATE accounts SET nickname = ? WHERE id = ?", (nickname, account["id"]))
                account["nickname"] = nickname
            return account
        name = nickname or f"DevPlayer-{device_id[-4:]}"
        self._q(
            "INSERT INTO accounts(device_id, nickname, steam_id, created_at) VALUES (?, ?, ?, ?)",
            (device_id, name, steam_id, now),
        )
        account = dict(self._q("SELECT * FROM accounts WHERE device_id = ?", (device_id,))[0])
        self._q("INSERT OR IGNORE INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')", (account["id"],))
        return account

    def get_account(self, account_id: int) -> dict[str, Any] | None:
        rows = self._q("SELECT * FROM accounts WHERE id = ?", (account_id,))
        return dict(rows[0]) if rows else None

    def set_nickname(self, account_id: int, nickname: str) -> dict[str, Any] | None:
        self._q("UPDATE accounts SET nickname = ? WHERE id = ?", (nickname, account_id))
        return self.get_account(account_id)

    def get_mmr(self, account_id: int) -> dict[str, Any]:
        rows = self._q("SELECT * FROM mmr WHERE account_id = ?", (account_id,))
        if rows:
            return dict(rows[0])
        self._q("INSERT INTO mmr(account_id, rating, season) VALUES (?, 1000, 'dev-season-1')", (account_id,))
        return {"account_id": account_id, "rating": 1000, "season": "dev-season-1"}

    def apply_result(self, match_id: str, winner_id: int, loser_id: int, replay_hash: str, data_hash: str) -> None:
        now = time.time()
        self._q(
            "INSERT INTO match_history(match_id, winner_id, loser_id, replay_hash, data_hash, created_at) VALUES (?, ?, ?, ?, ?, ?)",
            (match_id, winner_id, loser_id, replay_hash, data_hash, now),
        )
        self.get_mmr(winner_id)
        self.get_mmr(loser_id)
        self._q("UPDATE mmr SET rating = rating + 25 WHERE account_id = ?", (winner_id,))
        self._q("UPDATE mmr SET rating = MAX(0, rating - 25) WHERE account_id = ?", (loser_id,))

    def history(self, limit: int = 50) -> list[dict[str, Any]]:
        rows = self._q("SELECT * FROM match_history ORDER BY id DESC LIMIT ?", (limit,))
        return [dict(r) for r in rows]

    def enqueue(self, account_id: int, name: str, endpoint: str, data_hash: str, playlist: str) -> dict[str, Any]:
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
                   VALUES (?, ?, 'skirmish_shared', ?, ?, ?, ?, ?, 'matched', ?)""",
                (match_id, playlist, seed, other["account_id"], account_id, other.get("endpoint") or "", endpoint, now),
            )
            return self.get_match_for(account_id) or {"status": "matched", "matchId": match_id}
        self._q(
            "INSERT INTO queue(account_id, name, endpoint, data_hash, playlist, queued_at) VALUES (?, ?, ?, ?, ?, ?)",
            (account_id, name, endpoint, data_hash, playlist, time.time()),
        )
        return {"status": "queued"}

    def get_match_for(self, account_id: int) -> dict[str, Any] | None:
        rows = self._q(
            "SELECT * FROM matches WHERE (host_id = ? OR guest_id = ?) ORDER BY created_at DESC LIMIT 1",
            (account_id, account_id),
        )
        if not rows:
            queued = self._q("SELECT * FROM queue WHERE account_id = ?", (account_id,))
            if queued:
                return {"status": "queued"}
            return None
        m = dict(rows[0])
        return {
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

    def put_replay(self, match_id: str, data_hash: str, replay_hash: str) -> None:
        self._q(
            "INSERT OR REPLACE INTO replay_meta(match_id, data_hash, replay_hash, uploaded_at) VALUES (?, ?, ?, ?)",
            (match_id, data_hash, replay_hash, time.time()),
        )

    def get_replay(self, match_id: str) -> dict[str, Any] | None:
        rows = self._q("SELECT * FROM replay_meta WHERE match_id = ?", (match_id,))
        return dict(rows[0]) if rows else None
