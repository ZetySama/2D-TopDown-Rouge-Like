#!/usr/bin/env python3
"""EmberWick room layout renderer + validator (no Unity needed).

Usage:
    python render_layout.py <layout.json> --out <png> [--scale 2] [--validate] [--no-light] [--grid] [--walk]

Contract: .claude/skills/ew-env-composition/references/layout-format.md
Pure stdlib + Pillow. Deterministic (variant picks use an integer hash of the world tile, never random).
"""
import argparse
import colorsys
import glob
import json
import math
import os
import re
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps

TILE = 16                      # px per tile (PPU 16)
VOID_COLOR = (13, 15, 20)      # canvas outside the room grid
MAX_EXTEND = 6                 # max tiles the canvas grows beyond the grid (gates, tall props)
TERRAIN_CHARS = "gGdrw"
OVERLAY_CHARS = ".sk"
ELEV_CHARS = ".p"
PRIORITY = {"w": 3, "d": 2, "r": 1, "g": 0}
CORNER_CH = {"grass": "g", "dirt": "d", "rock": "r", "water": "w"}
DECAL_ANCHOR_CENTER = True     # decal x,y = centre of the decal sprite (documented in README)
SUBSAMPLE = 4                  # collider/cell overlap sampling (SUBSAMPLE^2 points per cell)
BLOCK_SAMPLES = 3              # a cell is blocked when >= this many sample points are inside a collider


# --------------------------------------------------------------------------------------------
# paths
# --------------------------------------------------------------------------------------------
def find_repo_root():
    d = os.path.dirname(os.path.abspath(__file__))
    for _ in range(8):
        if os.path.isdir(os.path.join(d, "2D Top Down RPG")):
            return d
        d = os.path.dirname(d)
    raise SystemExit("repo root (folder containing '2D Top Down RPG') not found above the script")


REPO = find_repo_root()
UNITY = os.path.join(REPO, "2D Top Down RPG")
PROJ = os.path.join(UNITY, "Assets", "_Project")
CATALOG_DIR = os.path.join(PROJ, "Data", "Environment", "Catalog")
PROPS_PREFAB_DIR = os.path.join(PROJ, "Prefabs", "Props")
PROPS_ART_DIR = os.path.join(PROJ, "Art", "Environment", "Forest", "Props")
BIOME_ASSET = os.path.join(PROJ, "Data", "Biomes", "Biome_Curukorman.asset")


def lerr(msg):
    print(msg, file=sys.stderr)


# --------------------------------------------------------------------------------------------
# catalog
# --------------------------------------------------------------------------------------------
class Catalog:
    def __init__(self):
        self.tiles = {}          # id -> tile (verified only)
        self.unverified = {}     # id -> tile
        self.sheets = {}         # sheet path -> Image
        self.crops = {}
        self.wang = {}           # 'g'|'d'|'r'|'w' -> {corners tuple: [tiles]}
        self.decals = {}
        for f in sorted(glob.glob(os.path.join(CATALOG_DIR, "*.catalog.json"))):
            with open(f, encoding="utf-8") as fh:
                d = json.load(fh)
            for t in d["tiles"]:
                t["_sheet"] = d["sheet"]
                t["_sid"] = d["sheet_id"]
                (self.tiles if t.get("verified") else self.unverified)[t["id"]] = t
        for t in self.tiles.values():
            if t["layer"] == "decal":
                self.decals[t["id"]] = t
        self._build_wang()

    def _build_wang(self):
        for key in "gdrw":
            self.wang[key] = {}
        for tid in sorted(self.tiles):
            t = self.tiles[tid]
            if t["layer"] not in ("ground", "water") or not t.get("corners"):
                continue
            r = t["rect"]
            if r["w"] != TILE or r["h"] != TILE:
                continue
            if t["role"].startswith("strip") or t["role"] == "single":
                continue
            cs = tuple(CORNER_CH.get(t["corners"][k]) for k in ("NW", "NE", "SE", "SW"))
            if None in cs:
                continue
            non_g = set(cs) - {"g"}
            if len(non_g) > 1:
                continue
            key = next(iter(non_g)) if non_g else "g"
            self.wang[key].setdefault(cs, []).append(t)

    def sheet(self, path):
        if path not in self.sheets:
            self.sheets[path] = Image.open(os.path.join(UNITY, path)).convert("RGBA")
        return self.sheets[path]

    def image(self, tile):
        """RGBA crop of a catalog tile (animated tiles: first frame)."""
        sheet, r = tile["_sheet"], tile["rect"]
        a = tile.get("anim")
        if a and a.get("frames"):
            fr = a["frames"][0]
            if isinstance(fr, dict):
                sheet, r = fr.get("sheet", sheet), fr["rect"]
        key = (sheet, r["x"], r["y"], r["w"], r["h"])
        if key not in self.crops:
            self.crops[key] = self.sheet(sheet).crop((r["x"], r["y"], r["x"] + r["w"], r["y"] + r["h"]))
        return self.crops[key]

    def get(self, tid):
        return self.tiles.get(tid)


# --------------------------------------------------------------------------------------------
# props (prefab YAML)
# --------------------------------------------------------------------------------------------
class PropDef:
    def __init__(self, kind):
        self.kind = kind
        self.sprites = []     # (png path, off x, off y, flipx, order)
        self.colliders = []   # ('box', cx, cy, sx, sy) | ('circle', cx, cy, r)
        self.ok = False
        self.problem = ""


_GUID_PNG = None


def guid_to_png():
    global _GUID_PNG
    if _GUID_PNG is None:
        _GUID_PNG = {}
        for meta in glob.glob(os.path.join(PROJ, "Art", "**", "*.png.meta"), recursive=True):
            try:
                txt = open(meta, encoding="utf-8").read()
            except OSError:
                continue
            m = re.search(r"^guid:\s*([0-9a-f]{32})", txt, re.M)
            if m:
                _GUID_PNG[m.group(1)] = meta[:-5]
    return _GUID_PNG


_PIVOT_CACHE = {}


def png_pivot(png):
    if png not in _PIVOT_CACHE:
        piv = (0.5, 0.0)
        try:
            txt = open(png + ".meta", encoding="utf-8").read()
            m = re.search(r"^\s*spritePivot:\s*\{x:\s*([-\d.]+),\s*y:\s*([-\d.]+)\}", txt, re.M)
            al = re.search(r"^\s*alignment:\s*(\d+)", txt, re.M)
            if m:
                piv = (float(m.group(1)), float(m.group(2)))
            elif al and al.group(1) != "9":
                piv = (0.5, 0.0)
        except OSError:
            pass
        _PIVOT_CACHE[png] = piv
    return _PIVOT_CACHE[png]


def _vec(txt, key):
    m = re.search(key + r":\s*\{x:\s*([-\d.eE]+),\s*y:\s*([-\d.eE]+)", txt)
    return (float(m.group(1)), float(m.group(2))) if m else None


