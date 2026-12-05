---
name: ew-env-composition
description: EmberWick layered room composition. Use when turning a room brief (ew-room-design) and a story (ew-env-storytelling) into a room layout file (*.layout.json), when placing terrain, elevation, paths, plazas, framing, prop clusters, decals and lights, when previewing/validating a layout with render_layout.py, or when a room looks flat, random or unframed. Obeys the tile constraints C1-C11.
---

# EmberWick: Environment Composition

Output: one `Data/Environment/Layouts/Forest/<Room>.layout.json` (format: `references/layout-format.md`, do not change). Inputs: room brief, story, `Docs/Environment/Catalog/CONSTRAINTS.md`, `art-rules.json`, `Docs/ART_DIRECTION.md`.

## Hard rule
**Never random placement.** Every object has a reason (path, frame, cluster, light, focal). Variation exists only as deterministic variant picks (hash of x,y, weights; see layout-format rule 3). No `Random`, no jitter, no shuffle. If you cannot say why an object is there, delete it.

## Workflow
| # | Step | Output | Key numbers |
|---|---|---|---|
| 1 | **Block-out** | `size`, `terrainRows` shape, `elevationRows`, water | Border 8 cells padding (builder) but visible frame >= 3 tiles; plateaus convex rectangles >= 3x3 (C4); ponds >= 2x2 (C5) |
| 2 | **Floor narrative** | dirt paths to every exit; `overlayRows` stone plaza at the focal | Path width 2-3, >= 6 tiles; plaza rectangle >= 3x3 (C6); no straight dirt edge > 6 tiles (C1) |
| 3 | **Framing** | trees/plateaus/rocks at the border, walls on the north, foreground | `references/layering.md` |
| 4 | **Clusters** | props from the story, hero at `zones.focal` | 3-5 props per cluster, anchors on border |
| 5 | **Decals** | density gradient | `references/density-gradients.md` |
| 6 | **Light plan** | `lights[]` | focal warm pool, exit lights, 2-4 warm + 1-2 cool accents; see below |
| 7 | **Render** | `python .claude/skills/ew-env-composition/scripts/render_layout.py <layout> --grid --validate` | Look at the PNG, fix errors, iterate until clean |
| 8 | **Visual QA** | hand over to `ew-visual-qa` | no Fail, score >= 80 |

Iterate 7 -> 1-6 at least twice. Do not stop at "validates": look at it as a player (hero 2.25 tiles tall, screen about 30x17 tiles).

## Constraints C1-C11, composition consequences
| C | Consequence for composition |
|---|---|
| C1 grass<->dirt | Free shapes; bend paths; break straight edges > 6 with decals/rocks |
| C2 one grass tile | Use decals and the tone/dirt patches to avoid flat green; never leave a large undecorated field outside the core |
| C3 rock patch | Convex blobs only, as border fill, not walkable floor |
| C4 plateau | Convex rectangles/blobs, cliff face south only, 1 tile high, not walkable: use as framing at N and sides; a plateau's south face reads as the back wall of the room |
| C5 water | Ponds >= 2x2, no diagonal checkerboard, north shore has the bank face; lilies at shores only |
| C6 stone plaza | Rectangles >= 2x2 or 1-wide strips; no L-shape; plaza under the focal object |
| C7 carpet | Interiors only (Shop, Hub tent) |
| C8 walls | South-facing only: north side of the room / ruin rows; max 5 middle tiles then a pillar/stub/gap; E/W/N walls are cap strips only |
| C9 fences | Free networks; Hub, camp, graveyard borders, soft path guidance |
| C10 decals | Transparent overlays on any floor; sparse on dirt/stone (dark green edge) |
| C11 diagonals | Only grass<->dirt; every other material meets in straight edges; separate X and Y by >= 1 grass cell |
Missing and not to be improvised: walkable stairs, tall cliffs, E/W/S wall faces, L-plazas, rivers (ASSET_REQUESTS).

## Lights (art-rules.json: global 0.75-0.85, 2-6 point lights, >= 2 warm with hue 0.02-0.12)
| Role | Count | Colour | Radius | Intensity |
|---|---|---|---|---|
| focal | 1 | warm #FF9A3C | 5-7 | 1.0-1.2 |
| exit | 1 per exit | warm #FFB45A | 4-5 | 0.9-1.1 |
| accent warm | 0-2 | #FF8C2E | 3-4 | 0.7-0.9 |
| accent cool | 1-2 | green-teal #4FA38A or blue #5A8CC8 | 3-5 | 0.5-0.7 |
Total point lights 3-6; at least 2 warm; dark corners stay dark (no pool in the core centre, place pools at its edges).

## Final checklist
- [ ] `render_layout.py ... --grid --validate` has 0 errors; warnings reviewed
- [ ] Combat core >= 10x7 free; exits reachable
- [ ] Frame >= 3 tiles, irregular inner edge, >= 1 height step
- [ ] Focal exists, framed, lit
- [ ] Clusters from the story, none in the core, no grid or even sprinkling
- [ ] Decal density edge/core >= 1.5 (target 2-3)
- [ ] 3-6 lights, >= 2 warm, global 0.75-0.85
- [ ] Notes list constraints applied and asset gaps

## References
- `references/layout-format.md` contract (read only)
- `references/layering.md` layer order, frame sizes, foreground
- `references/density-gradients.md` decal and prop density per zone
- `references/focal-points.md` hero object framing and light
- Related: `ew-room-design`, `ew-env-storytelling`, `ew-tile-relations`, `ew-art-direction`, `ew-visual-qa`
