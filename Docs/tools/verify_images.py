"""아이콘 제출 전 검사기 — Docs/Image_Production_Brief.md 6장.

사용법 (저장소 루트에서):
    python Docs/tools/verify_images.py                  # 전부
    python Docs/tools/verify_images.py skill_soul       # 접두 하나만 (job status category skill skill_soul pattern passive passive_sig stat ui)
    python Docs/tools/verify_images.py skill --sheet    # 검수용 시트 PNG 도 만든다 (Docs/art_review/)
    python Docs/tools/verify_images.py --progress       # 시트(ImageSpecs 의 ## 시트 XX00)마다 끝났는지

검사 항목
    크기      128×128 인가 (48×48 은 아직 더미 — 따로 센다)
    형식      RGBA PNG 인가
    내용      전부 투명하거나 전부 불투명하지 않은가
    판 모서리  판이 있는 계열 — 네 모서리가 투명한가 (둥근 사각·팔각·원 배지)
    선명도    반투명 픽셀이 많지 않은가 — 도트는 가장자리가 또렷하다 (경고만)
    색수      지나치게 많거나(일러스트·렌더) 적지 않은가 (경고만)
    잘림      투명 계열 — 2×2 시트에서 자를 때 이웃 칸 조각이 따라왔는가 (경고만)
    워터마크  오른쪽 아래 구석에 동떨어진 밝은 얼룩이 있는가 (의심만 알린다)

⚠ 이 검사기는 "규격" 만 본다. 무엇이 그려졌는지는 --sheet 로 눈으로 본다.
"""

import glob
import os
import re
import sys

try:
    from PIL import Image
except ImportError:
    sys.exit("Pillow 가 필요하다:  pip install pillow")

sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ICONS = os.path.join(ROOT, "Assets", "_project", "3.Textures", "Icons", "SoulMercenaries")
SPECS = os.path.join(ROOT, "Docs", "ImageSpecs")
SIZE, DUMMY = 128, 48

# 접두 → 판이 있나 (Brief 4장의 표와 같아야 한다). 긴 접두를 먼저 본다.
FAMILIES = [
    ("skill_soul", True), ("passive_sig", True), ("skill", True), ("passive", True), ("pattern", True),
    ("status", True), ("job", False), ("category", False), ("stat", False), ("ui", False),
]


def family(name):
    for prefix, plate in FAMILIES:
        if name.startswith(prefix + "_"):
            return prefix, plate
    return None, False


def check(path, plate):
    """한 장을 검사해 (상태, 에러 목록, 경고 목록) 을 돌려준다. 상태: ok / dummy / error."""
    errors, warns = [], []
    im = Image.open(path)
    if im.size == (DUMMY, DUMMY):
        return "dummy", errors, warns
    if im.size != (SIZE, SIZE):
        errors.append(f"크기 {im.size[0]}x{im.size[1]} — {SIZE}x{SIZE} 이어야 한다")
        return "error", errors, warns
    if im.mode != "RGBA":
        errors.append(f"형식 {im.mode} — RGBA 로 저장할 것")
        im = im.convert("RGBA")

    px = im.load()
    w, h = im.size
    soft = opaque = 0
    for y in range(h):
        for x in range(w):
            a = px[x, y][3]
            if a == 255:
                opaque += 1
            elif a:
                soft += 1
    total = w * h
    if opaque == 0:
        errors.append("전부 투명하다")
    elif opaque == total:
        errors.append("전부 불투명하다 — 판 바깥·배경은 투명이어야 한다")

    drawn = soft + opaque
    if drawn and soft / drawn > 0.10:
        warns.append(f"반투명 픽셀 {soft / drawn:.0%} — 가장자리가 번졌다 (도트는 거의 0%)")

    colors = len({px[x, y] for y in range(h) for x in range(w) if px[x, y][3]})
    if colors > 4000:
        warns.append(f"색 {colors:,}개 — 일러스트·렌더처럼 넓다 (논리 32 도트는 수십~수백)")
    if colors < 6:
        warns.append(f"색 {colors}개뿐 — 내용이 비었는지 확인")

    if plate:
        corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
        if any(c[3] for c in corners):
            errors.append("판 모서리가 채워져 있다 — 판은 둥근 사각·팔각·원이고 칸 모서리는 투명이다")
    else:
        edge = sum(px[x, 0][3] > 0 for x in range(w)) + sum(px[x, h - 1][3] > 0 for x in range(w)) \
            + sum(px[0, y][3] > 0 for y in range(h)) + sum(px[w - 1, y][3] > 0 for y in range(h))
        if edge / (2 * (w + h)) > 0.10:
            warns.append("가장자리에 그림이 닿았다 — 시트에서 어긋나게 잘렸는지, 여백을 넘었는지 확인")

    cx, cy = int(w * 0.88), int(h * 0.88)
    corner = [px[x, y] for y in range(cy, h) for x in range(cx, w) if px[x, y][3]]
    if len(corner) > 16 and sum(c[0] > 200 and c[1] > 200 and c[2] > 200 for c in corner) / len(corner) > 0.5:
        warns.append("오른쪽 아래 구석이 밝다 — 생성 도구 워터마크인지 확인")

    return ("error" if errors else "ok"), errors, warns


