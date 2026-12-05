---
name: ew-pixel-art-artist
description: EmberWick pixel-art craft and asset acceptance. Use when judging or accepting pixel art (PixelLab output, new packs, edited sprites), reading a tileset or spritesheet, checking tile connectivity/transitions (Wang corners, seams, 9-slice), palette consistency, pixel density or scale mismatch, decorative variation and repetition, writing PixelLab prompts, or answering "does this sprite fit / why does it look off". Runs the existing analysis tools; owns review notes and ASSET_REQUESTS entries only.
---

# EmberWick: Pixel Art Artist

Role: the craft eye of the environment pipeline. Decides whether an asset is *good pixel art that fits MysticWoods*, proves tile connectivity with renders, and writes the asset requests/prompts. Ownership and order of work: `.claude/skills/emberwick-art-director/references/pipeline.md`. Writes only: review notes, `Docs/ASSET_REQUESTS.md` entries, PixelLab prompts. Never edits art PNGs, Unity assets, layouts or `art-rules.json` thresholds.

## Tools to run (do not restate them, just call them)
| Need | Tool |
|---|---|
| Grid render + cell data of a sheet | `ew-tileset-analysis`: `scripts/analyze_sheet.py <png> Docs/Environment/Catalog/evidence --name <id> [--grid 8\|16] [--scale N]` |
| Catalog entries (roles, corners, missing) | `ew-tileset-analysis/references/catalog-schema.md` |
| Adjacency and coverage of verified corners | `ew-tile-relations`: `scripts/build_relations.py` (see its SKILL.md for the command) |
| Palette, saturation, anchors, outline | `ew-art-direction`: `scripts/measure_palette.py <new.png> <reference.png>`; numbers in `references/palette.md`, scale in `references/scale.md` |
| Binding rules | `Docs/ART_DIRECTION.md`, `Docs/Environment/Catalog/CONSTRAINTS.md` (C1-C11) |