def _num(txt, key, default=0.0):
    m = re.search(r"^\s*" + key + r":\s*([-\d.eE]+)", txt, re.M)
    return float(m.group(1)) if m else default


_PROP_CACHE = {}


def load_prop(kind):
    if kind in _PROP_CACHE:
        return _PROP_CACHE[kind]
    pd = PropDef(kind)
    _PROP_CACHE[kind] = pd
    path = os.path.join(PROPS_PREFAB_DIR, kind + ".prefab")
    if not os.path.isfile(path):
        pd.problem = "no prefab Prefabs/Props/" + kind + ".prefab"
        return pd
    txt = open(path, encoding="utf-8").read()
    docs = re.split(r"^--- !u!(\d+) &(\d+)\s*$", txt, flags=re.M)
    transforms, comps = {}, []     # transform: go -> (pos, scale, father_transform_id); comps by type
    go_of_transform = {}
    for i in range(1, len(docs), 3):
        typ, fid, body = int(docs[i]), docs[i + 1], docs[i + 2]
        if typ == 4:
            go = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)", body).group(1)
            pos = _vec(body, "m_LocalPosition") or (0.0, 0.0)
            sc = _vec(body, "m_LocalScale") or (1.0, 1.0)
            father = re.search(r"m_Father:\s*\{fileID:\s*(\d+)", body).group(1)
            transforms[fid] = (pos, sc, father, go)
            go_of_transform[go] = fid
        elif typ in (212, 61, 58):
            comps.append((typ, body))

    def world_off(go):
        x = y = 0.0
        tid = go_of_transform.get(go)
        chain = []
        while tid and tid in transforms:
            chain.append(transforms[tid])
            tid = transforms[tid][2]
        # root is chain[-1]; its own position is the prop pivot (ignored), scale applies to descendants
        sx = sy = 1.0
        for idx in range(len(chain) - 1, -1, -1):
            pos, sc = chain[idx][0], chain[idx][1]
            if idx == len(chain) - 1:      # root: its scale applies to descendants
                sx, sy = sc
                continue
            x += pos[0] * sx
            y += pos[1] * sy
            sx *= sc[0]
            sy *= sc[1]
        return x, y, sx, sy

    g2p = guid_to_png()
    order = 0
    for typ, body in comps:
        go = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)", body).group(1)
        enabled = int(_num(body, "m_Enabled", 1))
        ox, oy, sx, sy = world_off(go)
        if typ == 212:
            if not enabled:
                continue
            m = re.search(r"m_Sprite:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]{32})", body)
            if not m or m.group(1) not in g2p:
                continue
            flip = int(_num(body, "m_FlipX", 0)) == 1
            so = int(_num(body, "m_SortingOrder", 0))
            pd.sprites.append((g2p[m.group(1)], ox, oy, flip, (so, order)))
            order += 1
        else:
            if int(_num(body, "m_IsTrigger", 0)) == 1 or not enabled:
                continue
            off = _vec(body, "m_Offset") or (0.0, 0.0)
            cx, cy = ox + off[0] * sx, oy + off[1] * sy
            if typ == 61:
                size = _vec(body, "m_Size") or (1.0, 1.0)
                pd.colliders.append(("box", cx, cy, abs(size[0] * sx), abs(size[1] * sy)))
            else:
                pd.colliders.append(("circle", cx, cy, _num(body, "m_Radius", 0.5) * max(abs(sx), abs(sy))))
    pd.sprites.sort(key=lambda s: s[4])
    if not pd.sprites:
        pd.problem = "prefab has no enabled SpriteRenderer with a known sprite"
    else:
        pd.ok = True
    return pd


# --------------------------------------------------------------------------------------------
# biome light
# --------------------------------------------------------------------------------------------
def load_biome_light():
    color, inten = (1.0, 1.0, 1.0), 0.8
    try:
        txt = open(BIOME_ASSET, encoding="utf-8").read()
        m = re.search(r"_globalLightColor:\s*\{r:\s*([-\d.]+),\s*g:\s*([-\d.]+),\s*b:\s*([-\d.]+)", txt)
        if m:
            color = tuple(float(m.group(i)) for i in (1, 2, 3))
        m = re.search(r"_globalLightIntensity:\s*([-\d.]+)", txt)
        if m:
            inten = float(m.group(1))
    except OSError:
        lerr("warn: biome asset not found, using default light")
    return color, inten


# --------------------------------------------------------------------------------------------
# hashing / variant pick
# --------------------------------------------------------------------------------------------
def vhash(x, y, salt=0):
    h = (x * 374761393 + y * 668265263 + salt * 2147483647) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return h ^ (h >> 16)


def pick(tiles, wx, wy):
    if len(tiles) == 1:
        return tiles[0]
    total = sum(float(t.get("weight", 1)) for t in tiles)
    r = (vhash(wx, wy) % 100000) / 100000.0 * total
    acc = 0.0
    for t in tiles:     # tiles are sorted by id
        acc += float(t.get("weight", 1))
        if r < acc:
            return t
    return tiles[-1]


