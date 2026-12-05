# Combat space

Units are tiles (16 px). Hero is ~2.25 tiles tall; dash covers roughly 3-4 tiles. Numbers below are design defaults; changing core minimums is an art-direction decision (`art-rules.json`).

## Combat core
| Item | Rule |
|---|---|
| Size | >= 10 wide x 7 tall (either orientation); Elite/Boss prefer 12x8 / 16x11 |
| Position | Centred on the room's long axis, shifted toward the entry-to-exit line, not necessarily the geometric centre |
| Floor | Grass or dirt or stone plaza: calm, mid-tone, few decals (decal density in core <= 1/3 of edge density) |
| Forbidden inside | Colliding props, walls, water, plateau, Pit, trees, tall bush |
| Allowed inside | Non-colliding decals, a dirt path crossing, 1-2 cover pieces |
| Readability | Enemy telegraphs (ground rings, r 1.8-3.0) must be visible: no dark or busy tiles in the core |

## Cover (1-2 pieces)
| Cover | Use | Notes |
|---|---|---|
| Rock_M / Rock_L | Blocks projectiles, hides hero from Kemik Atici | Place off-centre, ~3 tiles from the core edge |
| Log_Long / Log_Moss | Lane divider, 3 tiles wide | Parallel to the main sightline, never across the exit lane |
| Stump_A/B, Pillar_Short | Small pocket cover | Pair with a story cluster at the border instead if not needed |
Rule: cover must leave >= 3 free tiles around it for dashing. Never place cover on a spawn point or on the entry-exit line.

## Enemy spawn rings
```
spawn point P (player)  ->  ring R = 6-9 tiles
enemy spawn points: on walkable floor, at 6-9 tiles from P,
                    spread over >= 2 quadrants, >= 3 tiles from each other,
                    >= 2 tiles from walls/plateau face, never on exit cells
```
| Role (GDD 8.1) | Spawn guidance |
|---|---|
| Kara Kurt (melee rusher) | Ring front side, 6-8 tiles; a clear run-up lane |
| Kemik Atici (ranged, keeps 6 u) | Far arc 8-9 tiles, behind some cover, with a long sightline to the core |
| Tas Golem (tank) | Nearest edge of the ring (6), slow, give it a flank path |
| Alev Kafatasi (exploder) | Side arcs; keep an escape lane open behind the player |
| Cadi Hekim (summoner) | Far corner 9 tiles, near a story cluster to make it a "lair" |
| Fare (minion) | Spawned by summoner: need walkable ground near the summoner |
| Yaban Domuzu (elit charger) | Opposite side from entry, a straight 7-tile charge lane |
Wave 2 uses different spawn points than wave 1 (other quadrants) so the player moves.

## Sightlines
- Keep at least one open lane of >= 9 tiles through the core (ranged enemy lane).
- Keep an open lane from spawn to each exit (also the visual guide: path + light).
- Block the sightline deliberately only with the 1-2 cover pieces.
- Trees/plateaus at the border are opaque to the eye but not to gameplay: the player can read the room edge from the core.

## Hazards
| Hazard | Rule |
|---|---|
| Pit | Outside the core, border ring only, max 2 per room, 2-tile walkable margin |
| Water | Convex pond >= 2x2 (C5), at the border or a corner; never splits the core |
| Thorns / root barrier | Only as exit lock (see `exits.md`) |
| Toxic spore decals | Visual only unless the hazard system adds damage; keep out of the core |

## Flow
```mermaid
flowchart LR
  E[Entry] --> C[Core fight] --> R[Reward appears] --> X[Exit choice]
```
- Entry opens into the core's edge (not into a corner trap).
- After the clear, the reward appears at its marker and the path to exits is lit.
- Backtracking distance entry -> farthest exit <= ~1.6x the room diagonal.

## Quick size guide
| Room | Interior (tiles) | Core |
|---|---|---|
| Combat small | 24 x 16 | 10x7 |
| Combat large | 29 x 17 | 12x8 |
| Elite | 29 x 19 | 12x8 |
| Boss | 29 x 21 or bigger | 16x11 |
| Treasure / Shop / Fountain / Event | 20-23 x 14-15 | no combat core; keep a 10x7 walking area |
