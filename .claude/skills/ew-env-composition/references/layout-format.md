# EmberWick room layout format v1 (contract)

A room layout is **authored data**, not generated noise. One file per room:
`2D Top Down RPG/Assets/_Project/Data/Environment/Layouts/Forest/<RoomName>.layout.json`.
The same file feeds (1) `render_layout.py` (preview + constraint validation, no Unity), and (2) the Unity
`LayoutImporter` (Faz 5). JSON so Unity's `JsonUtility` can read it: only objects, arrays, strings, numbers, bools.

## Coordinates
- 1 cell = 1 tile = 1 Unity unit (16 px). `origin` = world tile coordinate of grid cell (0,0), its **bottom-left**.
- Row strings are written **top row first** (as you see them). Row index 0 in the file = top = highest y.
  Grid cell (gx, gy) with gy counted from the bottom: `rows[size.h - 1 - gy][gx]`.
- `world = origin + (gx, gy)`; props/lights/markers use world coordinates (floats allowed, prop position = pivot = bottom-centre of the sprite, on the ground contact).

## Top-level fields
| Field | Type | Meaning |
|---|---|---|
| `version` | int | 1 |
| `room` | string | prefab name, e.g. `Room_Forest_Combat_01` |
| `biome` | string | `forest` |
| `origin` | int[2] | world tile of cell (0,0) |
| `size` | int[2] | `[w, h]` in cells; every row string has length `w`, every layer has `h` rows |
| `terrainRows` | string[] | base ground per cell (legend below). Every cell has a value |
| `overlayRows` | string[] | floor overlays drawn on top of terrain (`.` = none) |
| `elevationRows` | string[] | raised plateaus (`.` = none) |
| `walls` | WallSeg[] | south-facing stone wall segments |
| `props` | Prop[] | placed objects |
| `decals` | Decal[] | small ground details |
| `lights` | Light[] | point lights (the global light comes from the biome) |
| `doors` | Door[] | exits (must match the room's sockets) |
| `markers` | Markers | spawn, reward, enemy spawns |
| `zones` | Zones | design intent the QA checks against |
| `story` | string | one paragraph: what happened here (environmental storytelling) |
| `notes` | string[] | design notes, constraints applied |

### Legends
- `terrainRows`: `g` grass, `G` dark grass (needs E2, not yet available), `d` dirt, `r` rock patch, `w` water.
- `overlayRows`: `.` none, `s` stone floor (9-slice; each `s` region must be a filled rectangle ≥ 2x2 or a 1-wide straight strip, C6), `k` red carpet (interiors only).
- `elevationRows`: `.` none, `p` plateau. Each `p` region must be a filled rectangle ≥ 3 wide x ≥ 3 tall (top edge row, ≥1 centre row, 1 face row at the bottom; C4). Plateaus are not walkable.

### Objects
```
WallSeg { "x": int, "y": int, "length": int, "note": string }   // (x,y) = world tile of the WEST face_lower cell; cap at y+2, face rows y+1, y. length >= 2 (1 = stub). C8: max 5 middle tiles without a break
Prop    { "kind": string, "x": float, "y": float, "flip": bool, "group": string }  // kind = prefab name in Prefabs/Props (Tree_A, CampFire, Pillar_Torch, ...)
Decal   { "id": string, "x": float, "y": float }        // id = catalog tile id (ew_decal16.* / ew_decal8.*)
Light   { "x": float, "y": float, "color": "#RRGGBB", "radius": float, "intensity": float, "role": string }  // role: focal | exit | ambient | accent
Door    { "side": "N"|"E"|"W"|"S", "x": int, "y": int, "width": int }   // (x,y) = world tile of the opening's first cell
Markers { "spawn": float[2], "reward": float[2], "enemySpawns": float[] }  // enemySpawns flattened: [x0,y0,x1,y1,...]
Zones   { "combatCore": int[4], "focal": float[2], "focalKind": string } // combatCore = [x, y, w, h] world tiles
```

## Resolution rules (renderer and importer must agree)
1. **Terrain → Wang tiles.** Each grid VERTEX gets a terrain from its 4 surrounding cells: the majority; a 2–2 tie goes to the higher priority `w > d > r > g`. Then each cell's tile is the catalog tile whose `corners` match its 4 vertices (pair set grass/dirt, grass/rock, grass/water). A cell whose 4 vertices mix 3 terrains, or two non-grass terrains, has **no tile** → validation error ("separate X and Y by ≥ 1 grass cell").
2. **Overlay / elevation** are 9-slice by role from the catalog (`stone_floor.*`, `plateau.*`) inside each rectangle; terrain under them is still drawn.
3. **Variants:** when several verified tiles match, pick by a hash of (x, y) weighted by `weight` (deterministic, never `Random`).
4. Anything the catalog cannot draw is an error, never improvised.

## Validation (render_layout.py --validate)
Errors: row lengths/counts, unknown legend chars, terrain combos without a tile, non-rectangular overlay/plateau regions or too small, wall segment too short/long (C8), door not on the room edge, prop kind with no prefab, decal id not in the catalog, spawn/reward/enemy spawn on a non-walkable cell, combat core not free (props with colliders, plateau, water, walls inside it), exits unreachable from spawn.
Warnings: QA-style checks from `art-rules.json` (light count/warmth, density gradient, scatter CV, identical edge runs), focal object missing at `zones.focal`.
