# Density gradients

Goal: calm core, rich edges, concentrated hero area. QA: edge/core decoration density >= 1.5 (`minEdgeToCoreDensity`), scatter CV 0.3-1.2.

## Zones (distance measured from the combat core rectangle)
| Zone | Where | Decals per 100 cells (decal16 + decal8) | Prop density | Rules |
|---|---|---|---|---|
| Core | inside `zones.combatCore` | 2-4 (flat grass tufts, dirt stains only) | 0 colliders, <= 2 cover | Non-colliding, low contrast, no flowers (distracts telegraphs) |
| Core margin | 1-3 tiles around the core | 5-8 | cover only | Tufts, small flowers, rocks as `decal8` |
| Mid ring | 3-6 tiles from the core | 8-14 | clusters (story), 1 per ~30 cells | Clump decals around clusters |
| Edge | within the frame, up to 3 tiles from the border | 14-22 | bushes, rocks, trees (silhouette) | Dense, clumped, irregular |
| Focal area | radius 4-5 around the hero | 12-18 (stone cracks, moss, flowers) | cluster props, pillars | Highest narrative density |
| Paths / plaza | dirt path, stone plaza | 1-3 (sparse, C10) | none on the path | Keep clear: readable route |
Target edge/core ratio >= 2.5 (rule min 1.5).

## Clumping, not sprinkling
- Place decals as clumps of 3-7 within 1-2 tiles, then 3+ tiles of calm. 1-3 clumps per cluster of props, 4-8 along the border.
- Mix: mostly grass tufts (ew_decal8), some flowers, rare dirt stains; mushrooms only near rot/spore stories, at the base of Log_Moss/Stump/bush.
- Same decal id may not repeat > 3 times within a clump; no two clumps with identical id order.
- Never lay decals on a lattice (equal spacing) and never one single decal per cell row.

## Variation without randomness
- Use hash-based picks (x,y) weighted from the catalog's variants; write the chosen id explicitly in the layout (the file is the truth).
- Alternate flips and ids; avoid `maxIdenticalRun` 6 on edges/transitions.

## Prop density by zone
| Zone | Rule |
|---|---|
| Frame (outer 2-3 tiles) | Continuous silhouette with 1-2 gaps for story/rocks; trees of 3+ types |
| Mid ring | Clusters 4+ tiles apart; between them calm floor (>= 40% empty) |
| Core | Empty |
| Exits | Free gap, pedestal, pillars only |

## Self-check
1. Squint at the render: bright/dense edges and focal, dark-calm centre.
2. Count decals inside the core vs. an equal-area strip at the border: ratio >= 2.5.
3. `--validate` density and scatter warnings must be addressed (CV 0.3-1.2).
