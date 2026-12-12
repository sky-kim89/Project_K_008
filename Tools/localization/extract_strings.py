"""
Collect every Korean string the game can show, for the localization table.

Sources
  code   runtime C# under Assets/_project/1.Script (Editor/ and AutoPlay/ skipped)
         - plain literals                       "용병을 고용했습니다"
         - interpolated strings become TEMPLATES $"{name}의 체력 {hp}"  ->  "{0}의 체력 {1}"
           (literals nested inside the holes are collected on their own)
  asset  display fields of ScriptableObjects under Assets/_project/Data
  scene  TMP m_text in scenes and prefabs

Output
  Tools/localization/out/strings.tsv   korean <TAB> kind <TAB> first source
  (kind = code | template | asset | scene; a string seen in several places keeps its first kind)

Run from the project root:  python Tools/localization/extract_strings.py
"""
import os
import re
import sys
from collections import OrderedDict

ROOT = os.getcwd()
SCRIPT_ROOT = os.path.join('Assets', '_project', '1.Script')
DATA_ROOT = os.path.join('Assets', '_project', 'Data')
OUT_DIR = os.path.join('Tools', 'localization', 'out')

HANGUL = re.compile('[가-힣]')
BS = chr(92)

ASSET_FIELDS = {
    'SkillName', 'Description', 'DisplayName', 'Concept', 'Synopsis', 'Title', 'TalentName',
    'Name', 'Kind', 'OriginMonster', 'OriginJob', 'Job', 'RequiredJob', 'Id', 'RaceOnly', 'JobOnly',
    'Summary', 'Lore', 'Story', 'Text', 'Label', 'Tooltip', 'Hint', 'Message', 'Caption', 'Subtitle',
    'LevelNotes',
}

# Dev-only scenes, not in the build. Skipped here (not only in build_table) so a string they share with game
# data keeps the game's source instead of being dropped with them.
EXCLUDE_FILES = ('LocalizationManager.cs', 'AudioManager.cs',
                 'SoulBossPractice.cs', 'SoulBossPracticeSession.cs', 'SoulSkillPreview.cs')

# Lines whose literals are never shown to the player.
SKIP_LINE = re.compile(r'Debug\.Log|Debug\.Assert|throw new|\[Header\(|\[Tooltip\(|\[ContextMenu\(|\[MenuItem\(|\[InspectorName\(|Debug\.LogWarning|Debug\.LogError')


def has_korean(s):
    return HANGUL.search(s) is not None


# ── C# scanner ───────────────────────────────────────────────

def decode_regular(body):
    """Decode a C# regular string body (escapes)."""
    out = []
    i = 0
    while i < len(body):
        c = body[i]
        if c == BS and i + 1 < len(body):
            n = body[i + 1]
            if n == 'n': out.append('\n'); i += 2; continue
            if n == 't': out.append('\t'); i += 2; continue
            if n == 'r': out.append('\r'); i += 2; continue
            if n == '0': out.append('\0'); i += 2; continue
            if n == 'u' and i + 5 < len(body) + 0:
                try:
                    out.append(chr(int(body[i + 2:i + 6], 16))); i += 6; continue
                except ValueError:
                    pass
            out.append(n); i += 2; continue
        out.append(c)
        i += 1
    return ''.join(out)


