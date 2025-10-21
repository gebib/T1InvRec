# `App` — process entry (the exe)

🚀 **This is what you launch.** It is a thin executable: `Program.cs` → bootstrap → `Client.Game1`. No gameplay rules live here.

|                          |                                   |
|--------------------------|-----------------------------------|
| **Namespace / assembly** | `T1InvRec.App`                    |
| **Project**              | `App.csproj` (`OutputType` = Exe) |
| **Depends on**           | `Client` only                     |
| **Used by**              | You (Rider / `dotnet run`)        |

```text
App/
├── Program.cs              Main()
├── VersionInfo.cs          SemanticVersion, product, studio  ← bump with VERSION
├── Bootstrap/GameBootstrap.cs
└── App.csproj              copies content/T1InvRec + config/ + Client MGCB output
```

**Why a separate App?** So `Client` can stay a library (testable, reusable) while the exe owns process lifetime, version constants, and “copy content next to the exe” rules.

**Run**

```powershell
build the App project
```

When you increment the game version, update `VersionInfo.SemanticVersion` together with root `VERSION` and `Directory.Build.props` — see root [README → Versioning](../../README.md#versioning).
