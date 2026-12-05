# Room types

Source: `Docs/GDD.md` 2.3. Frequencies are Region 1. The "Focal" column must satisfy the QA prefix list (`Focal_`, `CampFire`, `Chest`, `Altar`, `Fountain`, `Statue`, `Stone_Frame`).

| Type | Size | Core | Exits | Focal | Reward position |
|---|---|---|---|---|---|
| Combat (50%) | 24x16 or 29x17 | 10x7 or 12x8 | 1-3, vary | Stone_Frame, CampFire (dead/lit), big Log cluster | Spawns at the core edge nearest the exits, lifts 0.6 s |
| Elite (10%, room 3+) | 29x19 | 12x8, boss-lite | 1-2 | Stone_Frame with Pillar_Torch pair | Rune_Pedestal near the main exit |
| Treasure (10%) | 20x14 | none (walking area) | 1-2 | Chest on a stone plaza | The chest itself, north-centre, framed |
| Shop (8%) | 22x14 | none | 1-2 | Table + vendor spot | 3 item pedestals + 1 reroll in a row at the north wall |
| Fountain (8%) | 20x14 | none | 1-2 | Fountain (asset request; interim Stone_Frame + Pit-like basin or Rune_Pedestal on a plaza) | The fountain; heal feedback |
| Event (10%) | 22x15 | none | 1-2 | Rune_Pedestal / Stone_Frame, Sign | Choice pedestals (2) side by side |
| Boss (region end) | 29x21+ | 16x11 | 1 (forward) + entry | Large landmark framing the arena (Pillar pair, stone plaza) | Appears at the arena centre or the exit |
| Start / Hub | 26x18 | none (no combat) | N exit "Zindana In" | CampFire (lit) | Interactables (altar, weapon rack) on a ring |

## Rules per type
### Combat
- 2-3 waves. Core + 2 spawn rings; 1-2 cover. 1-3 exits with reward icons (card, gold, heal, shop, event, elite).
- Variant knobs: open field / pillared ruin / pond edge / corridor-ish (long axis). Do not repeat the same knob twice in a run.
### Elite
- One elite + 3-5 adds; max 6 at once. Longer straight lane for the charger (7+ tiles). More light (3-4 pools) and a visible dominant landmark: tells the player something stronger is here.
- Exit lock same as Combat; reward pedestal for the rare boon.
### Treasure
- No enemies (or trapped chest variant with a Pit ring). The chest sits on a stone plaza (>= 3x3 rectangle, C6) in a framed alcove. Path from the entry leads to it; an obvious "approach" lane of 6+ tiles builds anticipation.
### Shop
- Calm, warm, safe: no hazards; table and pedestals in a line at the north, plaza (stone or red carpet interior only, C7). Torches on both sides. Keep the entry lane clear.
### Fountain
- Symmetry around the fountain; plaza rectangle; benches/ pillars at the sides; quiet light (cool-warm mix). A quiet room is the pacing reward: low prop count in the centre.
### Event
- Two or three pedestals / interactables in a semicircle 4-6 tiles from entry; a sign or ritual cluster explaining the choice; a slightly unsettling light (one cool accent).
### Boss
- Arena core 16x11 minimum with a ring path of >= 3 tiles around it; no cover that blocks Grumhal's charge paths (see GDD 9.1); landmark framing north; entry south; the forward exit hidden until the clear. Light: dramatic, dim ambient, 2 strong warm pools + cool rim.
### Start / Hub
- Non-combat. CampFire is the heart. Fences (C9) define the camp, interactables ring the fire, the dungeon gate is the architectural exit (two towers + lintel). Fireflies guide toward the gate.

## Variety budget (per biome)
- At least 2 variants per type; combat rooms need >= 4 distinct shapes (square, wide, L-free long, pond-corner).
- Exits: no more than 2 consecutive rooms may use the same exit sides.