# --------------------------------------------------------------------------------------------
# room model
# --------------------------------------------------------------------------------------------
class Room:
    def __init__(self, data, cat):
        self.d = data
        self.cat = cat
        self.errors, self.warnings, self.info = [], [], []
        self.ox, self.oy = (list(data.get("origin", [0, 0])) + [0, 0])[:2]
        sz = data.get("size", [0, 0])
        self.w, self.h = int(sz[0]), int(sz[1])
        self.name = data.get("room", "?")
        self.terrain = self._rows("terrainRows", "g", TERRAIN_CHARS, required=True)
        self.overlay = self._rows("overlayRows", ".", OVERLAY_CHARS)
        self.elev = self._rows("elevationRows", ".", ELEV_CHARS)
        self.walls = data.get("walls", [])
        self.props = data.get("props", [])
        self.decals = data.get("decals", [])
        self.lights = data.get("lights", [])
        self.doors = data.get("doors", [])
        self.markers = data.get("markers", {})
        self.zones = data.get("zones", {})
        # resolved layers
        self.ground_tile = {}     # (gx,gy) -> tile or None
        self.overlay_tile = {}
        self.elev_tile = {}
        self.wall_tiles = []      # (wx, wy, tile)
        self.decal_draw = []      # (tile, cx, cy)
        self.blocked = {}         # (gx,gy) -> reason
        self.door_cells = set()
        self.prop_defs = []       # PropDef or None per prop

    # ---- parsing
    def _rows(self, key, fill, legend, required=False):
        rows = self.d.get(key)
        if rows is None:
            if required:
                self.errors.append(f"missing '{key}'")
            rows = [fill * self.w] * self.h
        if not isinstance(rows, list) or len(rows) != self.h:
            self.errors.append(f"{key}: expected {self.h} rows, got {len(rows) if isinstance(rows, list) else 'non-list'}")
            rows = list(rows) if isinstance(rows, list) else []
            rows = (rows + [fill * self.w] * self.h)[: self.h]
        grid = {}
        bad = set()
        for ri, row in enumerate(rows):
            if len(row) != self.w:
                self.errors.append(f"{key}[{ri}]: length {len(row)} != width {self.w}")
                row = (row + fill * self.w)[: self.w]
            gy = self.h - 1 - ri
            for gx, c in enumerate(row):
                if c not in legend:
                    bad.add(c)
                    c = fill
                grid[(gx, gy)] = c
        for c in sorted(bad):
            self.errors.append(f"{key}: unknown legend char '{c}' (allowed: {legend})")
        return grid

    def inb(self, gx, gy):
        return 0 <= gx < self.w and 0 <= gy < self.h

    def world_to_cell(self, x, y):
        return int(math.floor(x - self.ox)), int(math.floor(y - self.oy))

    # ---- resolution (shared by render and validate)
    def resolve(self):
        cat = self.cat
        # dark grass is not drawable
        gcount = sum(1 for c in self.terrain.values() if c == "G")
        if gcount:
            self.errors.append(f"terrainRows: {gcount} cell(s) use 'G' dark grass (needs E2 art, not in catalog)")
        ter = {k: ("g" if v == "G" else v) for k, v in self.terrain.items()}
        # vertices
        vert = {}
        for vx in range(self.w + 1):
            for vy in range(self.h + 1):
                cells = [(vx - 1, vy - 1), (vx, vy - 1), (vx - 1, vy), (vx, vy)]
                cnt = {}
                for c in cells:
                    if self.inb(*c):
                        cnt[ter[c]] = cnt.get(ter[c], 0) + 1
                best = max(cnt.values())
                tied = [t for t, n in cnt.items() if n == best]
                vert[(vx, vy)] = max(tied, key=lambda t: PRIORITY[t])
        missing = {}
        for gy in range(self.h):
            for gx in range(self.w):
                cs = (vert[(gx, gy + 1)], vert[(gx + 1, gy + 1)], vert[(gx + 1, gy)], vert[(gx, gy)])
                non_g = set(cs) - {"g"}
                tile = None
                if len(non_g) <= 1:
                    key = next(iter(non_g)) if non_g else "g"
                    cand = cat.wang[key].get(cs)
                    if cand:
                        tile = pick(cand, self.ox + gx, self.oy + gy)
                reason = None
                if tile is None:
                    reason = ("mixes " + "/".join(sorted(non_g)) + " (separate by >= 1 grass cell)") if len(non_g) > 1 \
                        else "no verified tile for corners NW,NE,SE,SW=" + ",".join(cs)
                    missing.setdefault(reason, []).append((self.ox + gx, self.oy + gy))
                self.ground_tile[(gx, gy)] = tile
        for reason, cells in sorted(missing.items()):
            ex = ", ".join(f"({x},{y})" for x, y in cells[:6])
            self.errors.append(f"terrain: {len(cells)} cell(s) without tile, {reason}; e.g. {ex}")
        self._resolve_rects(self.overlay, "s", "overlay")
        self._resolve_rects(self.overlay, "k", "overlay")
        self._resolve_rects(self.elev, "p", "elevation")
        self._resolve_walls()
        self._resolve_decals()

    def _components(self, grid, ch):
        seen, comps = set(), []
        for gy in range(self.h):
            for gx in range(self.w):
                if grid[(gx, gy)] != ch or (gx, gy) in seen:
                    continue
                stack, comp = [(gx, gy)], []
                seen.add((gx, gy))
                while stack:
                    cx, cy = stack.pop()
                    comp.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if self.inb(nx, ny) and grid[(nx, ny)] == ch and (nx, ny) not in seen:
                            seen.add((nx, ny))
                            stack.append((nx, ny))
                comps.append(comp)
        return comps

    def _resolve_rects(self, grid, ch, kind):
        cat = self.cat
        for comp in self._components(grid, ch):
            xs = [c[0] for c in comp]
            ys = [c[1] for c in comp]
            x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
            w, h = x1 - x0 + 1, y1 - y0 + 1
            where = f"({self.ox + x0},{self.oy + y0}) {w}x{h}"
            if w * h != len(comp):
                self.errors.append(f"{kind} '{ch}' region at {where} is not a filled rectangle (C6/C4)")
                continue
            if ch == "p":
                if w < 3 or h < 3:
                    self.errors.append(f"plateau at {where}: needs >= 3x3 (top edge, centre, face row; C4)")
                    continue
                self.info.append(f"plateau {where}")
            elif ch in "sk":
                if ch == "k":
                    self.warnings.append(f"carpet 'k' at {where}: red carpet is for interiors only (C7)")
                if w == 1 and h == 1:
                    pass
                elif min(w, h) < 2 and max(w, h) < 2:
                    pass
                elif min(w, h) == 1:
                    pass
                elif w < 2 or h < 2:
                    self.errors.append(f"{kind} at {where}: region must be >= 2x2 or a 1-wide strip (C6)")
                    continue
            sets = {"s": "stone_floor", "k": "carpet_red", "p": "plateau"}[ch]
            for (gx, gy) in comp:
                role = self._slice_role(ch, gx - x0, y1 - gy, w, h)   # row 0 = top
                tid = f"mw_plains.plateau.{role}" if ch == "p" else f"mw_carpet.{sets}.{role}"
                t = cat.get(tid)
                if t is None:
                    self.errors.append(f"{kind} at {where}: catalog has no verified tile '{tid}'")
                    continue
                (self.elev_tile if ch == "p" else self.overlay_tile)[(gx, gy)] = t

    @staticmethod
    def _slice_role(ch, cx, ry, w, h):
        """9-slice role for column cx (0=west), row ry (0=top)."""
        if ch == "p":
            if ry == h - 1:
                return "face_end_w" if cx == 0 else ("face_end_e" if cx == w - 1 else "face")
            if ry == 0:
                return "corner_outer_nw" if cx == 0 else ("corner_outer_ne" if cx == w - 1 else "edge_n")
            return "edge_w" if cx == 0 else ("edge_e" if cx == w - 1 else "center")
        if w == 1 and h == 1:
            return "single"
        if w == 1:
            return "strip_v_n" if ry == 0 else ("strip_v_s" if ry == h - 1 else "strip_v_c")
        if h == 1:
            return "strip_h_w" if cx == 0 else ("strip_h_e" if cx == w - 1 else "strip_h_c")
        top, bot = ry == 0, ry == h - 1
        west, east = cx == 0, cx == w - 1
        if top:
            return "corner_outer_nw" if west else ("corner_outer_ne" if east else "edge_n")
        if bot:
            return "corner_outer_sw" if west else ("corner_outer_se" if east else "edge_s")
        return "edge_w" if west else ("edge_e" if east else "center")

    def _resolve_walls(self):
        cat = self.cat
        for i, s in enumerate(self.walls):
            try:
                x, y, L = int(s["x"]), int(s["y"]), int(s["length"])
            except (KeyError, ValueError, TypeError):
                self.errors.append(f"walls[{i}]: needs integer x, y, length")
                continue
            tag = f"wall at ({x},{y}) length {L}"
            if L < 1:
                self.errors.append(f"{tag}: too short (length >= 2, 1 = stub)")
                continue
            if L - 2 > 5:
                self.errors.append(f"{tag}: too long, max 5 middle tiles without a break (C8, length <= 7)")
            if L == 1:
                self.info.append(f"{tag}: stub")
                ids = ["mw_walls.wall_face_1wide.cap_single", "mw_walls.wall_face_1wide.face_upper", "mw_walls.wall_face_1wide.face_lower"]
                cols = [ids]
            else:
                cols = []
                for k in range(L):
                    if k == 0:
                        cols.append(["mw_walls.wall_face.cap_corner_outer_nw", "mw_walls.wall_face.face_end_w.1", "mw_walls.wall_face.face_end_w.2"])
                    elif k == L - 1:
                        cols.append(["mw_walls.wall_face.cap_corner_outer_ne", "mw_walls.wall_face.face_end_e.1", "mw_walls.wall_face.face_end_e.2"])
                    else:
                        cols.append(["mw_walls.wall_face.cap_edge_n", "mw_walls.wall_face.face_upper", "mw_walls.wall_face.face_lower"])
            ok = True
            for k, col in enumerate(cols):
                for row, tid in enumerate(col):          # row 0 = cap (y+2), 1 = upper (y+1), 2 = lower (y)
                    t = cat.get(tid)
                    if t is None:
                        if ok:
                            self.errors.append(f"{tag}: catalog has no verified tile '{tid}'")
                        ok = False
                        continue
                    wy = y + 2 - row
                    self.wall_tiles.append((x + k, wy, t))
                    gx, gy = x + k - self.ox, wy - self.oy
                    if self.inb(gx, gy):
                        self.blocked[(gx, gy)] = "wall"
            if not (self.inb(x - self.ox, y - self.oy) and self.inb(x + L - 1 - self.ox, y + 2 - self.oy)):
                self.warnings.append(f"{tag}: partly outside the room grid")

    def _resolve_decals(self):
        for i, dd in enumerate(self.decals):
            t = self.cat.decals.get(dd.get("id"))
            if t is None:
                self.errors.append(f"decals[{i}]: id '{dd.get('id')}' not in catalog (verified decal layer)")
                continue
            self.decal_draw.append((t, float(dd["x"]), float(dd["y"])))

    # ---- walkability
    def build_walkability(self):
        for (gx, gy), c in self.terrain.items():
            if c == "w":
                self.blocked.setdefault((gx, gy), "water")
        for (gx, gy), c in self.elev.items():
            if c == "p":
                self.blocked[(gx, gy)] = "plateau"
        # props
        self.prop_defs = []
        for i, p in enumerate(self.props):
            pd = load_prop(p.get("kind", ""))
            self.prop_defs.append(pd)
            if not pd.ok:
                self.errors.append(f"props[{i}] kind '{p.get('kind')}': {pd.problem}")
                continue
            px, py = float(p["x"]), float(p["y"])
            sgn = -1.0 if p.get("flip") else 1.0
            for col in pd.colliders:
                cx, cy = px + col[1] * sgn, py + col[2]
                if col[0] == "box":
                    hx, hy = col[3] / 2, col[4] / 2
                    ext = (cx - hx, cy - hy, cx + hx, cy + hy)
                    inside = lambda sx, sy: abs(sx - cx) <= hx and abs(sy - cy) <= hy
                else:
                    r = col[3]
                    ext = (cx - r, cy - r, cx + r, cy + r)
                    inside = lambda sx, sy: (sx - cx) ** 2 + (sy - cy) ** 2 <= r * r
                gx0, gx1 = int(math.floor(ext[0] - self.ox)), int(math.floor(ext[2] - self.ox))
                gy0, gy1 = int(math.floor(ext[1] - self.oy)), int(math.floor(ext[3] - self.oy))
                for gy in range(gy0, gy1 + 1):
                    for gx in range(gx0, gx1 + 1):
                        if not self.inb(gx, gy):
                            continue
                        n = 0
                        for a in range(SUBSAMPLE):
                            for b in range(SUBSAMPLE):
                                sx = self.ox + gx + (a + 0.5) / SUBSAMPLE
                                sy = self.oy + gy + (b + 0.5) / SUBSAMPLE
                                if inside(sx, sy):
                                    n += 1
                        if n >= BLOCK_SAMPLES and (gx, gy) not in self.blocked:
                            self.blocked[(gx, gy)] = "prop:" + p["kind"]
        # doors are always walkable
        for dr in self.doors:
            try:
                side, x, y, wd = dr["side"], int(dr["x"]), int(dr["y"]), int(dr.get("width", 1))
            except (KeyError, ValueError, TypeError):
                continue
            for k in range(max(1, wd)):
                c = (x - self.ox + (k if side in "NS" else 0), y - self.oy + (k if side in "EW" else 0))
                self.door_cells.add(c)
        for c in self.door_cells:
            self.blocked.pop(c, None)

    def walkable(self, gx, gy):
        return self.inb(gx, gy) and (gx, gy) not in self.blocked


