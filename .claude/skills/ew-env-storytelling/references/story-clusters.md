# Story clusters

All kinds below exist in `2D Top Down RPG/Assets/_Project/Prefabs/Props/` (checked 2026-12-06): Tree_A..D, Bush, Bush_Tall, Rock_S/M/L, Log, Log_Moss, Log_Long, Stump_A/B, Barrel, Crate, Crate_S, Jar, Bucket, Sign, Grave, Skull, Bones, Pit, Bench, Table, Pillar, Pillar_Torch, Pillar_Short, Pillar_Short_Torch, Rune_Pedestal, Ruin_Wall, Ruin_Wall_End, Stone_Frame, Chest, CampFire, Torch.
Ground items (not props): decals `ew_decal16.* / ew_decal8.*` (flowers, grass, mushrooms, dirt stains), `mw_water_deco` (lilies, water rocks), fences (C9), stone floor overlay, dirt path.

**Prop gaps (do not invent; add to `Docs/ASSET_REQUESTS.md`):** mushroom prop (use mushroom decals), axe, candle, statue, altar, fountain, banner, cart, spider web, root clusters, cage, net. Substitutes noted per story.

## Catalogue
| id | Story | Hero (focal) | Cluster A (scene) | Cluster B (cause/aftermath) | Cluster C (warning/detail) | Best anchors | Room types |
|---|---|---|---|---|---|---|---|
| woodcutter_camp | Abandoned woodcutter camp; they left in a hurry | CampFire (dead/low) | Log, Log_Long, Bench | Barrel, Crate, Crate_S, Bucket | Stump_A, Stump_B + Log_Moss (felled clearing), Sign | corner + focal | Combat, Event, Hub |
| collapsed_shrine | Shrine whose roots broke the stone | Stone_Frame | Pillar_Short x2 (one broken: use Ruin_Wall_End), Rock_S | Rune_Pedestal, Skull | Bush_Tall (overgrowth), Tree_C looming | wall (north) + focal | Combat, Elite, Event |
| wolf_den | Den of Kara Kurt; bones of those who strayed | Rock_L cluster (den mouth) at a plateau face | Bones x2, Skull | Log_Moss, Rock_M (den wall) | Grave (a lost traveller), Bush | corner / plateau face | Combat, Elite |
| ritual_circle | Cadi Hekim's ritual circle | Rune_Pedestal on a stone plaza (rectangle, C6) | Torch x2-3 (unlit/dim), Skull, Bones | Jar x2, Bucket, Barrel | Stump_A seats, Sign (warning) | focal (ring around plaza, not on the core) | Elite, Event |
| flooded_graveyard | Graveyard sinking into the rot | Grave cluster + Stone_Frame arch | Grave x3-4 (irregular), Skull | pond (terrain `w`) + lilies, Log_Moss | Bones, Rock_S, fence bits (C9) | wall + pond edge | Combat, Event, Treasure |
| fallen_giant | A giant tree fell and made a ruin | Log_Long chain (landmark) | Log_Moss, Stump_B | Bush_Tall, Rock_M | Bones, Torch (someone tried to light it) | wall / corner | Combat |
| merchant_wreck | A merchant's wagon was ambushed | Chest (broken) or Table | Crate x2, Crate_S, Barrel | Bones, Skull | Sign, Bucket, Bench | wall / path edge | Shop, Combat, Treasure |
| hunter_post | Hunter's lookout along the path | Pillar_Short_Torch + Bench | Table, Jar, Crate_S | Bones (prey), Rock_S | Sign, Bush | path edge (not on the path) | Combat, Event |
| spore_garden | Spore garden: roots feeding on rot | Rock_L ring (hollow) with mushroom decals | Bush x3, Bush_Tall | Log_Moss, Stump_B | Skull, decal mushrooms (ew_decal16) | corner | Combat, Elite |
| fireflies_glade | Safe glade where fireflies gather (Treasure/Fountain) | Chest or Stone_Frame | Tree_A/B x2 framing, Bush x2 | Rock_S, Log | decal flowers, warm light + firefly particles | focal | Treasure, Fountain |
| root_vault | Entrance to the roots; where the dungeon begins (Boss approach) | Pillar pair + Stone_Frame | Rock_L, Ruin_Wall x2 | Bones | Pit (hole in the floor, near the border) | wall / focal | Elite, Boss |
| camp_hub | Wanderer's camp (Hub) | CampFire (lit) | Bench, Log, Table, Jar | Barrel, Crate, Bucket | fences, Sign | focal | Hub |

## Combining
- Room = 1 story, 2-4 clusters. A cluster can come from the story's own column, or a tiny neutral filler (a Rock_S + Bush pair at a corner) that does not add a new story.
- Allowed pairings (causal): woodcutter_camp + wolf_den (the wolves drove them out); collapsed_shrine + spore_garden (roots broke the stone); flooded_graveyard + ritual_circle (the witch uses the dead).
- Avoid pairings: shop/merchant + wolf_den (no safety), hub + any hostile story.

## Cluster arrangement patterns
| Pattern | Use |
|---|---|
| Triangle | 3 props: big at apex towards the wall, two smaller in front, offset |
| Arc | 4-5 props around a hero (focal), open side faces the core or path |
| Lean-to | Props pressed to a wall/tree line: 1 big against the wall, small ones in front |
| Scatter trail | Bones/Skull leading toward the den (2-3 pieces, spacing 2-3 tiles), ends at the hero |
Spacing inside a cluster: 1-2 tiles centre to centre; between clusters: >= 4 tiles.
