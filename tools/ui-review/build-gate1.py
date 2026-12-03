#!/usr/bin/env python3
"""Builds a phase's Gate 1 package (sheet, README, items table, images) from the shot mockups and the phase's gate data.

  python3 build-gate1.py [--spec gate1-spec.json] [--sections all|id,id] [--out gate1] [--root <phase-dir>]   (or QBR=<phase-dir>)

  gate1/index.html   the sheet: one self-contained CSS block, relative image paths, eager images, one small local script
                     (the answer builder at the bottom; it only joins the chosen values into text)
  gate1/README.md    how to open it, every frame with its relative link, the items table, the reply format
  gate1/items.md     the items table with the recommendation, default and implementing plan
  gate1/img/         JPEGs, at most 1600px wide

Inputs, all in the phase folder: the gate data ($QBR/gate1-spec.json, see examples/gate1-spec.example.json) and the frame
records mockup-shoot.mjs wrote (the spec's "frames", default mockups/v1/frames.json; each frame's png and before.png are
relative to that file's folder). The builder never touches answers.json.

The spec:
  { "title", "lead" (HTML for the opening section), "frames"?, "readmeNote"?, "replyExample"?,
    "sections": [ { "id", "heading", "intro"? (HTML), "asks"? [item numbers], "mocks"? [mock ids], "frames"? [frame names],
                    "html"? (extra HTML after the questions) } ],
    "items": [ { "n", "title", "question", "options", "recommendation", "default", "kind": "nodefault"|"default",
                 "builtBy", "choices": [[value, label], ...] (the first is the recommendation) } ] }
A section takes the frames of its mocks (frame field "mock") and any frames it names. With --sections all, every frame must
land in a section. Every image gets a second pass that paints over any line naming a term of the local sensitive-names list
(read with tesseract), so the package carries no personal name; with no list the builder refuses to run.
"""
import argparse
import html
import json
import os
import re
import shutil
import subprocess
import sys

from PIL import Image

from qbr import ROOT as R, sensitive_regex

SENSITIVE = sensitive_regex()
e = html.escape

ap = argparse.ArgumentParser()
ap.add_argument('--spec', default='gate1-spec.json')
ap.add_argument('--sections', default='all')
ap.add_argument('--out', default='gate1')
ARGS = ap.parse_args()
OUT = ARGS.out if os.path.isabs(ARGS.out) else os.path.join(R, ARGS.out)


def inroot(p):
    return p if os.path.isabs(p) else os.path.join(R, p)


SPEC = json.load(open(inroot(ARGS.spec), encoding='utf-8'))
FRAMES_FILE = inroot(SPEC.get('frames', 'mockups/v1/frames.json'))
V1 = os.path.dirname(FRAMES_FILE)
FR = json.load(open(FRAMES_FILE, encoding='utf-8'))
FBYNAME = {f['name']: f for f in FR}
TITLE = SPEC['title']

SEC_SPEC = {s['id']: s for s in SPEC.get('sections', [])}
ALL_SECTIONS = ['start'] + [s['id'] for s in SPEC.get('sections', [])] + ['items', 'answers']
WANT = ALL_SECTIONS if ARGS.sections == 'all' else ['start'] + [s.strip() for s in ARGS.sections.split(',')] + ['answers']

# ---------------------------------------------------------------- the items
# (number, short title, plain question, options, recommendation, default text, kind, implemented by)
ITEMS = [(str(it['n']), it['title'], it['question'], it['options'], it['recommendation'], it['default'], it['kind'], it.get('builtBy', ''))
         for it in SPEC.get('items', [])]
ITEM = {it[0]: it for it in ITEMS}
CHOICES = {str(it['n']): [tuple(c) for c in it['choices']] for it in SPEC.get('items', [])}
for n in ITEM:
    if not CHOICES.get(n):
        sys.exit(f'item {n} has no choices')
NODEFAULT = [n for n, *_ in ITEMS if ITEM[n][6] == 'nodefault']
OTHER = [n for n in ITEM if n not in NODEFAULT]
RESUME_FORMAT = 'approved ' + ' '.join(f'{n}:{CHOICES[n][0][0]}' for n in NODEFAULT)
RESUME_EXAMPLE = SPEC.get('replyExample', ' '.join(f'{n}:{CHOICES[n][0][0]}' for n in OTHER[:3]))
RECOMMENDED_LINE = 'approved ' + ' '.join(f'{n}:{CHOICES[n][0][0]}' for n in NODEFAULT + OTHER)