# --------------------------------------------------------------------------------------------
# validation
# --------------------------------------------------------------------------------------------
def hue_of(hexcol):
    m = re.fullmatch(r"#([0-9a-fA-F]{6})", hexcol or "")
    if not m:
        return None
    v = m.group(1)
    r, g, b = (int(v[i:i + 2], 16) / 255 for i in (0, 2, 4))
    h, s, _v = colorsys.rgb_to_hsv(r, g, b)
    return h, s


def validate(room, rules, biome_intensity):
    E, W = room.errors, room.warnings
    d = room.d
    for key in ("version", "room", "biome", "origin", "size", "terrainRows", "doors", "markers", "zones"):
        if key not in d:
            E.append(f"missing top-level field '{key}'")
    if d.get("version") != 1:
        E.append(f"version must be 1, got {d.get('version')}")
    if room.w <= 0 or room.h <= 0:
        E.append("size must be positive")

    # props: prefab + position
    for i, p in enumerate(room.props):
        gx, gy = room.world_to_cell(float(p.get("x", 0)), float(p.get("y", 0)))
        if not room.inb(gx, gy):
            W.append(f"props[{i}] {p.get('kind')} at ({p.get('x')},{p.get('y')}) is outside the room grid")
        else:
            r = room.blocked.get((gx, gy))
            if r == "plateau" and p.get("group") == "frame":
                pass  # framing trees standing on a plateau top are intended (forest above the cliff)
            elif r in ("water", "plateau"):
                W.append(f"props[{i}] {p.get('kind')} at ({p.get('x')},{p.get('y')}) stands on {r}")

    # doors
    for i, dr in enumerate(room.doors):
        try:
            side, x, y, wd = dr["side"], int(dr["x"]), int(dr["y"]), int(dr.get("width", 1))
        except (KeyError, ValueError, TypeError):
            E.append(f"doors[{i}]: needs side, x, y, width")
            continue
        if side not in ("N", "E", "W", "S") or wd < 1:
            E.append(f"doors[{i}]: bad side '{side}' or width {wd}")
            continue
        gx, gy = x - room.ox, y - room.oy
        floor = room.data.get("floor") if hasattr(room, "data") else None
        if floor:  # contract v1.1: door cells sit on the row/column just outside the playable floor rect
            fx, fy, fw, fh = (int(v) for v in floor)
            on_edge = {"N": y == fy + fh, "S": y == fy - 1, "E": x == fx + fw, "W": x == fx - 1}[side]
        else:      # v1.0: door on the canvas edge
            on_edge = {"N": gy == room.h - 1, "S": gy == 0, "E": gx == room.w - 1, "W": gx == 0}[side]
        last = (gx + wd - 1, gy) if side in "NS" else (gx, gy + wd - 1)
        if not on_edge or not room.inb(gx, gy) or not room.inb(*last):
            E.append(f"doors[{i}] {side} at ({x},{y}) width {wd}: not on the room edge row/column or opening exceeds the edge")

    # markers
    mk = room.markers

    def check_point(label, pt):
        if not isinstance(pt, (list, tuple)) or len(pt) < 2:
            E.append(f"markers.{label}: expected [x,y]")
            return None
        gx, gy = room.world_to_cell(float(pt[0]), float(pt[1]))
        if not room.walkable(gx, gy):
            why = room.blocked.get((gx, gy), "outside grid" if not room.inb(gx, gy) else "?")
            E.append(f"markers.{label} ({pt[0]},{pt[1]}) is on a non-walkable cell ({why})")
        return gx, gy

    spawn_cell = check_point("spawn", mk.get("spawn")) if "spawn" in mk else None
    if "spawn" not in mk:
        E.append("markers.spawn missing")
    if "reward" in mk and mk["reward"]:
        check_point("reward", mk["reward"])
    es = mk.get("enemySpawns", [])
    if len(es) % 2:
        E.append("markers.enemySpawns: odd number of values")
    for i in range(0, len(es) - 1, 2):
        check_point(f"enemySpawns[{i // 2}]", [es[i], es[i + 1]])

    # combat core
    z = room.zones
    core = z.get("combatCore")
    comp = rules["composition"]
    core_area = 0
    if core and len(core) == 4:
        cx, cy, cw, ch = core
        bad = {}
        for wy in range(cy, cy + ch):
            for wx in range(cx, cx + cw):
                gx, gy = wx - room.ox, wy - room.oy
                if not room.inb(gx, gy):
                    bad.setdefault("outside grid", []).append((wx, wy))
                elif (gx, gy) in room.blocked:
                    bad.setdefault(room.blocked[(gx, gy)], []).append((wx, wy))
        for why, cells in sorted(bad.items()):
            ex = ", ".join(f"({a},{b})" for a, b in cells[:5])
            E.append(f"combat core not free: {len(cells)} cell(s) {why}; e.g. {ex}")
        if cw < comp["combatCoreMinWidth"] or ch < comp["combatCoreMinHeight"]:
            W.append(f"combat core {cw}x{ch} is smaller than {comp['combatCoreMinWidth']}x{comp['combatCoreMinHeight']} (art-rules)")
        core_area = sum(1 for wy in range(cy, cy + ch) for wx in range(cx, cx + cw) if room.inb(wx - room.ox, wy - room.oy))
    else:
        W.append("zones.combatCore missing (density / free-core checks skipped)")

    # reachability
    stats = {}
    if spawn_cell and room.walkable(*spawn_cell):
        seen = {spawn_cell}
        stack = [spawn_cell]
        while stack:
            cx_, cy_ = stack.pop()
            for n in ((cx_ + 1, cy_), (cx_ - 1, cy_), (cx_, cy_ + 1), (cx_, cy_ - 1)):
                if n not in seen and room.walkable(*n):
                    seen.add(n)
                    stack.append(n)
        stats["reachable cells"] = f"{len(seen)}/{room.w * room.h - len(room.blocked)} walkable"
        for i, dr in enumerate(room.doors):
            try:
                side, x, y, wd = dr["side"], int(dr["x"]), int(dr["y"]), int(dr.get("width", 1))
            except (KeyError, ValueError, TypeError):
                continue
            cells = [(x - room.ox + (k if side in "NS" else 0), y - room.oy + (k if side in "EW" else 0)) for k in range(max(1, wd))]
            if not any(c in seen for c in cells):
                E.append(f"exit unreachable from spawn: doors[{i}] {side} at ({x},{y})")
        for lab, pts in (("reward", [mk["reward"]] if mk.get("reward") else []),
                         ("enemy spawn", [[es[i], es[i + 1]] for i in range(0, len(es) - 1, 2)])):
            for pt in pts:
                c = room.world_to_cell(float(pt[0]), float(pt[1]))
                if room.walkable(*c) and c not in seen:
                    W.append(f"{lab} at ({pt[0]},{pt[1]}) is not reachable from spawn")

    # ---- warnings from art-rules
    lt = rules["lighting"]
    n = len(room.lights)
    if n < lt["pointLightsMin"] or n > lt["pointLightsMax"]:
        W.append(f"point lights: {n}, art-rules wants {lt['pointLightsMin']}..{lt['pointLightsMax']}")
    warm = 0
    for i, L in enumerate(room.lights):
        hs = hue_of(L.get("color"))
        if hs is None:
            E.append(f"lights[{i}]: color must be #RRGGBB")
            continue
        if float(L.get("radius", 0)) <= 0:
            E.append(f"lights[{i}]: radius must be > 0")
        if lt["warmHueMin"] <= hs[0] <= lt["warmHueMax"] and hs[1] > 0.2:
            warm += 1
    if warm < lt["warmLightsMin"]:
        W.append(f"warm lights: {warm}, art-rules wants >= {lt['warmLightsMin']} (hue {lt['warmHueMin']}..{lt['warmHueMax']})")
    if not (lt["globalIntensityMin"] <= biome_intensity <= lt["globalIntensityMax"]):
        W.append(f"biome global light intensity {biome_intensity} outside {lt['globalIntensityMin']}..{lt['globalIntensityMax']}")

    # density gradient
    if core and len(core) == 4 and core_area:
        cx, cy, cw, ch = core
        inside = outside = 0
        items = [(float(p["x"]), float(p["y"])) for p in room.props] + [(float(a["x"]), float(a["y"])) for a in room.decals]
        for (x, y) in items:
            if cx <= x < cx + cw and cy <= y < cy + ch:
                inside += 1
            elif room.inb(*room.world_to_cell(x, y)):
                outside += 1
        out_area = room.w * room.h - core_area
        di, do = inside / core_area, outside / max(1, out_area)
        stats["density in/out per tile"] = f"{di:.3f} / {do:.3f}"
        if di > 0 and do / di < comp["minEdgeToCoreDensity"]:
            W.append(f"density gradient: outside/inside = {do / di:.2f}, art-rules wants >= {comp['minEdgeToCoreDensity']} (props+decals)")
        elif di == 0 and outside == 0:
            W.append("no props or decals at all")

    # scatter CV
    pts = [(float(p["x"]), float(p["y"])) for p in room.props]
    if len(pts) >= 4:
        nn = []
        for i, a in enumerate(pts):
            nn.append(min(math.hypot(a[0] - b[0], a[1] - b[1]) for j, b in enumerate(pts) if j != i))
        mean = sum(nn) / len(nn)
        sd = math.sqrt(sum((v - mean) ** 2 for v in nn) / len(nn))
        cv = sd / mean if mean > 0 else 0.0
        stats["prop scatter CV"] = f"{cv:.2f} ({len(pts)} props)"
        if not (comp["minScatterCv"] <= cv <= comp["maxScatterCv"]):
            W.append(f"prop scatter CV {cv:.2f} outside {comp['minScatterCv']}..{comp['maxScatterCv']} ({'too regular' if cv < comp['minScatterCv'] else 'too clumped'})")
    else:
        W.append(f"only {len(pts)} prop(s): scatter CV not measurable (need >= 4)")

    # identical edge runs
    maxrun = comp["maxIdenticalRun"]
    layers = []
    layers.append(("terrain", {k: t["id"] for k, t in room.ground_tile.items() if t and "center" not in t["role"]}))
    layers.append(("overlay", {k: t["id"] for k, t in room.overlay_tile.items() if "center" not in t["role"]}))
    layers.append(("plateau", {k: t["id"] for k, t in room.elev_tile.items() if "center" not in t["role"]}))
    wl = {}
    for wx, wy, t in room.wall_tiles:
        wl[(wx - room.ox, wy - room.oy)] = t["id"]
    layers.append(("wall", wl))
    for name, g in layers:
        for horizontal in (True, False):
            lines = {}
            for (gx, gy), tid in g.items():
                lines.setdefault(gy if horizontal else gx, {})[gx if horizontal else gy] = tid
            for ln, cells in sorted(lines.items()):
                run, prev, start = 0, None, None
                for pos in sorted(cells):
                    tid = cells[pos]
                    if prev is not None and pos == prev[0] + 1 and tid == prev[1]:
                        run += 1
                    else:
                        run, start = 1, pos
                    prev = (pos, tid)
                    if run == maxrun + 1:
                        a = (room.ox + start, room.oy + ln) if horizontal else (room.ox + ln, room.oy + start)
                        W.append(f"identical edge run > {maxrun}: {name} '{tid}' {'row' if horizontal else 'column'} from {a} (break with a bend/decal/prop)")

    # focal
    prefixes = comp["focalNamePrefixes"]
    focal = z.get("focal")
    if comp.get("focalRequired", True):
        if not focal:
            W.append("zones.focal missing")
        else:
            near = [p for p in room.props if any(p["kind"].startswith(pr) for pr in prefixes)
                    and math.hypot(float(p["x"]) - focal[0], float(p["y"]) - focal[1]) <= 2.5]
            if not near:
                W.append(f"no focal object (prefix {prefixes}) within 2.5 tiles of zones.focal {focal}")
            fk = z.get("focalKind")
            if fk and not any(p["kind"] == fk and math.hypot(float(p["x"]) - focal[0], float(p["y"]) - focal[1]) <= 3.5 for p in room.props):
                W.append(f"zones.focalKind '{fk}' not found near zones.focal")
    stats["ground tiles"] = f"{sum(1 for t in room.ground_tile.values() if t)}/{room.w * room.h}"
    return stats


