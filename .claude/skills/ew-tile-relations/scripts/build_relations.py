"""
EmberWick tile relations builder (reads catalogs, writes derived data; never edits catalogs or sprites).

Wang corner model: a tile is described by the terrains at its 4 corners (NW, NE, SE, SW). Two tiles may sit side by side
when the touching corners match. From that rule this script DERIVES (never assumes):
  * adjacency lists per tile (E and S neighbours; W and N are the inverse),
  * per terrain pair, which of the 16 corner combinations exist -> what a full autotile needs and what is missing,
  * catalog sanity checks against the measured evidence (rect inside sheet, cell not empty, duplicates).

Usage:
  python build_relations.py <catalog_dir> <evidence_dir> <out_json> <out_md>
"""
import itertools
import json
import os
import sys
from collections import defaultdict

CORNERS = ("NW", "NE", "SE", "SW")
CORNER_LAYERS = {"ground", "ground_overlay", "water", "elevation"}
ROLE_NAMES = {  # key = corners in order NW, NE, SE, SW; A/B = the two terrains of the pair (alphabetical)
    "AAAA": "all A", "BBBB": "all B",
    "AABB": "A top / B bottom", "BBAA": "B top / A bottom", "ABBA": "A left / B right", "BAAB": "B left / A right",
    "AAAB": "B only SW", "AABA": "B only SE", "ABAA": "B only NE", "BAAA": "B only NW",
    "ABBB": "A only NW", "BABB": "A only NE", "BBAB": "A only SE", "BBBA": "A only SW",
    "ABAB": "diagonal A NW+SE", "BABA": "diagonal A NE+SW",
}


def load_catalogs(cat_dir):
    tiles, sheets = [], []
    for fn in sorted(os.listdir(cat_dir)):
        if not fn.endswith(".catalog.json"):
            continue
        with open(os.path.join(cat_dir, fn), encoding="utf-8") as f:
            data = json.load(f)
        sheets.append(data)
        for t in data.get("tiles", []):
            t["_sheet_id"] = data["sheet_id"]
            t["_sheet"] = data["sheet"]
            tiles.append(t)
    return sheets, tiles


def check(sheets, tiles, ev_dir):
    issues = []
    ids = set()
    for t in tiles:
        tid = t.get("id")
        if tid in ids:
            issues.append(f"duplicate id {tid}")
        ids.add(tid)
        role = t.get("role", "")
        if t.get("layer") in CORNER_LAYERS and role not in ("unknown", "anim_frame", "single")                 and not role.startswith("strip_") and not t.get("corners"):
            issues.append(f"{tid}: layer {t.get('layer')} needs corners")
        if t.get("role") == "unknown" and t.get("verified"):
            issues.append(f"{tid}: unknown role cannot be verified")
    for s in sheets:
        ev = os.path.join(ev_dir, f"{s['sheet_id']}_cells.json")
        if not os.path.exists(ev):
            issues.append(f"{s['sheet_id']}: no evidence cells json")
            continue
        with open(ev, encoding="utf-8") as f:
            cells = {(c["x"], c["y"]): c for c in json.load(f)["cells"]}
        w, h = s.get("size", [0, 0])
        for t in s.get("tiles", []):
            r = t.get("rect", {})
            if r.get("x", 0) + r.get("w", 0) > w or r.get("y", 0) + r.get("h", 0) > h:
                issues.append(f"{t['id']}: rect outside sheet")
            g = s.get("grid")
            on_grid = r.get("x", 0) % g == 0 and r.get("y", 0) % g == 0
            if on_grid and r.get("w") == g and r.get("h") == g and (r.get("x"), r.get("y")) not in cells:
                issues.append(f"{t['id']}: rect is an empty cell in the evidence")
    return issues


