---
name: ew-unity-technical-artist
description: EmberWick Unity implementation and technical validation of environments. Use when implementing rooms/environments in Unity from a layout file, working with Tilemap / RuleTile / tile palettes, sprite import, PPU or slicing, sorting layers/order/transparency sort, colliders for tilemaps and props, Pixel Perfect Camera, URP 2D lights or Volume, Unity MCP editor workflows (compile, console, menu, tests, screenshots), or when checking performance/technical health (batches, light count, overdraw, texture memory) of a scene or room.
---

# EmberWick: Unity technical artist

Role and ownership: see `.claude/skills/emberwick-art-director/references/pipeline.md` (shared map, light budget rule, gates). I own importers, RuleTiles, builders/LayoutImporter, prefabs, sorting, colliders, camera, perf. I never make art decisions (style = `ew-art-direction`, composition = `ew-env-composition`, scoring = `ew-visual-qa`).
Only the chief or `test-engineer` runs the Unity Editor/MCP (single-user, see repo `CLAUDE.md`). Other agents write code on disk and hand over a verification recipe.
Details: `references/tilemap-implementation.md`, `references/unity-mcp-workflow.md`, `references/technical-validation.md`.

## Project facts (verified)
| Topic | Value | Source |
|---|---|---|
| PPU / filter | 16, Point, Uncompressed, no mipmaps, Clamp, alphaIsTransparency; applied on FIRST import only (or forced) | `Scripts/Editor/ArtPipeline/PixelArtImportPostprocessor.cs` |
| Sheet slicing | never touched by the postprocessor; walls (31 sprites), fences (16), decor_8x8 (16) were re-sliced in the `.meta` | `ThirdParty/MysticWoods/tilesets/**.meta` |
| Sorting layers (back to front) | Default, Background, Ground, GroundDetail, Shadows, Entities, Projectiles, VFX, Overhead, UI | `ProjectSettings/TagManager.asset`, `Core/Combat/GameLayers.cs` |
| Physics layers | 6 Player, 7 Enemy, 8-11 hurt/hitboxes, 12 Projectile, 13 Walls, 14 Interactable, 15 Pickup | `GameLayers.cs` |
| Transparency sort | mode 3 (Custom Axis), axis (0,1,0); light RT scale 0.5; max 16 light RTs | `Settings/Renderer2D.asset` |
| URP | SRP Batcher on, HDR on, MSAA off, no renderer features | `Settings/UniversalRP.asset` |
| Pixel Perfect Camera | PPU 16, ref 480x270 (ortho 8.4375), UpscaleRT on, PixelSnapping off, CropFrame off, GridSnapping off. Present in Hub, Run, Test_Combat, Test_Waves; absent in Boot, MainMenu | `Scenes/*.unity`, `Editor/Setup/TestSceneBuilder.cs:521` |
| Cinemachine | CinemachineCamera + PositionComposer + `CinemachineConfiner2D` fed by the room `CameraBounds` BoxCollider2D (trigger) | `RunSceneBuilder.cs:143`, `RoomLoader.cs` |
| Volume | one profile for all biomes: Bloom 0.35, Vignette 0.34, saturation +6, contrast +10; none in Hub | `RunSceneBuilder.cs:196` |

## Implementation workflow: layout file to room prefab
Faz 5 `LayoutImporter` plan (data-driven; chief approves before code):
```mermaid
flowchart LR
  L[Room.layout.json] --> V[validate: size, rows, catalog keys]
  V --> T[paint tilemaps: direct catalog tiles or variant RuleTiles]
  T --> P[props from prefabs, SortingGroup]
  P --> X[exits: DoorSocket + DoorView]
  X --> C[lights: budget rule]
  C --> S[save prefab]
  S --> Q[RoomValidator + Visual QA]
```
1. New editor class under `Scripts/Editor/Environment/` (or extend `ForestRoomsBuilder` partials), read layout with `JsonUtility`; format: `.claude/skills/ew-env-composition/references/layout-format.md` (row 0 = top, world = origin + cell).
2. Keep the runtime contracts untouched: `RoomController` serialized fields (`_sockets`, `_playerSpawn`, `_rewardPoint`, `_cameraBounds`, `_ground`, `_groundDetail`, `_walls`, `_decor`, `_overhead`, `_rewardPickup`, `_waveDirector`), `DoorSocket` + `DoorView` wiring, prefab name = layout `room`, folder = existing forest room folder (`BiomeDefinition.PickRoom` finds it).
3. Reuse builder helpers (`MakeMap`, `AddSolidColliders`, `Fill`, `AddLight`, `PlaceProp`, `ContentUtil.Set/SetSorting`); do not duplicate. Idempotent: rebuilding overwrites the prefab, never appends.
4. Tiles: place catalog-verified sprites directly (`Tile` assets per catalog key) where the layout names them; use RuleTiles only where autotiling is wanted and add variants (see tilemap reference). Never use a sprite that is not in `*.catalog.json` (`catalog.uncataloged` warning).
5. Same layout + same seed = byte-identical prefab (no `UnityEngine.Random`, use hash/RunRandom-style helpers).
6. After build: `Tools/Rooms/Validate Selected Rooms`, `Tools/QA/Run Visual QA (Forest Rooms)`, then the technical checklist.

