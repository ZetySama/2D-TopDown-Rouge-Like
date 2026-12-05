# Structure sheets: findings (mw_walls, mw_carpet, mw_fences, mw_flooring, mw_wooden)

Catalog files: `2D Top Down RPG/Assets/_Project/Data/Environment/Catalog/<id>.catalog.json`.
Method: every cell viewed in the evidence render, regions re-cropped at 6-12x, bounding boxes/corner pixels measured with PIL, duplicates compared pixel-wise (alpha-0 normalized).
Convention used: `rect` of a tile is the full 16-grid cell (or multi-cell block) so placing the cell at its grid position reproduces the art; the real opaque bounds are in `notes`. Off-grid sprites (rugs, islands, flat crops) use tight pixel rects.

## Summary

| Sheet | Reality (differs from first look) |
|---|---|
| mw_walls | Mixed: cap ring (wall cap over void), 1-wide strips, 3-wide face block, 18px column. Cap art sits at local rows 9-15 of its cell. |
| mw_carpet | NOT a 9-slice autotile. Top-left and bottom-left are whole standalone rugs / stone islands. Right column (x64..95) is plain fill with octagon-hole corner pieces. |
| mw_fences | Clean 4x4 connection set: columns = horizontal rails, rows = vertical rails. 16 distinct tiles. |
| mw_flooring | Is NOT wood flooring: it is one more red rug (3x3) + a 2x2 block of 4 hole-corner pieces. |
| mw_wooden | 1 seamless 16x16 wood plank tile. |

## mw_walls (128x128)

### Pieces present
- `wall_cap_ring` cells (1..3, 0..2): cap seen from above. N/S bars 7px tall (y9-15 and y41-47), W/E walls only 9px wide (x16-24, x55-63), hole x25..54, y16..40 is empty. Corners rounded (outer). The hole SW corner is a 3px diagonal chamfer (y38-41); other three hole corners are square. Top and bottom bars are the same art (`cap_edge_n` == `cap_edge_s` == face-cap `(2,3)`), with the bumpy outline at the north side and no outline on the south side (it continues into a face).
- `wall_cap_strip_v` cells (0, 0..2): 1-tile-wide vertical cap, 16px wide, outlines on both sides, no bottom outline (y47 is a highlight row).
- `wall_face` cells (1..3, 3..5): cap row (y57-63) over a 2-tile-tall (32px) dark brick face. `(1,*)` closed W end (outline), `(3,*)` closed E end, `(2,*)` the only middle column.
- `wall_face_1wide` cells (0, 3..5): cap + 2-high face with outlines on both sides (pillar/stub).
- `wall_column` x71..88: light column (cap + 16px body, black divider in the middle) at y9..31 and dark body at y64..95. 18px wide, centered in a 32px block with 7px empty margin each side.
- Chief's first look verified: yes for (a) ring (but side walls are 9px, not 16, and the "inner corner around 1,2" is a one-corner chamfer), (b) cap + 2-high face, (c) column pieces (they are 18px wide, off-grid).

### Alignment / offsets (important for tilemaps)
| Item | Measurement |
|---|---|
| Cap bars | opaque only in local rows 9-15 of their cell (y9-15, y41-47, y57-63): 7px, top 9 rows of the cell are empty. Place the cap cell one row ABOVE the face; its visible 7px sit directly on top of the face. |
| Face | exactly grid-aligned: y64..95 = rows 4,5; x16..63 = cols 1..3. |
| Ring | art spans x16..63 (cols 1-3) and y9..47: Y is offset by +9px from the grid; X is aligned. |
| Ring thickness | 7px (N/S) and 9px (W/E), hole 30x25 px: not multiples of 16, ring cannot be enlarged. |
| Column | x71..88 (18px), y9..31 / y64..95: off-grid in X (starts 7px into the 2-cell block), Y same cap offset (9). |
| Corner `corners` data | measured at the cell corner pixel; because cap bars cover only the lower rows, N and S bars have identical corner signatures (void on top, wall on bottom). Use `role`, not corners, to tell them apart. |

### Missing for full coverage
Hole inner corners for NW/NE/SE (only SW exists, baked into cap_corner_outer_sw), T-junction/cross, doorway/opening (cap and face), face outer/inner corners, E/W/S-facing faces, face taller than 2 tiles, more than one middle face column (repeat of `(2,4)/(2,5)` has a visible 16px repetition and the mortar does not fully wrap: seam columns differ in 12 of 32 rows, not tested in-engine), closed bottom end of the cap strip.

### Recipe: wall of arbitrary length (south-facing, e.g. north room wall)
1. Row R-1: `cap_corner_outer_nw` (1,3), N x `cap_edge_n` (2,3), `cap_corner_outer_ne` (3,3).
2. Row R: `face_end_w.1` (1,4), N x `face_upper` (2,4), `face_end_e.1` (3,4).
3. Row R+1: `face_end_w.2` (1,5), N x `face_lower` (2,5), `face_end_e.2` (3,5).
4. Length 1: use `wall_face_1wide` (0,3),(0,4),(0,5). Total height is fixed = 7px cap + 32px face (39px).
See `evidence/review_walls_assembly.png` (a 6-wide wall, a 1-wide pillar, the column, the ring, and the 1-wide cap strip).
Height variation (tall wall) is not available. For a top-down "mass" wall (E/W/N seen from above) use `cap_strip_v_n/c/s` stacked (16px wide) or ring edges (9px thin).