# ---------------------------------------------------------------- images
MAX_H = {'before': 4400, 'after': 99999}
IMAGES = {}      # file name -> (source path, kind, narrow)
FRAME_SECTION = {}
README_FRAMES = []
PHONE_SCREEN_H = 1678   # a phone screen at scale 2 (390 x 839 css px)


def reg(name, src, kind, narrow):
    if name in IMAGES:
        return name
    if not os.path.exists(src):
        sys.exit(f'missing image {src}')
    if os.sep + 'private' + os.sep in src:
        sys.exit(f'refusing an image from private/: {src}')
    IMAGES[name] = (src, kind, narrow)
    return name


def target_size(name):
    src, kind, narrow = IMAGES[name]
    with Image.open(src) as im:
        w, h = im.size
    if narrow and kind == 'before':
        # today's phone responses are shot as the whole layout viewport; the sheet shows the first phone screen at the same scale as the drawing
        h = min(round(h * 780 / w), PHONE_SCREEN_H)
        return 780, h
    if w > 1600:
        h = round(h * 1600 / w)
        w = 1600
    return w, min(h, MAX_H[kind])


def figure(name, cap):
    w, h = target_size(name)
    return (f'<figure><a href="img/{name}"><img src="img/{name}" width="{w}" height="{h}" alt="{e(cap)}" loading="eager" decoding="sync"></a>'
            f'<figcaption>{e(cap)} (click for the full-size image)</figcaption></figure>')


def ua_phrase(f):
    return f'phone User-Agent (Pixel 7), {f["width"]}px wide' if f['ua'] == 'mobile' else f'desktop User-Agent, {f["width"]}px wide'


def evidence(f):
    bits = ['Sideways scroll: <strong>' + ('YES' if f.get('overflowX') else 'none') + '</strong>']
    if f.get('mobileLayout'):
        bits.append('Phone layout: <strong>yes</strong>, controls under 44px: <strong>' + str(f.get('controlsUnder44')) + '</strong>')
    else:
        bits.append(f'Controls under 24px: <strong>{f.get("controlsUnder24")}</strong>')
    bits.append(f'Page titles (h1): <strong>{f.get("h1Count")}</strong>')
    if f.get('domOrderIsDrawnOrder') is not None:
        bits.append('Tab order equals drawn order: <strong>' + ('yes' if f['domOrderIsDrawnOrder'] else 'NO') + '</strong>')
    if f.get('focusOk') is not None:
        bits.append('Focus reached by Tab: <strong>' + ('yes' if f['focusOk'] else 'NO') + '</strong>')
    if f.get('contrastFailures') is not None:
        bits.append(f'Contrast failures: <strong>{len(f["contrastFailures"])}</strong>')
    if f.get('problems'):
        bits.append(f'<strong class="bad">Page problems: {len(f["problems"])}</strong>')
    return '<p class="evid">' + ' &middot; '.join(bits) + '.</p>'


def frame_block(f, section, title=None, note=''):
    assert f['name'] not in FRAME_SECTION, f['name']
    FRAME_SECTION[f['name']] = section
    narrow = f['ua'] == 'mobile'
    figs = []
    if f.get('before'):
        key = f['before']['key']
        shot = f['before']['width']
        n = reg(f'before-{key}_' + ('phone' if narrow else f'w{shot}') + '.jpg', os.path.join(V1, f['before']['png']), 'before', narrow)
        cap = f'TODAY: the response now ({key}), ' + ('first phone screen' if narrow else f'{shot}px wide')
        figs.append(figure(n, cap))
    n = reg('after-' + f['name'] + '.jpg', os.path.join(V1, f['png']), 'after', narrow)
    figs.append(figure(n, f'DRAWN: {f["name"]}, {ua_phrase(f)}'))
    t = title or f.get('title') or f['name']
    README_FRAMES.append((section, f['name'], t))
    note = note or (e(f['note']) if f.get('note') else '')
    return (f'<div class="frame"><h3 id="f-{e(f["name"])}">{e(t)}</h3><div class="row cols-{len(figs)}{" narrow" if narrow else ""}">{"".join(figs)}</div>{evidence(f)}'
            + (f'<p class="note">{note}</p>' if note else '') + '</div>')


def frames_of_section(s):
    mocks = set(s.get('mocks', []))
    named = s.get('frames', [])
    for n in named:
        if n not in FBYNAME:
            sys.exit(f'section {s["id"]} names a frame that was not shot: {n}')
    return [f for f in FR if f.get('mock') in mocks or f['name'] in named]


