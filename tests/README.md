# `tests/` — automated checks

🧪 **xUnit** assembly `T1InvRec.Tests`. Fast, headless, no MonoGame window.

| Folder | Proves |
|--------|--------|
| `Sim/` | Determinism, replay checksum, combat/production/fog stubs |
| `Data/` | Def validation, content hash, localization, font policy |
| `Net/` | Serializer round-trip, two-session lockstep (in memory) |
| `Platform/` | Fake online / LAN identity stubs |
| Root | Bootstrap smoke (`test_arena` loads) |

```text
tests/
└── T1InvRec.Tests/
    ├── TestPaths.cs     repo content/T1InvRec
    ├── BootstrapSmokeTests.cs
    ├── Sim/ Data/ Net/ Platform/
    └── T1InvRec.Tests.csproj
```

```powershell
run the test project
```

**Not here:** UI click tests, two-process UDP lobby (manual), art diffs.
