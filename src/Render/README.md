# `Render` — isometric world draw

🖼️ **Paints the match.** Camera, terrain, Y-sorted sprites, fog overlay, selection rings, VFX, minimap/health bars. Reads **sim snapshots** only — never writes Sim state.

|                          |                            |
|--------------------------|----------------------------|
| **Namespace / assembly** | `T1InvRec.Render`          |
| **Depends on**           | Data, Sim (snapshot types) |
| **Used by**              | Client only                |

```text
Render/
├── WorldRenderer.cs
├── Instancing/     GPU instancing + Texture2DArray (50k units; no SpriteBatch)
├── Camera/         isometric camera + map AABB fit
├── Terrain/        diamond tiles
├── Sprites/        leftover SpriteBatch helper (units do not use this)
├── FogOfWar/       revealed vs never-seen
├── Selection/      rings / boxes
├── Effects/        VFX
├── Shaders/        RtsInstancing.fx, day/night tint
└── Cutscenes/      video layer stub
```

**Why not UI?** Thousands of world sprites must be instanced. Menus/HUD *chrome* (buttons, panels) belong in `src/UI/`. Minimap and mass health bars stay here.

**Units:** `InstancedUnitRenderer` binds a static quad (stream 0) and a `DynamicVertexBuffer` of `RtsInstanceData` (stream 1), then `DrawInstancedPrimitives`. Slice index selects a `Texture2DArray` layer so zoom does not bleed atlas frames. Draw records are `UnitDrawItem` structs — never live Sim objects.
