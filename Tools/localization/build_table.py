"""
Localization table builder for Soul Vessel.

  python Tools/localization/extract_strings.py          # 1. collect Korean strings -> out/strings.tsv
  python Tools/localization/build_table.py pending      # 2. write untranslated strings in batches -> out/pending/
  (translate a batch into Tools/localization/translations/<name>.tsv)
  python Tools/localization/build_table.py build        # 3. validate + write Assets/Resources/Localization/LocalizationTable.txt
  python Tools/localization/build_table.py status       #    coverage only

Translation files (UTF-8, tab separated, '\\n' for a line break, no header):
  translations/*.tsv         Korean, English, Japanese, ChineseSimplified, ChineseTraditional,
                             SpanishLatinAmerica, PortugueseBrazil, German, French, Indonesian
  translations/names*.tsv    Korean, English, Japanese, ChineseSimplified, ChineseTraditional
                             (proper nouns: key Name.<korean>, Latin languages fall back to English)
  translations/symbolic.tsv  Key, Korean, + the 9 languages (rows read by Get("Key"))
"""
import glob
import os
import re
import sys

BS = chr(92)
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
STRINGS = os.path.join(HERE, 'out', 'strings.tsv')
PENDING = os.path.join(HERE, 'out', 'pending')
TRANS = os.path.join(HERE, 'translations')
TABLE = os.path.join(ROOT, 'Assets', 'Resources', 'Localization', 'LocalizationTable.txt')
LANGS = ['Korean', 'English', 'Japanese', 'ChineseSimplified', 'ChineseTraditional',
         'SpanishLatinAmerica', 'PortugueseBrazil', 'German', 'French', 'Indonesian']

EXCLUDE_FILES = ('LocalizationManager.cs', 'AudioManager.cs',
                 # dev-only scenes, not in the build
                 'SoulBossPractice.cs', 'SoulBossPracticeSession.cs', 'SoulSkillPreview.cs')
PLACEHOLDER = re.compile(r'\{(\d+)\}')
TAG = re.compile(r'<[^<>]+>')
PLURAL = re.compile(r'\[(\d):[^|\[\]]*\|[^\[\]]*\]')


def unesc(s):
    out = []
    i = 0
    while i < len(s):
        if s[i] == BS and i + 1 < len(s):
            n = s[i + 1]
            out.append({'n': '\n', 't': '\t', BS: BS}.get(n, BS + n))
            i += 2
            continue
        out.append(s[i])
        i += 1
    return ''.join(out)


def esc(s):
    return s.replace(BS, BS + BS).replace('\n', BS + 'n').replace('\t', BS + 't')


def table_esc(s):
    # LocalizationManager.Decode only understands \n and \t
    return s.replace('\r', '').replace('\n', BS + 'n').replace('\t', BS + 't')


def is_name(src):
    if '/Recruits/' in src and src.endswith(':DisplayName'):
        return True
    if 'SoulPlainNames.cs' in src:
        return True
    m = re.search(r'SoulTournament\.cs:(\d+)$', src)
    if m and 232 <= int(m.group(1)) <= 236:
        return True
    return False


def load_strings():
    items = []
    for line in open(STRINGS, encoding='utf-8').read().split('\n'):
        if not line:
            continue
        ko, kind, src = line.split('\t')
        if any(src.split(':')[0].endswith(f) for f in EXCLUDE_FILES):
            continue
        items.append((unesc(ko), kind, src))
    return items


def load_translations():
    full, names, symbolic = {}, {}, []
    problems = []
    for path in sorted(glob.glob(os.path.join(TRANS, '*.tsv'))):
        base = os.path.basename(path)
        for no, line in enumerate(open(path, encoding='utf-8-sig').read().split('\n'), 1):
            line = line.rstrip('\r')
            if not line.strip() or line.startswith('#'):
                continue
            cols = [unesc(c) for c in line.split('\t')]
            where = f'{base}:{no}'
            if base == 'symbolic.tsv':
                if len(cols) != 11:
                    problems.append(f'{where}: symbolic row needs 11 columns, has {len(cols)}')
                    continue
                symbolic.append(cols)
            elif base.startswith('names'):
                if len(cols) != 5:
                    problems.append(f'{where}: names row needs 5 columns, has {len(cols)}')
                    continue
                names[cols[0]] = (cols, where)
            else:
                if len(cols) != 10:
                    problems.append(f'{where}: row needs 10 columns, has {len(cols)}: {cols[0][:30]}')
                    continue
                full[cols[0]] = (cols, where)
    return full, names, symbolic, problems


