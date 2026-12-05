---
name: ew-room-design
description: EmberWick gameplay layout of a room, done BEFORE any art. Use when designing a new room or reworking an existing one, when choosing room size, entry/exit positions, combat core, cover, enemy spawn rings, sightlines, hazards or reward position, or when a room type (Combat, Elite, Treasure, Shop, Fountain, Event, Boss, Start/Hub) needs its layout rules. Produces a "room brief" that feeds ew-env-storytelling and ew-env-composition.
---

# EmberWick: Room Design (gameplay first)

A room is an arena first and a picture second. This skill fixes the *playable* skeleton; art comes later (`ew-env-storytelling` -> `ew-env-composition` -> `ew-visual-qa`). Sources: `Docs/GDD.md` 2.3-2.4 (room types, flow), 8.1 (enemy roles), 11.2 (counts); `Docs/ART_DIRECTION.md` 2; `Docs/Environment/Catalog/CONSTRAINTS.md` C1-C11; rules in `art-rules.json` (`combatCoreMinWidth/Height` 10x7, `exitsMustBeReachable`).

## Workflow
1. Pick the room type and read its row in `references/room-types.md`.
2. Pick size, entry and exits (`references/exits.md`): vary positions and sides, do not default to centred N/E/W.
3. Carve the combat core, cover and spawn rings (`references/combat-space.md`).
4. Mark sightlines, hazards, reward position; draw the flow entry -> core -> exits.
5. Fill the **room brief** (below). Hand it to storytelling; its blocks map into the layout file (`zones`, `markers`, `doors`, `notes`).
6. Check against the gate list. Only then start art.

## Hard rules (gate list)
- [ ] Combat core >= 10x7 tiles, free of colliding props, walls, water, plateau; mid-tone, low-texture floor.
- [ ] 1-2 cover pieces in the core at most (Rock_M/Rock_L, Log_Long, Stump, Pillar_Short); never a full wall of cover.
- [ ] Every enemy spawn on walkable floor, 6-9 tiles from the player spawn, outside the core centre 2x2, not on exit/path-to-exit cells.
- [ ] Every exit reachable from spawn without crossing a hazard; spawn never overlaps an exit.
- [ ] Entry is not an exit and sits >= 8 tiles from the farthest enemy spawn.
- [ ] Reward is visible from the core but never inside it (north or beside an exit; Treasure/Shop/Fountain: focal).
- [ ] Hazards (Pit, water, thorns) leave a >= 2-tile walkable ring around the core and never block the only route to an exit.
- [ ] Enemy counts follow GDD 11.2 (Region 1: 2-3 waves, 4-7 total, max 5 at once; Elite room: 1 elite + 3-5, max 6).
- [ ] Size fits type (table in `room-types.md`); never smaller than core + 3 tiles border each side.

## Room brief template (copy into the design notes, then into the layout)
```
ROOM BRIEF
id:            Room_Forest_<Type>_<nn>
type:          Combat | Elite | Treasure | Shop | Fountain | Event | Boss | Start
size (tiles):  W x H            (playable interior; border thickness added by composition)
entry:         side + offset    (e.g. S, x=4 of 0..W)
exits:         [{side, offset, width 3, reward icon, lit: yes}]   (1-3; vary sides)
combat core:   [x, y, w, h]     (>= 10x7)           -> zones.combatCore
cover:         [{kind, x, y}]   (0-2 in core)       -> props (collider)
spawn:         [x, y]                                -> markers.spawn
enemy spawns:  ring 6-9 tiles from spawn, N points   -> markers.enemySpawns
waves:         counts per wave + roles (GDD 8.1)
sightlines:    list of long lanes to keep open (ranged enemy lane, exit lane)
hazards:       [{kind, area}] and why
reward:        [x, y] + how it appears               -> markers.reward
flow:          entry -> core -> exit order, one line
focal:         kind + [x, y]                         -> zones.focal / focalKind
notes:         constraints applied (C-numbers), open questions
```

## References
- `references/combat-space.md` core, cover, spawn rings, sightlines, hazards, role-based layout
- `references/room-types.md` per-type rules and sizes
- `references/exits.md` exit composition and placement variety
- Related: `ew-env-storytelling`, `ew-env-composition`, `ew-tile-relations`, `ew-visual-qa`
