# JSON schemas (`Data/Schemas`)

Runtime validation is `DefinitionValidator` (not a separate JSON Schema file).

| Type | Required fields |
|------|-----------------|
| `UnitDef` | id, faction, costs, weaponId (combat), producedFromBuildingId, prerequisites, spriteAtlas |
| `BuildingDef` | id, faction, costs, power, prerequisites, spriteAtlas; superweapons set `isSuperweapon` |
| `WeaponDef` | id, projectileFamily, damage, rangeTiles, cooldownTicks |
| `FactionDef` | id/folder `NAAF` \| `ACF` \| `UFO_Kethrani`, resourceModel, starting building/unit |
| `TechTreeDef` | nodes whose entityId and prerequisites exist |
| `MissionDef` | title/briefing keys, mapId, objectives, win |
| `MapDef` | width/height, >=2 spawns, resource nodes (`ore`/`oil`/`water`/`geo`), optional waterRects |
| `BalanceConstants` | tickRateHz (10), starting resources, UFO geo uplink minimum 260 |

JSON lives in `content/T1InvRec/Data/`. Maps are `content/T1InvRec/Maps/**/*.map`.
