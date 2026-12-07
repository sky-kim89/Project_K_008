"""Village art check + whole-village preview.

    python Docs/tools/verify_village.py            # check every file, write both previews
    python Docs/tools/verify_village.py --only tile_ guild_

Writes Docs/art_review/village_preview_lv1.png and village_preview_max.png:
the 30x15 map exactly as SoulVillageView lays it out (32 px a cell, shown x2),
buildings at their cells, gates at their cells (outline if the file is missing).
The map and cells are copied from SoulMercenariesContentCreator / SoulVillageView.
"""
import os, sys, warnings
from PIL import Image, ImageDraw

warnings.filterwarnings("ignore", category=DeprecationWarning)
sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "_project", "3.Textures", "Village")
OUT = os.path.join(ROOT, "Docs", "art_review")
CELL = 32

ROWS = [
    "...*..,.,.,*.........,........",
    "...,,.....................,...",
    "..........,.......,...,.....*.",
    "..............==.........,....",
    "....,,...,,..####.........*...",
    "..,....,.....####............,",
    "==========##########==========",
    "..,...=...##########....=..,..",
    "......=...##########....=.....",
    "....,.=...##########....=..*..",
    "......=...##########....=.....",
    "..,...=...##########....=.,...",
    "......=...##########....=.....",
    "==============================",
    "..,.....,.*.,,==............,.",
]
TILES = {".": "tile_grass", ",": "tile_grass2", "*": "tile_flowers", "=": "tile_path", "#": "tile_plaza"}

# name, cell, size (cells), sprite per level (index 0 = empty plot: None, drawn as open ground)
BUILDINGS = [
    ("길드", (1, 2), (5, 4), [None, "guild_1", "guild_2", "guild_3", "guild_4", "guild_5"]),
    ("상점", (17, 3), (4, 3), [None, "shop_1", "shop_2", "shop_3"]),
    ("성당", (25, 8), (4, 5), [None, "church_1", "church_2", "church_3"]),
    ("훈련소", (1, 9), (5, 4), [None, "training_1", "training_2", "training_3"]),
    ("무기고", (22, 3), (4, 3), [None, "storage_1", "storage_2", "storage_3"]),
    ("서고", (7, 2), (4, 4), [None, "library_1", "library_2", "library_3"]),
    ("추모비", (7, 10), (3, 3), [None, "memorial_1"]),
    ("영혼 제단", (21, 10), (3, 3), [None, "altar_1", "altar_2", "altar_3"]),
    ("떠돌이 상인", (10, 10), (3, 2), ["merchant_1", "merchant_1"]),
    ("게시판", (18, 11), (2, 2), ["board_1", "board_1", "board_2", "board_3"]),
    ("연금술 공방", (27, 3), (3, 3), [None, "alchemy_1", "alchemy_2", "alchemy_3"]),
    ("깃발대", (12, 0), (5, 3), [None, "flagstand_1", "flagstand_2", "flagstand_3", "flagstand_4", "flagstand_5"]),
]
GATES = [("gate_dungeon", (12, 7)), ("gate_boss", (16, 7)), ("gate_tournament", (14, 4)), ("gate_wave", (14, 11))]
# the swirl behind each frame: centre x, y and width in the frame's pixels (Village.asset SoulGateArt)
SWIRL = {"gate_dungeon": (32, 33.5, 48), "gate_boss": (31, 36, 44), "gate_wave": (31.5, 35.5, 46), "gate_tournament": (32, 45.5, 34)}
GATE_TINT = {"gate_dungeon": (179, 199, 255), "gate_boss": (255, 115, 107), "gate_wave": (255, 173, 71), "gate_tournament": (230, 190, 90)}

INTERIORS = ["altar", "board", "church", "guild", "library", "memorial", "merchant", "shop", "storage", "training", "alchemy", "flagstand"]


def expected():
    sizes = {name: (CELL, CELL) for name in TILES.values()}
    for _, _, (w, h), sprites in BUILDINGS:
        for s in sprites:
            if s:
                sizes[s] = (w * CELL, h * CELL)
    for g, _ in GATES:
        sizes[g + "_frame"] = (2 * CELL, 2 * CELL)
        sizes[g + "_swirl"] = (CELL, CELL)
    for room in INTERIORS:
        sizes["interior_" + room] = (480, 270)
    sizes["door_left"] = sizes["door_right"] = (120, 135)
    return sizes


def load(name):
    if not name:
        return None
    path = os.path.join(ART, name + ".png")
    return Image.open(path).convert("RGBA") if os.path.exists(path) else None


def seam_ratio(im):
    """How much harder the wrap-around edge is than an ordinary step between neighbouring columns/rows (1 = seamless)."""
    px = im.convert("RGB").load()
    w, h = im.size

    def d(a, b):
        return sum(abs(a[i] - b[i]) for i in range(3))

    inner = sum(d(px[x, y], px[x + 1, y]) for y in range(h) for x in range(w - 1)) / (h * (w - 1))
    inner += sum(d(px[x, y], px[x, y + 1]) for x in range(w) for y in range(h - 1)) / (w * (h - 1))
    edge = sum(d(px[w - 1, y], px[0, y]) for y in range(h)) / h + sum(d(px[x, h - 1], px[x, 0]) for x in range(w)) / w
    return edge / max(inner, 1e-6)


