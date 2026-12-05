"""
EmberWick tileset analysis helper (read-only on the source PNG).

Produces OBJECTIVE per-cell measurements and an evidence render so that tile roles are labeled from what the pixels
show, never from file names. It does not label roles itself: a reviewer (human or agent) looks at the render and the
metrics, then writes the catalog entry.

Usage:
  python analyze_sheet.py <sheet.png> <out_dir> [--grid 16] [--scale 6] [--name NAME]

Outputs (in out_dir):
  <name>_grid.png     sheet on magenta, upscaled, yellow grid, every cell labeled "col,row" (and px origin x,y)
  <name>_cells.json   per non-empty cell: col,row,x,y (px from TOP-LEFT), coverage, edge opacity (N,E,S,W),
                      mean RGB, top-3 colors, duplicate-of (identical pixels elsewhere)
"""
import argparse
import hashlib
import json
import os
from collections import Counter

from PIL import Image, ImageDraw

MAGENTA = (255, 0, 255, 255)
GRID = (255, 255, 0, 255)


def edge_opacity(px, x0, y0, g):
    def frac(coords):
        coords = list(coords)
        return round(sum(1 for (x, y) in coords if px[x, y][3] > 0) / len(coords), 2)
    return {
        "N": frac((x0 + i, y0) for i in range(g)),
        "E": frac((x0 + g - 1, y0 + i) for i in range(g)),
        "S": frac((x0 + i, y0 + g - 1) for i in range(g)),
        "W": frac((x0, y0 + i) for i in range(g)),
    }


def analyze(path, out_dir, grid, scale, name):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    px = im.load()
    cols, rows = w // grid, h // grid
    cells, seen = [], {}
    for r in range(rows):
        for c in range(cols):
            x0, y0 = c * grid, r * grid
            region = im.crop((x0, y0, x0 + grid, y0 + grid))
            data = [px[x, y] for y in range(y0, y0 + grid) for x in range(x0, x0 + grid)]
            opaque = [p for p in data if p[3] > 0]
            if not opaque:
                continue
            digest = hashlib.sha1(region.tobytes()).hexdigest()[:12]
            top = Counter((p[0], p[1], p[2]) for p in opaque).most_common(3)
            n = len(opaque)
            cell = {
                "col": c, "row": r, "x": x0, "y": y0,
                "coverage": round(n / len(data), 2),
                "edges": edge_opacity(px, x0, y0, grid),
                "mean_rgb": [round(sum(p[i] for p in opaque) / n) for i in range(3)],
                "top_colors": ["#%02x%02x%02x" % col for col, _ in top],
                "hash": digest,
            }
            if digest in seen:
                cell["duplicate_of"] = seen[digest]
            else:
                seen[digest] = f"{c},{r}"
            cells.append(cell)

    os.makedirs(out_dir, exist_ok=True)
    with open(os.path.join(out_dir, f"{name}_cells.json"), "w", encoding="utf-8") as f:
        json.dump({"sheet": path.replace("\\", "/"), "size": [w, h], "grid": grid,
                   "cols": cols, "rows": rows, "cells": cells}, f, indent=1)

    bg = Image.new("RGBA", im.size, MAGENTA)
    bg.alpha_composite(im)
    big = bg.resize((w * scale, h * scale), Image.NEAREST)
    d = ImageDraw.Draw(big)
    g = grid * scale
    for x in range(0, big.width + 1, g):
        d.line([(x, 0), (x, big.height)], fill=GRID, width=1)
    for y in range(0, big.height + 1, g):
        d.line([(0, y), (big.width, y)], fill=GRID, width=1)
    for c in range(cols):
        for r in range(rows):
            d.text((c * g + 2, r * g + 1), f"{c},{r}", fill=(255, 255, 255, 255))
    big.save(os.path.join(out_dir, f"{name}_grid.png"))
    return len(cells)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("sheet")
    ap.add_argument("out_dir")
    ap.add_argument("--grid", type=int, default=16)
    ap.add_argument("--scale", type=int, default=6)
    ap.add_argument("--name")
    a = ap.parse_args()
    nm = a.name or os.path.splitext(os.path.basename(a.sheet))[0]
    print(nm, analyze(a.sheet, a.out_dir, a.grid, a.scale, nm), "non-empty cells")
