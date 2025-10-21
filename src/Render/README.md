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
├── Camera/         isometric camera + map AABB fit
├── Terrain/        diamond tiles
├── Sprites/        batch + Y-sort
├── FogOfWar/       revealed vs never-seen
├── Selection/      rings / boxes
├── Effects/        VFX
├── Shaders/        e.g. day/night tint
└── Cutscenes/      video layer stub
```

**Why not UI?** Thousands of world sprites must be batched. Menus/HUD *chrome* (buttons, panels) belong in `src/UI/`. Minimap and mass health bars stay here.