class CsScanner:
    def __init__(self, text, path):
        self.t = text
        self.n = len(text)
        self.path = path
        self.found = []   # (value, kind, line)

    def line_of(self, pos):
        return self.t.count('\n', 0, pos) + 1

    def line_text(self, pos):
        a = self.t.rfind('\n', 0, pos) + 1
        b = self.t.find('\n', pos)
        return self.t[a:b if b >= 0 else self.n]

    def emit(self, value, kind, pos):
        if not has_korean(value):
            return
        if SKIP_LINE.search(self.line_text(pos)):
            return
        self.found.append((value, kind, self.line_of(pos)))

    def scan(self):
        i = 0
        t = self.t
        while i < self.n:
            c = t[i]
            if c == '/' and i + 1 < self.n and t[i + 1] == '/':
                j = t.find('\n', i)
                i = self.n if j < 0 else j
                continue
            if c == '/' and i + 1 < self.n and t[i + 1] == '*':
                j = t.find('*/', i + 2)
                i = self.n if j < 0 else j + 2
                continue
            if c == "'":
                i = self.skip_char(i)
                continue
            if c in '$@"':
                j = self.try_string(i)
                if j is not None:
                    i = j
                    continue
            i += 1
        return self.found

    def skip_char(self, i):
        j = i + 1
        while j < self.n:
            if self.t[j] == BS:
                j += 2
                continue
            if self.t[j] == "'":
                return j + 1
            if self.t[j] == '\n':
                return j
            j += 1
        return j

    def try_string(self, i):
        t = self.t
        prefix = ''
        j = i
        while j < self.n and t[j] in '$@' and len(prefix) < 3:
            prefix += t[j]
            j += 1
        if j >= self.n or t[j] != '"':
            return None
        if t.startswith('"""', j):
            # raw string literal: take it verbatim up to the closing """
            k = t.find('"""', j + 3)
            k = self.n if k < 0 else k
            body = t[j + 3:k]
            self.emit(body, 'code', i)
            return k + 3
        interp = '$' in prefix
        verbatim = '@' in prefix
        if not interp:
            value, end = self.read_plain(j + 1, verbatim)
            self.emit(value, 'code', i)
            return end
        template, end, holes = self.read_interpolated(j + 1, verbatim)
        if holes == 0:
            self.emit(template.replace('{{', '{').replace('}}', '}'), 'code', i)
        else:
            self.emit(template, 'template', i)
        return end

    def read_plain(self, j, verbatim):
        t = self.t
        start = j
        if verbatim:
            buf = []
            while j < self.n:
                if t[j] == '"':
                    if j + 1 < self.n and t[j + 1] == '"':
                        buf.append('"'); j += 2; continue
                    return ''.join(buf), j + 1
                buf.append(t[j]); j += 1
            return ''.join(buf), j
        while j < self.n:
            if t[j] == BS:
                j += 2
                continue
            if t[j] == '"':
                return decode_regular(t[start:j]), j + 1
            if t[j] == '\n':
                break
            j += 1
        return decode_regular(t[start:j]), j

    def read_interpolated(self, j, verbatim):
        """Returns (template with {n} holes and literal braces doubled, end, hole count)."""
        t = self.t
        out = []
        holes = 0
        while j < self.n:
            c = t[j]
            if verbatim:
                if c == '"':
                    if j + 1 < self.n and t[j + 1] == '"':
                        out.append('"'); j += 2; continue
                    return ''.join(out), j + 1, holes
            else:
                if c == BS:
                    out.append(decode_regular(t[j:j + 2]) if t[j + 1] != 'u' else decode_regular(t[j:j + 6]))
                    j += 2 if t[j + 1] != 'u' else 6
                    continue
                if c == '"':
                    return ''.join(out), j + 1, holes
                if c == '\n':
                    return ''.join(out), j, holes
            if c == '{':
                if j + 1 < self.n and t[j + 1] == '{':
                    out.append('{{'); j += 2; continue
                j = self.skip_hole(j + 1)
                out.append('{%d}' % holes)
                holes += 1
                continue
            if c == '}':
                if j + 1 < self.n and t[j + 1] == '}':
                    out.append('}}'); j += 2; continue
                out.append('}}'); j += 1; continue
            out.append(c)
            j += 1
        return ''.join(out), j, holes

    def skip_hole(self, j):
        """j is just after '{'. Returns the index just after the matching '}'. Nested strings are collected."""
        t = self.t
        depth = 0
        while j < self.n:
            c = t[j]
            if c in '([{':
                depth += 1
            elif c in ')]':
                depth -= 1
            elif c == '}':
                if depth == 0:
                    return j + 1
                depth -= 1
            elif c == "'":
                j = self.skip_char(j)
                continue
            elif c in '$@"':
                k = self.try_string(j)
                if k is not None:
                    j = k
                    continue
            j += 1
        return j


