# render_layout.py

Preview renderer + validator for EmberWick room layouts (`*.layout.json`, contract: `../references/layout-format.md`).
No Unity needed. Python 3 + Pillow only. Deterministic (same input = byte-identical PNG).

```
python render_layout.py <layout.json> --out <png> [--scale 2] [--validate] [--no-light] [--grid] [--walk]
```

| Flag | Effect |
|---|---|
| `--out` | PNG path (optional when `--validate` is given) |
| `--scale N` | integer upscale, nearest neighbour (default 2) |
| `--validate` | prints the report (errors first, then warnings, then stats); exit code 1 if any error |
| `--no-light` | skip lighting (flat albedo, best for judging tile seams) |
| `--grid` | faint 1-tile grid, world coords every 5 tiles, room bounds, door cells, markers (spawn green, reward gold, enemy spawns red, combat core dashed cyan, focal magenta cross) |
| `--walk` | tint non-walkable cells (red = wall/prop collider/plateau, blue = water) |

Missing/unresolvable ground tiles are drawn as a magenta X cell (never improvised). The canvas grows up to 6 tiles beyond the grid so gates and tall props are visible; the outside is dark void.

## Render order (bottom to top)
terrain (Wang) > overlays (stone `s`, carpet `k`) > plateaus > decals > walls > props + gates (Y-sorted by pivot y, higher y drawn first) > lighting.

## Exact vs approximated

| Part | Status |
|---|---|
| Terrain Wang resolution (vertex majority, tie priority `w>d>r>g`, 4-corner lookup, only `verified` tiles) | exact, per contract |
| Variant pick | exact algorithm but the hash is **ours**: `h=(x*374761393+y*668265263)` mixed, `% 100000`, weighted by `weight`, over world tile (x,y), candidates sorted by id. The Unity importer must reuse this exact function to match |
| Overlay / plateau 9-slice roles, wall recipe (cap at y+2, faces y+1 and y, W/E end pieces, 1-wide stub) | exact |
| Tile pixels, prop sprites + pivots (read from `.png.meta` `spritePivot`), prefab child offsets, flipX | exact |
| Water | first animation frame only |
| Colliders / walkability | box and circle colliders parsed from the prefab YAML (non-trigger, enabled). A cell counts as blocked when >= 3 of 16 sample points (4x4) lie inside a collider. Not the physics engine. Rotation ignored. Wall cells (cap + 2 face rows) are blocked fully (the real cap collider may be smaller) |
| Gates | **preview approximation**: `gate_front` centred on the N opening with its bottom at the door row's bottom edge; E/W: one `gate_pier` above and one below the opening, centred on the edge column; S: two piers left/right (no art exists). Not used for walkability |
| Lighting | approximation: image x (global colour x intensity + sum of radial falloff lights), plus a small additive glow (18%). Falloff `(1-d/r)^2`, radius in tiles. Real URP 2D lights, shadows, flicker differ |
| Decals | `x,y` interpreted as the **centre** of the decal sprite (contract does not say; confirm in the importer) |

Note on shapes: because a vertex tie goes to the higher priority, painted `d`/`w`/`r` areas grow by half a cell towards grass. A 2x2 water block renders as a plus-shaped pond; a 2-wide dirt path renders about 3 tiles wide. Paint accordingly.

## Validation implemented
Errors: row counts/lengths (all 3 layers), unknown legend chars, `G` dark grass, terrain combos without a verified tile (incl. three-terrain mixes, d/r, d/w, diagonals with no art), non-rectangular or too small overlay/plateau regions, wall length (<1, or >5 middle tiles = length > 7), wall tile missing in catalog, door not on the edge or opening beyond the edge, prop kind without prefab or sprite, decal id not in catalog, spawn/reward/enemy spawn on a non-walkable cell, combat core not free (any blocked cell, with reason), exits unreachable from spawn (4-neighbour flood fill, door cells forced walkable), bad light colour/radius, missing required top-level fields.

Warnings (thresholds from `art-rules.json`): combat core smaller than 10x7, light count 2..6, warm lights (hue 0.02..0.12, sat > 0.2) >= 2, biome global intensity range, density gradient (props+decals per tile outside core / inside core >= 1.5), prop scatter CV 0.3..1.2 (needs >= 4 props), identical edge runs > 6 (non-centre tiles per layer, rows and columns), focal object (prefix list) within 2.5 tiles of `zones.focal` and `focalKind`, red carpet `k` in a forest room, props outside the grid or standing on water/plateau, reward/enemy spawn unreachable, walls partly outside the grid.

Not implemented: door/socket matching against neighbouring rooms (no socket data), sorting layers, palette/saturation checks (ew-visual-qa).

## Known limitations
- Prop prefab light children (Light2D inside prefabs) are not rendered, only `lights[]` of the layout.
- Prefab rotation, polygon/capsule colliders and prefab variants are not handled (none exist in `Prefabs/Props` today).
- `--grid` labels use PIL's default font.
