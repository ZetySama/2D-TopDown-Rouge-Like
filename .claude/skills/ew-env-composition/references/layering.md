# Layering

Build the room from the back to the front. Each layer answers one question.

## Layer order
| # | Layer | Layout field | Question |
|---|---|---|---|
| 1 | Terrain | `terrainRows` | Where do grass, dirt, rock, water lie? |
| 2 | Elevation | `elevationRows` (`p`) | Where is the high ground (framing only)? |
| 3 | Floor overlay | `overlayRows` (`s`, `k`) | Where is the formal floor (plaza)? |
| 4 | Walls | `walls[]` | Where does man-made architecture stand (north only)? |
| 5 | Props | `props[]` | What stands on the floor (clusters, hero, border trees)? |
| 6 | Decals | `decals[]` | What small detail makes the floor readable? |
| 7 | Lights | `lights[]` | Where does the eye go? |
| 8 | Foreground | Overhead (props in `group: "overhead"`) | What passes in front of the hero for depth? |
Sorting follows `art-rules.json` (Ground, GroundDetail, Decor, Walls, Overhead; props on Entities; y-sort).

## Border / frame
| Zone | Thickness | Content |
|---|---|---|
| Outer rim (back) | 3-5 tiles beyond the playable edge | Dense Tree_A..D (never 3 identical neighbours), Bush, Rock_L; mostly dark |
| Mid frame | 2-3 tiles | Plateaus (south face), rocks, bush clumps, pond; inner edge irregular (notches 1-3 tiles deep every 4-6 tiles) |
| Inner edge | 1 tile | Soft transition: bush, rock, dirt patch, decals (never a straight line > 6) |
| North side | 3-4 tiles | Highest: plateau row + ruin wall segments (face looks into the room) |
| South side | 2-3 tiles | Lower: tree line and bushes, foreground branches |
| E/W sides | 2-3 tiles | Tree line + rocks; plateau edges allowed, wall caps only |
Heights: back (N) high, front (S) low; at least one plateau per room (framing, not walkable).

## Exit gaps
Cut a 3-wide gap through the frame; the path enters from the core; pillars + torches on both sides (see `ew-room-design/references/exits.md`). Keep the gap row free of props and decals with collision.

## Floor narrative order
1. Grass base everywhere.
2. Dirt paths: from spawn/core edge to each exit; one secondary path to the hero cluster (optional).
3. Stone plaza at the focal (rectangle >= 3x3, typically 5x3 to 7x4); path touches the plaza edge.
4. Decals on top (see density gradient).
5. Paths carry slight bends (offset 1-2 tiles every 6-8 tiles) with deterministic variant picks.

## Walls (C8)
- North row only; each segment length 2..5 middle tiles; between segments a pillar/Ruin_Wall_End/gap of 1-3 tiles.
- Walls are architecture: plaza behind the focal, exit pillars. Do not build wall rooms in the core.
- Wall faces cast a shadow band: keep decals and bushes off the 2 face rows.

## Foreground (Overhead)
- Branches/arches at the room edge, 1-3 pieces per side at most, never within 3 tiles of the core.
- Must not hide exits or enemies spawn points. Overhead fade handles the hero passing under.
- Foreground is mostly dark, low contrast: it frames, it does not distract.

## Do not
- Do not reshape the room to hide tile gaps (the old `FixDiagonals`): fix with a straight edge.
- Do not put props on walls or stairs that do not exist.
- Do not use plateaus as reachable platforms.
