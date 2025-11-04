from __future__ import annotations

import os
import subprocess
import sys
from urllib.error import URLError
from urllib.request import urlopen

from t1infra.paths import DB_PATH, PID_PATH, ensure_dirs


def write_pid() -> None:
    ensure_dirs()
    PID_PATH.write_text(str(os.getpid()), encoding="utf-8")


def read_pid() -> int | None:
    if not PID_PATH.is_file():
        return None
    text = PID_PATH.read_text(encoding="utf-8").strip()
    if not text.isdigit():
        return None
    return int(text)


def pid_alive(pid: int) -> bool:
    if sys.platform == "win32":
        result = subprocess.run(
            ["tasklist", "/FI", f"PID eq {pid}"],
            capture_output=True,
            text=True,
            check=False,
        )
        return str(pid) in result.stdout
    try:
        os.kill(pid, 0)
    except OSError:
        return False
    return True


def health_ok(port: int, timeout: float = 0.6) -> bool:
    try:
        with urlopen(f"http://127.0.0.1:{port}/v1/health", timeout=timeout) as resp:
            return resp.status == 200
    except (URLError, OSError, TimeoutError):
        return False


def kill_pid(pid: int) -> None:
    if sys.platform == "win32":
        subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True, check=False)
    else:
        try:
            os.kill(pid, 15)
        except OSError:
            return
    PID_PATH.unlink(missing_ok=True)


def run_server(host: str, port: int) -> None:
    import uvicorn

    from t1infra.api import app, store

    ensure_dirs()
    write_pid()
    print(f"T1_Infrastructure  http://{host}:{port}")
    print(f"SQLite  {DB_PATH}  ({store.account_count()} accounts, persisted until python run.py reset)")
    print("Ctrl+C to stop. From another terminal: python run.py stop")
    try:
        uvicorn.run(app, host=host, port=port, reload=False, log_level="info")
    finally:
        PID_PATH.unlink(missing_ok=True)
