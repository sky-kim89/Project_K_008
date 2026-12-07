"""아이콘 목록 추출기 — Docs/Image_Manifest.md 를 코드·데이터에서 다시 만든다.

사용법 (저장소 루트에서):
    python Docs/tools/extract_image_manifest.py

읽는 곳
    Assets/_project/1.Script/Editor/SoulMercenariesAssetBuilder.cs   지금 더미의 도안(글리프·색·판·테두리·뱃지)
    Assets/_project/1.Script/InGame/SoulMercenaries/**.cs            스탯·상태·분류 이름과 설명, UI 아이콘을 쓰는 코드
    Assets/_project/Data/SoulMercenaries/**.asset                    스킬·패시브·패턴 이름·설명, 누가 쓰는지
"""

import glob
import os
import re
import sys

sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SCRIPT = os.path.join(ROOT, "Assets", "_project", "1.Script")
SOUL = os.path.join(SCRIPT, "InGame", "SoulMercenaries")
DATA = os.path.join(ROOT, "Assets", "_project", "Data", "SoulMercenaries")
ICONS = os.path.join(ROOT, "Assets", "_project", "3.Textures", "Icons", "SoulMercenaries")
OUT = os.path.join(ROOT, "Docs", "Image_Manifest.md")


def read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read()


def unyaml(raw):
    raw = raw.strip()
    if raw.startswith('"'):
        raw = raw[1:-1] if raw.endswith('"') else raw[1:]
        raw = re.sub(r"\s*\n\s*", " ", raw).replace("\\ ", " ")
        return raw.encode("latin-1", "backslashreplace").decode("unicode_escape")
    return re.sub(r"\s*\n\s*", " ", raw)


def field(text, name, indent="  "):
    m = re.search(r"\n" + indent + name + r": (.*?)(?=\n" + indent + r"[A-Za-z_]+:|\Z)", text, re.S)
    return unyaml(m.group(1)) if m else None


def cell(text):
    return (text or "").replace("|", "/").replace("\n", " ").strip()


# ── C# tables ─────────────────────────────────────────────

def cs_cases(source, func, enum):
    """case Enum.X: return "..."; inside one function → {X: text}."""
    m = re.search(r"\b" + func + r"\s*\([^)]*\)\s*\{(.*?)\n        \}", source, re.S)
    body = m.group(1) if m else ""
    out = {}
    for key, text in re.findall(r"case " + enum + r"\.(\w+):\s*return \$?\"((?:[^\"\\]|\\.)*)\"", body):
        out[key] = re.sub(r"\{[^}]*\}", "N", text)
    return out


enums = read(os.path.join(SOUL, "SoulContent.cs"))


def enum_names(name):
    m = re.search(r"enum " + name + r"\s*\{([^}]*)\}", enums)
    return [part.split("=")[0].strip() for part in m.group(1).split(",") if part.strip()]


TRIGGERS = enum_names("SoulTrigger")
KINDS = enum_names("SoulDamageKind")
CATEGORIES = enum_names("SoulPatternCategory")
stat_ids = {int(v): k for k, v in re.findall(r"(\w+)\s*=\s*(\d+)", read(os.path.join(SCRIPT, "InGame", "Stat", "StatType.cs")))}

describe = read(os.path.join(SOUL, "View", "SoulDescribe.cs"))
combat = read(os.path.join(SOUL, "SoulCombat.cs"))
rules_cs = read(os.path.join(SOUL, "SoulStatRules.cs"))
combat_names = cs_cases(rules_cs, "CombatName", "StatType")
lower_desc = cs_cases(describe, "LowerDescription", "StatType")
trigger_names = cs_cases(describe, "Trigger", "SoulTrigger")
category_names = cs_cases(describe, "Category", "SoulPatternCategory")
category_names.setdefault("Encounter", "조우")
status_names = cs_cases(combat, "StatusName", "SoulStatus")

upper = {}
stat_rules = read(os.path.join(DATA, "StatRules.asset"))
for block in re.split(r"\n  - Id: ", stat_rules.split("UpperStatInfo:")[1].split("\n  [A-Z]")[0])[1:]:
    sid = int(block.split("\n")[0])
    upper[stat_ids[sid]] = (field("\n" + block, "DisplayName", "    "), field("\n" + block, "Description", "    "))


def stat_name(key):
    return upper[key][0] if key in upper else combat_names.get(key, key)


# ── current dummy (IconArt spec) ──────────────────────────

builder = read(os.path.join(SCRIPT, "Editor", "SoulMercenariesAssetBuilder.cs"))
dummy = {}
for key, glyph, hexc, back, frame, badge in re.findall(
        r'new Spec\("([^"]+)", G\.(\w+), "(\w+)", B\.(\w+), F\.(\w+)(?:, D\.(\w+))?\)', builder):
    dummy[key.replace(":", "_")] = f"{glyph} #{hexc} {back}/{frame}" + (f" +{badge}" if badge and badge != "None" else "")

# ── assets: who uses what ─────────────────────────────────