# ---------------------------------------------------------------- text pieces
def md_inline(t):
    t = e(t)
    t = re.sub(r'`([^`]+)`', r'<code>\1</code>', t)
    t = re.sub(r'\*\*([^*]+)\*\*', r'<strong>\1</strong>', t)
    return t


KIND_LABEL = {'nodefault': '<span class="tag nd">NO DEFAULT: answer by name</span>', 'default': '<span class="tag df">default in force</span>'}


def ask(*nums):
    rows = []
    for n in nums:
        _, title, q, opts, rec, dflt, kind, impl = ITEM[str(n)]
        rows.append(f'<li><strong>Item {n}: {e(title)}</strong> {KIND_LABEL[kind]}<br>{e(q)}<br><span class="muted">Reply words: {e(opts)}. Recommendation: <strong>{e(rec)}</strong>. Default: {e(dflt)}.</span></li>')
    return '<div class="ask"><p class="ask-head">The question this section asks</p><ul>' + ''.join(rows) + '</ul></div>'


def sec_spec(sid):
    s = SEC_SPEC[sid]
    out = [f'<section id="{e(sid)}"><h2>{e(s["heading"])}</h2>', s.get('intro', ''), ask(*s['asks']) if s.get('asks') else '', s.get('html', '')]
    for f in frames_of_section(s):
        out.append(frame_block(f, sid))
    out.append('</section>')
    return ''.join(out)


# ---------------------------------------------------------------- fixed sections
def sec_start():
    toc = ''.join(f'<li><a href="#{e(s)}">{e(SEC_SPEC[s]["heading"] if s in SEC_SPEC else s.capitalize())}</a></li>' for s in ALL_SECTIONS[1:] if s in WANT)
    nd = ', '.join(f'item {n}' for n in NODEFAULT) or 'none'
    return (f'<section id="start"><h1>{e(TITLE)}</h1>{SPEC.get("lead", "")}'
            f'<div class="box"><p><strong>Items with no default</strong> (answer by name): {nd}. Every other item takes its default if you say nothing. '
            'The answer builder at the bottom composes the reply line.</p></div>'
            f'<nav class="toc box"><ul>{toc}</ul></nav></section>')


def items_rows():
    return ''.join(f'<tr class="{kind}"><td>{e(n)}</td><td><strong>{e(title)}</strong><br>{e(q)}</td><td>{e(opts)}</td><td>{e(rec)}</td><td>{e(dflt)}</td><td>{e(impl)}</td></tr>'
                   for n, title, q, opts, rec, dflt, kind, impl in ITEMS)


def sec_items():
    return ('<section id="items"><h2>All items</h2><div class="scroll"><table class="grid"><thead><tr><th>#</th><th>Item</th><th>Reply words</th><th>Recommendation</th>'
            f'<th>Default</th><th>Built by</th></tr></thead><tbody>{items_rows()}</tbody></table></div></section>')


def sel(n):
    opts = ''.join(f'<option value="{e(v)}">{e(t)}</option>' for v, t in CHOICES[n])
    nd = n in NODEFAULT
    first = '<option value="" selected>(choose: no default)</option>' if nd else ''
    if not nd:
        opts = opts.replace('<option', '<option selected', 1)
    title = ITEM[n][1]
    return (f'<div class="ab-row{" ab-nd" if nd else ""}"><label for="ab-{e(n)}">Item {e(n)}: {e(title)}</label>'
            f'<select id="ab-{e(n)}" data-key="{e(n)}" data-nd="{"1" if nd else "0"}">{first}{opts}</select>'
            f'<span class="muted">{"no default: answer by name" if nd else "default " + e(CHOICES[n][0][0])}</span></div>')


