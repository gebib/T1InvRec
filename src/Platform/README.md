# `Platform` — online / LAN / future stores

🔌 **OS and store adapters** behind interfaces. Sim never calls platform SDK. Swap a stub / Fake Steam ↔ real Steam ↔ LAN without rewriting gameplay.

|                          |                                     |
|--------------------------|-------------------------------------|
| **Namespace / assembly** | `T1InvRec.Platform`                 |
| **Depends on**           | (keep Sim-free)                     |
| **Used by**              | Client online flows, Backend, tests |

```text
Platform/
├── Interfaces/    IPlatformServices, ILobbyService, INetworkTransport, IAccountService
├── Models/        lobby metadata / packets
├── Steam/         Steam lobby + P2P transport
├── Lan/           LAN discovery + UDP
├── Replay/        replay-as-transport (playback)
└── Future/        Xbox / EOS empty adapters
```

**Config:** `config/platform/` (never commit secrets — see `.gitignore`). DevAccount reads `dev_account.json` (or the committed `.example`): SteamID, persona, optional avatar PNG. `IAccountService` is the ship contract — platform SDK later implements the same methods.

**Rule:** new store = new folder implementing the same interfaces. Do not `#if STEAM` inside Sim or UI.
