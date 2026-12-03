#!/usr/bin/env python3
"""Cover every non-fixture row of a real-data capture with a solid block, layout unchanged, before it enters a gate package.

    mask-real-rows.py <raw.png> <record.json> <out.png>

<record.json> is the capture record written by the phase's BEFORE capture script: { cssWidth, boxes: [{x, y, w, h}], rowsTotal,
rowsFixture, rowsMasked }, boxes in CSS pixels from the top left of the image. A box is one row or slip whose text holds no
phase fixture marker (P<N> / p<N>). The block is flat and opaque (no blur, no tint), so nothing of the row survives in the pixels. The tool
re-reads the written file and fails if any box is not one flat colour. A frame with real data and no record is refused.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw

BLOCK = (74, 74, 74)


def check_record(rec):
    """Refuse a record that disagrees with itself: the boxes must be exactly the rows that need masking, each non-empty."""
    for key in ('rowsTotal', 'rowsFixture', 'rowsMasked'):
        if not isinstance(rec.get(key), int):
            sys.exit(f'record has no integer {key}')
    n = len(rec['boxes'])
    if rec['rowsMasked'] != rec['rowsTotal'] - rec['rowsFixture']:
        sys.exit(f"record says {rec['rowsMasked']} rows are masked but {rec['rowsTotal']} total minus {rec['rowsFixture']} fixture rows is "
                 f"{rec['rowsTotal'] - rec['rowsFixture']}")
    if n != rec['rowsMasked']:
        sys.exit(f"record lists {n} boxes but says {rec['rowsMasked']} rows need masking")
    if any(b['w'] <= 0 or b['h'] <= 0 for b in rec['boxes']):
        sys.exit('record holds an empty box')


def mask(raw, record, out):
    rec = json.loads(Path(record).read_text())
    check_record(rec)
    im = Image.open(raw).convert('RGB')
    k = im.width / rec['cssWidth']
    d = ImageDraw.Draw(im)
    for b in rec['boxes']:
        d.rectangle([round(b['x'] * k), round(b['y'] * k), round((b['x'] + b['w']) * k) - 1, round((b['y'] + b['h']) * k) - 1], fill=BLOCK)
    im.save(out)
    # verify: every box is one flat colour in the written file
    chk = Image.open(out).convert('RGB')
    bad = 0
    for b in rec['boxes']:
        x0, y0 = round(b['x'] * k), round(b['y'] * k)
        x1, y1 = min(chk.width, round((b['x'] + b['w']) * k)), min(chk.height, round((b['y'] + b['h']) * k))
        if x1 <= x0 or y1 <= y0:
            bad += 1  # a box that falls outside the image cannot be verified, so it is not a pass
            continue
        colours = chk.crop((x0, y0, x1, y1)).getcolors(maxcolors=4)
        if colours is None or len(colours) != 1 or colours[0][1] != BLOCK:
            bad += 1
    return len(rec['boxes']), bad


if __name__ == '__main__':
    if len(sys.argv) != 4:
        print(__doc__)
        sys.exit(2)
    n, bad = mask(*sys.argv[1:])
    print(f'masked {n} rows, {bad} not flat')
    sys.exit(1 if bad else 0)
