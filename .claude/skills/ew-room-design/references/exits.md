# Exits

Source: `Docs/ART_DIRECTION.md` 3. An exit is architecture, not a sprite stuck on a wall. Exits are decided here (position) and built in `ew-env-composition`.

## Anatomy (every exit)
```
[ reward pedestal (Rune_Pedestal) ]    1 tile in front of the gap, reward icon floats 1 tile above
[ path: dirt, leads from the core ]    >= 6 tiles long, width 2-3
[ gap: 3 tiles wide ]                  opening in the tree line / cliff / ruin wall
[ pillar pair: Pillar_Torch x2 ]       one each side (torch lit = warm light, role "exit")
[ lintel/overhead: optional ]          Overhead branches or Stone_Frame
[ lock: root/thorn barrier ]           grows in the gap during combat (Bush_Tall cluster + vfx)
```
| Part | Prop / tile | Note |
|---|---|---|
| Pillars | `Pillar_Torch`, or `Pillar` + `Torch` | Torch gives the warm light; keep 3 tiles apart (gap) |
| Wall segment | Stone wall (C8, south-facing only) | Only exits on the north side can use wall faces; other sides use pillars + tree line/plateau gap |
| Path | dirt terrain `d` | Grass-dirt transitions are free-form (C1); bend it to avoid >6 straight edge tiles |
| Reward pedestal | `Rune_Pedestal` | Not counted as a focal object |
| Lock | `Bush_Tall` x3-5 cluster | Pool-spawned at runtime; layout only marks the position |
| Entry (no lock) | Same gap, plus "no way back" sign: Sign, broken fence, rubble (`Rock_S`) | Entry stays open; mark it visually as the way you came |

## Placement variety
| Rule | Detail |
|---|---|
| Not always N/E/W centred | Offset along the side: choose from thirds (1/6, 1/3, 1/2, 2/3, 5/6 of the side) |
| Side mix | Per biome, rotate: N+E, E+S, W+N, N only, E+W+S; the entry is the opposite or an adjacent side |
| Exit count | 1-3; combat rooms mostly 2; dead-end rooms (Treasure/Shop/Fountain) 1-2 |
| Doors vs shape | Cut exits where the room shape produces a natural alcove; do not cut exits into a perfectly straight edge if the border can be notched |
| South exits | Wall faces cannot be used (C8 south-facing only): use tree-line + plateau gap, pillars |
| East/west exits | Pillars + tree line; wall caps only as top strips |
| Unique per room | No two exits in one room share the same pillar/torch pattern; vary prop mix (one with Pillar_Torch, one with a Ruin_Wall_End stub + Torch) |

## Light and guide
- Every exit has a warm point light (role `exit`, radius 4-5, intensity 0.9-1.1) at the torch.
- The dirt path from the core to the exit is the main guide; the brightest pool in the room belongs to the most rewarding exit (or the focal at hub).
- Exits must be visible from the core at spawn time (no exit hidden behind a plateau) unless it is a secret route.

## Validation
- `doors[]` entries lie on the room edge; each reachable from `markers.spawn` over walkable cells.
- Gap width = 3 (`doors[].width`), pedestal and torches do not block the 3-wide passage.
- Reward marker for each exit icon is placed at the pedestal.
