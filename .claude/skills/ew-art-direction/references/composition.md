# Composition

Distilled from ENVIRONMENT_AUDIT section 3 and ART_DIRECTION section 2; principles only, no game's art is copied. Numbers map to `composition` in art-rules.json.

1. **Focal point.** Every room has one hero object (`focalRequired`; exit rune pedestals do NOT count, every exit has one): CampFire, Chest (treasure), Stone_Frame, altar, fountain, statue, or any object named `Focal_*`. Place it north-centre, framed symmetrically (two pillars, two trees, two torches), lit by a warm pool.
2. **Framing.** The boundary is a thick, irregular silhouette (2-3 tiles, notched inner edge): cliff face, tree line, rocks, water. At least one height step per room (plateau + lowland).
3. **Combat core.** Centre at least 10x7 tiles free of colliding props and walls (`combatCoreMinWidth/Height`), mid-tone and low-texture. At most 1-2 cover pieces in the core.
4. **Density gradient.** Decoration density outside the core is at least 1.5x the density inside (`minEdgeToCoreDensity`): detail gathers at edges, corners and around the focal point.
5. **Prop clusters of 3-5 with a story.** Abandoned camp (log + barrel + dead fire), graveyard corner (grave + skull + candle), woodcutter (stump + axe + log pile). Lean on walls and corners, with ground contact/shadow.
6. **Avoid grid-like scatter** (nearest-neighbour distance CV < 0.3) **and salt-and-pepper scatter** (CV > 1.2, evenly sprinkled singles). Healthy placement is clumped: tight clusters separated by gaps.
7. **No long identical runs.** No more than 6 identical non-fill tiles in a row on edge/transition maps (`maxIdenticalRun`); vary or break with rocks, roots, notches.
8. **Ground storytelling.** Grass, then dirt paths that lead to exits, ruin stone paving around the focal point, then decals. Paths go somewhere.
9. **Exits and light guides.** Every door socket is reachable from the spawn (`exitsMustBeReachable`). Exits are architecture (pillars + path + reward pedestal), lit by warm torches; a dirt path and the brightest light pool lead the eye toward the exit.
10. **Foreground depth.** Use the Overhead layer sparingly (branches, arches) at room edges, never over the combat core.
