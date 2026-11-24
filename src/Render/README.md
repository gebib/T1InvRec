# `Render` — isometric world draw

🖼️ **Paints the match.** Camera, terrain, GPU-instanced unit bodies, SpriteBatch buildings/overlays, fog, VFX, minimap. Reads **sim snapshots** only — never writes Sim state. Formation, steering, and facing stay in Sim.

|                          |                            |
|--------------------------|----------------------------|
| **Namespace / assembly** | `T1InvRec.Render`          |
| **Depends on**           | Data, Sim (snapshot types) |
| **Used by**              | Client only                |

```text
Render/
├── WorldRenderer.cs
├── Instancing/
│   ├── InstancedSpriteRenderer.cs  LIVE atlas GPU instancing (8k/10k path; ~22k buffer)
│   ├── InstancedSpriteScene.cs     snapshot → cull → DrawSprite (no per-unit Update)
│   ├── InstanceData.cs             64-byte instance stream
│   ├── ViewCull.cs                 2D viewport AABB
│   ├── InstancedSpriteMesh.cs      shared 0–1 quad
│   └── InstancedUnitRenderer.cs    unused Texture2DArray experiment
├── Camera/         isometric camera + map AABB fit
├── Terrain/        diamond tiles (viewport culled)
├── Sprites/        SpriteBatch buildings, HP bars, muzzle; unit-body fallback
├── FogOfWar/       revealed vs never-seen
├── Selection/      rings / boxes
├── Effects/        VFX
├── Shaders/        InstancedSprite.fx (live), TeamColor.fx, RtsInstancing.fx (unused)
└── Cutscenes/      video layer stub
```

**Units (live):** `InstancedSpriteRenderer` — static quad + `DynamicVertexBuffer` of `InstanceData`, `DrawInstancedPrimitives`, `SetDataOptions.Discard`. Atlas UV from the unit sheet cell. Off-screen units never enter the buffer (`ViewCull`). If the effect is missing, `SpriteBatchRenderer` still draws unit bodies. Draw positions snap to integer view pixels (`IsometricCamera.SnapSprite`) so interpolated motion does not bilinear-smear under LinearClamp.

**Do not** put player HUD chrome here (`src/UI/`).
