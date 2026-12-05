---
name: ew-visual-qa
description: EmberWick visual quality assurance for rooms and environments. Use after building or changing any room/level/Hub layout, after tileset or art-rules changes, before calling a room "done", or when asked "is this room good / does it pass / show before-after". Runs automated composition, lighting, sorting and catalog checks against art-rules.json, renders baselines, and walks the manual checklist with screenshots.
---

# EmberWick: Visual QA

A room is done only when it passes this skill. QA never edits rooms; it reports, and the composition/implementation skills fix.

## 1. Automated checks (Unity, chief session only)
Run the menu **Tools/QA/Run Visual QA (Forest Rooms)** (Unity MCP `execute_menu_item`). It:
- opens each room prefab in a preview scene (read-only),
- extracts tile grids, free/walkable cells, exits, decoration points, lights and the catalog lookup (`VisualQaRunner`),
- scores each room with `QaScorer` against `Assets/_Project/Data/Environment/Catalog/art-rules.json`,
- writes `Docs/QA/visual-qa-report.md|json` and baseline renders `Docs/QA/RoomBaselines/<Room>.png`.

| Rule id | What it checks | Severity |
|---|---|---|
| composition.combat_core | largest free rectangle ≥ 10x7 (either orientation) | Fail |
| composition.focal | a focal object exists (name prefixes in rules) | Fail |
| layout.exits_reachable | every door socket reachable from spawn | Fail |
| sorting.layer | tilemaps on their allowed sorting layers | Fail |
| composition.identical_run | identical tile repeated in a straight line on non-fill layers | Warning |
| composition.density_gradient | decoration denser at the edges than in the combat core | Warning |
| composition.scatter_grid / scatter_noise | nearest-neighbour CV: too regular (grid) or too even (salt-and-pepper) | Warning |
| lighting.global / point_count / warm | global intensity window, light count, warm sources | Warning |
| catalog.uncataloged | tilemap sprites not in the verified catalog | Warning |
| sorting.prop_layer | prop sorting layer | Warning |

Score = 100 − 15·Fail − 5·Warning. **Gate: no Fail and score ≥ 80** for a room to ship (rooms below stay in the backlog with their findings).

## 2. Visual review (always, numbers are not enough)
1. View the baseline render of each changed room next to its previous baseline (git history of `Docs/QA/RoomBaselines/`).
2. Take an in-game screenshot at gameplay zoom (Unity MCP `manage_camera` screenshot; player at spawn and at the focal point).
3. Walk the checklist in `references/checklist.md`; write the result in the report under the room.

## 3. Reporting
- Before/after table per room: score, fails, warnings, and the two images.
- Every Fail gets an owner skill: composition (layout), tilemap-impl (sorting, layers), art-direction (rules), tileset-analysis (catalog).
- Changing a threshold in `art-rules.json` is an art-direction decision, never a way to make a room pass.

## Testing the QA itself
Pure metrics and scorer live in `Scripts/Editor/Environment/VisualQa/` (`QaMetrics`, `QaScorer`) with EditMode tests in `Tests/EditMode/ArtPipeline/`. Run EditMode tests after changing them.
