# `tmp/` — scratch only

Throwaway helpers (one-off `.py`, dumps, generated intermediates). **Not** a game tool and **not** shipped content.

Anything in this folder except this `README.md` is gitignored. Do not put canonical GDD, pipeline inputs, or code that the game needs to build here.

Agents: put intermediate `.py` / dumps / one-off generators **here**, not in `src/`, `docs/`, or the `tools_and_docs/` root. Glyphset rebuild: `python tools_and_docs/tmp/sync_ui_font_glyphset.py`.
