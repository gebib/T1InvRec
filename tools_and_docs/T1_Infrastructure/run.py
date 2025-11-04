"""Bootstrap T1_Infrastructure: venv, install, then start/stop/status/reset.

Usage (Python 3.11+):
    python run.py
    python run.py stop
    python run.py status
    python run.py reset
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def venv_python() -> Path:
    if sys.platform == "win32":
        return ROOT / ".venv" / "Scripts" / "python.exe"
    return ROOT / ".venv" / "bin" / "python"


def ensure_venv() -> Path:
    py = venv_python()
    if not py.is_file():
        print("Creating virtual environment...")
        subprocess.check_call([sys.executable, "-m", "venv", str(ROOT / ".venv")])
    probe = subprocess.run(
        [str(py), "-c", "import t1infra, uvicorn, fastapi"],
        capture_output=True,
        check=False,
    )
    if probe.returncode != 0:
        subprocess.check_call([str(py), "-m", "pip", "install", "-q", "-e", str(ROOT)])
    return py


def main() -> int:
    if sys.version_info < (3, 11):
        print("Python 3.11+ is required.", file=sys.stderr)
        return 1
    py = ensure_venv()
    args = sys.argv[1:] or ["start"]
    return subprocess.call([str(py), "-m", "t1infra", *args], cwd=str(ROOT))


if __name__ == "__main__":
    raise SystemExit(main())
