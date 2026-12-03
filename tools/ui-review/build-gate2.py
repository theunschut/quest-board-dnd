#!/usr/bin/env python3
"""Builds a phase's Gate 2 package, local only (no review branch, no push):

  gate2/index.html, gate2/README.md, gate2/img/   (answers.json is written later, by the operator step)

One self-contained HTML file: one CSS block, relative image paths, eager images, and one small local script (the answer
builder and the fixed bar at the bottom: it only joins the chosen values into one reply line). No external link, so it opens
from file:// with no failed request. Every image is JPEG, at most 1600px wide.

Usage: python3 build-gate2.py [--spec gate2-spec.json] [--before before] [--after after/final] [--pages all|name,name]
                              [--ua desktop|mobile] [--widths 1440,390] [--out gate2] [--version v1] [--root <phase-dir>]
  a name is a manifest row id (that row only) or a section id (the whole section); with names the sheet holds only those
  pages (a partial sheet); --ua and --widths narrow the pairs. `--pages all` (the default) builds the complete sheet.

Inputs, all in the phase folder (QBR or --root): the BEFORE and AFTER sweeps (<dir>/report.json and <dir>/<ua>/<png>, as
sweep.mjs writes them), manifest.json, and the gate data in gate2-spec.json (see examples/gate2-spec.example.json):
  { "title", "intro" (HTML), "readmeNote"?, "ownChanges"? [text],
    "sections": [ { "id", "title", "note"? (HTML), "rows": [manifest ids] } ],
    "contextBefore"? { afterRowId: beforeRowId }   the nearest BEFORE for a state that did not exist before
    "realRows"? [ids]                              rows that list real people or boards (see below)
    "decisions": [ { "id", "title", "short", "opts": [[value, label], ...], "rec" } ] }
Real people and boards: a row named in realRows is never read from the raw sweep image. Its frames must exist as masked copies
in $QBR/gate2-work/<a|b>-<id>-<ua>-<size>.png (made with mask-real-rows.py); a pair with no masked copy shows no image.
Every image also gets a tesseract pass that paints over any line naming a term of the local sensitive-names list; with no
list the builder refuses to run.
"""
import hashlib
import html
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor

from PIL import Image, ImageDraw

from qbr import ROOT as R, sensitive_regex

SENSITIVE = sensitive_regex()
Image.MAX_IMAGE_PIXELS = None
args = sys.argv[1:]


def opt(name, default=None):
    return args[args.index(name) + 1] if name in args else default


def inroot(p):
    return p if os.path.isabs(p) else os.path.join(R, p)


OUT = inroot(opt('--out', 'gate2'))
ONLY = opt('--pages', 'all')
ONLY = None if ONLY == 'all' else set(ONLY.split(','))
ONLY_UA = opt('--ua')
ONLY_W = opt('--widths')
ONLY_W = set(ONLY_W.split(',')) if ONLY_W else None
PARTIAL = ONLY is not None
VERSION = opt('--version', 'v1')
AFTER = inroot(opt('--after', 'after/final'))
BEFORE = inroot(opt('--before', 'before'))
WORK = os.path.join(R, 'gate2-work')       # masked frames of the real-data pages (never part of a package)
CACHE = os.path.join(R, '.gate2-cache')

SPEC = json.load(open(inroot(opt('--spec', 'gate2-spec.json')), encoding='utf-8'))
TITLE = SPEC['title']


def J(p):
    return json.load(open(p, encoding='utf-8'))


def size_of(x):
    return x.get('size') or f'{x.get("width")}x{(x.get("viewport") or {}).get("height", "")}'


REP_A = J(os.path.join(AFTER, 'report.json'))
REP_B = J(os.path.join(BEFORE, 'report.json'))
RA = {(x['id'], x['ua'], size_of(x)): x for x in REP_A if not x.get('skipReason')}
RB = {(x['id'], x['ua'], size_of(x)): x for x in REP_B if not x.get('skipReason')}
REPMAP = {os.path.realpath(x['screenshot']): x for x in REP_A + REP_B if x.get('screenshot')}
_man = J(os.path.join(R, 'manifest.json'))
MAN = {r['id']: r for r in (_man if isinstance(_man, list) else _man['rows'])}
SECTIONS = SPEC.get('sections', [])
SECTION_TITLES = {s['id']: s['title'] for s in SECTIONS}
SECTION_TITLES.update({'decisions': 'Decisions', 'answers': 'Answer builder'})
PAGE_SECTIONS = {s['id']: s['rows'] for s in SECTIONS}
CTX_BEFORE = SPEC.get('contextBefore', {})
REAL = set(SPEC.get('realRows', []))
DECISIONS = SPEC.get('decisions', [])
ALL_TOKENS = [(d['id'], d['rec']) for d in DECISIONS]
for _s in SECTIONS:
    for _r in _s['rows']:
        if _r not in MAN:
            sys.exit(f'section {_s["id"]} names a row that is not in manifest.json: {_r}')

