# Sorting

Sorting layers (ProjectSettings/TagManager.asset, back to front): Default, Background, Ground, GroundDetail, Shadows, Entities, Projectiles, VFX, Overhead, UI. There is no "Walls" layer.

## Target rule (`sorting.tilemapLayers`, `propLayer = Entities`)
| Tilemap | Allowed layers | Why |
|---|---|---|
| Ground | Ground | Opaque fill, always below everything |
| GroundDetail | GroundDetail | Transparent patches (dirt, paths) over Ground |
| Water | GroundDetail | Flat surface, above ground fill, below shadows and entities |
| Decor | GroundDetail or Shadows | Flat decals (flowers, pebbles) must never cover characters |
| Walls | Entities | Wall/cliff faces have height: they must Y-sort with characters, so a hero standing north of a wall is hidden by its face and south of it covers it. A flat "Ground" layer would let the hero walk over wall faces |
| WallsSolid | Entities | Collider-only helper map under Walls; same layer to stay consistent |
| Overhead | Overhead | Tree crowns, arches, branches in front of everything (not UI) |
| Props (renderers) | Entities | Y-sorted together with heroes and enemies |

Do not put tilemaps on Projectiles, VFX or UI.

## Does the current builder comply?
`ForestRoomsBuilder.Rooms.cs` (lines ~189-200): Ground=Ground/0, GroundDetail=GroundDetail/0, Water=GroundDetail/1, Walls=Entities/0 (Individual mode), Decor=GroundDetail/2, Overhead=Overhead/0, WallsSolid=Entities/0. All names and layers are inside the rule. Caveats:
- Walls in `Individual` mode only Y-sort with sprites if the URP 2D renderer transparency sort mode is Custom Axis (0,1,0); verify in the 2D Renderer data.
- Order values within a layer are not checked by the rule; Water (1) and Decor (2) sit above GroundDetail (0), which is intended.
- Overhead is currently empty (audit section 3); an empty map does not violate the rule but loses depth.
