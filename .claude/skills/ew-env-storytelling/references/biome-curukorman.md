# Biome: Curukorman (Region 1)

Source: `Docs/GDD.md` 1.3, `Docs/ART_DIRECTION.md` 4, `Docs/Environment/Catalog/CONSTRAINTS.md`.

## Motifs (what the forest is about)
| Motif | Meaning | How to show it with existing assets |
|---|---|---|
| Woodcutters' forest | Humans lived and worked here | Stumps, logs, crates, barrels, benches, signs |
| Roots going down | The forest feeds the dungeon | Pit near the border, Rock_L rings, Bush_Tall overgrowth, mushroom decals |
| Rot and spores | Everything softens and decays | Log_Moss, mushroom decals, dark ground patches, Bush_Tall, green-cool accent light |
| Ruins | Old Asmor stonework swallowed by the forest | Pillar / Pillar_Short (torch variants), Ruin_Wall(_End), Stone_Frame, stone plaza |
| Fireflies | Guides that the dungeon lord could not extinguish | Warm-gold particles/lights near exits and the focal; never in the core centre |
| Danger from the wild | Wolves, witches | Bones, Skull, Grave, Rune_Pedestal |

## Mood
- Global light dim (0.75-0.85), sunset warmth; warm pools orange (hue 0.02-0.12), 1-2 cool accents (green-teal #3A6B5A-ish, cool blue) for rot/spore/water.
- Palette anchors from `art-rules.json`: forest green #347B2C/#509B66, brown #755338/#9D7658, stone grey #677598/#8F9AB0, outline #21110D, accent warm #BC4952/orange light. Slightly desaturated (mean saturation <= 0.65).

## Prop budget (per room)
| Item | Count |
|---|---|
| Hero | 1 |
| Clusters | 2-4 of 3-5 props = 8-16 story props |
| Border trees (Tree_A..D) | in framing, not budgeted as story: reuse the 4 types with flips, never 3 of the same in a row |
| Bushes / rocks as filler | 6-10, as part of border silhouette |
| Torches/pillars with light | 2-4 (exits + focal) |
| Total colliding props in the core | <= 2 |

## Tone per room type
| Type | Story hints |
|---|---|
| Combat | woodcutter_camp, wolf_den, fallen_giant, hunter_post, spore_garden |
| Elite | collapsed_shrine, ritual_circle, root_vault, wolf_den (alpha) |
| Treasure | fireflies_glade, merchant_wreck, flooded_graveyard (sunken chest) |
| Shop | merchant_wreck (a trader who set up in the ruins), a camp lit warmly |
| Fountain | fireflies_glade with a plaza; ruin pillars; quiet |
| Event | ritual_circle, collapsed_shrine, flooded_graveyard (a choice at an altar) |
| Boss | root_vault: the oldest roots, Grumhal's arena ringed with bark-like rocks and scorched stumps |
| Hub | camp_hub |

## Do / don't
- Do: let one thing be obviously wrong (a wolf's skull on a pedestal, a lit torch in an abandoned camp).
- Do: let vegetation overtake man-made props (Bush_Tall near crates).
- Don't: put the same Grave group in two combat rooms in a row; don't reuse the "camp" corner twice in a room.
- Don't: place story props on the path or inside the exit gap.

## Asset gaps for this biome (see `Docs/ASSET_REQUESTS.md`)
Mushroom prop, axe, candle, statue, altar, fountain, banner, spider web, root clusters, cage. Substitute with decals or leave as note until PixelLab/asset arrives.