def sheet(tag, files):
    """검수용 시트 — 원본 128 · 표시 48 · 가장 작은 표시 18 을 나란히."""
    from PIL import ImageDraw
    cols, pad, label = 8, 8, 14
    cell = SIZE + 48 + 18 + pad * 4
    row_h = SIZE + label + pad * 2
    rows = (len(files) + cols - 1) // cols
    out = Image.new("RGBA", (cols * cell, max(1, rows) * row_h), (34, 32, 44, 255))
    d = ImageDraw.Draw(out)
    for i, (name, path) in enumerate(files):
        im = Image.open(path).convert("RGBA")
        x, y = (i % cols) * cell + pad, (i // cols) * row_h + pad
        out.alpha_composite(im.resize((SIZE, SIZE), Image.NEAREST), (x, y))
        out.alpha_composite(im.resize((48, 48), Image.BOX), (x + SIZE + pad, y))
        out.alpha_composite(im.resize((18, 18), Image.BOX), (x + SIZE + pad + 48 + pad, y))
        d.text((x, y + SIZE + 2), name[-24:], fill=(230, 230, 230, 255))
    path = os.path.join(ROOT, "Docs", "art_review", f"sheet_{tag}.png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


def spec_sheets():
    """ImageSpecs 의 시트 → [파일 키] (문서 순서대로)."""
    sheets = {}
    for spec in sorted(glob.glob(os.path.join(SPECS, "0*.md"))):
        current = None
        with open(spec, encoding="utf-8") as f:
            for line in f:
                m = re.match(r"#{2,3} 시트 (\w+)", line)
                if m:
                    current = m.group(1)
                    sheets[current] = []
                    continue
                m = re.match(r"- `(\w+)`", line)
                if m and current:
                    sheets[current].append(m.group(1))
    return sheets


def progress():
    done = pending = partial = 0
    for tag, keys in spec_sheets().items():
        states = []
        for key in keys:
            path = os.path.join(ICONS, key + ".png")
            states.append(check(path, family(key)[1])[0] if os.path.isfile(path) else "missing")
        ok = states.count("ok")
        if ok == len(keys):
            mark, done = "완료", done + 1
        elif ok == 0 and "error" not in states:
            mark, pending = "대기", pending + 1
        else:
            mark, partial = "진행", partial + 1
        detail = "" if mark != "진행" else "  " + ", ".join(f"{k}={s}" for k, s in zip(keys, states) if s != "ok")
        print(f"{tag:5} {mark}  {ok}/{len(keys)}{detail}")
    print(f"\n시트 완료 {done} · 진행 {partial} · 대기 {pending}")


def main():
    if "--progress" in sys.argv:
        progress()
        return
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    only = args[0] if args else None
    ok = dummy = errs = warns_n = 0
    shown = []
    for path in sorted(glob.glob(os.path.join(ICONS, "*.png"))):
        name = os.path.basename(path)[:-4]
        fam, plate = family(name)
        if fam is None:
            print(f"  ERROR  {name}: 접두를 모른다 — Brief 4장의 계열이 아니다")
            errs += 1
            continue
        if only and fam != only:
            continue
        state, errors, warns = check(path, plate)
        for e in errors:
            print(f"  ERROR  {name}: {e}")
        for w in warns:
            print(f"  warn   {name}: {w}")
        errs += len(errors)
        warns_n += len(warns)
        if state == "ok":
            ok += 1
            shown.append((name, path))
        elif state == "dummy":
            dummy += 1
    if "--sheet" in sys.argv and shown:
        print(f"시트: {sheet(only or 'all', shown)}")
    print(f"\n통과 {ok} · 더미(48px, 남은 일) {dummy} · 에러 {errs} · 경고 {warns_n}")
    sys.exit(1 if errs else 0)


if __name__ == "__main__":
    main()