def print_report(room, stats, out=sys.stdout):
    E, W = room.errors, room.warnings
    out.write(f"== VALIDATION  {room.name}  ({room.w}x{room.h}, origin {room.ox},{room.oy}) ==\n")
    out.write(f"ERRORS ({len(E)})\n")
    for i, m in enumerate(E, 1):
        out.write(f"  E{i:02d} {m}\n")
    out.write(f"WARNINGS ({len(W)})\n")
    for i, m in enumerate(W, 1):
        out.write(f"  W{i:02d} {m}\n")
    if stats:
        out.write("STATS  " + " | ".join(f"{k}: {v}" for k, v in stats.items()) + "\n")
    out.write("RESULT " + ("FAIL" if E else "PASS") + f" ({len(E)} errors, {len(W)} warnings)\n")


# --------------------------------------------------------------------------------------------
# rendering
# --------------------------------------------------------------------------------------------
def get_font(size):
    try:
        return ImageFont.load_default(size=size)
    except TypeError:
        return ImageFont.load_default()


class Canvas:
    """Native-resolution RGB canvas mapped to world tile coordinates."""

    def __init__(self, x0, y0, x1, y1):
        self.x0, self.y0, self.x1, self.y1 = x0, y0, x1, y1      # world tile bbox, x1/y1 exclusive
        self.img = Image.new("RGB", ((x1 - x0) * TILE, (y1 - y0) * TILE), VOID_COLOR)

    def px(self, wx, wy):
        return (wx - self.x0) * TILE, (self.y1 - wy) * TILE

    def paste_tile(self, img, wx, wy):
        """paste an image whose bottom-left is at world tile corner (wx, wy)."""
        x, y = self.px(wx, wy)
        self.img.paste(img, (int(round(x)), int(round(y - img.height))), img)

    def paste_pivot(self, img, wx, wy, pivot, flip=False):
        if flip:
            img = ImageOps.mirror(img)
            pivot = (1.0 - pivot[0], pivot[1])
        x, y = self.px(wx, wy)
        left = x - pivot[0] * img.width
        bottom = y + pivot[1] * img.height
        self.img.paste(img, (int(round(left)), int(round(bottom - img.height))), img)