def sec_answers():
    rows = ''.join(sel(n) for n in NODEFAULT + OTHER)
    order = json.dumps(NODEFAULT)
    nd = ', '.join(NODEFAULT) or 'none'
    return f'''<section id="answers"><h2>Answer builder</h2>
<p>Items with no default ({e(nd)}) start empty: the line below names what is still missing until you choose. The other boxes start on the default and are not your answer until you copy the line and send it.</p>
<p>Format of the reply: <code>{e(RESUME_FORMAT)}</code> (every item without a default is required), followed by any other answers, for example <code>{e(RESUME_EXAMPLE)}</code>. To reject drawings, reply <code>redraw:</code> and the frames and the change wanted.</p>
<div class="ab">{rows}
<div class="ab-row"><label for="ab-copy-change">A copy change (optional)</label><input id="ab-copy-change" type="text" placeholder="key=new text"></div>
<div class="ab-row"><label for="ab-redraw">Redraw instead (optional: frames and the change wanted)</label><input id="ab-redraw" type="text" placeholder="frame name: ..."></div>
<p><strong>Your reply line</strong></p><textarea id="ab-out" readonly rows="3"></textarea>
<p><button type="button" id="ab-copy">Copy the line</button> <span id="ab-ok" class="muted"></span></p></div></section>
<script id="answer-builder">
(function () {{
  var sels = document.querySelectorAll('select[data-key]');
  var redraw = document.getElementById('ab-redraw');
  var copyChange = document.getElementById('ab-copy-change');
  var out = document.getElementById('ab-out');
  function build() {{
    if (redraw.value.replace(/\\s+/g, '') !== '') {{ out.value = 'redraw: ' + redraw.value.trim(); return; }}
    var missing = [];
    var parts = [];
    var order = {order};
    var byKey = {{}};
    for (var i = 0; i < sels.length; i++) {{ byKey[sels[i].getAttribute('data-key')] = sels[i]; }}
    for (var j = 0; j < order.length; j++) {{
      var s = byKey[order[j]];
      if (s.value === '') {{ missing.push(order[j]); }} else {{ parts.push(order[j] + ':' + s.value); }}
    }}
    if (missing.length > 0) {{ out.value = 'NOT READY: still to answer by name: item ' + missing.join(', item '); return; }}
    for (var k = 0; k < sels.length; k++) {{
      var key = sels[k].getAttribute('data-key');
      if (order.indexOf(key) < 0) {{ parts.push(key + ':' + sels[k].value); }}
    }}
    if (copyChange.value.replace(/\\s+/g, '') !== '') {{ parts.push('copy:' + copyChange.value.trim()); }}
    out.value = 'approved ' + parts.join(' ');
  }}
  document.addEventListener('input', build);
  document.addEventListener('change', build);
  build();
  document.getElementById('ab-copy').addEventListener('click', function () {{
    out.select();
    var done = function () {{ document.getElementById('ab-ok').textContent = 'copied'; }};
    if (navigator.clipboard && navigator.clipboard.writeText) {{ navigator.clipboard.writeText(out.value).then(done, function () {{ document.execCommand('copy'); done(); }}); }}
    else {{ document.execCommand('copy'); done(); }}
  }});
}})();
</script>'''


CSS = '''
:root{--bg:#f6f1e7;--panel:#fff;--ink:#1d1710;--muted:#5d5142;--line:#cdbfa8;--gold:#8b4513;--ok:#1d6b3a;--bad:#a52a1d;--nd:#a52a1d;--yo:#7a4b00;--st:#35566b}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.55 system-ui,-apple-system,"Segoe UI",sans-serif}
main{max-width:1500px;margin:0 auto;padding:24px 20px 80px}h1{font-size:28px;margin:0 0 8px;color:var(--gold)}h2{font-size:22px;margin:48px 0 8px;border-top:3px solid var(--gold);padding-top:12px}h3{font-size:17px;margin:24px 0 6px}
.lead{font-size:17px}.box{background:var(--panel);border:1px solid var(--line);border-radius:10px;padding:12px 18px;margin:16px 0}
.toc ul{columns:2;font-size:15px}.muted{color:var(--muted);font-size:14px}.ok{color:var(--ok)}.bad{color:var(--bad)}
.ask{background:#fff8e6;border:1px solid #d9b45a;border-radius:8px;padding:8px 16px;margin:12px 0}.ask-head{margin:4px 0;font-weight:700}.ask ul{margin:4px 0;padding-left:20px}.ask li{margin:6px 0}
.tag{display:inline-block;font-size:12px;font-weight:700;padding:1px 8px;border-radius:99px;color:#fff;vertical-align:middle}.nd{background:var(--nd)}.st{background:var(--st)}.df{background:#5d5142}
.frame{margin:18px 0 28px}.row{display:flex;gap:16px;align-items:flex-start}.row figure{margin:0;flex:1 1 0;min-width:0}
.row.narrow figure{flex:0 1 420px}.row img{display:block;width:100%;height:auto;border:1px solid var(--line);background:#222}
figcaption{font-size:13px;color:var(--muted);margin-top:4px}.evid{font-size:13px;color:var(--muted);margin:6px 0}.note{font-size:14px;margin:4px 0}
.scroll{overflow-x:auto}table.grid{width:100%;border-collapse:collapse;background:var(--panel);font-size:14px}.grid th,.grid td{border:1px solid var(--line);padding:6px 8px;text-align:left;vertical-align:top}.grid th{background:#efe4cf}
tr.nodefault td:first-child{border-left:5px solid var(--nd)}
code{background:#efe4cf;padding:1px 5px;border-radius:4px;font-size:13px}.ab{background:var(--panel);border:1px solid var(--line);border-radius:10px;padding:14px 18px}
.ab-row{display:flex;gap:12px;align-items:center;flex-wrap:wrap;margin:8px 0}.ab-row label{flex:0 0 340px;font-weight:600}.ab-row.ab-nd label{color:var(--nd)}
.ab-row input{flex:1 1 360px;font:inherit;padding:6px 8px;border:1px solid var(--line);border-radius:6px}.ab-row select{font:inherit;padding:6px 8px;border:1px solid var(--line);border-radius:6px}
textarea{width:100%;font:14px/1.4 ui-monospace,monospace;border:1px solid var(--line);border-radius:6px;padding:8px}button{background:var(--gold);color:#fff;border:0;border-radius:6px;padding:9px 18px;font:inherit;font-weight:700;cursor:pointer}
@media (max-width:900px){.row{flex-wrap:wrap}.toc ul{columns:1}}
'''

