# `Net` — lockstep session

📡 **Multiplayer sync.** Sends **game commands** (and checksums), never unit positions. Each peer runs the same `Sim`.

|                          |                                      |
|--------------------------|--------------------------------------|
| **Namespace / assembly** | `T1InvRec.Net`                       |
| **Depends on**           | Sim, Data                            |
| **Used by**              | Client (when online is wired); tests |

```text
Net/
├── Lockstep/        session, command delay buffer, batcher
├── Protocol/        handshake, command packet, checksum packet
├── Serialization/   CommandSerializer, LockstepWire
└── Diagnostics/     DesyncReport
```

**Why it exists:** Keep sockets/wire format out of Sim. Offline skirmish can use `LockstepSession.LocalOffline` so the command path is identical to MP.

**Does not belong here:** Steam lobby UI, HTTP ranked APIs (`Backend`), rendering.
