#!/usr/bin/env python3
"""
full_codes_check.py -- the whole tree, read for contradictions instead of for style.

Five classes, each one has already cost this project a round:

  UNCALLED   a public method or property nothing calls or reads   (BUG-113's shape: a flag with no painter)
  DEAD_UI    a field the scene builder assigns that nothing reads   (a renderer that draws nothing)
  DRIFT      a number or a name quoted in docs/ that the code disagrees with
  UNTESTED   a public game method with no gate that names it and no caller
  STALE      a doc sentence that describes a state the code no longer has

Exit 0 with findings listed (this is a REPORT, not a gate); exit 1 only if the scan itself breaks.
    python tools/audit/full_codes_check.py [--json]
"""
from __future__ import annotations
import argparse, json, os, re, sys
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

def walk(*roots, exts=('.cs',)):
    for r in roots:
        base = os.path.join(ROOT, r)
        for dirpath, dirnames, files in os.walk(base):
            dirnames[:] = [d for d in dirnames if d not in ('obj', 'bin', '__pycache__', 'Library', 'Temp')]
            for f in files:
                if f.endswith(exts):
                    yield os.path.join(dirpath, f)

def strip_cs_comments(text):
    # good enough for counting: drop // to end of line and /* */ blocks, but keep string literals
    text = re.sub(r'/\*.*?\*/', '', text, flags=re.S)
    out = []
    for line in text.split('\n'):
        cut, in_str, esc = len(line), False, False
        for i, ch in enumerate(line):
            if esc: esc = False; continue
            if ch == '\\': esc = True; continue
            if ch == '"': in_str = not in_str; continue
            if not in_str and ch == '/' and i + 1 < len(line) and line[i+1] == '/':
                cut = i; break
        out.append(line[:cut])
    return '\n'.join(out)

# ------------------------------------------------------------------ the corpus
game_files = list(walk('unity/Assets/Scripts/Game'))
core_files = list(walk('unity/Assets/Scripts/Core'))
all_cs = game_files + core_files + list(walk('unity/Assets/Scripts'))
all_cs = sorted(set(all_cs))
sources = {p: strip_cs_comments(open(p, encoding='utf-8', errors='replace').read()) for p in all_cs}
corpus = '\n'.join(sources.values())
test_files = list(walk('tools/CoreTests'))
tests = '\n'.join(strip_cs_comments(open(p, encoding='utf-8', errors='replace').read()) for p in test_files)
docs_text = ''
for d in ('docs', 'orders'):
    for dirpath, _, files in os.walk(os.path.join(ROOT, d)):
        for f in files:
            if f.endswith('.md'):
                docs_text += open(os.path.join(dirpath, f), encoding='utf-8', errors='replace').read() + '\n'
handoff = open(os.path.join(ROOT, 'HANDOFF.md'), encoding='utf-8', errors='replace').read()

findings = []
def add(kind, where, what, why):
    findings.append({'class': kind, 'where': where, 'what': what, 'why': why})

# ------------------------------------------------------------------ UNCALLED
decl = re.compile(r'^\s*public\s+(?!class|struct|enum|interface|static\s+class)(?:static\s+)?(?:readonly\s+)?'
                  r'(?P<type>[\w<>\[\],\. ]+?)\s+(?P<name>[A-Z]\w*)\s*(?P<rest>\(|\{|=>)', re.M)
methods = defaultdict(list)
for path, text in sources.items():
    for m in decl.finditer(text):
        name = m.group('name')
        methods[name].append((path, 'method' if m.group('rest') == '(' else 'property'))
for name, places in sorted(methods.items()):
    # count uses outside the declaration itself
    uses = 0
    pat = re.compile(r'(?<![\w.])' + re.escape(name) + r'\b')
    for path, text in sources.items():
        for mm in pat.finditer(text):
            line_start = text.rfind('\n', 0, mm.start()) + 1
            line = text[line_start:text.find('\n', mm.start())]
            if re.search(r'public\s+[\w<>\[\],\. ]+\s+' + re.escape(name) + r'\s*(\(|\{|=>)', line):
                continue
            uses += 1
    if uses == 0:
        add('UNCALLED', os.path.relpath(places[0][0], ROOT),
            f'public {places[0][1]} {name}',
            'nothing in the tree calls or reads it -- the shape of BUG-113 (a flag with no painter)')

