from __future__ import annotations

import argparse
import json
import sys
from urllib.request import urlopen

from t1infra import DEFAULT_HOST, DEFAULT_PORT, __version__
from t1infra.paths import DB_PATH, PID_PATH
from t1infra.server import health_ok, kill_pid, pid_alive, read_pid, run_server


def cmd_start(host: str, port: int) -> int:
    pid = read_pid()
    if pid and pid_alive(pid) and health_ok(port):
        print(f"Already running  pid={pid}  http://127.0.0.1:{port}/v1/health")
        return 0
    if pid and pid_alive(pid) and not health_ok(port):
        print(f"Stale/unhealthy pid {pid}; stopping it first.")
        kill_pid(pid)
    run_server(host, port)
    return 0


def cmd_stop() -> int:
    pid = read_pid()
    if not pid:
        print("Not running (no pid file).")
        return 0
    if not pid_alive(pid):
        PID_PATH.unlink(missing_ok=True)
        print("Not running (stale pid file removed).")
        return 0
    kill_pid(pid)
    print(f"Stopped pid {pid}.")
    return 0


def cmd_status(port: int) -> int:
    pid = read_pid()
    alive = bool(pid and pid_alive(pid))
    healthy = health_ok(port)
    print(f"pid_file  {PID_PATH}  pid={pid}  process={'alive' if alive else 'absent'}")
    print(f"sqlite    {DB_PATH}  exists={DB_PATH.is_file()}")
    if healthy:
        with urlopen(f"http://127.0.0.1:{port}/v1/health", timeout=1) as resp:
            body = json.loads(resp.read().decode("utf-8"))
        print(f"health    {body}")
        return 0
    print("health    unreachable")
    return 1


def cmd_reset() -> int:
    pid = read_pid()
    if pid and pid_alive(pid):
        print("Stop the API first:  python run.py stop")
        return 1
    from t1infra.db import Store
    from t1infra.seed import seed

    store = Store()
    store.reset()
    n = seed(store, force=True)
    store.close()
    print(f"Database reset and seeded ({n} dummy accounts).")
    return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="T1 Infrastructure — studio HTTP + SQLite for T1InvRec. No UI."
    )
    parser.add_argument(
        "command",
        nargs="?",
        default="start",
        choices=["start", "stop", "status", "reset"],
        help="start (default) boots the API with dummy data",
    )
    parser.add_argument("--host", default=DEFAULT_HOST)
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    args = parser.parse_args(argv)
    if args.command == "start":
        print(f"T1 Infrastructure v{__version__}")
        return cmd_start(args.host, args.port)
    if args.command == "stop":
        return cmd_stop()
    if args.command == "status":
        return cmd_status(args.port)
    if args.command == "reset":
        return cmd_reset()
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