def scan_code():
    results = []
    for dp, dn, fn in os.walk(SCRIPT_ROOT):
        parts = dp.replace(os.sep, '/').split('/')
        if 'Editor' in parts or 'AutoPlay' in parts:
            continue
        for f in sorted(fn):
            if not f.endswith('.cs') or f in EXCLUDE_FILES:
                continue
            p = os.path.join(dp, f)
            text = open(p, encoding='utf-8-sig', errors='ignore').read().replace('\r\n', '\n')
            for value, kind, line in CsScanner(text, p).scan():
                results.append((value, kind, f'{p.replace(os.sep, "/")}:{line}'))
    return results


# ── Unity YAML scalars ──────────────────────────────────────

KEY_LINE = re.compile(r'^(\s*)(- )?([A-Za-z_][A-Za-z0-9_]*): ?(.*)$')


def decode_dq(body):
    out = []
    i = 0
    while i < len(body):
        c = body[i]
        if c == BS and i + 1 < len(body):
            n = body[i + 1]
            if n == 'u':
                out.append(chr(int(body[i + 2:i + 6], 16))); i += 6; continue
            if n == 'x':
                out.append(chr(int(body[i + 2:i + 4], 16))); i += 4; continue
            if n == 'U':
                out.append(chr(int(body[i + 2:i + 10], 16))); i += 10; continue
            m = {'n': '\n', 't': '\t', 'r': '\r', '"': '"', BS: BS, '/': '/', ' ': ' ', '0': '\0', 'N': '\x85', '_': '\xa0', 'L': ' ', 'P': ' '}
            if n in m:
                out.append(m[n]); i += 2; continue
            if n == '\n':   # escaped line break: join without space
                i += 2
                while i < len(body) and body[i] in ' \t':
                    i += 1
                continue
            out.append(n); i += 2; continue
        out.append(c)
        i += 1
    return ''.join(out)


def fold(lines):
    """YAML flow folding: single line break -> space, empty line -> newline."""
    out = ''
    pending_newlines = 0
    for k, ln in enumerate(lines):
        s = ln if k == 0 else ln.strip()
        if k == 0:
            out = s.rstrip(' ') if len(lines) > 1 else s
            continue
        if s == '':
            pending_newlines += 1
            continue
        if pending_newlines:
            out += '\n' * pending_newlines
            pending_newlines = 0
        elif out.endswith(BS) and not out.endswith(BS + BS):
            out += '\n'   # keep escaped break marker for decode_dq
        else:
            out += ' '
        out += s.rstrip(' ') if k < len(lines) - 1 else s
    return out


def read_scalar(lines, idx, first, indent):
    """Returns (value, next index)."""
    if first.startswith('"'):
        body_lines = [first[1:]]
        j = idx + 1
        while not ends_dq(body_lines[-1]) and j < len(lines):
            body_lines.append(lines[j])
            j += 1
        joined = fold(body_lines)
        joined = joined[:joined.rfind('"')]
        return decode_dq(joined), j
    if first.startswith("'"):
        body_lines = [first[1:]]
        j = idx + 1
        while not ends_sq(body_lines[-1]) and j < len(lines):
            body_lines.append(lines[j])
            j += 1
        joined = fold(body_lines)
        joined = joined[:joined.rfind("'")]
        return joined.replace("''", "'"), j
    body_lines = [first]
    j = idx + 1
    while j < len(lines):
        ln = lines[j]
        if ln.strip() == '':
            body_lines.append('')
            j += 1
            continue
        ind = len(ln) - len(ln.lstrip(' '))
        if ind <= indent or KEY_LINE.match(ln) and ind <= indent + 2:
            break
        body_lines.append(ln)
        j += 1
    while body_lines and body_lines[-1] == '':
        body_lines.pop()
    return fold(body_lines), j


