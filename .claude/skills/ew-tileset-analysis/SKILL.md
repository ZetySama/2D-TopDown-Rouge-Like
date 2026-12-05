---
name: ew-tileset-analysis
description: EmberWick tileset/spritesheet analysis. Use before any tile or environment sprite is used in a room, when a new tileset/sheet is added (MysticWoods, New Assets, PixelLab output), or when a builder needs to know what a sheet cell is. Produces evidence renders + measured cell data and a verified catalog entry per tile. Never labels from file names.
---

# EmberWick: Tileset Analysis

Goal: turn a sprite sheet into **verified catalog entries** (`Assets/_Project/Data/Environment/Catalog/<sheet-id>.catalog.json`) that every later step (relations, composition, tilemap builders) can trust.

Contract: [references/catalog-schema.md](references/catalog-schema.md). Read it first.

## Hard rules
1. **Look before labeling.** Every role and every corner terrain comes from looking at the pixels (evidence render, zoomed crops). File names, folder names and pack descriptions are hints only.
2. **Measure, do not guess.** Run `scripts/analyze_sheet.py` and use its numbers (coverage, edge opacity, duplicates). Grid misalignment is measured (first opaque row/column), never assumed.
3. **Unsure = `unknown`.** Write what you saw in `notes`, leave `verified: false`. Builders ignore unverified tiles.
4. **Missing is data.** Each set lists its missing pieces. Missing pieces go to `Docs/ASSET_REQUESTS.md`; they are never drawn in code or improvised from other tiles.
5. **Read-only on art.** Analysis never edits PNGs. Re-slicing (import settings) is a separate, approved step done in Unity by the chief session.

## Steps
1. **Evidence:** run this command (use `--grid 8` for 8 px sheets):
   ```
   python .claude/skills/ew-tileset-analysis/scripts/analyze_sheet.py "<sheet.png>" Docs/Environment/Catalog/evidence --name <sheet-id> [--grid 16] [--scale 6]
   ```
   It writes `<sheet-id>_grid.png` (magenta background, yellow grid, `col,row` labels) and `<sheet-id>_cells.json`.
2. **Overview:** view `_grid.png`. Identify the blocks (patch 3x3, strips, single, inner-corner block, elevation face rows, animation frames, decals).
3. **Zoom:** for every ambiguous cell, crop its 3x3 neighbourhood scaled 10–12x and view it. Read the 4 corners.
4. **Write entries** per the schema: `id`, `rect` (top-left px), `cell`, `set`, `layer`, `role`, `corners`, `stack` (multi-row faces), `variant_group`, `anim`, `evidence`, `notes`, `verified`.
5. **Set summary:** `complete` + `missing` for each set.
6. **Validate:** the JSON parses; then run `ew-tile-relations` (it checks catalog vs evidence and reports coverage).
7. **Slicing check (Unity, chief only):** the Unity sprite slices must match the catalog rects (16 px grid, non-empty cells, names `<file>_<col>_<row>`). If they do not, propose a re-slice; do not do it silently.

## Style screen (with `ew-art-direction`)
While analyzing, note per sheet: outline (colour, thickness), palette saturation, perspective (top-down 3/4 vs side view: side-scroller sheets are banned for floors/walls), pixel scale (PPU 16, Point, uncompressed), baked shadows. A sheet that fails the style screen is cataloged with `notes` but not verified for use.

## Known sheets (EmberWick)
| Sheet id | File | Notes |
|---|---|---|
| mw_plains | MysticWoods/tilesets/plains.png | dirt patch, 1-tile plateau cliff, rock patch |
| mw_walls | MysticWoods/tilesets/walls/walls.png | wall cap ring + 2-tile front face + columns (re-sliced 16 px, 2026-12-05) |
| mw_carpet | MysticWoods/tilesets/floors/carpet.png | red carpet (top) + slate stone floor (bottom) |
| mw_water | MysticWoods/tilesets/water1..6.png | pond 3x3 with bank face, islet, 6-frame animation |
| mw_fences | MysticWoods/tilesets/fences.png | 4x4 fence connection set (re-sliced 2026-12-05) |
| mw_decor8 / mw_decor16 | decor_8x8.png / decor_16x16.png | decals (8 px re-sliced 2026-12-05) |