def missing_tile_img(c=(255, 0, 255)):
    im = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 255))
    dr = ImageDraw.Draw(im)
    dr.rectangle([0, 0, TILE - 1, TILE - 1], outline=c)
    dr.line([0, 0, TILE - 1, TILE - 1], fill=c)
    dr.line([0, TILE - 1, TILE - 1, 0], fill=c)
    return im


def sprite_image(path):
    return Image.open(path).convert("RGBA")


def gate_items(room):
    """Preview approximation of the gates: list of (art path, pivot world x, pivot world y)."""
    items = []
    gf = os.path.join(PROPS_ART_DIR, "gate_front.png")
    gp = os.path.join(PROPS_ART_DIR, "gate_pier.png")
    for dr in room.doors:
        try:
            side, x, y, wd = dr["side"], int(dr["x"]), int(dr["y"]), int(dr.get("width", 1))
        except (KeyError, ValueError, TypeError):
            continue
        if side == "N":
            items.append((gf, x + wd / 2.0, float(y)))
        elif side in "EW":
            cx = x + 0.5
            items.append((gp, cx, float(y + wd)))          # pier north of the opening
            items.append((gp, cx, float(y - 3)))           # pier south of the opening
        else:   # S: piers left/right of the opening (approximation, no S art exists)
            cy = float(y)
            items.append((gp, x - 1.5, cy))
            items.append((gp, x + wd + 0.5, cy))
    return items