def ends_dq(s):
    k = len(s) - 1
    while k >= 0 and s[k] in ' \t':
        k -= 1
    if k < 0 or s[k] != '"':
        return False
    # count preceding backslashes
    b = 0
    m = k - 1
    while m >= 0 and s[m] == BS:
        b += 1
        m -= 1
    return b % 2 == 0 and not (len(s.strip()) == 1 and False)


def ends_sq(s):
    st = s.rstrip()
    if not st.endswith("'"):
        return False
    q = len(st) - len(st.rstrip("'"))
    return q % 2 == 1


def scan_yaml(path, fields, kind):
    results = []
    lines = open(path, encoding='utf-8', errors='ignore').read().replace('\r\n', '\n').split('\n')
    i = 0
    while i < len(lines):
        m = KEY_LINE.match(lines[i])
        if not m:
            i += 1
            continue
        indent = len(m.group(1))
        key = m.group(3)
        first = m.group(4)
        if fields is not None and key not in fields:
            i += 1
            continue
        if first == '' and fields is not None:
            # a list of strings: "Key:" then "- value" lines (LevelNotes)
            j = i + 1
            while j < len(lines):
                item = re.match(r'^(\s*)- (.*)$', lines[j])
                if not item or len(item.group(1)) < indent or KEY_LINE.match(lines[j]):
                    break
                value, nxt = read_scalar(lines, j, item.group(2), len(item.group(1)))
                if has_korean(value):
                    results.append((value, kind, f'{path.replace(os.sep, "/")}:{j + 1}:{key}'))
                j = max(nxt, j + 1)
            i = j
            continue
        if first == '' or first.startswith(('{', '[', '&', '!', '|', '>')):
            i += 1
            continue
        if first.startswith('"') and len(first) > 1 and ends_dq(first) and not first.endswith(BS + '"') or first == '""':
            value, j = decode_dq(first.strip()[1:-1]), i + 1
        else:
            value, j = read_scalar(lines, i, first, indent)
        if has_korean(value):
            results.append((value, kind, f'{path.replace(os.sep, "/")}:{i + 1}:{key}'))
        i = max(j, i + 1)
    return results


def scan_assets():
    results = []
    for dp, dn, fn in os.walk(DATA_ROOT):
        for f in sorted(fn):
            if f.endswith('.asset'):
                results += scan_yaml(os.path.join(dp, f), ASSET_FIELDS, 'asset')
    # Resources assets with display text (icon sets, catalogs)
    for dp, dn, fn in os.walk(os.path.join('Assets', 'Resources')):
        for f in sorted(fn):
            if f.endswith('.asset'):
                results += scan_yaml(os.path.join(dp, f), ASSET_FIELDS, 'asset')
    return results


def scan_scenes():
    results = []
    roots = [os.path.join('Assets', 'Scenes'), os.path.join('Assets', '_project')]
    for r in roots:
        for dp, dn, fn in os.walk(r):
            if '/Editor' in dp.replace(os.sep, '/'):
                continue
            for f in sorted(fn):
                if f.endswith('.unity') or f.endswith('.prefab'):
                    results += scan_yaml(os.path.join(dp, f), {'m_text'}, 'scene')
    return results


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    all_items = scan_code() + scan_assets() + scan_scenes()
    table = OrderedDict()
    for value, kind, src in all_items:
        value = value.replace('\r', '')
        if value.strip() == '':
            continue
        if value not in table:
            table[value] = (kind, src)
    with open(os.path.join(OUT_DIR, 'strings.tsv'), 'w', encoding='utf-8', newline='\n') as w:
        for value, (kind, src) in table.items():
            w.write(value.replace(BS, BS + BS).replace('\n', BS + 'n').replace('\t', BS + 't') + '\t' + kind + '\t' + src + '\n')
    counts = {}
    chars = {}
    for value, (kind, src) in table.items():
        counts[kind] = counts.get(kind, 0) + 1
        chars[kind] = chars.get(kind, 0) + len(value)
    print('unique strings', len(table), 'chars', sum(chars.values()))
    for k in counts:
        print(f'  {k:9s} {counts[k]:6d} strings {chars[k]:7d} chars')


if __name__ == '__main__':
    main()