FIXED = {'start': sec_start, 'items': sec_items, 'answers': sec_answers}


def build_sheet():
    unknown = [s for s in WANT if s not in FIXED and s not in SEC_SPEC]
    if unknown:
        sys.exit(f'unknown sections: {unknown}')
    parts = [FIXED[s]() if s in FIXED else sec_spec(s) for s in ALL_SECTIONS if s in WANT]
    return ('<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'
            f'<title>{e(TITLE)}</title><style>' + CSS + '</style></head><body><main>' + ''.join(parts) + '</main></body></html>')


def md_cell(t):
    return t.replace('|', '/')


def item_row_md(it):
    n, title, q, opts, rec, dflt, kind, impl = it
    d = dflt
    if kind == 'nodefault' and 'no default' not in d.lower():
        d = 'no default: ' + d
    return f'| {n} | {md_cell(title)}. {md_cell(q)} | {md_cell(opts)} | {md_cell(rec)} | {md_cell(d)} | {md_cell(impl)} |'


def reply_md():
    return ['## Reply format', '', f'`{RESUME_FORMAT}` (every item without a default is required) followed by any other answers, for example `{RESUME_EXAMPLE}`.',
            'To reject drawings: `redraw:` and the frames and the change wanted.', '',
            'Recommended answers (a recommendation is not an answer until you send it):', '', f'`{RECOMMENDED_LINE}`', '']


def items_md():
    nd = ', '.join(NODEFAULT) or 'none'
    out = [f'# {TITLE}: the {len(ITEMS)} items', '',
           f'Items without a default ({nd}) must be answered by name. Every other item takes its default if you say nothing.', '',
           '| # | Item | Reply words | Recommendation | Default | Built by |', '|---|------|-------------|----------------|---------|----------|']
    out += [item_row_md(it) for it in ITEMS]
    out += [''] + reply_md()
    return '\n'.join(out)


def readme():
    lines = [f'# {TITLE}', '',
             'Open `index.html` in this folder from your file manager or with `xdg-open index.html`. It needs no server and no network; every image is in `img/`. Nothing here is published.', '',
             SPEC.get('readmeNote', 'Everything shown is fixture data: invented boards and accounts. Any line naming a real person is covered by a block of the surrounding colour. The sheet ends with an answer builder that composes the reply line.'), '']
    lines += reply_md()
    lines += ['## Items', '', '| Item | Title | Recommendation | Default | Built by |', '|------|-------|----------------|---------|----------|']
    for n, title, q, opts, rec, dflt, kind, impl in ITEMS:
        lines.append(f'| {n} | {md_cell(title)} | {md_cell(rec)} | {md_cell(dflt)} | {md_cell(impl)} |')
    lines += ['', '## Frames by section', '']
    cur = None
    order = [f['name'] for f in FR]
    for sec, name, title in sorted(README_FRAMES, key=lambda x: (ALL_SECTIONS.index(x[0]), order.index(x[1]))):
        if sec != cur:
            lines += ['', f'### {sec}', '']
            cur = sec
        lines.append(f'- [{title}: {name}](index.html#f-{name}) (`img/after-{name}.jpg`)')
    return '\n'.join(lines) + '\n'


