"""Dummy studio accounts, history, replays, and custom lobbies for Prototype 1."""

from __future__ import annotations

from t1infra.db import Store
from t1infra.paths import EXPECTED_DATA_HASH

# Steam 64-bit IDs are fake studio numbers for DevAccount tickets. Not real platform SDK.
PLAYERS = [
    {
        "device_id": "dev-pc-nova",
        "steam_id": "76561198000000001",
        "steam_persona": "NovaPrime",
        "nickname": "EagleOne",
        "emblem": "NAAF",
        "mmr": 1240,
        "speedrun_badge": False,
    },
    {
        "device_id": "dev-pc-redstar",
        "steam_id": "76561198000000002",
        "steam_persona": "RedStar_88",
        "nickname": "DragonFire",
        "emblem": "ACF",
        "mmr": 1180,
        "speedrun_badge": False,
    },
    {
        "device_id": "dev-pc-keth",
        "steam_id": "76561198000000003",
        "steam_persona": "KethWatcher",
        "nickname": "SilentOrbit",
        "emblem": "UFO",
        "mmr": 1310,
        "speedrun_badge": False,
    },
    {
        "device_id": "dev-pc-hilo",
        "steam_id": "76561198000000004",
        "steam_persona": "HiloLocal",
        "nickname": "BayRunner",
        "emblem": "NAAF",
        "mmr": 1050,
        "speedrun_badge": True,
    },
    {
        "device_id": "dev-pc-mauna",
        "steam_id": "76561198000000005",
        "steam_persona": "MaunaScout",
        "nickname": "AshLine",
        "emblem": "ACF",
        "mmr": 990,
        "speedrun_badge": False,
    },
    {
        "device_id": "dev-pc-vortex",
        "steam_id": "76561198000000006",
        "steam_persona": "VortexNine",
        "nickname": "EventHorizon",
        "emblem": "UFO",
        "mmr": 1420,
        "speedrun_badge": True,
    },
    {
        "device_id": "dev-pc-wsl5",
        "steam_id": "76561198000000007",
        "steam_persona": "WS_L5_Host",
        "nickname": "WorkStation",
        "emblem": "NAAF",
        "mmr": 1100,
        "speedrun_badge": False,
    },
    {
        "device_id": "dev-pc-newpilot",
        "steam_id": "76561198000000008",
        "steam_persona": "NewPilot",
        "nickname": "",
        "emblem": None,
        "mmr": 1000,
        "speedrun_badge": False,
    },
]


def seed(store: Store, *, force: bool = False) -> int:
    """Fill dummy data only on a blank DB. Never overwrites live client data unless force=True (reset)."""
    if not force and store.is_initialized():
        return store.account_count()
    if not force and store.account_count():
        store.mark_initialized()
        return store.account_count()

    ids: dict[str, int] = {}
    for p in PLAYERS:
        account = store.insert_seed_account(
            p["device_id"],
            p["steam_id"],
            p["steam_persona"],
            p["nickname"],
            p["emblem"],
            p["mmr"],
            p["speedrun_badge"],
        )
        ids[p["nickname"] or p["steam_persona"]] = account["id"]

    h = EXPECTED_DATA_HASH
    store.apply_result("m0001001", ids["EagleOne"], ids["DragonFire"], "rp-hilo-001", h, "ranked", "hilo_bay")
    store.apply_result("m0001002", ids["SilentOrbit"], ids["BayRunner"], "rp-hilo-002", h, "quick", "hilo_bay")
    store.apply_result("m0001003", ids["EventHorizon"], ids["AshLine"], "rp-hilo-003", h, "ranked", "hilo_bay")
    store.apply_result("m0001004", ids["EagleOne"], ids["SilentOrbit"], "rp-hilo-004", h, "skirmish", "hilo_bay")

    store.put_replay("m0001001", h, "rp-hilo-001", "hilo_bay", "ranked")
    store.put_replay("m0001002", h, "rp-hilo-002", "hilo_bay", "quick")
    store.put_replay("m0001003", h, "rp-hilo-003", "hilo_bay", "ranked")
    store.put_replay("m0001004", h, "rp-hilo-004", "hilo_bay", "skirmish")

    for p in PLAYERS:
        key = p["nickname"] or p["steam_persona"]
        store.set_mmr(ids[key], p["mmr"])

    store.insert_seed_lobby(
        "L0001001",
        "Hilo Bay - evening",
        ids["WorkStation"],
        "hilo_bay",
        "public",
        [
            {"slot": 0, "account_id": ids["WorkStation"], "faction": "NAAF", "team": 0, "ready": True},
            {"slot": 1, "account_id": ids["DragonFire"], "faction": "ACF", "team": 1, "ready": False},
        ],
    )
    store.insert_seed_lobby(
        "L0001002",
        "Friends 1v1",
        ids["EventHorizon"],
        "hilo_bay",
        "friends",
        [
            {"slot": 0, "account_id": ids["EventHorizon"], "faction": "UFO", "team": 0, "ready": True},
        ],
    )
    store.add_report(ids["EagleOne"], ids["AshLine"], "seed: language in chat (dummy)")
    store.mark_initialized()
    return store.account_count()