def check_row(cols, where, problems):
    ko = cols[0]
    want = sorted(set(PLACEHOLDER.findall(ko)))
    tags = len(TAG.findall(ko))
    for lang, value in zip(LANGS[1:], cols[1:]):
        if value == '':
            continue
        got = sorted(set(PLACEHOLDER.findall(value)))
        if got != want:
            problems.append(f'{where}: {lang} placeholders {got} != {want}: {ko[:40]}')
        if len(TAG.findall(value)) != tags:
            problems.append(f'{where}: {lang} tag count differs: {ko[:40]}')
        if re.search('[가-힣]', value):
            problems.append(f'{where}: {lang} still has Hangul: {value[:40]}')
        # "[0:tile|tiles]": singular/plural by hole 0's number (LocalizationManager.Plurals) — the hole must exist
        for hole in PLURAL.findall(value):
            if hole not in want:
                problems.append(f'{where}: {lang} plural word for missing hole {{{hole}}}: {value[:40]}')
        if value.count('[') != len(PLURAL.findall(value)) + ko.count('['):
            problems.append(f'{where}: {lang} malformed plural word: {value[:40]}')


def pending(size=120, names_only=False):
    full, names, symbolic, problems = load_translations()
    os.makedirs(PENDING, exist_ok=True)
    for old in glob.glob(os.path.join(PENDING, ('names' if names_only else 'batch') + '_*.tsv')):
        os.remove(old)
    todo = []
    for ko, kind, src in load_strings():
        if is_name(src):
            if names_only and ko not in names:
                todo.append((ko, src))
        elif not names_only and ko not in full:
            todo.append((ko, src))
    todo.sort(key=lambda x: x[1])
    for b in range(0, len(todo), size):
        with open(os.path.join(PENDING, f'{"names" if names_only else "batch"}_{b // size:03d}.tsv'), 'w', encoding='utf-8', newline='\n') as w:
            for ko, src in todo[b:b + size]:
                w.write(esc(ko) + '\t' + src.replace('Assets/_project/', '') + '\n')
    print(f'{len(todo)} pending -> {PENDING} ({(len(todo) + size - 1) // size} files)')


def build(write=True):
    full, names, symbolic, problems = load_translations()
    items = load_strings()
    for cols, where in full.values():
        check_row(cols, where, problems)
    rows = []
    seen_keys = set()
    for cols in symbolic:
        rows.append(cols)
        seen_keys.add(cols[0])
    total = done = name_total = name_done = 0
    used = set()
    for ko, kind, src in items:
        if ko in used:
            continue
        used.add(ko)
        if is_name(src):
            name_total += 1
            if ko in names:
                name_done += 1
                c = names[ko][0]
                key = 'Name.' + ko
                if key not in seen_keys:
                    rows.append([key, ko, c[1], c[2], c[3], c[4], '', '', '', '', ''])
                    seen_keys.add(key)
            continue
        total += 1
        if ko in full:
            done += 1
            if ko not in seen_keys:
                rows.append([ko] + full[ko][0])
                seen_keys.add(ko)
    # extra_*.tsv: hand-made rows (templates for strings the code joins with '+') are always kept
    for ko, (cols, where) in full.items():
        if os.path.basename(where.split(':')[0]).startswith('extra') and ko not in seen_keys:
            rows.append([ko] + cols)
            seen_keys.add(ko)
            used.add(ko)
    # translations whose Korean no longer appears in the game are dropped (reported)
    stale = [k for k in full if k not in used]
    print(f'strings {total}: translated {done} ({done * 100 // max(total, 1)}%) · names {name_done}/{name_total} · stale {len(stale)}')
    if problems:
        print(f'{len(problems)} problem(s):')
        for p in problems[:60]:
            print('  ' + p)
    if write:
        with open(TABLE, 'w', encoding='utf-8', newline='\n') as w:
            w.write('\t'.join(['Key'] + LANGS) + '\n')
            w.write('# Generated by Tools/localization/build_table.py — edit Tools/localization/translations/*.tsv, not this file.\n')
            for r in rows:
                w.write('\t'.join(table_esc(c) for c in r) + '\n')
        print(f'wrote {len(rows)} rows -> {os.path.relpath(TABLE, ROOT)}')


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else 'status'
    if cmd == 'pending':
        pending(names_only='--names' in sys.argv)
    elif cmd == 'build':
        build(True)
    else:
        build(False)
