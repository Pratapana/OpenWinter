#!/usr/bin/env python3
"""List interface text hardcoded in the client that localization/<lang>.tsv does not translate yet.

Usage (repository root):  python tools/ui_strings.py [language=cn]
It is a heuristic over string literals: it misses interpolated ($"...") text and can list internal names.
Only a Label or Button whose whole text matches is translated; see docs/TRANSLATING.md.
"""
import pathlib, re, sys

sys.stdout.reconfigure(encoding='utf-8')
ROOT = pathlib.Path(__file__).resolve().parent.parent
FILES = [p for d in ('client/UI', 'client/Settings') for p in (ROOT / d).rglob('*.cs')
         if not re.search(r'Capture|Probe|/Nui/Model/', p.as_posix())]
LITERAL = re.compile(r'(?<![$@\\])"((?:[^"\\\n]|\\.)*)"')
# Starts with a capital, has a lower-case letter, no identifier punctuation, and is not CamelCase or code-like.
TEXT = re.compile(r"^[A-Z][^_{}<>\\=|#]*[a-z][^_{}<>\\=|#]*$")
CAMEL = re.compile(r'^\S*[a-z][A-Z]\S*$|^\S*[./]\S+$')


def candidates():
    found = {}
    for path in sorted(FILES):
        for line in path.read_text(encoding='utf-8-sig').splitlines():
            if line.lstrip().startswith('//'):
                continue
            for m in LITERAL.finditer(line):
                s = m.group(1)
                if TEXT.match(s) and not CAMEL.match(s):
                    found.setdefault(s, path.relative_to(ROOT).as_posix())
    return found


if __name__ == '__main__':
    lang = sys.argv[1] if len(sys.argv) > 1 else 'cn'
    table = ROOT / 'localization' / f'{lang}.tsv'
    rows = [l.split('\t') for l in table.read_text(encoding='utf-8').splitlines() if l and not l.startswith('#')] if table.exists() else []
    bad = [r for r in rows if len(r) != 2]
    assert not bad, f'lines without exactly one tab: {bad[:5]}'
    dup = {r[0] for r in rows if sum(x[0] == r[0] for x in rows) > 1}
    assert not dup, f'duplicate entries: {sorted(dup)[:5]}'
    known = {r[0] for r in rows}
    missing = {s: f for s, f in candidates().items() if s not in known}
    last = None
    for s, f in sorted(missing.items(), key=lambda kv: (kv[1], kv[0])):
        if f != last:
            print(f'# {f}')
            last = f
        print(s)
    print(f'# translated {len(known)}, candidates not in the table: {len(missing)}', file=sys.stderr)
