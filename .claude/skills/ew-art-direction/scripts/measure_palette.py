#!/usr/bin/env python3
"""Measure palette anchors and saturation of pixel-art sheets.

Usage: python measure_palette.py [--top N] [--merge D] [--alpha A] a.png b.png ...
Prints JSON: per-file stats (opaque px, mean HSV saturation, top colours, darkest frequent colour)
plus overall merged anchors. Near-duplicate colours (RGB euclidean < D, default 12) are merged
into the more frequent one. Pixels with alpha < A (default 200) are ignored.
"""
import sys, json, colorsys, argparse
from collections import Counter
from PIL import Image


def load(path, amin):
    im = Image.open(path).convert("RGBA")
    return Counter((r, g, b) for r, g, b, a in (im.get_flattened_data() if hasattr(im, "get_flattened_data") else im.getdata()) if a >= amin)


def merge(counter, dist):
    out = []  # [rgb, count]
    for rgb, n in counter.most_common():
        for e in out:
            if sum((x - y) ** 2 for x, y in zip(rgb, e[0])) < dist * dist:
                e[1] += n
                break
        else:
            out.append([rgb, n])
    out.sort(key=lambda e: -e[1])
    return out


def hexs(rgb):
    return "#%02X%02X%02X" % tuple(rgb)


def sat(counter):
    tot = sum(counter.values())
    if not tot:
        return 0.0
    s = sum(colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[1] * n for (r, g, b), n in counter.items())
    return s / tot


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--top", type=int, default=16)
    ap.add_argument("--merge", type=float, default=12)
    ap.add_argument("--alpha", type=int, default=200)
    a = ap.parse_args()
    overall = Counter()
    files = {}
    for f in a.files:
        c = load(f, a.alpha)
        overall.update(c)
        m = merge(c, a.merge)
        tot = sum(c.values())
        # outline candidate: most frequent colour with value < 0.25
        dark = [e for e in m if colorsys.rgb_to_hsv(*(x / 255 for x in e[0]))[2] < 0.25]
        files[f] = {
            "opaquePixels": tot,
            "meanSaturation": round(sat(c), 4),
            "top": [{"hex": hexs(e[0]), "share": round(e[1] / tot, 4)} for e in m[: a.top]],
            "outlineCandidate": hexs(dark[0][0]) if dark else None,
        }
    m = merge(overall, a.merge)
    tot = sum(overall.values())
    dark = [e for e in m if colorsys.rgb_to_hsv(*(x / 255 for x in e[0]))[2] < 0.25]
    res = {
        "files": files,
        "overall": {
            "opaquePixels": tot,
            "meanSaturation": round(sat(overall), 4),
            "maxFileMeanSaturation": max(v["meanSaturation"] for v in files.values()),
            "anchors": [{"hex": hexs(e[0]), "share": round(e[1] / tot, 4),
                         "hsv": [round(x, 3) for x in colorsys.rgb_to_hsv(*(y / 255 for y in e[0]))]} for e in m[: a.top]],
            "outline": hexs(dark[0][0]) if dark else None,
        },
    }
    print(json.dumps(res, indent=2))


if __name__ == "__main__":
    main()
