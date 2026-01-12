# `config/` — runtime settings

🎛️ **JSON the game reads at startup** (title, paths, default locale, logging, dev flags). Not secrets.

| File                            | Purpose                                                        |
|---------------------------------|----------------------------------------------------------------|
| `appsettings.json`              | Content paths, FPS target, max players, ImGui debug flag       |
| `platform/steam.json`           | Steam app placeholders (public)                                |
| `platform/backend.json.example` | Copy → `backend.json` with T1_Infrastructure or production URL |
| `platform/input_layout.json`    | GDD §9 gameplay action map (Options → Controls) |
| `platform/menu_layout.json`     | Everyday menu chords (Options → Menu keys), separate from gameplay |
| `platform/campaign_progress.json` | Local campaign progress + `unlock-campaigns` debug flag (gitignored) |
| `platform/.gitkeep`             | Keep the folder in git                                         |

**🚫 Never commit:** `steam.secrets.json`, `backend.json` (machine URL), `campaign_progress.json` (local progress), `appsettings.Development.json`, `*.pfx` (see `.gitignore`).

While developing, start **`tools_and_docs/T1_Infrastructure`**  so `http://127.0.0.1:5055` answers. The shipped game will use the real studio URL in the same file.

Client / Data loaders should honor `Paths.ContentRoot` (`content/T1InvRec`) so tests and the exe agree on where files live.