assets = {}
guid_of = {}
for path in glob.glob(os.path.join(DATA, "**", "*.asset"), recursive=True):
    text = read(path)
    name = os.path.basename(path)[:-6]
    assets[name] = text
    meta = path + ".meta"
    if os.path.exists(meta):
        m = re.search(r"guid: (\w+)", read(meta))
        if m:
            guid_of[m.group(1)] = name


def display(name):
    text = assets[name]
    for f in ("DisplayName", "OriginMonster", "SkillName", "Id"):
        v = field(text, f)
        if v:
            return v
    return name


def linked(text, name):
    m = re.search(r"\n  " + name + r": \{fileID: \d+, guid: (\w+)", text)
    return guid_of.get(m.group(1)) if m else None


users = {}
for name, text in assets.items():
    for guid in set(re.findall(r"guid: (\w+), type: 2", text)):
        if guid in guid_of and guid_of[guid] != name:
            users.setdefault(guid_of[guid], set()).add(name)


def who(asset, concepts=False):
    out = set()
    for variant in (asset, asset + "Plus", asset + "Refined"):
        for user in users.get(variant, ()):
            if user.startswith(("Skill", "SoulSkill", "Passive", "Dungeon", "Village", "StatRules")) or user in (asset + "Plus", asset + "Refined"):
                continue
            label = display(user)
            if user.startswith("Soul"):
                label += " 영혼"
            elif user.startswith("Recruit_"):
                text = assets[user]
                race = linked(text, "Race")
                template = linked(text, "Template")
                job = field(assets[template], "Job") if template else None
                label += f" ({' '.join(x for x in (display(race) if race else None, job) if x) or '용병'})"
                concept = field(text, "Concept")
                if concept and concepts:
                    label += f" — {concept}"
            elif user.startswith("Mercenary"):
                label += f" ({field(assets[user], 'Job') or '용병'})"
            out.add(label)
    items = sorted(out)
    return ", ".join(items[:6]) + (f" 외 {len(items) - 6}" if len(items) > 6 else "")


def bonuses(text, key="AlwaysBonuses"):
    m = re.search(r"\n  " + key + r":\n((?:  - Stat: \d+\n    Value: [-\d.e+]+\n)+)", text)
    if not m:
        return ""
    parts = []
    for sid, value in re.findall(r"Stat: (\d+)\n    Value: ([-\d.e+]+)", m.group(1)):
        stat = stat_ids.get(int(sid), sid)
        parts.append(f"{stat_name(stat)} {'+' if float(value) >= 0 else ''}{float(value):g}")
    return ", ".join(parts)


def kind_of(text):
    """The damage element, only when the thing deals damage at all."""
    if re.search(r"\n  Damage:\n    Flat: 0\n    Terms: \[\]", text):
        return ""
    v = field(text, "DamageKind")
    return KINDS[int(v)] if v and v.isdigit() and int(v) < len(KINDS) else ""


# ── rows by family ────────────────────────────────────────

files = sorted(os.path.basename(p)[:-4] for p in glob.glob(os.path.join(ICONS, "*.png")))
rows = {}


def add(family, key, name, meaning, used=""):
    rows.setdefault(family, []).append((key, name, meaning, used))


skills = {field(t, "SoulId"): n for n, t in assets.items() if n.startswith(("Skill", "SoulSkill")) and not n.endswith(("Plus", "Refined"))}
passives = {field(t, "SoulId"): n for n, t in assets.items() if n.startswith("Passive")}
job_keys = dict(re.findall(r'case "(\S+)": return "(\w+)";', read(os.path.join(SOUL, "View", "SoulIconSet.cs"))))
job_names = {v: k for k, v in job_keys.items()}

ui_refs = {}
for path in glob.glob(os.path.join(SOUL, "**", "*.cs"), recursive=True):
    for line in read(path).split("\n"):
        for key in re.findall(r'Ui\("(\w+)"\)|"ui:(\w+)"', line):
            key = key[0] or key[1]
            ui_refs.setdefault(key, [])
            snippet = re.sub(r"\s+", " ", line.strip())[:110]
            if len(ui_refs[key]) < 2:
                ui_refs[key].append(f"{os.path.basename(path)}: `{snippet}`")

# supplies (potions, scrolls, tools) draw their icon from a ui key
supplies = {}
for sid, name, icon in re.findall(r'Id = (\w+|"\w+"), Item = [\w.]+, Name = "([^"]+)", Icon = "(\w+)"', read(os.path.join(SOUL, "SoulSupplies.cs"))):
    supplies.setdefault(icon, []).append(name)