def compute_bbox(room):
    x0, y0, x1, y1 = room.ox, room.oy, room.ox + room.w, room.oy + room.h
    ext = []

    def grow(l, b, r, t):
        ext.append((l, b, r, t))

    for art, px_, py_ in gate_items(room):
        im = Image.open(art)
        piv = png_pivot(art)
        w, h = im.width / TILE, im.height / TILE
        grow(px_ - piv[0] * w, py_ - piv[1] * h, px_ + (1 - piv[0]) * w, py_ + (1 - piv[1]) * h)
    for p, pd in zip(room.props, room.prop_defs):
        if not pd or not pd.ok:
            continue
        for png, ox, oy, _f, _o in pd.sprites:
            im = Image.open(png)
            piv = png_pivot(png)
            w, h = im.width / TILE, im.height / TILE
            px_, py_ = float(p["x"]) + ox, float(p["y"]) + oy
            grow(px_ - piv[0] * w, py_ - piv[1] * h, px_ + (1 - piv[0]) * w, py_ + (1 - piv[1]) * h)
    for l, b, r, t in ext:
        x0 = min(x0, max(int(math.floor(l)), room.ox - MAX_EXTEND))
        y0 = min(y0, max(int(math.floor(b)), room.oy - MAX_EXTEND))
        x1 = max(x1, min(int(math.ceil(r)), room.ox + room.w + MAX_EXTEND))
        y1 = max(y1, min(int(math.ceil(t)), room.oy + room.h + MAX_EXTEND))
    return x0, y0, x1, y1


def render(room, args, biome_light):
    cat = room.cat
    cv = Canvas(*compute_bbox(room))
    miss = missing_tile_img()
    # 1 terrain
    for gy in range(room.h):
        for gx in range(room.w):
            t = room.ground_tile.get((gx, gy))
            cv.paste_tile(cat.image(t) if t else miss, room.ox + gx, room.oy + gy)
    # 2 overlays
    for (gx, gy), t in sorted(room.overlay_tile.items()):
        cv.paste_tile(cat.image(t), room.ox + gx, room.oy + gy)
    # 3 plateaus
    for (gx, gy), t in sorted(room.elev_tile.items()):
        cv.paste_tile(cat.image(t), room.ox + gx, room.oy + gy)
    # 4 decals (x,y = sprite centre)
    for t, x, y in room.decal_draw:
        im = cat.image(t)
        wx, wy = (x - im.width / TILE / 2, y - im.height / TILE / 2) if DECAL_ANCHOR_CENTER else (x, y)
        px, py = cv.px(wx, wy)
        cv.img.paste(im, (int(round(px)), int(round(py - im.height))), im)
    # 5 walls: lower rows first so caps are on top
    for wx, wy, t in sorted(room.wall_tiles, key=lambda e: e[1]):
        cv.paste_tile(cat.image(t), wx, wy)
    # 6 props + gates, Y-sorted by pivot y (higher y first)
    draws = []
    for i, (p, pd) in enumerate(zip(room.props, room.prop_defs)):
        if not pd or not pd.ok:
            continue
        draws.append((float(p["y"]), float(p["x"]), i, "prop", p, pd))
    for j, (art, gx_, gy_) in enumerate(gate_items(room)):
        draws.append((gy_, gx_, 10000 + j, "gate", art, None))
    draws.sort(key=lambda d: (-d[0], d[1], d[2]))
    for py_, px_, _i, kind, obj, pd in draws:
        if kind == "prop":
            flip = bool(obj.get("flip"))
            sgn = -1.0 if flip else 1.0
            for png, ox, oy, sf, _o in pd.sprites:
                cv.paste_pivot(sprite_image(png), px_ + ox * sgn, py_ + oy, png_pivot(png), flip=(flip != sf))
        else:
            cv.paste_pivot(sprite_image(obj), px_, py_, png_pivot(obj))
    return cv


def to_scaled(cv, scale):
    return cv.img.resize((cv.img.width * scale, cv.img.height * scale), Image.NEAREST)


def apply_lighting(img, cv, room, scale, biome_light):
    gcol, gint = biome_light
    base = tuple(min(255, int(round(c * gint * 255))) for c in gcol)
    lightmap = Image.new("RGB", img.size, base)
    glow = Image.new("RGB", img.size, (0, 0, 0))
    grad = Image.radial_gradient("L")      # 0 centre -> ~180 at the edge midpoint (255 only in the corners)
    for L in room.lights:
        try:
            col = [int(L["color"][i:i + 2], 16) / 255 for i in (1, 3, 5)]
            r = float(L["radius"]) * TILE * scale
            inten = float(L.get("intensity", 1.0))
        except (KeyError, ValueError, TypeError):
            continue
        if r <= 1:
            continue
        d = int(round(r * 2))
        fall = grad.resize((d, d), Image.BICUBIC).point(lambda v: int(255 * (max(0.0, 1 - v / 180.0) ** 2)))
        tint = Image.merge("RGB", [fall.point(lambda v, c=c: int(min(255, v * c * min(inten, 1.2)))) for c in col])
        px, py = cv.px(float(L["x"]), float(L["y"]))
        pos = (int(round(px * scale - r)), int(round(py * scale - r)))
        tl = Image.new("RGB", img.size, (0, 0, 0))
        tl.paste(tint, pos)
        lightmap = ImageChops.add(lightmap, tl)
        glow = ImageChops.add(glow, tl)
    out = ImageChops.multiply(img, lightmap)
    return ImageChops.add(out, glow.point(lambda v: int(v * 0.18)))