# ---------------------------------------------------------------- text safety
SCRUB = [(re.compile(r'[A-Za-z0-9._%+-]+@example\.invalid', re.I), 'a fixture address'), (re.compile(r'example\.invalid', re.I), 'the placeholder domain'),
         (re.compile(r'[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z]{2,}'), 'an address'), (SENSITIVE, '-'),
         (re.compile(r'localhost|127\.0\.0\.1', re.I), 'the scratch host'), (re.compile(r'credentials\.json', re.I), 'the credentials record')]


def scrub(t):
    t = str(t)
    for rx, rep in SCRUB:
        t = rx.sub(rep, t)
    return re.sub(r'\b(token|password|secret|passwd|pwd)\s*([:=])', r'\1 -', t, flags=re.I)


def e(t):
    return html.escape(scrub(t))


def T(t):
    t = e(t)
    t = re.sub(r'`([^`]+)`', r'<code>\1</code>', t)
    return re.sub(r'\*\*([^*]+)\*\*', r'<strong>\1</strong>', t)


def table(rows, head=None, cls=''):
    h = '<tr>' + ''.join(f'<th>{c}</th>' for c in head) + '</tr>' if head else ''
    return f'<div class="tw {cls}"><table>' + h + ''.join('<tr>' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>' for r in rows) + '</table></div>'


# ---------------------------------------------------------------- images
IMAGES = {}   # key -> (path, maxw, kind)
PAIRS = []    # (section, pair id, caption, [(kind, key)]) for the README
DIMS = {}


def safe_key(key):
    return re.sub(r'[^A-Za-z0-9_.-]', '_', key)


def reg(key, path, maxw, kind='plain'):
    key = safe_key(key)
    if os.sep + 'private' + os.sep in path:
        sys.exit(f'refusing an image from private/: {path}')
    IMAGES[key] = (path, maxw, kind)
    return key, f'img/{key}.jpg'


def fig(key, path, cap, maxw, kind='plain', tall=False, tag=''):
    key, rel = reg(key, path, maxw, kind)
    cls = ' class="tall"' if tall else ''
    return (f'<figure{cls}><div class="shot"><a href="{rel}"><img src="{rel}" alt="{html.escape(re.sub("<[^>]+>", "", scrub(cap)))}" @@DIM:{key}@@></a></div>'
            f'<figcaption>{tag}{cap}</figcaption></figure>')


def none_fig(text):
    return f'<figure class="none"><div class="shot"><p>{text}</p></div></figure>'


def masked(kind, row, ua, size):
    p = os.path.join(WORK, f'{kind}-{row}-{ua}-{size}.png')
    return p if os.path.exists(p) else None


def shot_path(rep, side_dir):
    if not rep or not rep.get('screenshot'):
        return None
    p = os.path.join(side_dir, rep['ua'], os.path.basename(rep['screenshot']))
    return p if os.path.exists(p) else None


# ---------------------------------------------------------------- evidence per pair
def evidence(a, b):
    parts = []
    cf = [c for c in a.get('contrastFailures', []) if c.get('inMain', True)]
    s = f'contrast in main: {len(cf)} failing of {a.get("contrastTested", 0)} tested'
    if cf:
        s += ' (' + ', '.join(f'{c["selector"]} {c["ratio"]}:1' for c in cf[:2]) + ')'
    if b is not None:
        s += f' (BEFORE {len([c for c in b.get("contrastFailures", []) if c.get("inMain", True)])} of {b.get("contrastTested", 0)})'
    parts.append(s)
    parts.append(f'focus ring missing: {len(a.get("focusRingMissing", []))}')
    small = len(a.get('smallTargets', []))
    parts.append(('phone targets under 44px: ' if a['ua'] == 'mobile' else 'small targets: ') + (str(small) if small else 'none'))
    un = lambda r: len([t for t in r.get('controls', []) if t.get('visible') and not t.get('hasName') and not t.get('zeroSized')])
    parts.append(f'unnamed visible controls: {un(a)}' + (f' (BEFORE {un(b)})' if b else ''))
    parts.append(f'horizontal scroll: {"yes" if a.get("overflow") else "none"} (scroll width {a.get("scrollWidth")} at {size_of(a).split("x")[0]}'
                 + (f'; BEFORE {"yes" if b.get("overflow") else "none"}, {b.get("scrollWidth")}' if b else '') + ')')
    if a.get('textSpacingOverflow'):
        parts.append('text spacing (1.4.12): overshoot')
    parts.append(f'console errors {len(a.get("consoleErrors", []))}, page errors {len(a.get("pageErrors", []))}, failed requests {len(a.get("failedRequests", []))}'
                 + (f' (BEFORE {len(b.get("consoleErrors", []))}, {len(b.get("pageErrors", []))}, {len(b.get("failedRequests", []))})' if b else ''))
    if a.get('actionFailures'):
        parts.append(f'action failures: {len(a["actionFailures"])}')
    if a.get('assertFailures'):
        parts.append(f'assert failures: {len(a["assertFailures"])}')
    return '<p class="evid">' + ' &middot; '.join(e(p) for p in parts) + '</p>'


# ---------------------------------------------------------------- one pair
def pid_of(row, ua, size):
    return f'{row}@{size.split("x")[0]}-{"d" if ua == "desktop" else "m"}'


def pair(section, row, ua, size, maxw=1400, tall=False):
    a = RA.get((row, ua, size))
    if a is None:
        return ''
    wid = size.split('x')[0]
    layout = 'desktop' if ua == 'desktop' else 'phone'
    pid = pid_of(row, ua, size)
    label = f'<span class="pid">{pid}</span>'
    after_only = bool(MAN[row].get('afterOnly'))
    brow = CTX_BEFORE.get(row, row)
    ctx = after_only or row in CTX_BEFORE
    b = RB.get((brow, ua, size))
    real = row in REAL or brow in REAL
    note_real = ' (the install\'s real rows are covered by flat blocks)' if real else ''
    ks = []
    # BEFORE
    bpath = masked('b', brow, ua, size) if real else shot_path(b, BEFORE)
    if bpath:
        kb = f'b-{pid}'
        cap = f'BEFORE {wid} ({layout}){note_real}'
        if ctx:
            cap = f'BEFORE {wid} ({layout}): the nearest page as it was; this state did not exist before{note_real}'
        before = fig(kb, bpath, cap, maxw, 'before', tall=tall, tag=label)
        ks.append(('before', kb))
    else:
        why = 'this real-data page has no masked copy' if real else 'no equivalent capture'
        before = none_fig(f'BEFORE: {why}' + (' (this state did not exist before).' if ctx else '.'))
    # AFTER
    apath = masked('a', row, ua, size) if real else shot_path(a, AFTER)
    if apath:
        ka = f'a-{pid}'
        after = fig(ka, apath, f'AFTER {wid} ({layout}){note_real}', maxw, 'after', tall=tall, tag=label)
        ks.append(('after', ka))
    else:
        after = none_fig('AFTER: ' + ('this real-data page has no masked copy.' if real else 'the capture image is missing.'))
    PAIRS.append((section, pid, f'{row} {wid} ({layout})', ks))
    return f'<div class="pair c2" id="pair-{pid.replace("@", "-")}">{before}{after}</div>' + evidence(a, b)


def sizes_for(row, ua):
    out = [k[2] for k in RA if k[0] == row and k[1] == ua]
    out = [s for s in out if not ONLY_W or s.split('x')[0] in ONLY_W]
    return sorted(set(out), key=lambda s: -int(s.split('x')[0]) if s.split('x')[0].isdigit() else 0)


def page_block(section, row):
    note = MAN[row].get('note') or row
    ao = ' <span class="pid">after-only state</span>' if MAN[row].get('afterOnly') else ''
    rl = ' <span class="pid">real people or boards: rows masked</span>' if row in REAL else ''
    o = [f'<h3 id="p-{e(row)}">{e(row)}: {e(note)}{ao}{rl}</h3>']
    for ua in ('desktop', 'mobile'):
        if ONLY_UA and ua != ONLY_UA:
            continue
        for size in sizes_for(row, ua):
            o.append(pair(section, row, ua, size, maxw=1400 if ua == 'desktop' else 560))
    return '\n'.join(o)


def sec_pages(sec):
    s = next(x for x in SECTIONS if x['id'] == sec)
    rows = [r for r in s['rows'] if not PARTIAL or sec in ONLY or r in ONLY]
    o = [f'<section id="{e(sec)}"><h2>{e(s["title"])}</h2>', s.get('note', '')]
    o += [page_block(sec, r) for r in rows]
    o.append('</section>')
    return '\n'.join(o)


# ---------------------------------------------------------------- decisions and the answer builder
def sec_decisions():
    rows = [[f'<strong>{e(d["id"])}</strong>', T(d['title']), e(d['rec'])] for d in DECISIONS]
    return ('<section id="decisions"><h2>Decisions</h2><p>Every item needs an explicit answer; silence approves nothing. My recommendation is shown, '
            'and is not your answer until you send the reply line.</p>' + table(rows, ['Id', 'Question', 'Recommendation']) + '</section>')


def sel(key, label, opts, rec, cls=''):
    o = ''.join(f'<option value="{e(v)}"{" selected" if v == rec else ""}>{e(t)}</option>' for v, t in opts)
    return (f'<div class="ab-row {cls}"><label for="ab-{e(key)}">{label}</label><select id="ab-{e(key)}" data-key="{e(key)}">{o}</select>'
            f'<span class="muted">recommendation: {e(rec)}</span></div>')


def sec_answers():
    rows = [sel(d['id'], f'<strong>{e(d["id"])}</strong>: ' + e(d.get('short', d['title'])), [tuple(x) for x in d['opts']], d['rec']) for d in DECISIONS]
    tok = ' '.join(f'{a}:{b}' for a, b in ALL_TOKENS)
    return f'''<section id="answers"><h2>Answer builder</h2>
<p>One control per decision, each starting on <strong>my recommendation</strong>. That is not your answer until you copy the reply line (the fixed bar at the bottom of the window always shows it) and send it.</p>
<p>Reply format: <code>approved {e(tok)}</code>. To reject a pair or an item, put the ids and what is wanted in the text field: the line then reads <code>reject: &lt;your words&gt; | &lt;the tokens&gt;</code>.</p>
<div class="ab">{"".join(rows)}
<div class="ab-row"><label for="ab-reject">Redraw or reject (optional: the pair ids or item ids, and what is wanted)</label><input id="ab-reject" type="text" placeholder="row@1440-d: what is wanted"></div>
</div></section>
'''


ANSWER_SCRIPT = '''<script id="answer-builder">
(function () {
  var sels = document.querySelectorAll('select[data-key]');
  var rej = document.getElementById('ab-reject');
  var out = document.getElementById('bar-out');
  function build() {
    var parts = [];
    for (var i = 0; i < sels.length; i++) { parts.push(sels[i].getAttribute('data-key') + ':' + sels[i].value); }
    var text = rej.value.replace(/\\s+/g, ' ').trim();
    out.value = text !== '' ? 'reject: ' + text + ' | ' + parts.join(' ') : 'approved ' + parts.join(' ');
  }
  document.addEventListener('input', build);
  document.addEventListener('change', build);
  build();
  document.getElementById('bar-copy').addEventListener('click', function () {
    out.select();
    var done = function () { document.getElementById('bar-ok').textContent = 'copied'; };
    if (navigator.clipboard && navigator.clipboard.writeText) { navigator.clipboard.writeText(out.value).then(done, function () { document.execCommand('copy'); done(); }); }
    else { document.execCommand('copy'); done(); }
  });
})();
</script>'''

CSS = """:root{--bg:#f6f1e4;--fg:#1f1a14;--muted:#5a4d3c;--card:#fffdf6;--line:#d9ccb0;--accent:#7a3f12;--ask:#fff3cd;--ok:#1d6b3a;--bad:#a52a1d}
*{box-sizing:border-box}html{-webkit-text-size-adjust:100%}body{margin:0;background:var(--bg);color:var(--fg);font:16px/1.55 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:1500px;margin:0 auto;padding:12px 14px 150px}h1{font-size:1.7rem;line-height:1.2;margin:.6em 0 .3em;color:var(--accent)}h2{font-size:1.3rem;margin:2em 0 .4em;padding-top:.5em;border-top:3px solid var(--accent)}h3{font-size:1.1rem;margin:1.8em 0 .3em;overflow-wrap:anywhere}
a{color:var(--accent)}code{background:#efe5cd;padding:0 .25em;border-radius:3px;font-size:.92em;overflow-wrap:anywhere}
.tw{overflow-x:auto;margin:.6em 0;border:1px solid var(--line);border-radius:6px;background:var(--card)}table{border-collapse:collapse;width:100%;font-size:.88rem}th,td{padding:.4em .6em;border-bottom:1px solid var(--line);text-align:left;vertical-align:top}th{background:#efe5cd;font-size:.82rem}
nav.toc{display:flex;flex-wrap:wrap;gap:.4em .9em;padding:.6em 0;border-bottom:1px solid var(--line)}nav.toc a{font-weight:600}
.ask{background:var(--ask);border-left:5px solid #c79a00;padding:.5em .8em;border-radius:4px}.note{color:var(--muted);font-size:.92rem}.rec{color:var(--ok)}
.pair{display:grid;gap:12px;align-items:start;margin:.6em 0}.pair.c1{grid-template-columns:minmax(0,1fr)}.pair.c2{grid-template-columns:repeat(2,minmax(0,1fr))}.pair.c3{grid-template-columns:repeat(3,minmax(0,1fr))}.pair.c4{grid-template-columns:repeat(4,minmax(0,1fr))}
figure{margin:0;background:var(--card);border:1px solid var(--line);border-radius:6px;padding:6px}.shot img{display:block;width:auto;max-width:100%;height:auto;border-radius:3px}figcaption{font-size:.84rem;color:var(--muted);padding:.4em .2em 0;overflow-wrap:anywhere}
figure.tall .shot{max-height:760px;overflow-y:auto;border:1px solid var(--line);border-radius:3px}figure.none .shot{padding:1em;color:var(--muted);font-size:.9rem}
.pid{display:inline-block;background:#e6dcc3;color:#3b2f1f;border-radius:3px;padding:0 .35em;margin-right:.4em;font:600 .78rem ui-monospace,monospace}
.evid{font-size:.84rem;color:var(--muted);margin:.2em 0 1.2em}details>summary{cursor:pointer;font-weight:600;margin:.4em 0}
.ab{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:10px 16px}.ab-row{display:flex;gap:12px;align-items:center;flex-wrap:wrap;margin:6px 0;border-bottom:1px solid #eee3c8;padding-bottom:6px}
.ab-row label{flex:1 1 520px;font-size:.92rem}.ab-row select{font:inherit;padding:5px 8px;border:1px solid var(--line);border-radius:6px;flex:0 0 230px}.ab-row .muted{color:var(--muted);font-size:.84rem;flex:0 0 190px}
.ab-row input{flex:1 1 420px;font:inherit;padding:6px 8px;border:1px solid var(--line);border-radius:6px}
#bar{position:fixed;left:0;right:0;bottom:0;z-index:10;background:#2b1d10;color:#fff;border-top:3px solid #c79a00;padding:8px 14px;display:flex;gap:10px;align-items:center}
#bar label{font-weight:700;white-space:nowrap}#bar-out{flex:1 1 auto;min-width:0;font:13px/1.4 ui-monospace,monospace;padding:6px 8px;border:1px solid #6b5a43;border-radius:6px;background:#fffdf6;color:#1f1a14}
#bar button{background:#c79a00;color:#1f1a14;border:0;border-radius:6px;padding:8px 16px;font:inherit;font-weight:700;cursor:pointer}#bar-ok{color:#bde5c8;font-size:.9rem;min-width:3.5em}
@media (max-width:900px){.pair.c2,.pair.c3,.pair.c4{grid-template-columns:1fr}#bar{flex-wrap:wrap}}
@media print{figure{break-inside:avoid}#bar{display:none}}"""


# ---------------------------------------------------------------- page assembly
def build_sheet():
    order = [s['id'] for s in SECTIONS] + (['decisions', 'answers'] if DECISIONS else [])
    secs = []
    for s in order:
        if PARTIAL:
            if s in PAGE_SECTIONS:
                if not (s in ONLY or set(PAGE_SECTIONS[s]) & ONLY):
                    continue
            elif s not in ONLY:
                continue
        secs.append(s)
    fixed = {'decisions': sec_decisions, 'answers': sec_answers}
    body = [fixed[s]() if s in fixed else sec_pages(s) for s in secs]
    toc = ''.join(f'<a href="#{e(s)}">{e(SECTION_TITLES[s])}</a>' for s in secs)
    bar = ''
    if 'answers' in secs:
        bar = ('<div id="bar"><label for="bar-out">Reply line</label><input id="bar-out" type="text" readonly aria-label="The assembled reply line">'
               '<button type="button" id="bar-copy">Copy</button><span id="bar-ok" role="status"></span></div>' + ANSWER_SCRIPT)
    return (f'<!DOCTYPE html>\n<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'
            f'<title>{e(TITLE)} {e(VERSION)}</title><style>{CSS}</style></head><body><main><h1>{e(TITLE)} ({e(VERSION)})</h1>{SPEC.get("intro", "")}'
            f'<nav class="toc" aria-label="Sections">{toc}</nav>\n' + '\n'.join(body) + f'\n</main>{bar}</body></html>\n'), secs


def readme(secs):
    o = [f'# {TITLE} {VERSION} (local only)', '',
         'Open `index.html` in this folder in a browser (for example `xdg-open index.html`). It is a plain local file: no server, no network and no app needed. The frames are in `img/`. '
         'Nothing here was pushed, and no review branch, tag or pull request exists for it.', '',
         SPEC.get('readmeNote', 'The frames show fixture data on the phase review boards. Real rows are covered by flat blocks, and any line naming a real person is painted out. Keep the package on this machine.'), '']
    if SPEC.get('ownChanges'):
        o += ["**This phase's own visible changes**", ''] + [f'- {x}' for x in SPEC['ownChanges']] + ['']
    if 'decisions' in secs:
        o += ['## Decisions and reply format', '', 'Every item needs an answer; silence approves nothing.', '',
              '| Id | Recommendation | Question |', '|---|---|---|']
        for d in DECISIONS:
            title = re.sub(r'\s+', ' ', scrub(d['title'])).replace('|', '/')
            o.append(f'| {d["id"]} | {d["rec"]} | {title[:200]} |')
        o += ['', 'Reply `approved` followed by one `id:answer` per item. With every recommendation:', '', '    approved ' + ' '.join(f'{a}:{b}' for a, b in ALL_TOKENS), '',
              'To reject or redraw, write `reject:` followed by the pair ids or item ids and what is wanted, then `|` and the answer tokens.', '']
    o += ['## Pairs', '']
    cur = None
    for s, pid, cap, keys in PAIRS:
        if s != cur:
            o += ['', f'### {SECTION_TITLES.get(s, s)}', '']
            cur = s
        links = ', '.join(f'[{kind}](img/{safe_key(k)}.jpg)' for kind, k in keys)
        o.append(f'- `{pid}` {cap}: {links}')
    return '\n'.join(o) + '\n'


# ---------------------------------------------------------------- image output (sensitive lines painted out)
def paint(im, boxes):
    px = im.load()
    draw = ImageDraw.Draw(im)
    for x0, y0, x1, y1 in boxes:
        x0, y0, x1, y1 = max(0, int(x0)), max(0, int(y0)), min(im.width - 1, int(x1)), min(im.height - 1, int(y1))
        sx = x0 - 8 if x0 > 10 else min(im.width - 1, x1 + 8)
        for yy in range(y0, y1 + 1):
            draw.line([(x0, yy), (x1, yy)], fill=px[sx, yy])


def geometric_footer(im, path):
    """Paint the page footer (the credit line lives there) when the capture record measured its height (footerHeight)."""
    rep = REPMAP.get(os.path.realpath(path))
    if not rep or not rep.get('footerHeight') or not rep.get('width'):
        return im
    W, H = im.size
    scale = W / rep['width']
    fh = int(rep['footerHeight'] * scale)
    px = im.load()
    draw = ImageDraw.Draw(im)
    for yy in range(max(0, H - fh), H):
        draw.line([(0, yy), (int(W * 0.86), yy)], fill=px[W - 3, yy])
    return im


def sensitive_boxes(im):
    """tesseract over the whole image, doubled in size, for every line naming a sensitive term"""
    big = im.resize((im.width * 2, im.height * 2), Image.LANCZOS)
    fd, tmp = tempfile.mkstemp(suffix='.png', dir=CACHE)
    os.close(fd)
    try:
        big.save(tmp)
        out = subprocess.run(['tesseract', tmp, 'stdout', '--psm', '11', 'tsv'], capture_output=True, text=True, timeout=600, env=dict(os.environ, OMP_THREAD_LIMIT='1')).stdout
    finally:
        os.remove(tmp)
    lines = {}
    for ln in out.split('\n')[1:]:
        c = ln.split('\t')
        if len(c) < 12 or c[0] != '5' or not c[11].strip():
            continue
        lines.setdefault((c[2], c[3], c[4]), []).append(c)
    boxes = []
    for ws in lines.values():
        if not SENSITIVE.search(' '.join(w[11] for w in ws)):
            continue
        boxes.append((min(int(w[6]) for w in ws) / 2 - 4, min(int(w[7]) for w in ws) / 2 - 3, max(int(w[6]) + int(w[8]) for w in ws) / 2 + 4, max(int(w[7]) + int(w[9]) for w in ws) / 2 + 3))
    return boxes


def cache_path(src, maxw, kind):
    # The deny-list is part of the key, so a changed list re-reads every image.
    h = hashlib.sha1(f'{src}|{os.path.getmtime(src)}|{os.path.getsize(src)}|{maxw}|{kind}|{SENSITIVE.pattern}|g2'.encode()).hexdigest()
    return os.path.join(CACHE, h + '.jpg')


def make_image(item):
    key, (src, maxw, kind) = item
    cp = cache_path(src, maxw, kind)
    if os.path.exists(cp):
        with Image.open(cp) as im:
            return key, cp, 0, im.size
    im = Image.open(src).convert('RGB')
    if kind in ('before', 'after'):
        im = geometric_footer(im, src)
    if im.width > maxw:
        im = im.resize((maxw, round(im.height * maxw / im.width)), Image.LANCZOS)
    if im.width > 1600:
        im = im.resize((1600, round(im.height * 1600 / im.width)), Image.LANCZOS)
    painted = 0
    tmpjpg = cp + '.' + re.sub(r'[^A-Za-z0-9]', '_', key)[:60] + '.tmp.jpg'
    for _ in range(4):
        boxes = sensitive_boxes(im)
        if not boxes:
            break
        paint(im, boxes)
        painted += len(boxes)
    else:
        raise SystemExit(f'could not redact {src}')
    im.save(tmpjpg, 'JPEG', quality=74, optimize=True)
    os.replace(tmpjpg, cp)
    return key, cp, painted, im.size


def write_images(outdir):
    if not shutil.which('tesseract'):
        sys.exit('tesseract is not installed: the sensitive-name pass over every image cannot run')
    os.makedirs(CACHE, exist_ok=True)
    os.makedirs(outdir, exist_ok=True)
    painted = {}
    with ThreadPoolExecutor(max_workers=8) as ex_:
        for key, cp, n, size in ex_.map(make_image, list(IMAGES.items())):
            shutil.copyfile(cp, os.path.join(outdir, key + '.jpg'))
            DIMS[key] = size
            if n:
                painted[key] = n
    keep = {k + '.jpg' for k in IMAGES}
    for n in os.listdir(outdir):
        if n not in keep:
            os.remove(os.path.join(outdir, n))
    print('sensitive lines painted over in', len(painted), 'images')


def main():
    sheet, secs = build_sheet()
    os.makedirs(OUT, exist_ok=True)
    write_images(os.path.join(OUT, 'img'))
    sheet = re.sub(r'@@DIM:([^@]+)@@', lambda m: f'width="{DIMS[m.group(1)][0]}" height="{DIMS[m.group(1)][1]}"', sheet)
    open(os.path.join(OUT, 'index.html'), 'w', encoding='utf-8').write(sheet)
    open(os.path.join(OUT, 'README.md'), 'w', encoding='utf-8').write(readme(secs))
    print('sheet', len(sheet), 'bytes;', len(IMAGES), 'images;', len(PAIRS), 'pairs; sections', ','.join(secs))


main()