## mw_carpet (96x128)

### Present
- Top-left: 4 whole red rugs (terrain `carpet`): 10x42 (cells 0,0..2), 42x42 (cells 1..3,0..2), 10x10 (0,3), 42x10 (1..3,3). Each has 3px margin inside its cell block, scalloped dark border, light highlight line. They are single sprites: there are no separate edge/corner tiles on the 16 grid.
- Right block x64..95,y0..47: opaque red fill with 8x8 transparent octagon holes. The four tiles (4,0),(5,0),(4,1),(5,1) are quarters of one hole centered at (80,16): `corner_inner_se/sw/ne/nw`. Cells (4,2),(5,2) are the DIAGONAL cases (two quarter-holes each: NW+SE and NE+SW). Corners measured as `void` at the notch corner (hole is transparent = ground visible). Verified. Review: `review_carpet_notches.png`.
- Bottom-left: 4 whole stone-floor islands (terrain `stone_floor`, outside = transparent `void`): 14x44, 46x46, 12x12, 44x14 px, ragged light-stone rim with dark outline, slate interior.
- Bottom-right block x64..95,y64..111: slate fill with a 2x2 transparent pixel hole and ragged light-stone ornament at the shared corners; same 4+2 structure. Marked `verified:false` for the inner-corner meaning: pixel corners are void, but the ornament does not use the dark outline of the island rims.
- Two off-grid flat crops usable as `center`: carpet (72,23,16,16) uniform #9e2e46; stone (70,85,16,16) uniform #414b66.

### Missing / issues
No grid edge pieces, no outer corners, no strips for either carpet or stone floor; the 3x3 and 1xN "rugs" are whole sprites (the interior is flat so a manual pixel 9-slice would be possible but is not cataloged). The "inner corner" tiles make HOLES inside a filled area, not concave corners of a patch boundary. Their fill is flat so any 16x16 center crop mates with them.

### Recipe: stone plaza
> **Chief review (2026-12-05), supersedes the paragraph below:** the 3x3 cells of the big island (cols 1–3, rows 4–6) work as a **9-slice**: a 7x5 composite built by repeating the middle edge cells and the center showed no visible seam. The catalog now has `stone_floor` (and `carpet_red`) as 9-slice + strips + single. Any rectangle ≥ 2x2 is buildable; concave corners are still missing (see `CONSTRAINTS.md` C6).

Original agent note: Not buildable as an arbitrary rectangle from tiles (no edge set). Options: (a) place `rug_stone_big` (46x46) as a sprite, plus the small/wide/tall islands for variation; (b) fill an area with `stone_fill.center` crops and cut holes with the notch quarters (ornamental, needs `verified` review), edges would be hard cut; (c) request edge/corner tiles (ASSET_REQUESTS) or do a manual 9-slice of `rug_stone_big`.

## mw_fences (64x64)
16 distinct tiles (no duplicates), each = one post plus rail stubs. Columns: 0 none, 1 E, 2 W+E, 3 W. Rows: 0 S, 1 N+S, 2 N, 3 none (S edge .44/N edge .31 opacity proves vertical plank joins; E/W edge .38 proves rail stubs). Mapping to roles: single (0,3); strip_h_w/c/e (1..3,3); strip_v_n/c/s (0,0..2); corner_outer_nw/ne/sw/se at (1,0),(3,0),(1,2),(3,2). The T and cross junction tiles ((2,0),(1,1),(2,1),(3,1),(2,2)) have role `unknown` (+ `connections` field) because the schema has no junction role; they are valid pieces. Extra field `connections` (N/E/S/W) added to every fence tile. Rails stubs reach 2-3px into the neighbor cell gap but stay inside the cell: seamless. Posts include a baked purple foot shadow. Review: `review_fences_connections.png` (rect fence 5x4 built from corners/strips).
Missing: gate, diagonal, back-view.

## mw_flooring (80x48)
Content is carpet, not flooring: a 42x42 red rug (bbox x3..44,y3..44, slightly different art from mw_carpet's) and a 32x32 2x2 block of 4 `corner_inner_*` quarters forming one hole centered at (64,16). About 9 opaque green (#509b66) pixels are baked at the hole rim (grass seen through the hole). No diagonal pieces, no edges. Flat crop: (8,7,16,16) from the rug interior.

## mw_wooden (16x16)
One opaque 16x16 plank tile, 2 colors, horizontal planks, seamless horizontally and vertically (1px top/bottom mismatch). Terrain `wood`. See `review_flooring_wooden.png` (4x4 repeat).

## Review crops (evidence/)
`review_walls_alignment.png`, `review_walls_assembly.png`, `review_carpet_notches.png`, `review_fences_connections.png`, `review_flooring_wooden.png`.

## Questions for the chief
1. Schema has no role for T/cross junction (fences) and diagonal (notch) tiles: kept as `unknown` with notes. Add roles or leave?
2. Cap ring N/S bars carry identical corners; builders must use `role`. OK?
3. ASSET_REQUESTS candidates: tile-based edge/corner/strip set for carpet and stone floor, wall faces for E/W/S and openings.