for file in files:
    prefix, _, key = file.partition("_")
    if prefix == "stat":
        name = stat_name(key)
        add("stat", file, name, upper[key][1] if key in upper else lower_desc.get(key, ""))
    elif prefix == "status":
        add("status", file, status_names.get(key, key), "상태 이상")
    elif prefix == "category":
        add("category", file, category_names.get(key, key), "패턴 분류")
    elif prefix == "job":
        add("job", file, job_names.get(key, key), "직업 배지")
    elif prefix == "pattern":
        text = assets.get(key, "")
        cat = field(text, "Category")
        meaning = "분류 " + category_names.get(CATEGORIES[int(cat)], "") if cat and cat.isdigit() else ""
        tag = field(text, "WeaponTag")
        meaning += (f" · 무기 {tag}" if tag else "") + (f" · {kind_of(text)}" if kind_of(text) else "")
        add("pattern", file, field(text, "Id") or key, meaning, who(key))
    elif prefix == "skill":
        asset = skills.get(key)
        text = assets.get(asset, "")
        desc = field(text, "Description") or ""
        trig = field(text, "Trigger")
        extra = [trigger_names.get(TRIGGERS[int(trig)], "") if trig and trig.isdigit() else "", kind_of(text)]
        job = field(text, "RequiredJob")
        if job:
            extra.append("직업 " + job)
        add("skill_soul" if key.startswith("soul_") else "skill", file, field(text, "SkillName") or key,
            " · ".join(e for e in extra if e) + (" — " + desc if desc else ""), who(asset) if asset else "")
    elif prefix == "passive":
        asset = passives.get(key)
        text = assets.get(asset, "")
        desc = field(text, "Description") or ""
        trig = field(text, "SoulEvent")
        when = trigger_names.get(TRIGGERS[int(trig)], "") if trig and trig.isdigit() else ""
        meaning = desc or " · ".join(x for x in (when, bonuses(text)) if x)
        add("passive_sig" if key.startswith("sig_") else "passive", file, field(text, "SkillName") or key, meaning, who(asset, key.startswith("sig_")) if asset else "")
    elif prefix == "ui":
        refs = ui_refs.get(key, [])
        if key in supplies:
            refs = ["보급품: " + ", ".join(supplies[key])] + refs
        add("ui", file, key, "<br>".join(refs) or "(코드에서 이름을 조립해 쓴다)")

TITLES = [
    ("stat", "스탯", "이름·설명 = 스탯 규칙(StatRules)과 `SoulDescribe.LowerDescription` 원문"),
    ("status", "상태 이상", "`SoulCombat.StatusName`"),
    ("category", "패턴 분류", "`SoulDescribe.Category`"),
    ("job", "직업", "`SoulIconSet.JobKey`"),
    ("pattern", "패턴 (행동)", "이름 = 패턴 에셋 Id · 쓰는 곳 = 그 패턴을 가진 용병·몬스터·영혼"),
    ("skill", "용병 스킬", "발동 조건 · 피해 속성 — 설명(있으면). `+`(Plus) 판은 같은 그림을 쓴다"),
    ("skill_soul", "영혼 스킬", "몬스터 영혼을 흡수하면 얻는다. 정제(Refined) 판은 같은 그림을 쓴다"),
    ("passive", "패시브 (종족·영혼)", "설명이 비어 있으면 발동 조건 · 상시 보너스로 대신 적는다"),
    ("passive_sig", "패시브 (용병 고유)", "모집 용병 한 명마다 하나 — 쓰는 곳 = 그 용병"),
    ("ui", "UI 기호", "쓰는 곳 = 그 키를 부르는 코드 줄"),
]

lines = [
    "# 아이콘 목록 (코드·데이터에서 뽑은 것)",
    "",
    "> 자동 생성 — `python Docs/tools/extract_image_manifest.py` 로 다시 만든다. 손으로 고치지 않는다.",
    "> 이름·의미 칸은 **게임 데이터 원문**이다. 그림이 이 뜻과 어긋나면 그림이 틀린 것이다. `N` 은 런타임 숫자 자리다.",
    "> 경로는 전부 `Assets/_project/3.Textures/Icons/SoulMercenaries/<파일>.png` · 지금 전부 48×48 더미.",
    "> '현재' = 지금 더미를 찍은 IconArt 조합(글리프 · 색 · 판/테두리 · 뱃지) — 다시 그릴 때 되풀이하지 말 것.",
    "> 제작 규칙은 `Docs/Image_Production_Brief.md` 가 정본이다 — 이 파일은 목록일 뿐이다.",
    "",
    "| 계열 | 장수 |",
    "|---|---:|",
]
for fam, title, _ in TITLES:
    lines.append(f"| {title} | {len(rows.get(fam, []))} |")
lines.append(f"| **합계** | **{sum(len(v) for v in rows.values())}** |")
for fam, title, note in TITLES:
    lines += ["", f"## {title} ({len(rows.get(fam, []))})", "", note, "", "| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |", "|---|---|---|---|---|"]
    for key, name, meaning, used in rows.get(fam, []):
        lines.append(f"| `{key}` | {cell(dummy.get(key, '-'))} | {cell(name)} | {cell(meaning) if fam == 'ui' else cell(meaning)} | {cell(used)} |")

with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
print(f"{OUT}: {sum(len(v) for v in rows.values())} icons")
for fam, title, _ in TITLES:
    print(f"  {title}: {len(rows.get(fam, []))}")
