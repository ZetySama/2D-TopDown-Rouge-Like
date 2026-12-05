# Palette (measured)

Measured with `scripts/measure_palette.py` on MysticWoods `tilesets/plains.png`, `tilesets/grass.png`, `tilesets/walls/walls.png`, `tilesets/water1.png`, `objects/objects.png` (opaque pixels, alpha >= 200, colours within RGB distance 12 merged). 40,309 opaque pixels.

| Hex | Role | Share |
|---|---|---|
| #53A03B | grass light / foliage highlight | 17.6% |
| #677598 | stone / wall light (cool grey-blue) | 11.6% |
| #9D7658 | dirt / cliff face light | 10.6% |
| #509B66 | grass mid (base ground, teal-green) | 8.8% |
| #755338 | dirt / wood mid | 7.4% |
| #414B66 | stone shadow | 7.1% |
| #21110D | **outline** (dark brown, plains/water/objects) | 5.3% |
| #347B2C | foliage mid | 4.7% |
| #4D8AB3 | water | 4.0% |
| #503625 | wood / cliff shadow | 3.4% |
| #114517 | foliage dark | 3.0% |
| #242A3D | stone outline / deep shadow | 3.0% |
| #296640 | grass dark | 2.9% |
| #082B0C | foliage outline (deep green) | 2.9% |
| #8F9AB0 | stone highlight | (walls 4.6%) |
| #BC4952 | accent red (mushroom, banner) | 1.7% (objects) |

Outline: walls.png uses pure #000000 (14% of that sheet) and #242A3D; everything else uses #21110D. `art-rules.json` stores #21110D (majority).

## Mean HSV saturation per sheet
| Sheet | Mean S |
|---|---|
| plains.png | 0.487 |
| grass.png | 0.484 |
| walls.png | 0.291 |
| water1.png | 0.565 |
| objects.png | 0.592 (max) |
| all merged | 0.510 |

Rule: `maxMeanSaturation = 0.65` (about 10% above the max 0.592). Direction: ART_DIRECTION asks for "slightly low saturation", so assets above 0.65 are flagged; new assets should sit near 0.3-0.6. Stone is cool and desaturated; warm light comes from light sources and accents, not base colours.
