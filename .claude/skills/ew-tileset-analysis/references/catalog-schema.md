# EmberWick tileset catalog: schema (contract)

The catalog is the single source of truth about what each tile IS. Builders and the composition step may only use
tiles that are in the catalog with `"verified": true`. Nothing is labeled from a file name: every entry is written
after looking at the evidence render (`*_grid.png`) and the measured cell data (`*_cells.json`) of `analyze_sheet.py`.

Files:
- `2D Top Down RPG/Assets/_Project/Data/Environment/Catalog/<sheet-id>.catalog.json`: one file per sheet.
- `Docs/Environment/Catalog/evidence/<sheet-id>_grid.png` and `<sheet-id>_cells.json`: the evidence.

## Sheet file

```json
{
  "sheet_id": "mw_plains",
  "sheet": "Assets/ThirdParty/MysticWoods/tilesets/plains.png",
  "grid": 16,
  "size": [96, 192],
  "palette_notes": "dark green-black 1px outline, mid saturation",
  "sets": [ { "set": "dirt_patch", "summary": "3x3 dirt hole in grass + strips + inner corners", "complete": false,
              "missing": ["corner_inner_* for diagonal (checker) cases"] } ],
  "tiles": [ /* entries, see below */ ]
}
```

## Tile entry

| Field | Type | Meaning |
|---|---|---|
| `id` | string | `<sheet_id>.<set>.<role>[.<n>]`, unique. Example `mw_plains.dirt_patch.edge_n` |
| `rect` | {x,y,w,h} | Pixels, origin **top-left** of the sheet (as in the evidence render). Multi-cell sprites allowed (`w`/`h` > grid) |
| `cell` | [col,row] | Grid cell of the top-left of `rect` |
| `set` | string | Logical set, e.g. `dirt_patch`, `plateau`, `rock_patch`, `stone_floor`, `wall_kit`, `pond`, `fence`, `decal` |
| `layer` | enum | `ground` (opaque base), `ground_overlay` (transparent patch drawn over ground), `elevation` (raised terrain incl. its face), `wall`, `water`, `decal` (small detail on a tile), `prop` (free object) |
| `role` | enum | See role list |
| `corners` | {NW,NE,SE,SW} | Terrain at each corner (Wang corner model). Required for `ground`, `ground_overlay`, `water`, `elevation` top tiles. Use the terrain vocabulary |
| `stack` | {above, below} | For multi-row pieces (cliff/wall faces): role that must be directly above / below. Optional |
| `opaque` | bool | Cell fully covered (coverage 1.0 in the cell data) |
| `variant_group` | string | Tiles that are interchangeable in the same situation. Same group = free variation |
| `weight` | number | Relative pick weight inside the variant group (default 1) |
| `anim` | object\|null | `{ "frames": [ids or rects], "fps": 4 }` |
| `evidence` | string | `<grid png>#col,row` |
| `notes` | string | What you saw (short). Mention anything odd (half tile, baked shadow, outline break) |
| `verified` | bool | `true` only if you looked at the render cell and the metrics agree |

### Roles
- **Patch / 9-slice:** `center`, `edge_n`, `edge_e`, `edge_s`, `edge_w`, `corner_outer_nw|ne|se|sw` (convex), `corner_inner_nw|ne|se|sw` (concave), `strip_h_w|strip_h_c|strip_h_e` (1 tall), `strip_v_n|strip_v_c|strip_v_s` (1 wide), `single` (1x1 island).
- **Elevation / wall:** `top_*` (use patch roles for the top surface, e.g. `top_edge_n`), `face`, `face_upper`, `face_lower`, `face_end_w|e`, `cap_*` (wall cap ring, patch roles), `column_cap`, `column_body`, `stairs`.
- **Diagonal (checker):** `corner_diag_nwse` (inner terrain at NW+SE), `corner_diag_nesw`.
- **Connection sets (fences, rails):** `junction_t_n|e|s|w` (T, stem direction), `cross`; such tiles also carry `connections: {N,E,S,W: bool}`.
- **Other:** `decal`, `prop`, `anim_frame`, `unknown` (must carry notes; never used by builders).

Note: corner signatures can be identical for different roles (e.g. wall cap N and S bars). Builders read `role` first, `corners` second.

### Terrain vocabulary (corners)
`grass`, `grass_dark`, `dirt`, `rock`, `stone_floor`, `plateau` (raised grass top), `cliff` (face), `water`, `wall` (masonry), `carpet`, `wood`, `void` (transparent).

## Rules
1. Corner terrains come from the pixels at the corner of the cell, not from the role name.
2. If a cell does not fit any role cleanly, use `unknown` with notes. Never force it.
3. Duplicates (`duplicate_of` in cell data) get the same `variant_group`, and the duplicate is noted.
4. A set lists what is **missing** for full coverage (e.g. no inner corners). Missing pieces go to `Docs/ASSET_REQUESTS.md`, they are never invented.
