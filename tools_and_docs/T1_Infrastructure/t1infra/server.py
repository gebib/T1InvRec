from __future__ import annotations

import subprocess
import sys
import threading
from collections.abc import Callable
from t1infra import DEFAULT_HOST, DEFAULT_PORT
from t1infra.paths import ROOT

LogFn = Callable[[str], None]


class ApiProcess:
    def __init__(self) -> None:
        self.proc: subprocess.Popen[str] | None = None
        self._reader: threading.Thread | None = None

    @property
    def running(self) -> bool:
        return self.proc is not None and self.proc.poll() is None

    def start(self, host: str, port: int, log: LogFn, extra_console: bool = False) -> None:
        if self.running:
            log("Already running.")
            return
        cmd = [sys.executable, "-m", "uvicorn", "t1infra.api:app", "--host", host, "--port", str(port)]
        flags = 0
        if sys.platform == "win32":
            flags |= subprocess.CREATE_NEW_PROCESS_GROUP
            if extra_console:
                flags |= subprocess.CREATE_NEW_CONSOLE
        self.proc = subprocess.Popen(
            cmd,
            cwd=str(ROOT),
            stdout=None if extra_console else subprocess.PIPE,
            stderr=None if extra_console else subprocess.STDOUT,
            text=True,
            bufsize=1,
            creationflags=flags,
        )
        log(f"Starting API  http://{host}:{port}  (pid {self.proc.pid})")
        if not extra_console and self.proc.stdout is not None:
            self._reader = threading.Thread(target=self._pump, args=(self.proc.stdout, log), daemon=True)
            self._reader.start()

    def stop(self, log: LogFn) -> None:
        if not self.proc:
            log("Not running.")
            return
        pid = self.proc.pid
        if sys.platform == "win32":
            subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True, check=False)
        else:
            self.proc.terminate()
            try:
                self.proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                self.proc.kill()
        self.proc = None
        log(f"Stopped API (pid {pid}).")

    @staticmethod
    def _pump(stream, log: LogFn) -> None:
        try:
            for line in stream:
                log(line.rstrip("\n"))
        except Exception:
            return


def run_headless(host: str = DEFAULT_HOST, port: int = DEFAULT_PORT) -> None:
    import uvicorn

    uvicorn.run("t1infra.api:app", host=host, port=port, reload=False)
