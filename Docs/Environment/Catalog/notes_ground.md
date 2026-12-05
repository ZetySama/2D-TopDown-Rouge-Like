# Ground catalog notes (plains, grass, water, decor)

Catalogs: `2D Top Down RPG/Assets/_Project/Data/Environment/Catalog/mw_{plains,grass,water,decor16,decor8,water_deco,water_lillies}.catalog.json`.
Corner check: every opaque/transparent corner was also sampled from pixels (4x4 block at each cell corner); the result is appended to the tile notes as `[pixel-corner check n/4]` when it is below 4.

## mw_plains (66 cells, 58 verified)

| Set | Present | Missing |
|---|---|---|
| dirt_patch (rows 0-3) | 3x3 hole + 4 inner (x4-5,y0-1) + 2 diagonal checker (y2) + strips v/h + single. Wang-complete grass/dirt (16/16 with grass.png) | only 1 center, 1 art per edge (self-edge match 12-15/16 px) |
| plateau (rows 4-7) | outer corners N, edges N/W/E, center, 1-tile cliff face row (face_end_w/face/face_end_e), low strip_h x3, strip_v x3, single mound | cliff side faces, stairs, 2-tile face, verified concave corners |
| rock_patch (rows 8-11) | 4x3 boulder block, 4 inner + 2 diag, strip_h x3, single. Wang-complete | strip_v; pieces are positional pairs, not variants |

Surprising details:
- **Layout is "dual use"**: the plateau's bottom row (row 6) is both the S rim of the top and the cliff face. There is no separate edge_s; minimum height is 2 top rows + face, or the 1-tile `strip_h` row 7 (face + thin top in one cell).
- **Plateau pieces at x4-5 (rows 4-6) are NOT confirmed concave corners.** Same 2x3 arrangement as the dirt block, but the art is a dark-outlined brown bump with a transparent hole at the 4-cell junction. Cataloged as `corner_inner_*` / `corner_diag_*` with `verified:false`; needs a composition test (see review image).
- **Diagonal roles**: contract roles have no checker case. I used `corner_diag_nwse` and `corner_diag_nesw` (corners fully specify them). Rename if the schema prefers another name.
- Rock patch: 9-slice borders N, E, S are clean grass; the W column has a ~4 px rock outline stub at the cell border (`edge_w`, `corner_outer_sw` unverified because the NW/SW corner pixel reads rock).
- Strips (`strip_*`, `single`) have all four corner pixels = outside terrain (body sits mid-cell); builders must not use them in Wang corner mode.
- plains.png has no pure grass cell; use `mw_grass` (flat 509b66, identical colour).

## mw_grass: 1 tile, flat single colour (256/256 px = #509b66), seamless, verified. Missing: any variation.

## mw_water (13 cells + island composite, 14 entries, all verified)
- 3x3 pond (dirt bank only on the N rim, grass lips elsewhere) + 4 inner pieces that together draw a 2x2 grass island (also cataloged as one 32x32 `pond.single`, corners all water).
- anim: frames water1..6, same rect, fps 4. Alpha is identical across frames. **The center tile (2,1) is static** (0 changed pixels in all frames); only shore pixels move.
- Missing: diagonal shoreline pieces (cells 4,2 / 5,2 empty), strips/channels, 1-tile pond, banks on other sides. Not cataloged: `water-sheet.png` (480x48) in the same folder.

## mw_decor16 / mw_decor8
- Everything except the 4 dirt blotches (decor16 row 4) is **opaque with the ground baked in** (grass 509b66, dirt 9d7658 in decor8 row 3). Usable only as a replacement for a plain ground tile; as overlay it shows a coloured square. decor8 is on an 8 px grid (4 per 16 px cell).
- Dirt blotches are flat #755338 (cliff-face brown), unoutlined, transparent.

## mw_water_deco / mw_water_lillies
- water_deco: 4 blue stones, ripple streak, glint, 6 lily pads. water_lillies repeats the same 6 pads with shadow alpha differing by 3-13 px (near-duplicates, same variant_group).

## Review crops (`Docs/Environment/Catalog/evidence/`)
1. `review_plains_dirt_inner_diag.png`: dirt inner corners + checker pieces (x4-5, rows 0-2).
2. `review_plains_plateau.png`: plateau 3x3 + face row, strips, single.
3. `review_plains_plateau_inner_unverified.png`: the unverified plateau inner/diag block.
4. `review_plains_rock_patch.png`: rock patch, inner pieces, strips (W column ragged border).
5. `review_water_pond_island.png`: pond 3x3 and 2x2 island.
6. `review_decor16_baked_bg.png`: baked grass backgrounds and transparent dirt blotches.
