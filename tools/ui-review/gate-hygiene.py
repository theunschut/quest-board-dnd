#!/usr/bin/env python3
"""Hygiene check for a gate package (Gate 1 and Gate 2).

  python3 gate-hygiene.py <package-dir> [--ocr] [--root <phase-dir>]   (or QBR=<phase-dir>)

Allows one inline script (the answer builder, id answer-builder) with no network or markup-building calls. Fails when the directory holds anything but index.html, README.md, img/ and the two operator-side files items.md and
answers.json; holds a symlink or a file with credentials in its name; when a text file contains a local address, an account
address, a credential or a connection string; when the sheet links outside the package; when an image is wider than 1600px or
is not a JPEG (the crop behaviour recording is the one allowed non-image); and when index.html, opened from file://, makes a
failed request. --ocr also reads every image with tesseract and fails on an address, a local host or a sensitive name.

The names of real members, accounts, characters and credits come from the local, git-ignored deny-list
(tools/ui-review/local/sensitive-names.txt, see qbr.py). Without it the check refuses to run: it never passes without names.
"""
import os
import re
import subprocess
import sys

from PIL import Image

from qbr import ROOT, sensitive_regex

SENSITIVE = sensitive_regex()

ALLOWED = {'index.html', 'README.md', 'items.md', 'answers.json', 'img'}
REQUIRED = {'index.html', 'img'}
TEXT = ['index.html', 'README.md', 'items.md', 'answers.json']
FORBIDDEN = [('localhost', re.compile(r'localhost', re.I)), ('127.0.0.1', re.compile(r'127\.0\.0\.1')), ('example.invalid', re.compile(r'example\.invalid', re.I)),
             ('::1 host', re.compile(r'\[::1\]')), ('email address', re.compile(r'[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z]{2,}')),
             ('credential assignment', re.compile(r'\b(password|passwd|pwd|secret|api[_-]?key|token)\b\s*[:=]\s*\S', re.I)),
             ('connection string', re.compile(r'(Trusted_Connection|User Id\s*=|Server\s*=|Data Source\s*=|Initial Catalog)', re.I)),
             ('credentials file', re.compile(r'credentials\.json', re.I)), ('sensitive name', SENSITIVE)]
