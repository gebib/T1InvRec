# Localization tables

Runtime strings. One folder per locale. **Keys** stay stable; **values** are translated.

| Flag | Locale              | Folder                 |
|------|---------------------|------------------------|
| 🇺🇸 | English             | `en/strings.json`      |
| 🇨🇳 | Chinese Simplified  | `zh-Hans/strings.json` |
| 🇷🇺 | Russian             | `ru/strings.json`      |
| 🇩🇪 | German              | `de/strings.json`      |
| 🇧🇷 | Portuguese (Brazil) | `pt-BR/`               |
| 🇪🇸 | Spanish             | `es/strings.json`      |
| 🇫🇷 | French              | `fr/strings.json`      |

Loaded by `src/Data` (`LocalizationLoader` / `ILocalizationService`). UI refreshes via `UiLocalizationBridge`.

Full workflow: [tools_and_docs/docs/localization/README.md](../../../tools_and_docs/docs/localization/README.md).
