---
name: ew-art-direction
description: EmberWick art direction gate. Use before adding or accepting any sprite, tileset, prop, enemy, light or room composition; when a new asset (PixelLab, New Assets, third party) must be style-checked against MysticWoods; or when changing art-rules.json (palette, composition, lighting, sorting rules used by the visual QA). Enforces the binding rules of Docs/ART_DIRECTION.md in machine-checkable form.
---

# EmberWick: Art Direction

Purpose: keep every visual in one style (dark-outline 16 px top-down 3/4, MysticWoods look) and make the rules measurable. Human-readable source: `Docs/ART_DIRECTION.md` (binding). Machine-readable: `Assets/_Project/Data/Environment/Catalog/art-rules.json` (loaded as `ArtRules` by the visual QA, `Scripts/Editor/Environment/VisualQa/QaContracts.cs`).

## Hard rules
1. **No code-drawn art.** No Texture2D-generated characters/enemies/bosses/doors.
2. **Source order:** (a) `Assets/New Assets/` and `Assets/ThirdParty/MysticWoods/`, (b) PixelLab (budget is the chief's), (c) edit existing sprites (tint, crop).
3. **One style:** dark outline, 16 px grid, PPU 16, Point filter, no compression, 3/4 top-down.
4. **Scale:** hero ~36 px figure; see `references/scale.md`.
5. **Palette:** limited per room, anchored on measured MysticWoods colours, slightly desaturated; see `references/palette.md`.
6. **Light language:** dim global light + 2-4 warm pools; see `references/lighting-language.md`.
7. **Side-scroller packs banned** for ground/walls (Tileset Scroller Summer, SHADOW Series).
8. Nothing looks pasted: props sit on a surface (shadow, ground contact); exits are architecture.

## Style screen of a new asset
1. Run `python .claude/skills/ew-art-direction/scripts/measure_palette.py <new.png> <reference.png>`; compare mean saturation and top colours with `art-rules.json` (`palette.maxMeanSaturation`, anchors, outline).
2. Render the asset next to a MysticWoods reference (e.g. `objects/objects.png` tree or `tilesets/plains.png`) at 1:1 and at 4x (nearest-neighbour). Compare: outline colour and thickness (1 px dark), palette family, saturation, light direction, perspective (3/4 top-down, not side view), pixel density (no mixed pixel sizes, no anti-aliased blur).
3. Verdict per asset: pass / fixable (tint, outline recolour, rescale by integer factor) / reject. Record rejects in `Docs/ASSET_REQUESTS.md`.
4. Import: PPU 16, Point, uncompressed (AssetPostprocessor does this).

## Output and versioning
- Changes to `art-rules.json` bump `version` and need a one-line reason in the commit/report; field names must stay identical to `ArtRules` (no comments, no extra fields; validate with `python -c "import json;json.load(open(...))"`).
- Re-measure palette via the script when the reference set changes; update `references/palette.md` with the numbers.

## References
- `references/palette.md` measured anchors and saturation
- `references/lighting-language.md`
- `references/scale.md`
- `references/sorting.md`
- `references/composition.md`
- Related: `ew-tileset-analysis`, `ew-tile-relations`, `Docs/ENVIRONMENT_AUDIT.md`, `Docs/Environment/Catalog/CONSTRAINTS.md`
