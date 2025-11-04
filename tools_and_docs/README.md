# `tools_and_docs/` — docs and helper tools

Not the running game. RTS gameplay, Sim, Client, and shipped content live in `src/` and `content/`. **Everything in this folder is supporting work** — design docs, asset pipeline, studio HTTP simulation, roadmap UI, font tooling. Related to T1InvRec; not part of the shipped exe.

Each tool is its **own folder** (name = tool) and can be opened in **Rider** as an independent project. Open a folder → its `README.md`.

```text
tools_and_docs/
├── README.md
├── docs/               GDD, overview, architecture, ADRs, localization
├── Pipeline/           asset import, packing, publishing/update helpers  (.NET)
├── T1_Infrastructure/  simulated studio HTTP + SQLite  (Python)
├── Pt1_guide/          Prototype 1 interactive roadmap  (Vite / React)
├── fontbm/             bitmap-font CLI binaries
└── tmp/                scratch scripts (gitignored except README.md)
```

Same git as `T1InvRec`. Tools are not compiled into `App`.

## Rider

Open **`T1InvRec.sln`** for the game (`App`). Shared run configurations (`.run/`):

| Run config | What it starts |
|------------|----------------|
| **App** | The game (Rider creates this from `src/App`) |
| **T1_Infrastructure** | Python studio HTTP (`python run.py` — no UI) |
| **Pt1_guide** | Vite dev server  |
| **Pipeline** | `dotnet build` of the pipeline |

To work on a tool **alone** (File → Open that folder / its `.sln`):

| Tool | Open in Rider | Run |
|------|----------------|-----|
| **T1_Infrastructure** | this folder (`pyproject.toml`) | `python run.py` |
| **Pipeline** | `Pipeline.sln` |  or build the project |
| **Pt1_guide** | this folder (`package.json`) |  or `npm run dev` |

The game still runs if T1_Infrastructure is down; online menus then show unreachable.
