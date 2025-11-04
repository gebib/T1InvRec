from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA_DIR = ROOT / "data"
LOG_DIR = ROOT / "logs"
DB_PATH = DATA_DIR / "t1infra.sqlite3"
PID_PATH = DATA_DIR / "t1infra.pid"

# Prototype data_hash until PT-02 freezes the real pack hash.
EXPECTED_DATA_HASH = "pt1-dev"


def ensure_dirs() -> None:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    LOG_DIR.mkdir(parents=True, exist_ok=True)