# ---------------------------------------------------------------- images
def ocr_redact(im, scale=1):
    """Read the image (enlarged by scale, small text reads better) with tesseract and paint over every line naming a sensitive term, sampling the fill beside the line."""
    import csv
    import io
    import tempfile
    from PIL import ImageDraw
    with tempfile.TemporaryDirectory() as td:
        pth = os.path.join(td, 'x.jpg')
        big = im if scale == 1 else im.resize((im.width * scale, im.height * scale), Image.LANCZOS)
        big.save(pth, 'JPEG', quality=80)
        out = subprocess.run(['tesseract', pth, 'stdout', '--psm', '11', 'tsv'], capture_output=True, text=True, timeout=600).stdout
    rows = list(csv.DictReader(io.StringIO(out), delimiter='\t', quoting=csv.QUOTE_NONE))
    lines = {}
    for r in rows:
        if r.get('level') != '5' or not (r.get('text') or '').strip():
            continue
        lines.setdefault((r['block_num'], r['par_num'], r['line_num']), []).append(r)
    px = im.load()
    draw = ImageDraw.Draw(im)
    painted = 0
    for ws in lines.values():
        text = ' '.join(w['text'] for w in ws)
        if not SENSITIVE.search(text):
            continue
        hit = [w for w in ws if SENSITIVE.search(w['text'])]
        created = [w for w in ws if w['text'].lower().startswith('created')]
        start = min(int(w['left']) for w in (created or hit)) // scale - 4
        x1 = max(int(w['left']) + int(w['width']) for w in ws) // scale + 4
        y0 = min(int(w['top']) for w in ws) // scale - 3
        y1 = max(int(w['top']) + int(w['height']) for w in ws) // scale + 3
        sx = min(im.width - 1, x1 + 10)
        for yy in range(max(0, y0), min(im.height, y1)):
            draw.line([(max(0, start), yy), (min(im.width - 1, x1), yy)], fill=px[sx, yy])
        painted += 1
    return painted


def prepare(item):
    name, (src, kind, narrow) = item
    with Image.open(src) as im:
        im = im.convert('RGB')
        w, h = target_size(name)
        if narrow and kind == 'before':
            im = im.resize((780, round(im.height * 780 / im.width)), Image.LANCZOS).crop((0, 0, 780, h))
        else:
            if im.width > 1600:
                im = im.resize((1600, round(im.height * 1600 / im.width)), Image.LANCZOS)
            if im.height > MAX_H[kind]:
                im = im.crop((0, 0, im.width, MAX_H[kind]))
        n = sum(ocr_redact(im, sc) for sc in (2, 1, 3))
        return name, im, n


def write_images(outdir):
    from concurrent.futures import ThreadPoolExecutor
    if not shutil.which('tesseract'):
        sys.exit('tesseract is not installed: the sensitive-name pass over every image cannot run')
    os.makedirs(outdir, exist_ok=True)
    Image.MAX_IMAGE_PIXELS = None
    painted = {}
    with ThreadPoolExecutor(max_workers=4) as ex:
        for name, im, n in ex.map(prepare, list(IMAGES.items())):
            im.save(os.path.join(outdir, name), 'JPEG', quality=80, optimize=True)
            if n:
                painted[name] = n
    print('sensitive lines painted over in', len(painted), 'images')


def main():
    sheet = build_sheet()
    if ARGS.sections == 'all':
        missing = sorted(set(FBYNAME) - set(FRAME_SECTION))
        if missing:
            sys.exit(f'frames in no section: {missing}')
    os.makedirs(OUT, exist_ok=True)
    img = os.path.join(OUT, 'img')
    if os.path.isdir(img):
        shutil.rmtree(img)
    for f in ('index.html', 'README.md', 'items.md'):
        p = os.path.join(OUT, f)
        if os.path.exists(p):
            os.remove(p)
    write_images(img)
    open(os.path.join(OUT, 'index.html'), 'w', encoding='utf-8').write(sheet)
    open(os.path.join(OUT, 'items.md'), 'w', encoding='utf-8').write(items_md())
    open(os.path.join(OUT, 'README.md'), 'w', encoding='utf-8').write(readme())
    print('sheet', len(sheet), 'bytes;', len(IMAGES), 'images;', len(FRAME_SECTION), 'frames in sections')


main()