def check(only):
    problems = 0
    for name, size in expected().items():
        if only and not any(name.startswith(p) for p in only):
            continue
        im = load(name)
        if im is None:
            print(f"  MISSING  {name}.png" + ("  (new file — expected)" if name.startswith("gate_") else ""))
            problems += not name.startswith("gate_")
            continue
        notes = []
        if im.size != size:
            notes.append(f"size {im.size[0]}x{im.size[1]} ≠ {size[0]}x{size[1]}")
        alpha = [p[3] for p in im.getdata()]
        shown = sum(1 for a in alpha if a > 0)
        partial = sum(1 for a in alpha if 0 < a < 255)
        colours = len(set(im.getdata()))
        opaque_needed = name.startswith("tile_") or name.startswith("interior_") or name.startswith("door_")
        if opaque_needed and shown < len(alpha):
            notes.append("has transparent pixels (must be fully opaque)")
        if shown and partial / shown > .10:
            notes.append(f"partial alpha {100 * partial / shown:.0f}% (> 10%: soft edges)")
        if name.startswith("tile_") and im.size == size:
            r = seam_ratio(im)
            if r > 2.0:
                notes.append(f"seam ratio {r:.1f} (> 2: visible grid when tiled)")
        flag = "FAIL" if any(n.startswith("size") or "opaque" in n for n in notes) else ("WARN" if notes else "ok")
        problems += flag == "FAIL"
        print(f"  {flag:4}     {name}.png  {im.size[0]}x{im.size[1]}  colours {colours}  " + "; ".join(notes))
    return problems


def preview(level_pick, path):
    w, h = len(ROWS[0]), len(ROWS)
    margin = 3
    canvas = Image.new("RGBA", ((w + 2 * margin) * CELL, (h + 2 * margin) * CELL), (41, 56, 33, 255))
    grass = load("tile_grass")
    for y in range(-margin, h + margin):
        for x in range(-margin, w + margin):
            key = ROWS[y][x] if 0 <= y < h and 0 <= x < w else "."
            tile = load(TILES[key]) or grass
            if tile:
                canvas.alpha_composite(tile.resize((CELL, CELL), Image.NEAREST), ((x + margin) * CELL, (y + margin) * CELL))
    draw = ImageDraw.Draw(canvas)
    for _, (cx, cy), (sw, sh), sprites in BUILDINGS:
        im = load(level_pick(sprites))
        box = ((cx + margin) * CELL, (cy + margin) * CELL)
        if im:
            canvas.alpha_composite(im.resize((sw * CELL, sh * CELL), Image.NEAREST), box)
        # where the name plate sits (SoulVillageView.Plate: 18 px under the bottom edge to 26 px over it, UI units = half in art px)
        pw = min(max(sw * 64, 180), 260) / 2
        mid = box[0] + sw * CELL / 2
        bottom = box[1] + sh * CELL
        draw.rectangle([mid - pw / 2, bottom - 1, mid + pw / 2, bottom + 21], fill=(15, 15, 23, 200), outline=(158, 133, 82, 230))
    for name, (cx, cy) in GATES:
        im, swirl = load(name + "_frame"), load(name + "_swirl")
        box = ((cx + margin) * CELL, (cy + margin) * CELL)
        if im:
            if swirl:
                x, y, size = SWIRL[name]
                s = round(size * 2 * CELL / im.size[0])
                canvas.alpha_composite(swirl.resize((s, s), Image.NEAREST), (box[0] + round(x - s / 2), box[1] + round(y - s / 2)))
            canvas.alpha_composite(im.resize((2 * CELL, 2 * CELL), Image.NEAREST), box)
        else:
            draw.rectangle([box[0] + 4, box[1] + 4, box[0] + 2 * CELL - 4, box[1] + 2 * CELL - 4], outline=GATE_TINT[name] + (255,), width=2)
        mid, bottom = box[0] + CELL, box[1] + 2 * CELL
        draw.rectangle([mid - 50, bottom - 1, mid + 50, bottom + 21], fill=(15, 15, 23, 200), outline=GATE_TINT[name] + (230,))
    canvas = canvas.resize((canvas.size[0] * 2, canvas.size[1] * 2), Image.NEAREST)
    os.makedirs(OUT, exist_ok=True)
    canvas.save(path)
    print(f"  preview  {os.path.relpath(path, ROOT)}")


def strips(path):
    """Every building's levels side by side (plot first), one row each — to see the growth reads."""
    rows = []
    for _, _, (sw, sh), sprites in BUILDINGS:
        ims = [load(s) for s in dict.fromkeys(s for s in sprites if s)]
        rows.append([im.resize((sw * CELL, sh * CELL), Image.NEAREST) if im else Image.new("RGBA", (sw * CELL, sh * CELL)) for im in ims])
    gap = 8
    width = max(sum(im.size[0] + gap for im in row) for row in rows) + gap
    height = sum(max(im.size[1] for im in row) + gap for row in rows) + gap
    sheet = Image.new("RGBA", (width, height), (58, 74, 46, 255))
    y = gap
    for row in rows:
        x = gap
        for im in row:
            sheet.alpha_composite(im, (x, y))
            x += im.size[0] + gap
        y += max(im.size[1] for im in row) + gap
    sheet = sheet.resize((sheet.size[0] * 2, sheet.size[1] * 2), Image.NEAREST)
    sheet.save(path)
    print(f"  levels   {os.path.relpath(path, ROOT)}")


if __name__ == "__main__":
    only = [a for a in sys.argv[1:] if not a.startswith("--")]
    print("Village art check")
    bad = check(only)
    preview(lambda s: s[1], os.path.join(OUT, "village_preview_lv1.png"))
    preview(lambda s: s[-1], os.path.join(OUT, "village_preview_max.png"))
    strips(os.path.join(OUT, "village_levels.png"))
    print(f"{bad} file(s) failing" if bad else "all present files pass the hard checks")
    sys.exit(1 if bad else 0)
