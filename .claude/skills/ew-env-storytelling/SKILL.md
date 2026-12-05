---
name: ew-env-storytelling
description: EmberWick environmental storytelling for rooms. Use after the room brief exists and before composing the layout, when deciding what a room is ABOUT, which hero (focal) object it has, which 2-4 prop clusters tell its story, or when auditing a room whose props feel random or repeated. Maps story clusters to prop prefabs that really exist in Prefabs/Props and to the Curukorman lore.
---

# EmberWick: Environmental Storytelling

Every room tells one small story, readable in 3 seconds without text. Props are not decoration sprinkled around: each has a reason. Lore: `Docs/GDD.md` 1.2-1.3 (Curukorman: former woodcutter forest, roots descending to the dungeon, mushrooms, spores, fireflies guiding the Ember Wanderer). Style limits: `Docs/ART_DIRECTION.md` 2.

## Inputs / outputs
| In | Out |
|---|---|
| Room brief (`ew-room-design`): type, size, core, exits, focal slot | `story` paragraph + hero object + 2-4 clusters, each with kinds and anchor (goes into the layout's `story`, `props[].group`, `zones.focal`) |

## Workflow
1. Pick ONE story (see `references/story-clusters.md` and `references/biome-curukorman.md`). Write it in 2-3 sentences: who was here, what happened, what is left.
2. Choose the **hero object** (focal): the thing the story is about. One per room, north/off-centre, framed.
3. Choose 2-4 **clusters** (3-5 props each) that are facets of the story: the scene (hero), the cause, the aftermath, the warning.
4. Give each cluster an anchor: `wall` (leans on a wall/tree line), `corner`, `focal` (around the hero), `path` (beside a path, never on it).
5. Check against the rules below and the repetition limits.
6. Output the template.

## Rules
| Rule | Detail |
|---|---|
| One story per room | Clusters must agree (a wolf den and a woodcutter camp in one room needs a causal link: "the wolves drove the woodcutters out") |
| Cluster size | 3-5 props, tight (within ~3 tiles), with at least 1 large + 1 medium + 1-3 small pieces |
| Anchors | Clusters lean on walls, corners, plateau faces, tree lines, ponds. Never in the combat core. Max 2 cover pieces in the core are tactical, not story |
| Not a grid | No equal spacing, no rows of same kind; use triangle / arc / clump with gaps of 3+ tiles between clusters |
| Not even sprinkling | Between clusters leave calm floor; density gradient is handled in `ew-env-composition` |
| Reason to exist | Every prop answers "why is it here?" through a neighbour (barrel next to campfire, bones next to a den) |
| Flip, not rotate | Use `flip` on props for variation; deterministic variant picks only |
| Prefer the focal to dominate | Hero object visibly larger or lit; clusters around it support, they do not compete |
| Repetition | See limits below |

## Repetition limits (across a run / biome)
- Same story id: max 1 per run, max 2 per biome across all rooms.
- Same hero object kind in two consecutive rooms: no.
- A cluster recipe (same kinds and arrangement) may appear in <= 30% of a biome's rooms; mirror (flip) and swap one member to vary.
- Same exit-pillar pattern is not a story cluster: it is architecture, vary it in `ew-room-design/references/exits.md`.

## Template (copy to the layout notes)
```
STORY
id:      <story id from story-clusters.md>
story:   <2-3 sentences: who, what happened, what remains>
hero:    kind=<prefab>, at=[x,y], framing=<pillars | trees | torches>
clusters:
  - name: <short>   anchor: wall|corner|focal|path   at: [x,y] (center)   facet: scene|cause|aftermath|warning
    props: [<Kind xN>, ...]       # 3-5, existing prefabs only
    why:   <one line reason>
  - ...
rules check: not in core | no grid | repetition ok | clusters agree
asset gaps: <missing props, e.g. mushroom prop, axe> -> Docs/ASSET_REQUESTS.md
```

## References
- `references/story-clusters.md` catalogue of stories, prop kinds, anchors
- `references/biome-curukorman.md` palette of motifs, lore hooks, light mood, prop budget for the biome
- Related: `ew-room-design` (brief in), `ew-env-composition` (placement), `ew-visual-qa`