HERE = os.path.dirname(os.path.abspath(__file__))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    if not args:
        sys.exit('usage: gate-hygiene.py <package-dir> [--ocr]')
    d = os.path.abspath(args[0])
    fails = []
    names = set(os.listdir(d))
    for n in sorted(names - ALLOWED):
        fails.append(f'unexpected entry in package: {n}')
    for n in sorted(REQUIRED - names):
        fails.append(f'missing required entry: {n}')
    for root, dirs, files in os.walk(d):
        for n in dirs + files:
            p = os.path.join(root, n)
            if os.path.islink(p):
                fails.append('symlink: ' + os.path.relpath(p, d))
            if 'credential' in n.lower():
                fails.append('credentials file name: ' + os.path.relpath(p, d))
    img = os.path.join(d, 'img')
    njpg = 0
    if os.path.isdir(img):
        for n in sorted(os.listdir(img)):
            p = os.path.join(img, n)
            if os.path.isdir(p):
                fails.append('directory inside img: ' + n)
                continue
            low = n.lower()
            if low.endswith(('.jpg', '.jpeg')):
                njpg += 1
                with Image.open(p) as im:
                    if im.format != 'JPEG':
                        fails.append(f'not a JPEG: img/{n}')
                    if im.width > 1600:
                        fails.append(f'image wider than 1600px ({im.width}): img/{n}')
            elif n == 'crop-behaviour.webm':
                pass
            else:
                fails.append(f'unexpected file in img: {n}')
    for t in TEXT:
        p = os.path.join(d, t)
        if not os.path.isfile(p):
            continue
        s = open(p, encoding='utf-8').read()
        for label, rx in FORBIDDEN:
            m = rx.search(s)
            if m:
                fails.append(f'{t}: contains {label}: {m.group(0)[:60]!r}')
    # Every BEFORE with real data must be its masked copy ($QBR/mockups/v1/data/before-meta.json, written by the phase's BEFORE
    # capture: { "<key>[@<width>]": { "realData": bool, "masked": bool } }).
    meta_path = os.path.join(ROOT, 'mockups', 'v1', 'data', 'before-meta.json')
    if os.path.isdir(img) and os.path.isfile(meta_path):
        import json
        meta = json.load(open(meta_path, encoding='utf-8'))
        for n in sorted(os.listdir(img)):
            if n.startswith('before-') and n.endswith('.jpg'):
                key = n[len('before-'):-4]
                head, _, tail = key.rpartition('_')
                key = f'{head}@{tail}'
                m = meta.get(key) or meta.get(head)
                if m is None:
                    fails.append(f'BEFORE image with no capture record: {n}')
                elif m.get('realData') and not m.get('masked'):
                    fails.append(f'unmasked real-data BEFORE: {n}')
    idx = os.path.join(d, 'index.html')
    if os.path.isfile(idx):
        s = open(idx, encoding='utf-8').read()
        for m in re.finditer(r'(?:src|href)="([^"]+)"', s):
            u = m.group(1)
            if u.startswith('#'):
                continue
            if re.match(r'^[a-z][a-z0-9+.-]*:', u, re.I) or u.startswith('//'):
                fails.append(f'index.html links outside the package: {u[:80]}')
            elif not os.path.exists(os.path.join(d, u)):
                fails.append(f'index.html links a missing file: {u}')
        # One small local script is allowed: the answer builder, which only joins the chosen values into text. It may not reach
        # the network or build markup from strings.
        scripts = re.findall(r'<script\b([^>]*)>(.*?)</script>', s, re.S | re.I)
        for attrs, body in scripts:
            if 'src=' in attrs.lower() or 'id="answer-builder"' not in attrs:
                fails.append('index.html holds a script other than the answer builder')
            bad = re.search(r'(fetch\(|XMLHttpRequest|WebSocket|import\(|https?:|innerHTML|outerHTML|insertAdjacentHTML|eval\(|new Function|document\.write|localStorage|sessionStorage|location\.)', body)
            if bad:
                fails.append(f'the answer builder uses {bad.group(1)!r}')
        if len(scripts) > 1:
            fails.append('index.html holds more than one script')
        if re.search(r'<script[^>]*>', s, re.I) and not scripts:
            fails.append('index.html holds an unclosed script')
        if re.search(r'\son[a-z]+\s*=', s, re.I):
            fails.append('index.html holds an inline event handler')
        # the file:// open (bundled Chromium, zero failed requests)
        r = subprocess.run(['node', os.path.join(HERE, 'gate-open.mjs'), d], capture_output=True, text=True, timeout=300)
        if r.returncode != 0:
            fails.append('file:// open failed: ' + (r.stderr.strip() or r.stdout.strip())[:600])
    if '--ocr' in sys.argv and os.path.isdir(img):
        rx = re.compile(r'(localhost|127\.0\.0\.1|example\.invalid|[A-Za-z0-9._-]+@[A-Za-z0-9-]+\.[A-Za-z]{2,}|' + SENSITIVE.pattern + ')', re.I)
        hits = 0
        jpgs = [os.path.join(img, n) for n in sorted(os.listdir(img)) if n.lower().endswith('.jpg')]
        from concurrent.futures import ThreadPoolExecutor

        def ocr(p):
            try:
                out = subprocess.run(['tesseract', p, 'stdout', '--psm', '11'], capture_output=True, text=True, timeout=240).stdout
            except Exception as ex:  # a failed read is a failure, not a pass
                return p, None, str(ex)
            return p, rx.findall(out), ''

        with ThreadPoolExecutor(max_workers=4) as ex:
            for p, found, err in ex.map(ocr, jpgs):
                if found is None:
                    fails.append(f'ocr failed: {os.path.basename(p)} {err}')
                elif found:
                    hits += 1
                    fails.append(f'ocr found {sorted(set(f if isinstance(f, str) else f[0] for f in found))[:3]} in {os.path.basename(p)}')
        print(f'ocr read {len(jpgs)} images')
    if fails:
        print('HYGIENE FAILED')
        for f in fails:
            print(' -', f)
        sys.exit(1)
    print(f'hygiene ok: {njpg} jpeg, entries {sorted(names)}')


main()
