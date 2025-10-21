from __future__ import annotations

import argparse
import sys
import tkinter as tk
from tkinter import messagebox, scrolledtext, ttk
from urllib.request import urlopen

from t1infra import DEFAULT_HOST, DEFAULT_PORT, __version__
from t1infra.db import Store
from t1infra.paths import DB_PATH, LOG_DIR, ROOT, ensure_dirs
from t1infra.server import ApiProcess, run_headless


class ControlPanel(tk.Tk):
    def __init__(self) -> None:
        super().__init__()
        ensure_dirs()
        self.title(f"T1 Infrastructure  v{__version__}")
        self.geometry("820x560")
        self.minsize(720, 480)
        self.configure(bg="#1a1b26")
        self.api = ApiProcess()
        self.host_var = tk.StringVar(value=DEFAULT_HOST)
        self.port_var = tk.StringVar(value=str(DEFAULT_PORT))
        self.status_var = tk.StringVar(value="STOPPED")
        self.console_var = tk.BooleanVar(value=False)
        self._build()
        self.protocol("WM_DELETE_WINDOW", self._on_close)
        self.after(800, self._tick)

    def _build(self) -> None:
        pad = {"padx": 10, "pady": 6}
        header = tk.Frame(self, bg="#16161e")
        header.pack(fill="x")
        tk.Label(
            header,
            text="T1 Infrastructure",
            fg="#7aa2f7",
            bg="#16161e",
            font=("Consolas", 16, "bold"),
        ).pack(anchor="w", padx=12, pady=(10, 0))
        tk.Label(
            header,
            text="Simulated studio services for T1InvRec  ·  not the game",
            fg="#565f89",
            bg="#16161e",
            font=("Consolas", 10),
        ).pack(anchor="w", padx=12, pady=(0, 10))

        bar = tk.Frame(self, bg="#1a1b26")
        bar.pack(fill="x", **pad)
        tk.Label(bar, text="Bind", fg="#c0caf5", bg="#1a1b26", font=("Consolas", 10)).pack(side="left")
        tk.Entry(bar, textvariable=self.host_var, width=16, font=("Consolas", 10)).pack(side="left", padx=6)
        tk.Label(bar, text="Port", fg="#c0caf5", bg="#1a1b26", font=("Consolas", 10)).pack(side="left")
        tk.Entry(bar, textvariable=self.port_var, width=8, font=("Consolas", 10)).pack(side="left", padx=6)
        ttk.Checkbutton(bar, text="Also open a console window", variable=self.console_var).pack(side="left", padx=12)

        btns = tk.Frame(self, bg="#1a1b26")
        btns.pack(fill="x", **pad)
        ttk.Button(btns, text="Start", command=self._start).pack(side="left", padx=4)
        ttk.Button(btns, text="Stop", command=self._stop).pack(side="left", padx=4)
        ttk.Button(btns, text="Reset database", command=self._reset_db).pack(side="left", padx=4)
        ttk.Button(btns, text="Open data folder", command=self._open_data).pack(side="left", padx=4)
        tk.Label(btns, textvariable=self.status_var, fg="#9ece6a", bg="#1a1b26", font=("Consolas", 11, "bold")).pack(
            side="right", padx=8
        )

        self.log = scrolledtext.ScrolledText(
            self,
            bg="#16161e",
            fg="#c0caf5",
            insertbackground="#c0caf5",
            font=("Consolas", 10),
            state="disabled",
        )
        self.log.pack(fill="both", expand=True, padx=10, pady=(0, 10))
        self._append(f"Root: {ROOT}")
        self._append(f"SQLite: {DB_PATH}")
        self._append("Start the API, then run T1InvRec. The game reads config/platform/backend.json.")
        self._append("Released players will hit the real studio URL; this process is the local stand-in.")

    def _append(self, line: str) -> None:
        self.log.configure(state="normal")
        self.log.insert("end", line + "\n")
        self.log.see("end")
        self.log.configure(state="disabled")
        try:
            LOG_DIR.mkdir(parents=True, exist_ok=True)
            with (LOG_DIR / "t1infra.log").open("a", encoding="utf-8") as fh:
                fh.write(line + "\n")
        except OSError:
            pass

    def _start(self) -> None:
        try:
            port = int(self.port_var.get().strip())
        except ValueError:
            messagebox.showerror("T1 Infrastructure", "Port must be a number.")
            return
        host = self.host_var.get().strip() or DEFAULT_HOST
        self.api.start(host, port, self._append, extra_console=self.console_var.get())

    def _stop(self) -> None:
        self.api.stop(self._append)
        self.status_var.set("STOPPED")

    def _reset_db(self) -> None:
        if self.api.running:
            messagebox.showinfo("T1 Infrastructure", "Stop the API before resetting the database.")
            return
        if not messagebox.askyesno("Reset database", "Delete all simulated accounts, MMR, queue, and history?"):
            return
        Store().reset()
        self._append("Database reset.")

    def _open_data(self) -> None:
        path = DB_PATH.parent
        path.mkdir(parents=True, exist_ok=True)
        if sys.platform == "win32":
            import os

            os.startfile(path)  # noqa: S606
        else:
            self._append(str(path))

    def _tick(self) -> None:
        if self.api.running:
            port = self.port_var.get().strip() or str(DEFAULT_PORT)
            try:
                with urlopen(f"http://127.0.0.1:{port}/v1/health", timeout=0.4) as resp:
                    ok = resp.status == 200
            except Exception:
                ok = False
            self.status_var.set("RUNNING · healthy" if ok else "STARTING…")
        else:
            self.status_var.set("STOPPED")
        self.after(800, self._tick)

    def _on_close(self) -> None:
        if self.api.running:
            self.api.stop(self._append)
        self.destroy()


def launch_gui() -> None:
    ControlPanel().mainloop()


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="T1 Infrastructure control panel / headless API.")
    parser.add_argument("--headless", action="store_true", help="Run the HTTP API in this terminal (no GUI).")
    parser.add_argument("--host", default=DEFAULT_HOST)
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    args = parser.parse_args(argv)
    if args.headless:
        run_headless(args.host, args.port)
        return 0
    launch_gui()
    return 0
