# `Pipeline` — assets, packing, publishing

🏭 Offline **content pipeline** for T1InvRec: import maps/atlases/audio/cutscenes, validate naming, and later pack/publish updates. Not the game exe.

Everything this tool needs lives **in this folder**.

```text
Pipeline/
├── README.md
├── Pipeline.sln       open this in Rider to work on Pipeline alone
├── Pipeline.csproj
├── run.cmd            dotnet build
├── Importers/     Map, SpriteAtlas, Audio, Cutscene (stubs today)
├── Validators/    AssetValidator (stub)
└── Sample/        pipeline inputs you dropped (fonts, 3D, UI packs, menu shots)
```

Turns authoring under `source_assets/` / `content/raw/` into the shipped tree `content/T1InvRec/`.

References `src/Data` for definition types.

## Run independently (Rider)

Open **`Pipeline.sln`** in this folder (or the `Pipeline` project under `tools_and_docs` in `T1InvRec.sln`).  builds the project. This tool is not the game exe.
