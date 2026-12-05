---
name: ew-tile-relations
description: EmberWick tile relationship mapping. Use after the tileset catalog changes, before designing or building a room layout, or when asking "which tile can sit next to which", "is this transition possible", "what pieces are missing for grass↔dirt / wall / water". Derives adjacency and transition coverage from verified catalog corners; never assumes relations.
---

# EmberWick: Tile Relations

Input: verified catalog entries (`Assets/_Project/Data/Environment/Catalog/*.catalog.json`, see `ew-tileset-analysis`).
Output: `Assets/_Project/Data/Environment/Catalog/tile-relations.json` + `Docs/Environment/Catalog/RELATIONS.md` (generated, do not hand-edit).

## Model
- **Wang corners:** each ground/overlay/water/elevation-top tile has terrains at NW, NE, SE, SW. Tile B may sit east of tile A when `A.NE == B.NW` and `A.SE == B.SW` (south: `A.SW == B.NW`, `A.SE == B.NE`). Same layer only.
- **Terrain pair coverage:** for two terrains there are 16 corner combinations. A *blob-ready* pair has the 4 edges, 4 outer corners and 4 inner corners (12) plus both pure tiles. Diagonals (A at NW+SE only) are rare; layouts must avoid them unless present.
- **Stacks:** multi-row pieces (cliff faces, wall faces) use `stack.above/below`. A face column is valid only as cap → face_upper → face_lower → ground.
- **Layers:** a transparent `ground_overlay` patch is drawn over an opaque `ground`; relations are checked per layer, and an overlay's `void` corners mean "base layer shows through".

## Steps
1. Run:
   ```
   python .claude/skills/ew-tile-relations/scripts/build_relations.py "2D Top Down RPG/Assets/_Project/Data/Environment/Catalog" Docs/Environment/Catalog/evidence "2D Top Down RPG/Assets/_Project/Data/Environment/Catalog/tile-relations.json" Docs/Environment/Catalog/RELATIONS.md
   ```
2. Fix every item under **Catalog issues** (in the catalog, with evidence), then run again.
3. Read the **coverage** table:
   - Missing combinations become **layout constraints** for `ew-env-composition` (e.g. "no inner corners: a dirt region must be convex", "stone floor needs ≥2-wide strips").
   - Missing pieces that limit quality are added to `Docs/ASSET_REQUESTS.md` with the exact combination (e.g. `grass/dirt: B only NW inner corner`), never improvised.
4. Hand the constraint list to composition. A layout that needs a missing combination is rejected by `ew-visual-qa`.

## Do not
- Do not infer a relation from role names ("edge_n must fit center"): only corners decide.
- Do not change the layout geometry to hide a missing piece silently (the current `FixDiagonals` approach). Report it as a constraint instead.
