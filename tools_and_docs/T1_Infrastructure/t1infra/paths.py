from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA_DIR = ROOT / "data"
LOG_DIR = ROOT / "logs"
DB_PATH = DATA_DIR / "t1infra.sqlite3"
PID_PATH = DATA_DIR / "t1infra.pid"

# Frozen by PT-02 DataHashService over content/T1InvRec/Data + Maps.
EXPECTED_DATA_HASH = "8b30ef9bea1dad5d1942ec8f708c3089e14e5de8605434d75ce9ec6fdfbeff9e"


def ensure_dirs() -> None:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    LOG_DIR.mkdir(parents=True, exist_ok=True)
