# `config/` — runtime settings

🎛️ **JSON the game reads at startup** (title, paths, default locale, logging, dev flags). Not secrets.

| File                            | Purpose                                                        |
|---------------------------------|----------------------------------------------------------------|
| `appsettings.json`              | Content paths, FPS target, max players, ImGui debug flag       |
| `platform/steam.json`           | Steam app placeholders (public)                                |
| `platform/backend.json.example` | Copy → `backend.json` with T1_Infrastructure or production URL |
| `platform/input_layout.json`    | GDD §9 default action map (remap UI is later; missing file is rewritten) |
| `platform/.gitkeep`             | Keep the folder in git                                         |

**🚫 Never commit:** `steam.secrets.json`, `backend.json` (machine URL), `appsettings.Development.json`, `*.pfx` (see `.gitignore`).

While developing, start **`tools_and_docs/T1_Infrastructure`** (`python run.py`) so `http://127.0.0.1:5055` answers. The shipped game will use the real studio URL in the same file.

Client / Data loaders should honor `Paths.ContentRoot` (`content/T1InvRec`) so tests and the exe agree on where files live.
