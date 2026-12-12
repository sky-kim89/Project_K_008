import sys, os
BS = chr(92)
table = 'Assets/Resources/Localization/LocalizationTable.txt'
rows = {}
keys = {}
for line in open(table, encoding='utf-8-sig').read().split('\n')[1:]:
    line = line.rstrip('\r')
    if not line or line.startswith('#'): continue
    cols = line.split('\t')
    rows[cols[1]] = cols
    keys[cols[0]] = cols
strings = [l.split('\t')[0] for l in open('Tools/localization/out/strings.tsv', encoding='utf-8').read().split('\n') if l]
hit = [s for s in strings if s in rows]
print('table rows', len(rows), 'strings', len(strings), 'exact reuse', len(hit))
print(hit[:80])
# symbolic keys referenced by code via Get("...")
import re
used = set()
for dp, dn, fn in os.walk('Assets/_project/1.Script'):
    for f in fn:
        if f.endswith('.cs'):
            for m in re.finditer(r'\.Get(?:ForSplash)?\("([^"]+)"\)', open(os.path.join(dp, f), encoding='utf-8-sig', errors='ignore').read()):
                used.add(m.group(1))
print('Get keys', sorted(used))
print('missing from table', [k for k in used if k not in keys and k not in rows])
