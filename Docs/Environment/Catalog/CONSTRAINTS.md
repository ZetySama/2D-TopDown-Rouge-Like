# EmberWick: layout constraints from the tile catalog (Faz 1, 2026-12-05)

Derived from `RELATIONS.md` (generated), the catalogs in `Assets/_Project/Data/Environment/Catalog/` and the notes
`notes_ground.md` / `notes_structures.md`. `ew-env-composition` must obey these; `ew-visual-qa` rejects layouts that
break them. When an asset arrives that removes a constraint, update this file and re-run `build_relations.py`.

| # | Material / set | What we have (verified) | Constraint for layouts | Removed by |
|---|---|---|---|---|
| C1 | **Grass ↔ dirt** (`mw_plains` dirt + `mw_grass`) | Full 16/16 corner set (edges, outer, inner, both diagonals) | Free shapes allowed. One art per edge → avoid straight dirt edges longer than ~6 tiles (visible repetition); break them with decals or a bend | Edge variants (PixelLab) |
| C2 | **Grass ground** | 1 flat tile (`#509b66`) | Large grass areas need decals (`mw_decor16`, opaque, replaces a ground cell) and a tone layer; no grass variants exist | Grass variants + dark grass (PixelLab) |
| C3 | **Grass ↔ rock patch** | 14/16; `edge_w` and `corner_outer_sw` unverified (outline touches the cell edge) | Rock patches only as convex blobs that do not need the missing "B only NE" / west-edge cases; prefer as border fill, not as walkable floor | Composition test of the 2 pieces |
| C4 | **Plateau (raised grass, 1-tile cliff)** | Outer corners, edges, center, 1-tile south face, strips, mound. Concave pieces unverified | Plateaus must be **convex** (rectangles or convex blobs), cliff face only on the **south** side, height always 1 tile. No stairs: plateau tops are not reachable (decoration / framing only) | Tall cliff set with side faces, inner corners, stairs (PixelLab) |
| C5 | **Water pond** (`mw_water`, 6 frames) | 14/16 (no diagonals), bank face on the north edge, 2x2 islet | Ponds ≥ 2x2, no checkerboard diagonals, the north shore shows a bank face (water is lower). Use `mw_water_deco` / lillies near shores, not on open water center | Chainable shoreline / river set |
| C6 | **Stone floor** (`mw_carpet` lower half) | 9-slice with rim, 1-wide strips, single; edges repeat seamlessly (chief seam test) | Stone plazas are **rectangles ≥ 2x2** (or 1-wide strips). No L-shapes, no concave corners. Plazas sit on top of grass/dirt as an overlay | Concave corner + crack variants |
| C7 | **Red carpet** | 9-slice + strips + single + octagon notch pieces | Interiors only (Shop / Hub tent). Rectangles; notch pieces are decorative holes | — |
| C8 | **Stone wall (3/4)** (`mw_walls`) | South-facing wall: cap (7 px) + 2-tile face, W/E end pieces, 1-wide stub; ring cap (fixed size) | Walls in tilemaps only **face south** (north side of a room or a ruin row), height fixed 39 px. Only one middle face column → repeat at most ~5 tiles before breaking with a pillar/stub, ivy, or a gap. E/W/N walls only as top-down cap strips (16 px). No doorways in the wall art: openings are gaps between end pieces | Faces for E/W/S, openings, corners, taller faces |
| C9 | **Fence** (`mw_fences`) | Full connection set incl. T and cross | Free fence networks; use for Hub/camp/graveyard borders and soft path guidance | — |
| C10 | **Decals** | ✅ Faz 2 (2026-12-05): `ew_decal16` (16) + `ew_decal8` (12) **şeffaf** decal; baked çim (#509b66) renk anahtarıyla çıkarıldı. Eski opak `mw_decor*` hâlâ katalogda | Decal'lar artık her zeminin **üstüne bindirilir** (Decor katmanı). 8 px decal'lar prop/8 px alt ızgara ile. Kayalarda koyu yeşil temas kenarı var: toprak/taş üstünde seyrek kullan | — (kaldırıldı) |
| C11 | **Diagonals** | Only grass↔dirt has them | Every other material: no checkerboard corners. The current `FixDiagonals` geometry hack is replaced by this rule (reject, do not silently reshape) | — |

## What this means for room design now
- Rooms can already get: real dirt paths with any shape, convex raised plateaus as framing, rectangular stone plazas around a focal object, south-facing ruin walls on the north side, fences, ponds.
- Not yet: walkable elevation (stairs), tall cliffs, L-shaped plazas, walls facing E/W/S, rivers. These go to `ASSET_REQUESTS` (PixelLab, Faz 2).