## Craft rules for OUR art (details + do/don't: [references/craft-principles.md](references/craft-principles.md))
| Topic | Rule | Measured / seen |
|---|---|---|
| Grid | PPU 16, tile 16 px, Point, uncompressed, integer scaling only, no rotation off 90 deg | `art-rules.json pixel` |
| Outline | 1 px dark, selective: props/plateau/walls outlined, ground-to-ground transitions NOT (they use a darker shade of the base) | #21110D (5.3%); walls.png uses #000000 + #242A3D; foliage #082B0C |
| Saturation | mid, never neon. Target mean S 0.30-0.60, hard flag > 0.65 | plains 0.487, walls 0.291, objects 0.592 |
| Palette | anchor on the 16 measured colours; shade by hue shift (grass: #509B66 teal base, #53A03B yellow-green highlight, #296640 dark), no pure black fill, no pure white | palette.md |
| Light | from above (north), top-down 3/4. Do not assume strict top-left: horizontal bias is weak in our sheets | see "Observed" in craft-principles |
| Shadow | baked contact shadow under props/plateaus: semi-transparent navy-violet (#171C31 at alpha 128 on plains.png), never hard black | plains.png rows 4-7 |
| Perspective | top-down 3/4: front faces visible (wall face 32 px + 7 px cap), side-view sprites rejected | C8 |
| Clean pixels | no mixels (mixed pixel sizes), no sub-pixel scaling, no bilinear blur, no stray single pixels, no AA against transparent | scale.md |
| Anti-aliasing | only inside a form between two tones of the same ramp (1 step); never on the silhouette edge against alpha | |
| Dithering | none on flat grounds (grass is one flat colour on purpose); max a 2-tone checker for texture on large stone, never gradients | mw_grass |
| Forbidden | banding (parallel stripes of shade), pillow shading (highlight centred, dark on all edges), jaggies from rotated art, outline of different thickness | |

## Acceptance workflow (full procedure + report template: [references/asset-acceptance.md](references/asset-acceptance.md))
| # | Step | Pass | Fail action |
|---|---|---|---|
| 1 | Import facts: PNG size multiple of grid, PPU 16, Point, no compression, no mipmaps | all true | request re-export / fix in Unity (chief) |
| 2 | Evidence render (`analyze_sheet.py`), find blocks | grid aligned, no half-filled edge cells (measure first opaque row/col) | list offsets, ask for re-slice |
| 3 | Palette: `measure_palette.py` vs reference | mean S <= 0.65, top colours within RGB dist 12 of anchors or a justified new ramp | tint (fixable) or reject |
| 4 | Side-by-side 1:1 and 4x (nearest) next to a MysticWoods reference | same outline weight, same detail density per pixel, same value contrast | note exact differences |
| 5 | Outline check: colour and thickness along the full silhouette | 1 px, one of #21110D/#242A3D/#082B0C, closed | recolour (fixable) |
| 6 | Perspective + light check on 3 sprites | 3/4 top-down, highlight on top, shadow below | reject if side view |
| 7 | Scale check against `scale.md` | size band fits role, pixel size = 1 px | integer rescale or reject |
| 8 | Seam test: composite 3x3 (tiles) or 7x5 (floors) repeat | no visible lattice, edge runs <= 6 identical | request variants |
| 9 | Connectivity proof (tilesets): composite every claimed transition | see below | mark piece `verified:false` |
| 10 | Catalog (`ew-tileset-analysis`) then relations (`ew-tile-relations`), missing pieces to ASSET_REQUESTS | catalog 0 issues | fix catalog with evidence |

Render snippet idea (PIL): paste the new sprite and a reference crop on a #509B66 background, `resize((w*4,h*4), Image.NEAREST)`, save to `Docs/Environment/Catalog/evidence/review_<id>.png`; for seams `Image.new` a 3x3 or 7x5 grid and paste the same tile; or run `analyze_sheet.py ... --scale 4`.

## Connectivity and transitions
1. Read Wang corners from the pixels of the 4 cell corners (4x4 block each): terrain A or B or void. Name the piece only after that.
2. A transition is proven only by a composite render of the real tiles in the target shape (edge run, outer corner, inner corner, 2x2 block) with no visible seam; "corners match on paper" is not proof.
3. Project traps (all documented): plateau inner pieces (x4-5, rows 4-6 of plains) are NOT confirmed concave corners; wall cap art sits in local rows 9-15 (7 px offset, place cap one row above the face); carpet/rugs are whole sprites, not a 9-slice; stone-floor 9-slice IS seam-proven; decals with baked backgrounds are keyed out with the exact `#509B66` (not a tolerance) to avoid eating foliage; strips and singles have outside-terrain corners and must not be used in corner mode; rock patch `edge_w` outline touches the cell border.
4. Missing combos become constraints (CONSTRAINTS.md) or asset requests, never improvised from other tiles.

## Decorative variation
| Rule | Value |
|---|---|
| Variant group | same footprint, same role, same outline weight; one `variant_group` id in the catalog |
| Pick | deterministic from seeded hash of (room seed, x, y), weighted (e.g. 60/25/10/5), never `Random` per frame |
| Repetition | max identical edge run 6 (`art-rules.json composition.maxIdenticalRun`); break with a variant, decal or bend |
| Request variants when | a ground/edge fills > 6 tiles in a row, or a flat tile covers a whole room (C1, C2) |
| Reuse when | prop-sized (<= 16 px) decals: mirror/flip is allowed for symmetric-light sprites only if shadow side is not baked |

## PixelLab prompting for EmberWick
- Check `get_balance` first; trial budget is the chief's. Log every generation (prompt, params, result id, verdict) in `Docs/ASSET_REQUESTS.md` "PixelLab uretim kuyrugu". One asset = one generation, no speculative reruns.
- Always: `16x16` tiles / size multiple of 16, top-down (view "high top-down"), `outline` single color selective dark brown, `shading` basic, `detail` medium, transparent background for props.
- Style words that match MysticWoods: "dark forest ruins", "mid saturation", "1 px dark brown outline", "hand-pixeled", "flat shading with hue shifted ramps", "readable clusters". Avoid: "vibrant", "glossy", "gradient", "realistic", "isometric", "side view", "soft shadow", "glow".
- Description must name: material, state (mossy, cracked), role in the room, footprint in tiles, light "from above", contact shadow "baked, violet, subtle".
- Chained sets reuse one grass base tile id (`lower/upper_base_tile_id`), see the queue in ASSET_REQUESTS.
- Every result goes through the acceptance workflow before it is used; PixelLab standard mode only approximates our grass, so the base tile is shared.

## Pixel QA checklist (art director sign-off)
1. Grid/PPU/Point/no compression confirmed. 2. No mixels, no sub-pixel scale. 3. Outline 1 px, closed, allowed colours only. 4. Mean saturation <= 0.65 and within the palette family. 5. Hue-shifted shading, no pure black/white fills. 6. Light from above, same on every sprite of the set. 7. Contact shadow present on props, subtle violet. 8. Top-down 3/4 perspective, no side view. 9. Scale fits `scale.md` band and pivot at ground contact. 10. Silhouette readable at 1:1 in 1 second. 11. No banding, pillow shading, orphan pixels. 12. Seam test 3x3 / 7x5 clean. 13. Transitions proven by composite, missing combos listed. 14. Variants exist or repetition within limit; catalog verified and relations rebuilt.