def relations(tiles):
    usable = [t for t in tiles if t.get("verified") and t.get("corners") and t.get("layer") in CORNER_LAYERS]
    adj = {}
    for a in usable:
        ca = a["corners"]
        east = [b["id"] for b in usable if b["layer"] == a["layer"] and ca["NE"] == b["corners"]["NW"] and ca["SE"] == b["corners"]["SW"]]
        south = [b["id"] for b in usable if b["layer"] == a["layer"] and ca["SW"] == b["corners"]["NW"] and ca["SE"] == b["corners"]["NE"]]
        adj[a["id"]] = {"E": east, "S": south}

    # coverage of the 16 combinations per (layer, terrain pair)
    by_pair = defaultdict(lambda: defaultdict(list))
    for t in usable:
        terr = sorted(set(t["corners"].values()))
        if len(terr) > 2:
            continue
        pairs = [tuple(terr)] if len(terr) == 2 else []
        for pair in pairs:
            key = "".join("A" if t["corners"][c] == pair[0] else "B" for c in CORNERS)
            by_pair[(t["layer"], pair)][key].append(t["id"])
    # pure tiles count for every pair that includes their terrain
    pure = defaultdict(list)
    for t in usable:
        terr = set(t["corners"].values())
        if len(terr) == 1:
            pure[(t["layer"], terr.pop())].append(t["id"])
    coverage = []
    for (layer, (ta, tb)), combos in sorted(by_pair.items()):
        combos = dict(combos)
        combos["AAAA"] = pure.get((layer, ta), []) + pure.get(("ground", ta), [])
        combos["BBBB"] = pure.get((layer, tb), []) + pure.get(("ground", tb), [])
        for key, terr in (("AAAA", ta), ("BBBB", tb)):
            if terr == "void":  # empty cell: always available on an overlay layer
                combos[key] = ["<empty>"]
        allkeys = ["".join(p) for p in itertools.product("AB", repeat=4)]
        present = {k: v for k, v in combos.items() if v}
        missing = [k for k in allkeys if k not in present]
        coverage.append({
            "layer": layer, "A": ta, "B": tb,
            "present": {k: present[k] for k in sorted(present)},
            "missing": missing,
            "missing_named": [ROLE_NAMES.get(k, k) for k in missing],
            "blob_ready": all(k in present for k in ("AABB", "BBAA", "ABBA", "BAAB", "AAAB", "AABA", "ABAA", "BAAA",
                                                       "ABBB", "BABB", "BBAB", "BBBA")),
        })
    return adj, coverage


def main():
    cat_dir, ev_dir, out_json, out_md = sys.argv[1:5]
    sheets, tiles = load_catalogs(cat_dir)
    issues = check(sheets, tiles, ev_dir)
    adj, coverage = relations(tiles)
    stats = {
        "sheets": len(sheets), "tiles": len(tiles),
        "verified": sum(1 for t in tiles if t.get("verified")),
        "unknown": sum(1 for t in tiles if t.get("role") == "unknown"),
    }
    os.makedirs(os.path.dirname(out_json), exist_ok=True)
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump({"stats": stats, "issues": issues, "coverage": coverage, "adjacency": adj}, f, indent=1)

    lines = ["# Tile relations report (generated by build_relations.py, do not edit)", "",
             f"Sheets {stats['sheets']} · tiles {stats['tiles']} · verified {stats['verified']} · unknown {stats['unknown']}", ""]
    lines += ["## Catalog issues", ""] + ([f"- {i}" for i in issues] or ["- none"]) + [""]
    lines += ["## Transition coverage (Wang corners, 16 combinations per terrain pair)", "",
              "| Layer | A | B | Present | Missing | Blob-ready |", "|---|---|---|---|---|---|"]
    for c in coverage:
        lines.append(f"| {c['layer']} | {c['A']} | {c['B']} | {len(c['present'])}/16 | "
                     f"{', '.join(c['missing_named']) or '-'} | {'yes' if c['blob_ready'] else 'no'} |")
    lines += ["", "Diagonal combinations (ABAB/BABA) are rare in hand-made sets; layouts must avoid them unless present.", ""]
    with open(out_md, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print(json.dumps(stats), f"issues={len(issues)}", f"pairs={len(coverage)}")


if __name__ == "__main__":
    main()
