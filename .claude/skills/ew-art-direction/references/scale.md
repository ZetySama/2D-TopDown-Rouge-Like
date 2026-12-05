# Scale

Source: ART_DIRECTION golden rule 4. PPU 16 means 1 tile = 16 px = 1 world unit; tileSize 16 in art-rules.json.

| Thing | Size | Tiles |
|---|---|---|
| Hero figure | ~36 px (character canvas 40 px) | 2.25 |
| Normal enemy | 24-34 px | 1.5-2.1 |
| Tank enemy | 40-48 px | 2.5-3 |
| Boss | 80-128 px | 5-8 |
| Tree | >= 3 tiles tall (48+ px), clearly larger than hero | >= 3 |
| Structures, pillars, gate | clearly larger than hero | 3+ |
| Small props (jar, bucket, skull) | 8-16 px | 0.5-1 |

## PPU 16 rules
- All sprites: PPU 16, Point filter, no compression, no mipmaps.
- Rescale only by integer factors (2x boss from Golem is fine; 1.5x is not: mixed pixel sizes break the style).
- Never rotate pixel art by non-90 degree angles in the sprite itself; do it only for VFX.
- Sprite pivot at the ground contact point so Y-sorting and shadows work.
- Pixel density must match: a 128 px boss drawn with 1-px detail at 4x pixel size is a style violation.