def draw_grid_overlay(img, cv, room, scale, walk):
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)
    t = TILE * scale
    font = get_font(max(9, 4 * scale + 3))
    if walk:
        for (gx, gy), why in room.blocked.items():
            x, y = cv.px(room.ox + gx, room.oy + gy + 1)
            col = (255, 40, 40, 70) if why != "water" else (60, 120, 255, 70)
            dr.rectangle([x * scale, y * scale, x * scale + t - 1, y * scale + t - 1], fill=col)
    for wx in range(cv.x0, cv.x1 + 1):
        x = (wx - cv.x0) * t
        strong = wx % 5 == 0
        dr.line([x, 0, x, img.height], fill=(255, 255, 255, 70 if strong else 28))
    for wy in range(cv.y0, cv.y1 + 1):
        y = (cv.y1 - wy) * t
        strong = wy % 5 == 0
        dr.line([0, y, img.width, y], fill=(255, 255, 255, 70 if strong else 28))
    # room bounds
    x0, y1 = cv.px(room.ox, room.oy)
    x1, y0 = cv.px(room.ox + room.w, room.oy + room.h)
    dr.rectangle([x0 * scale, y0 * scale, x1 * scale - 1, y1 * scale - 1], outline=(255, 255, 255, 110))
    for wx in range(cv.x0, cv.x1):
        if wx % 5 == 0:
            x, y = (wx - cv.x0) * t, 1
            dr.text((x + 2, y), str(wx), fill=(255, 255, 255, 220), font=font)
    for wy in range(cv.y0, cv.y1):
        if wy % 5 == 0:
            x, y = 1, (cv.y1 - wy - 1) * t
            dr.text((x, y + 1), str(wy), fill=(255, 255, 255, 220), font=font)
    # door cells
    for gx, gy in room.door_cells:
        x, y = cv.px(room.ox + gx, room.oy + gy + 1)
        dr.rectangle([x * scale, y * scale, x * scale + t - 1, y * scale + t - 1], outline=(255, 255, 0, 230))

    def pt(x, y):
        px, py = cv.px(x, y)
        return px * scale, py * scale

    mk = room.markers
    rr = max(4, t * 0.3)
    if mk.get("spawn"):
        x, y = pt(*mk["spawn"][:2])
        dr.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(40, 220, 80, 200), outline=(255, 255, 255, 255))
    if mk.get("reward"):
        x, y = pt(*mk["reward"][:2])
        dr.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(255, 205, 40, 210), outline=(255, 255, 255, 255))
    es = mk.get("enemySpawns", [])
    for i in range(0, len(es) - 1, 2):
        x, y = pt(es[i], es[i + 1])
        dr.ellipse([x - rr * 0.8, y - rr * 0.8, x + rr * 0.8, y + rr * 0.8], fill=(235, 40, 40, 200), outline=(255, 255, 255, 255))
    core = room.zones.get("combatCore")
    if core and len(core) == 4:
        xa, ya = pt(core[0], core[1] + core[3])
        xb, yb = pt(core[0] + core[2], core[1])
        dash = max(4, t // 2)
        col = (0, 230, 240, 255)
        for xx in range(int(xa), int(xb), dash * 2):
            dr.line([xx, ya, min(xx + dash, xb), ya], fill=col, width=2)
            dr.line([xx, yb, min(xx + dash, xb), yb], fill=col, width=2)
        for yy in range(int(ya), int(yb), dash * 2):
            dr.line([xa, yy, xa, min(yy + dash, yb)], fill=col, width=2)
            dr.line([xb, yy, xb, min(yy + dash, yb)], fill=col, width=2)
    foc = room.zones.get("focal")
    if foc:
        x, y = pt(*foc[:2])
        k = t * 0.6
        dr.line([x - k, y, x + k, y], fill=(255, 0, 255, 255), width=2)
        dr.line([x, y - k, x, y + k], fill=(255, 0, 255, 255), width=2)
    out = img.convert("RGBA")
    out.alpha_composite(ov)
    return out.convert("RGB")


def add_legend(img, room, args, result_line):
    lines = [f"{room.name}  {room.w}x{room.h}  origin ({room.ox},{room.oy})  scale x{args.scale}  "
             f"lighting {'off' if args.no_light else 'on (approximate)'}"]
    lines.append("PREVIEW APPROXIMATION: gates (gate_front N, gate_pier E/W/S) are drawn at the door openings, final placement is up to the importer.")
    if args.grid:
        lines.append("markers: green=spawn  gold=reward  red=enemy spawns  cyan dashed=combat core  magenta cross=focal  yellow box=door cells")
    if args.walk:
        lines.append("walk overlay: red = blocked (wall/prop/plateau), blue = water")
    if result_line:
        lines.append(result_line)
    font = get_font(max(10, 4 * args.scale))
    lh = (font.size if hasattr(font, "size") else 10) + 4
    wrapped = []
    for ln in lines:
        cur = ""
        for word in ln.split(" "):
            trial = (cur + " " + word).strip()
            if cur and font.getlength(trial) > img.width - 12:
                wrapped.append(cur)
                cur = word
            else:
                cur = trial
        wrapped.append(cur)
    out = Image.new("RGB", (img.width, img.height + lh * len(wrapped) + 6), (24, 26, 32))
    out.paste(img, (0, 0))
    dr = ImageDraw.Draw(out)
    for i, ln in enumerate(wrapped):
        dr.text((6, img.height + 3 + i * lh), ln, fill=(220, 220, 225), font=font)
    return out


# --------------------------------------------------------------------------------------------
def main():
    ap = argparse.ArgumentParser(description="EmberWick layout renderer + validator")
    ap.add_argument("layout")
    ap.add_argument("--out", help="output PNG (omit with --validate to only validate)")
    ap.add_argument("--scale", type=int, default=2)
    ap.add_argument("--validate", action="store_true")
    ap.add_argument("--no-light", action="store_true")
    ap.add_argument("--grid", action="store_true")
    ap.add_argument("--walk", action="store_true", help="tint non-walkable cells")
    args = ap.parse_args()
    if not args.out and not args.validate:
        ap.error("give --out and/or --validate")

    with open(args.layout, encoding="utf-8") as fh:
        data = json.load(fh)
    rules = json.load(open(os.path.join(CATALOG_DIR, "art-rules.json"), encoding="utf-8"))
    cat = Catalog()
    biome_light = load_biome_light()
    room = Room(data, cat)
    room.resolve()
    room.build_walkability()
    stats = {}
    result_line = None
    if args.validate:
        stats = validate(room, rules, biome_light[1])
        print_report(room, stats)
        result_line = f"validation: {'FAIL' if room.errors else 'PASS'} ({len(room.errors)} errors, {len(room.warnings)} warnings)"
    if args.out:
        cv = render(room, args, biome_light)
        img = to_scaled(cv, args.scale)
        if not args.no_light:
            img = apply_lighting(img, cv, room, args.scale, biome_light)
        if args.grid or args.walk:
            img = draw_grid_overlay(img, cv, room, args.scale, args.walk)
        img = add_legend(img, room, args, result_line)
        os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
        img.save(args.out)
        print(f"wrote {args.out} ({img.width}x{img.height})")
    sys.exit(1 if (args.validate and room.errors) else 0)


if __name__ == "__main__":
    main()
