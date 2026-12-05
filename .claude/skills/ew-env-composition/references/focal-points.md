# Focal points

Every room has exactly one hero object. QA accepts prefixes: `Focal_`, `CampFire`, `Chest`, `Altar`, `Fountain`, `Statue`, `Stone_Frame` (exit `Rune_Pedestal` does not count).

## Existing focal kinds
| Kind | Rooms | Framing |
|---|---|---|
| CampFire | Combat (dead/low), Event, Hub (lit) | Logs/benches arc; torches optional |
| Stone_Frame | Combat, Elite, Event, Fountain (interim) | Pillar pair + trees at the sides, stone plaza |
| Chest | Treasure, Shop wreck | Plaza 3x3, two torches or two trees |
Missing (asset requests): Altar, Fountain, Statue. Interim: Stone_Frame + Rune_Pedestal on a plaza.

## Placement
- North-centre or off-centre north (x in 35-65% of width), 3-6 tiles inside the northern frame, outside the combat core but visible from it.
- Elite and Boss: north, 4+ tiles from the core's north edge so it does not block the arena.
- Hub: centre of the camp; ring of interactables at radius 4-5.
- Treasure/Shop/Fountain/Event: dead-centre of the room's walking area, symmetric.
- Never place the hero on a path or exit gap.

## Framing (symmetry with variation)
| Element | Rule |
|---|---|
| Pair | 2 pillars or 2 torches or 2 trees at +/-3-4 tiles; make them not identical (one broken `Pillar_Short`, one `Pillar_Torch`) |
| Backdrop | Plateau face or ruin wall behind it (tight, darker) |
| Ground | Stone plaza rectangle 5x3..7x4 under it; dirt path touches the plaza edge |
| Cluster | 1-2 story clusters touch the plaza edge (anchor `focal`) |

## Contrast and light
- Brightest warm pool of the room at the hero: radius 5-7, intensity 1.0-1.2, `#FF9A3C`, role `focal`.
- Background behind the hero is darker; surrounding floor mid-tone; hero outline stays dark (#21110D).
- Optional cool accent behind or beside (green-teal for rot, blue for water/ritual), radius 3-4, intensity 0.5-0.7.
- Warm pool must not wash the combat core: centre of the pool at least 4 tiles from the core edge or an intensity at the lower end.

## Hierarchy test (5-second look at the render)
1. First look: the hero or the lit exit.
2. Second look: the story clusters.
3. Last: border detail.
If the eye lands on a random prop, remove or dim it. If two heroes compete, demote one into a cluster member.

## Boss focal
Landmark, not an interactable: tall ruin pillars (Pillar x2-4) around the arena's north, scorched/mossy Stump ring; light dramatic: dim ambient, 2 strong warm pools at the pillars + cool rim light.