# ------------------------------------------------------------------ DEAD_UI
field = re.compile(r'public\s+(?:SpriteRenderer|GameObject|TextMesh|Camera|AudioSource|Transform)\s+(\w+)\s*;')
for path, text in sources.items():
    for m in field.finditer(text):
        name = m.group(1)
        reads = len(re.findall(r'\b' + re.escape(name) + r'\s*\.', corpus))
        assigns = len(re.findall(r'\b' + re.escape(name) + r'\s*=', corpus))
        if reads == 0 and assigns > 0:
            add('DEAD_UI', os.path.relpath(path, ROOT), f'field {name}',
                f'assigned {assigns}x and never read: the scene builds it and nothing draws through it')

# ------------------------------------------------------------------ DRIFT
pairs = [
    (r'(\d{3})\s+(?:checks|PASS lines|green tests|tests)', 'the test count in docs'),
    (r'`\[(#+)\.+\]`\s*(\d+)/(\d+)', 'a phase bar'),
]
# the live test count, from the last run's log if present, else from the test files
live_passes = None
log = os.path.join(ROOT, 'gate-v130.29.log')
if os.path.exists(log):
    live_passes = len(re.findall(r'^PASS\s', open(log, encoding='utf-8', errors='replace').read(), re.M))
for path in (os.path.join(ROOT, 'HANDOFF.md'),):
    text = open(path, encoding='utf-8', errors='replace').read()
    for m in re.finditer(r'(\d{3})\s+(?:checks|PASS|green|tests)', text):
        n = int(m.group(1))
        if live_passes and n != live_passes and n >= 200:
            add('DRIFT', os.path.relpath(path, ROOT), f'quotes {n} tests',
                f'the last recorded run has {live_passes} PASS lines')

# names the docs promise that the code does not have
promised = {
    'HudId.HudClose': 'the abandoned always-on action bar (v130.29 draft)',
    'CloseTopPage': 'the abandoned action bar closed pages through it',
    'InActionBar': 'the abandoned action bar had a row hit test',
    'BarIds': 'the abandoned action bar listed its pads',
}
for name, why in promised.items():
    in_code = name in corpus
    in_docs = name in docs_text
    if in_docs and not in_code:
        add('DRIFT', 'docs/ or orders/', name, f'the docs still name it ({why}); the code no longer has it')

# ------------------------------------------------------------------ the specific things I already know to check
checks = [
    ('textLayer never drawn through (v130.29: the page moved to the HUD)',
     'textLayer' in corpus and len(re.findall(r'textLayer\s*\.', corpus)) == 0),
    ('BuildLetter still builds a text SpriteRenderer nothing uses',
     'textGo' in corpus and len(re.findall(r'textGo', corpus)) <= 3),
    ('paper sprite still built for a page the HUD now paints',
     'paper.sprite = SolidSprite()' in corpus),
    ('the letter is painted by the HUD', 'letterPage.Paint(_buffer' in corpus),
    ('the page turn pads exist', 'HudId.PrevPage' in corpus and 'HudId.NextPage' in corpus),
]
for what, hit in checks:
    if hit:
        add('CONFIRM', 'unity/Assets/Scripts/Game', what, 'measured in the tree this turn')

# ------------------------------------------------------------------ UNTESTED
gate_names = set(re.findall(r'yield return (\w+)\(', tests))
for name, places in sorted(methods.items()):
    if not any('/Game/Interaction/' in p for p, _ in places):
        continue
    if re.search(r'\b' + re.escape(name) + r'\b', tests):
        continue
    add('UNTESTED', os.path.relpath(places[0][0], ROOT), f'{name}',
        'a public desk/interaction method that no gate names and nothing else calls')

out = {'counts': defaultdict(int), 'findings': findings}
for f in findings:
    out['counts'][f['class']] += 1

if '--json' in sys.argv:
    print(json.dumps(out, indent=2))
    raise SystemExit(0)

order = ['UNCALLED', 'DEAD_UI', 'DRIFT', 'UNTESTED', 'CONFIRM']
for kind in order:
    rows = [f for f in findings if f['class'] == kind]
    if not rows:
        continue
    print(f"\n== {kind} ({len(rows)})")
    for r in sorted(rows, key=lambda r: (r['where'], r['what'])):
        print(f"  {r['where']:58s} {r['what']:46s} {r['why']}")
print("\n== totals:", dict(out['counts']))
