# Localization tables

Runtime strings. One folder per locale. **Keys** stay stable; **values** are translated.

| Flag | Locale              | Folder                 |
|------|---------------------|------------------------|
| 🇺🇸 | English             | `en/strings.json`      |
| 🇨🇳 | Chinese Simplified  | `zh-Hans/strings.json` |
| 🇷🇺 | Russian             | `ru/strings.json`      |
| 🇩🇪 | German              | `de/strings.json`      |
| 🇪🇸 | Spanish             | `es/strings.json`      |
| 🇧🇷 | Portuguese (Brazil) | `pt-BR/`               |
| 🇫🇷 | French              | `fr/strings.json`      |
| 🇯🇵 | Japanese            | `ja/strings.json`      |
| 🇰🇷 | Korean              | `ko/strings.json`      |
| 🇵🇱 | Polish              | `pl/strings.json`      |
| 🇮🇹 | Italian             | `it/strings.json`      |
| 🇹🇷 | Turkish             | `tr/strings.json`      |
| 🇨🇿 | Czech               | `cs/strings.json`      |
| 🇺🇦 | Ukrainian           | `uk/strings.json`      |

Loaded by `src/Data` (`LocalizationLoader` / `ILocalizationService`). UI refreshes via `UiLocalizationBridge`.

Full workflow: [tools_and_docs/docs/localization/README.md](../../../tools_and_docs/docs/localization/README.md).