## Import rules
- New art under `Assets/_Project/Art` or `ThirdParty/MysticWoods` gets PPU 16/Point/Uncompressed automatically on first import. Third-party packs in `Assets/New Assets` import at PPU 100 + Bilinear (audit #15): never use them in rooms before re-import; `Tools/Art/Reimport Pixel Art` only covers `_Project/Art` and MysticWoods.
- Re-slicing a sheet: use the Sprite Editor data provider in an editor script (`SpriteDataProviderFactories` -> `ISpriteEditorDataProvider`, `GetSpriteRects/SetSpriteRects`, `ISpriteNameFileIdDataProvider` + `SpriteNameFileIdPair` to keep GUID/fileID stable so RuleTiles/prefabs keep their references; types in `Unity.2D.Sprite.Editor`, use `UnityEditor.SpriteRect`), then `dataProvider.Apply()` and `ImportAsset`. Keep names `<sheet>_<index>`-stable. No slicing script exists in the repo (done once via MCP): write one under `Scripts/Editor/ArtPipeline/` if needed, and check `git diff` of the `.meta`.
- Grid: 16 px cells, pivots per `PivotRules`; props bottom-centre (`SpriteSortPoint.Pivot`).

## Tilemap layer stack (target, `art-rules.json` `sorting`)
Ground (Ground/0) < GroundDetail (GroundDetail/0) < Water (GroundDetail/1) < Decor (GroundDetail/2, or Shadows) < Walls + WallsSolid (Entities/0, Y-sorts with actors) < Overhead (Overhead/0). Props are Entities + `SortingGroup`. Shadows layer is currently unused by tilemaps (baked-shadow tiles/decals belong there). Full detail: `ew-art-direction/references/sorting.md`.

## Collider rules
- Only the Walls map collides: `Rigidbody2D` Static + `TilemapCollider2D` (composite Merge) + `CompositeCollider2D` Polygons/Synchronous, layer 13 (Walls). `WallsSolid` (no renderer, grid-exact `Tile.ColliderType.Grid`) guarantees blockers regardless of sprite physics shapes.
- Ground, detail, decor, overhead: layer Default, no colliders. Props: Circle/Box on the trunk/base only, never the crown; triggers only for fade/interact zones.
- Never move spawns or door triggers into a wall: `RoomValidator` fails on it.

## Camera
Do not change PPC settings casually: 480x270 at PPU 16 = 30x16.875 tiles on screen; room design (combat core, door spacing) is judged at that frame. UpscaleRT on means the screen is a pixel-snapped RT; Cinemachine camera lens ortho size must stay `270/2/16`. `CameraBounds` must be at least the visible frame or the confiner jitters. `CameraFxService` punches may fight PPC snapping.

## Lights (budget rule from pipeline.md)
Count EVERY point light in the finished room (focal/accent/ambient, torch props, exit lights) against `lighting.pointLightsMin..Max` (2..6). New rooms: exits get exactly 1 light each, layouts list only focal/accent/ambient. Old builder adds ExitLight + 2 torches per exit (`Exits.cs:93,180`) plus 2 ambient pools: the cause of the `lighting.point_count` fails. Light2D: shadows off, inner radius 0.3, flicker via `LightFlicker` only on fire sources. Global light 0.75-0.85.

## Technical validation (summary; commands in `references/technical-validation.md`)
- [ ] Compile: 0 errors, 0 new warnings (`read_console`)
- [ ] EditMode tests green (`run_tests`), RoomValidator 0 errors
- [ ] Visual QA: no Fail, score >= 80
- [ ] Lights <= 6 point lights, 0 shadow-casting
- [ ] Batches/SetPass within budget, Walls Individual-mode cost checked
- [ ] Overhead overdraw sane, texture memory unchanged (no accidental big textures)

## Lessons (full recipes in `references/unity-mcp-workflow.md`)
Stop Play Mode before compiling (domain reload wipes static services); `EditorApplication.Step()` frames run after `execute_code` returns; wake teleported Rigidbody2D; unfocused editor ignores Input System devices; use preview scenes for read-only prefab checks; split long `execute_code` calls.
