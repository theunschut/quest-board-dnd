// Rendered-page probes for a UI phase audit. Each probe runs inside the page (self-contained functions passed to
// page.evaluate) and the Node side post-processes with contrast.mjs. Loaded by audit-shoot.mjs (--probes) and by
// sweep.mjs. runProbes(page, { ua, outDir, id, noSamples, row }) returns, per capture:
//
//   contrastFailures[]  every visible text element whose colour over its effective background is under the WCAG bar:
//                       { selector, sample (<= 40 chars, null when noSamples), ratio, bar, board, fontSize, fontWeight,
//                         color, inMain }  (inMain: the element sits inside #main-content)
//   measured[]          for each selector of the row's `measure` list: { selector, count, minRatio } with the same
//                       compositing as the contrast probe (minRatio is null when nothing matched or nothing scorable)
//   overflow            the page scrolls horizontally (scrollWidth > clientWidth)
//   smallTargets[]      (phone UA only) interactive elements under 44x44 CSS px: { key, w, h, inline }
//   focusRingMissing[]  every tabbable element whose focused computed outline and box-shadow show no ring
//   editorTab           when an .EasyMDEContainer exists: { present, leaves, ariaLabel, describedby }
//   posterOverflow[]    every .quest-poster-text whose scrollHeight exceeds clientHeight + 1
//   posterGlyphs[]      per poster key (quest-poster--<key>): { key, worstGlyphP10, darkestPixel, glyphs } from pixels (see (e))
//   controls[]          role, accessible name and geometry of every interactive element
//   consoleErrors[], pageErrors[]  filled by the caller (sweep.mjs); [] here
import { parse, over, ratio, BOARDS, BLOCKING_BOARDS } from './contrast.mjs';

// ---------------------------------------------------------------- (a) contrast and measured selectors
// One in-page pass collects text items (every visible text node's element) and measure items (elements matching the
// row's selectors). Each item carries the colour layers beneath it, bottom-up, for the Node side to composite.
function collectInPage(arg) {
  // arg is the measure selector list (legacy call) or { measure, stack }. With stack set, an element that paints several
  // background layers (the glass panel: a translucent white layer over a scrim layer) is scored as the stack it is,
  // not as one alternative surface per colour stop, which scores glass alone and understates a parchment text pair.
  const measureSelectors = Array.isArray(arg) ? arg : arg.measure;
  const stack = !Array.isArray(arg) && Boolean(arg.stack);
  const out = [];
  const seen = new Set();
  // A selector inside a poster carries the poster's key (the quest-poster--<key> modifier) after an at sign, so a
  // contrast exception can be written, and held to a floor, per poster.
  const posterKey = el => {
    const p = el.closest && el.closest('.quest-poster');
    const m = p && /quest-poster--([a-z0-9]+)/.exec(p.className);
    return m ? '@' + m[1] : '';
  };
  const sel = el => {
    if (el.id) return `${el.tagName.toLowerCase()}#${el.id}${posterKey(el)}`;
    const cls = [...el.classList].slice(0, 2).join('.');
    return el.tagName.toLowerCase() + (cls ? '.' + cls : '') + posterKey(el);
  };
  const isVisible = el => {
    const r = el.getBoundingClientRect();
    if (r.width === 0 || r.height === 0) return false;
    for (let e = el; e && e.nodeType === 1; e = e.parentElement) {
      const cs = getComputedStyle(e);
      if (cs.display === 'none' || cs.visibility === 'hidden' || cs.visibility === 'collapse') return false;
      if (Number(cs.opacity) === 0) return false;
    }
    return true;
  };
  const colourRe = /rgba?\([^)]*\)|#[0-9a-fA-F]{3,8}\b/g;
  const describe = (el, text, measure) => {
    const cs = getComputedStyle(el);
    // Effective opacity of the element and its ancestors multiplies the text alpha.
    let opacity = 1;
    for (let e = el; e && e.nodeType === 1; e = e.parentElement) opacity *= Number(getComputedStyle(e).opacity);
    // Background layers bottom-up: walk ancestors collecting non-transparent colours until an opaque one or the
    // page (body/html), where the board image is assumed.
    const layers = [];
    let boardImage = false;
    let imageSurface = false;
    for (let e = el; e && e.nodeType === 1; e = e.parentElement) {
      const bs = getComputedStyle(e);
      const bg = bs.backgroundColor;
      // The page itself: the board image is painted behind the body, whose own white colour never shows.
      if (e === document.body || e === document.documentElement) {
        if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent' && bg !== 'rgb(255, 255, 255)') layers.push(bg);
        boardImage = true;
        break;
      }
      let opaque = false;
      if (stack) {
        // Layers of one element, top-most first (the walk is reversed below): each gradient part, then the colour.
        const bi = bs.backgroundImage || '';
        const parts = [];
        let depth = 0, cur = '';
        for (const ch of bi) {
          if (ch === '(') depth++;
          if (ch === ')') depth--;
          if (ch === ',' && depth === 0) { parts.push(cur); cur = ''; } else cur += ch;
        }
        if (cur.trim()) parts.push(cur);
        let raster = false;
        for (const part of parts) {
          if (/gradient\(/.test(part)) {
            const stops = [...new Set(part.match(colourRe) || [])];
            if (stops.length === 1) layers.push(stops[0]); else if (stops.length) layers.push({ stops });
            if (stops.length && stops.every(c => /^rgb\(/.test(c) || /,\s*1\)$/.test(c))) opaque = true;
          } else if (/url\(/.test(part)) raster = true;
        }
        if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent') {
          layers.push(bg);
          if (/^rgb\(/.test(bg) || /,\s*1\)$/.test(bg)) opaque = true;
        }
        if (!opaque && raster) { imageSurface = true; break; }
        if (opaque) break;
        continue;
      }
      if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent') {
        layers.push(bg);
        opaque = /^rgb\(/.test(bg) || /,\s*1\)$/.test(bg);
      }
      // A gradient paints above the colour of the same element: score against each of its colour stops.
      const bi = bs.backgroundImage || '';
      if (!opaque && /gradient\(/.test(bi)) {
        const stops = bi.match(colourRe) || [];
        if (stops.length) {
          layers.push({ stops });
          opaque = stops.every(c => /^rgb\(/.test(c) || /,\s*1\)$/.test(c));
        }
      }
      // A raster image (card paper, poster) cannot be scored from CSS: its pixels are sampled from a screenshot.
      if (!opaque && /url\(/.test(bi)) { imageSurface = true; break; }
      if (opaque) break;
    }
    return {
      selector: sel(el), sample: text.replace(/\s+/g, ' ').trim().slice(0, 40), color: cs.color, opacity,
      fontSize: parseFloat(cs.fontSize), fontWeight: Number(cs.fontWeight) || 400,
      layers: layers.reverse(), boardImage, imageSurface, inMain: Boolean(el.closest('#main-content')),
      measure: measure ?? null,
      rect: imageSurface ? (() => { const r = el.getBoundingClientRect(); return [r.left + window.scrollX, r.top + window.scrollY, r.width, r.height]; })() : null,
    };
  };
  const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let n = walker.nextNode(); n; n = walker.nextNode()) {
    const text = n.nodeValue.replace(/\s+/g, ' ').trim();
    if (!text) continue;
    const el = n.parentElement;
    if (!el || seen.has(el)) continue;
    if (['SCRIPT', 'STYLE', 'NOSCRIPT', 'OPTION'].includes(el.tagName)) continue;
    if (!isVisible(el)) continue;
    seen.add(el);
    out.push(describe(el, text, null));
  }
  const counts = {};
  for (const s of measureSelectors ?? []) {
    counts[s] = 0;
    for (const el of document.querySelectorAll(s)) {
      if (!isVisible(el)) continue;
      counts[s]++;
      out.push(describe(el, el.textContent || '', s));
    }
  }
  return { items: out, counts };
}

// Raster-image surfaces (card paper, poster art) cannot be scored from CSS. Hide all text, take one full-page
// screenshot, and read the pixels under each such element: mean, lightest and darkest 10th-percentile colour.
async function sampleImageSurfaces(page, items) {
  const targets = items.map((it, i) => ({ i, rect: it.rect })).filter(t => t.rect);
  if (!targets.length) return new Map();
  await page.addStyleTag({ content: '*{color:transparent !important;-webkit-text-fill-color:transparent !important;text-shadow:none !important;caret-color:transparent !important}' });
  const buf = await page.screenshot({ fullPage: true, animations: 'disabled', caret: 'hide' });
  await page.evaluate(() => { document.querySelectorAll('style').forEach(st => { if (st.textContent.startsWith('*{color:transparent')) st.remove(); }); });
  const samples = await page.evaluate(async ({ b64, targets }) => {
    const bin = atob(b64); const bytes = new Uint8Array(bin.length);
    for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    const bmp = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
    const cv = new OffscreenCanvas(bmp.width, bmp.height);
    const cx = cv.getContext('2d', { willReadFrequently: true });
    cx.drawImage(bmp, 0, 0);
    const k = window.devicePixelRatio || 1;
    const out = {};
    for (const t of targets) {
      const x = Math.max(0, Math.floor(t.rect[0] * k)), y = Math.max(0, Math.floor(t.rect[1] * k));
      const w = Math.min(bmp.width - x, Math.ceil(t.rect[2] * k)), h = Math.min(bmp.height - y, Math.ceil(t.rect[3] * k));
      if (w < 1 || h < 1) continue;
      const d = cx.getImageData(x, y, w, h).data;
      const px = [];
      const step = Math.max(1, Math.floor((w * h) / 400));
      for (let p = 0; p < w * h; p += step) px.push([d[p * 4], d[p * 4 + 1], d[p * 4 + 2], 0.2126 * d[p * 4] + 0.7152 * d[p * 4 + 1] + 0.0722 * d[p * 4 + 2]]);
      px.sort((a, c) => a[3] - c[3]);
      const lo = px[Math.floor(px.length * 0.10)], hi = px[Math.min(px.length - 1, Math.floor(px.length * 0.90))];
      const mean = [0, 1, 2].map(c => Math.round(px.reduce((s2, q) => s2 + q[c], 0) / px.length));
      out[t.i] = { mean, lo: lo.slice(0, 3), hi: hi.slice(0, 3) };
    }
    return out;
  }, { b64: buf.toString('base64'), targets });
  return new Map(Object.entries(samples).map(([k, v]) => [Number(k), v]));
}

// Lowest ratio of an item over every surface it can sit on: each blocking board, each gradient stop, or the sampled
// image pixels. Returns { worst, board } or null when nothing could be scored.
function scoreItem(it, sm) {
  let worst = Infinity, worstBoard = null;
  if (it.imageSurface) {
    if (!sm) return null;
    const t = parse(it.color);
    for (const c of [sm.mean, sm.lo, sm.hi]) {
      const surface = { r: c[0], g: c[1], b: c[2], a: 1 };
      const fg = over({ ...t, a: t.a * it.opacity }, surface);
      const r = ratio(fg, surface);
      if (r < worst) { worst = r; worstBoard = 'image-sampled'; }
    }
  } else {
    const boards = it.boardImage ? BLOCKING_BOARDS : ['opaque'];
    // Expand gradient layers into alternative surfaces (one per colour stop); every alternative is scored.
    const variants = it.layers.reduce((acc, l) => (typeof l === 'string' ? acc.map(v => [...v, l]) : l.stops.flatMap(st => acc.map(v => [...v, st]))), [[]]);
    for (const b of boards) {
      for (const v of variants) {
        try {
          const base = parse(it.boardImage ? BOARDS[b] : '#ffffff');
          const surface = v.reduce((under, l) => over(parse(l), under), { ...base, a: 1 });
          const t = parse(it.color);
          const fg = over({ ...t, a: t.a * it.opacity }, surface);
          const r = ratio(fg, surface);
          if (r < worst) { worst = r; worstBoard = b; }
        } catch { /* unparsed colour function (lab(), color-mix()): skipped */ }
      }
    }
  }
  return worst === Infinity ? null : { worst, board: worstBoard };
}

export async function contrastProbe(page, { noSamples = false, measure = [], stack = false } = {}) {
  const { items, counts } = await page.evaluate(collectInPage, stack ? { measure, stack } : measure);
  const sampled = await sampleImageSurfaces(page, items);
  const failures = [];
  const minBySelector = Object.fromEntries(measure.map(s => [s, null]));
  let unscoredImage = 0, tested = 0;
  items.forEach((it, idx) => {
    const sc = scoreItem(it, sampled.get(idx));
    if (it.measure) {
      if (sc && (minBySelector[it.measure] === null || sc.worst < minBySelector[it.measure])) minBySelector[it.measure] = sc.worst;
      return; // measure items are not text-node items: they never count as failures or as tested text
    }
    if (it.imageSurface && !sc) { unscoredImage++; return; }
    tested++;
    if (!sc) return;
    const large = it.fontSize >= 24 || (it.fontSize >= 18.66 && it.fontWeight >= 700);
    const bar = large ? 3.0 : 4.5;
    if (sc.worst < bar) {
      failures.push({ selector: it.selector, sample: noSamples ? null : it.sample, ratio: Number(sc.worst.toFixed(2)), bar, board: sc.board, fontSize: it.fontSize, fontWeight: it.fontWeight, color: it.color, inMain: it.inMain });
    }
  });
  const measured = measure.map(s => ({ selector: s, count: counts[s] ?? 0, minRatio: minBySelector[s] === null ? null : Number(minBySelector[s].toFixed(2)) }));
  return { tested, unscoredImage, failures, measured };
}

// ---------------------------------------------------------------- (b) interactive inventory, phone targets, poster text
function controlsInPage(noSamples) {
  const sel = 'a[href], button, input, select, textarea, summary, [tabindex], [role=button], [role=link], [role=tab], label.btn';
  const docW = Math.max(document.documentElement.scrollWidth, document.body.scrollWidth);
  const roleOf = el => {
    const r = el.getAttribute('role');
    if (r) return r;
    const t = el.tagName.toLowerCase();
    if (t === 'a') return 'link';
    if (t === 'button' || t === 'summary') return 'button';
    if (t === 'select') return 'combobox';
    if (t === 'textarea') return 'textbox';
    if (t === 'label') return 'button';
    if (t === 'input') {
      const ty = (el.getAttribute('type') || 'text').toLowerCase();
      if (['checkbox', 'radio'].includes(ty)) return ty;
      if (['submit', 'button', 'reset', 'image'].includes(ty)) return 'button';
      return 'textbox';
    }
    return 'generic';
  };
  const out = [];
  const counts = new Map();
  for (const el of document.querySelectorAll(sel)) {
    if (el.tagName === 'INPUT' && el.type === 'hidden') continue;
    const cs = getComputedStyle(el);
    let hidden = cs.display === 'none' || cs.visibility === 'hidden';
    for (let e = el.parentElement; e && !hidden; e = e.parentElement) {
      const ps = getComputedStyle(e);
      if (ps.display === 'none' || ps.visibility === 'hidden') hidden = true;
    }
    // A checkbox or radio is operated through its visible label too: the target is the union of both boxes.
    let r = el.getBoundingClientRect();
    let labelBox = null;
    if (el.tagName === 'INPUT' && ['checkbox', 'radio'].includes(el.type) && el.labels?.length) {
      const lr = [...el.labels].map(l => l.getBoundingClientRect()).find(b => b.width > 0 && b.height > 0);
      if (lr) labelBox = lr;
    }
    const text = (el.textContent || '').replace(/\s+/g, ' ').trim();
    const labels = el.labels ? [...el.labels].map(l => l.textContent.replace(/\s+/g, ' ').trim()).join(' ') : '';
    const name = el.getAttribute('aria-label') || el.getAttribute('aria-labelledby') || el.getAttribute('title') || labels
      || (el.tagName === 'INPUT' ? (el.value && ['submit', 'button', 'reset'].includes(el.type) ? el.value : el.placeholder) : '')
      || text || el.querySelector('img[alt]')?.getAttribute('alt') || '';
    const nameAttr = el.getAttribute('name') || '';
    // The key holds role and accessible name only: never an href, an input value or any other attribute value (a
    // calendar subscription address is a bearer credential and lives in an href and an input value).
    const base = noSamples
      ? [el.tagName.toLowerCase(), el.getAttribute('type') || '', nameAttr, el.id || '', roleOf(el)].join('|')
      : [el.tagName.toLowerCase(), el.getAttribute('type') || '', nameAttr, el.id || '', roleOf(el), name.replace(/\s+/g, ' ').trim().slice(0, 30)].join('|');
    const n = counts.get(base) ?? 0; counts.set(base, n + 1);
    // A stretched link's ::after covers its row or card, so that whole box is the target (checked, not assumed).
    const host = el.matches('.row-nav-link') ? el.closest('.member-row, .member-card, .players-row, .shop-card') : null;
    const stretched = host && getComputedStyle(el, '::after').position === 'absolute';
    const box = stretched ? host.getBoundingClientRect() : (labelBox ?? r);
    const inline = el.tagName === 'A' && cs.display === 'inline' && Boolean([...el.parentElement.childNodes].some(c => c.nodeType === 3 && c.nodeValue.trim()));
    const clipHidden = el.matches('.btn-check') || (r.width <= 1 && r.height <= 1) || (el.matches('.visually-hidden') && r.width <= 1);
    out.push({
      key: n ? `${base}#${n}` : base, tag: el.tagName.toLowerCase(), role: roleOf(el),
      name: noSamples ? null : name.slice(0, 60), hasName: Boolean(name.trim()),
      visible: !hidden && r.width > 0 && r.height > 0 && !clipHidden,
      zeroSized: r.width === 0 || r.height === 0,
      outside: r.width > 0 && (r.right + window.scrollX < 0 || r.left + window.scrollX > docW + 1),
      box: [Math.round(r.left + window.scrollX), Math.round(r.top + window.scrollY), Math.round(r.width), Math.round(r.height)],
      target: [Math.round(box.width), Math.round(box.height)], inline,
    });
  }
  return out;
}

function posterOverflowInPage() {
  return [...document.querySelectorAll('.quest-poster-text')].filter(e => e.scrollHeight > e.clientHeight + 1)
    .map(e => ({ selector: e.id ? `#${e.id}` : e.className.toString().slice(0, 60), scrollHeight: e.scrollHeight, clientHeight: e.clientHeight }));
}

// ---------------------------------------------------------------- (c) focus rings
// Real Tab presses in DOM order. An editor that traps Tab (focus stays inside .EasyMDEContainer) is jumped over by
// focusing the next tabbable element after it, so the probe still visits the rest of the page.
export async function focusRingProbe(page, noSamples = false) {
  await page.evaluate(() => { document.activeElement?.blur?.(); window.scrollTo(0, 0); });
  const total = await page.evaluate(() => document.querySelectorAll('a[href], button, input, select, textarea, summary, [tabindex]').length);
  const limit = Math.min(total + 8, 400);
  const missing = [];
  const visited = new Set();
  let stuck = 0, last = null;
  for (let i = 0; i < limit; i++) {
    await page.keyboard.press('Tab');
    const info = await page.evaluate((noSamples) => {
      const el = document.activeElement;
      if (!el || el === document.body || el === document.documentElement) return { body: true };
      const cs = getComputedStyle(el);
      const ow = parseFloat(cs.outlineWidth) || 0;
      const outlineColor = cs.outlineColor;
      const drawsOutline = cs.outlineStyle !== 'none' && ow > 0 && !/rgba\(\d+, \d+, \d+, 0\)/.test(outlineColor);
      let shadow = cs.boxShadow && cs.boxShadow !== 'none';
      // A stretched poster link draws the ring on its poster (the :has(:focus-visible) rule), not on the link text.
      const host = el.closest('.quest-poster');
      let hostRing = false;
      if (host) {
        const hs = getComputedStyle(host);
        hostRing = (hs.outlineStyle !== 'none' && (parseFloat(hs.outlineWidth) || 0) > 0) || (hs.boxShadow && hs.boxShadow !== 'none');
      }
      // A phone quest card draws the same ring on the card; its glass card has a resting shadow, so only an outline counts.
      const cardHost = el.closest('.quest-card-mobile, .quest-log-card, .quest-log-item, .agenda-slip, .avail-card, .member-card, .member-row, .players-row, .dm-quest-row, .contact-filter-check-label, .shop-card');
      if (cardHost) {
        const cs2 = getComputedStyle(cardHost);
        hostRing = cs2.outlineStyle !== 'none' && (parseFloat(cs2.outlineWidth) || 0) > 0;
      }
      const r = el.getBoundingClientRect();
      const text = (el.getAttribute('aria-label') || el.textContent || el.getAttribute('name') || '').replace(/\s+/g, ' ').trim().slice(0, 30);
      const id = [el.tagName.toLowerCase(), el.getAttribute('type') || '', el.getAttribute('name') || '', el.id || '',
        noSamples ? '' : text].join('|');
      return {
        id, ring: drawsOutline || Boolean(shadow) || hostRing, inEditor: Boolean(el.closest('.EasyMDEContainer')),
        tiny: r.width <= 1 && r.height <= 1,
      };
    }, noSamples);
    if (info.body) { if (++stuck > 2) break; continue; }
    if (info.id === last) {
      // Tab did not move: a trapped editor. Step past it so the probe can finish the page.
      if (++stuck > 1 && info.inEditor) {
        await page.evaluate(() => {
          const c = document.activeElement.closest('.EasyMDEContainer');
          const all = [...document.querySelectorAll('a[href], button, input, select, textarea, summary, [tabindex]')]
            .filter(e => !c.contains(e) && !e.disabled && e.tabIndex >= 0 && e.getClientRects().length);
          const after = all.find(e => c.compareDocumentPosition(e) & Node.DOCUMENT_POSITION_FOLLOWING);
          if (after) after.focus(); else document.activeElement.blur();
        });
        stuck = 0;
      } else if (stuck > 3) break;
      continue;
    }
    stuck = 0; last = info.id;
    if (visited.has(info.id)) { if (visited.size >= total) break; continue; }
    visited.add(info.id);
    if (!info.ring && !info.tiny) missing.push({ key: info.id });
  }
  return missing;
}

// ---------------------------------------------------------------- (d) editor Tab probe
// Focus the first Markdown editor's CodeMirror input, press Tab, and record where focus went. `leaves` is true when
// focus left the editor container (the keyboard trap is gone).
export async function editorTabProbe(page) {
  const present = await page.evaluate(() => Boolean(document.querySelector('.EasyMDEContainer')));
  if (!present) return { present: false, leaves: null, ariaLabel: null, describedby: null };
  const attrs = await page.evaluate(() => {
    const cm = document.querySelector('.EasyMDEContainer .CodeMirror');
    if (cm?.CodeMirror) cm.CodeMirror.focus();
    const el = document.activeElement;
    return {
      inside: Boolean(el?.closest('.EasyMDEContainer')),
      ariaLabel: el?.getAttribute('aria-label') ?? null,
      describedby: el?.getAttribute('aria-describedby') ?? null,
    };
  });
  // Mark the container that holds focus before the key press: a form can carry two editors in a row, and Tab
  // moving from the first into the second is leaving the first (the trap is about not being able to move on).
  await page.evaluate(() => {
    document.querySelectorAll('[data-probe-origin]').forEach((e) => e.removeAttribute('data-probe-origin'));
    document.activeElement?.closest('.EasyMDEContainer')?.setAttribute('data-probe-origin', '1');
  });
  await page.keyboard.press('Tab');
  const leaves = await page.evaluate(() => !document.activeElement?.closest('.EasyMDEContainer[data-probe-origin]'));
  return { present: true, focusedEditor: attrs.inside, leaves, ariaLabel: attrs.ariaLabel, describedby: attrs.describedby };
}


// ---------------------------------------------------------------- (e) poster glyph contrast
// Text on a poster sits on raster art, so the contrast of the ink under each letter is measured from pixels: the page is
// captured with its text and again with the text hidden; a glyph pixel is one the text darkened to at least 60% of the
// way to the ink colour, and its ratio is the ink colour over the pixel underneath. A glyph is a run of columns in a
// text line that holds glyph pixels; its score is the 10th percentile of its pixels. Per poster key (the
// quest-poster--<key> modifier) the probe keeps the worst glyph score, the darkest single pixel and the glyph count.
async function posterGlyphProbe(page) {
  const lines = await page.evaluate(() => [...document.querySelectorAll('.quest-poster')].flatMap(p => {
    const m = /quest-poster--([a-z0-9]+)/.exec(p.className);
    const key = m ? m[1] : 'unknown';
    const out = [];
    p.querySelectorAll('.quest-poster-text a, .quest-poster-meta p').forEach(node => {
      const w = document.createTreeWalker(node, NodeFilter.SHOW_TEXT);
      let n;
      while ((n = w.nextNode())) {
        if (n.parentElement.closest('.visually-hidden')) continue;
        const r = document.createRange(); r.selectNodeContents(n);
        [...r.getClientRects()].forEach(c => { if (c.width > 2 && c.height > 2) out.push({ key, x: c.left + scrollX, y: c.top + scrollY, w: c.width, h: c.height }); });
      }
    });
    return out;
  }));
  if (!lines.length) return [];
  const shot = () => page.screenshot({ fullPage: true, animations: 'disabled', caret: 'hide' });
  const normal = await shot();
  const handle = await page.evaluateHandle(() => { const st = document.createElement('style'); st.dataset.probeGlyph = '1'; st.textContent = '.quest-poster-text a, .quest-poster-text p, .quest-poster-text strong, .quest-poster-text time{color:transparent !important;-webkit-text-fill-color:transparent !important;text-shadow:none !important}'; document.head.append(st); return st; });
  await page.waitForTimeout(100);
  const hidden = await shot();
  await page.evaluate(() => document.querySelectorAll('style[data-probe-glyph]').forEach(e => e.remove()));
  await handle.dispose();
  const res = await page.evaluate(async ({ a, b, lines }) => {
    const load = async b64 => {
      const bin = atob(b64); const bytes = new Uint8Array(bin.length);
      for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
      const bmp = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
      const cv = new OffscreenCanvas(bmp.width, bmp.height); const cx = cv.getContext('2d', { willReadFrequently: true });
      cx.drawImage(bmp, 0, 0); return { cx, w: bmp.width, h: bmp.height };
    };
    const A = await load(a), B = await load(b);
    const lin = new Float64Array(256);
    for (let i = 0; i < 256; i++) { const c = i / 255; lin[i] = c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); }
    const L = (d, i) => 0.2126 * lin[d[i]] + 0.7152 * lin[d[i + 1]] + 0.0722 * lin[d[i + 2]];
    const inkL = 0.2126 * lin[0x1a] + 0.7152 * lin[0x0f] + 0.0722 * lin[0x08];
    const k = window.devicePixelRatio || 1;
    const out = {};
    for (const ln of lines) {
      const x0 = Math.max(0, Math.floor(ln.x * k)), y0 = Math.max(0, Math.floor(ln.y * k));
      const w = Math.min(A.w - x0, Math.ceil(ln.w * k) + 1), h = Math.min(A.h - y0, Math.ceil(ln.h * k) + 1);
      if (w < 2 || h < 2) continue;
      const da = A.cx.getImageData(x0, y0, w, h).data, db = B.cx.getImageData(x0, y0, w, h).data;
      const colHas = new Array(w).fill(false); const colPix = Array.from({ length: w }, () => []);
      let minPix = Infinity;
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
        const i = (y * w + x) * 4; const bg = L(db, i), nl = L(da, i);
        if (bg - nl > 0.6 * (bg - inkL)) { const r = (bg + 0.05) / (inkL + 0.05); colHas[x] = true; colPix[x].push(r); if (r < minPix) minPix = r; }
      }
      const rec = out[ln.key] || (out[ln.key] = { worstGlyphP10: Infinity, darkestPixel: Infinity, glyphs: 0 });
      if (minPix < rec.darkestPixel) rec.darkestPixel = minPix;
      let start = -1;
      for (let x = 0; x <= w; x++) {
        const on = x < w && colHas[x];
        if (on && start < 0) start = x;
        else if (!on && start >= 0) {
          const px = []; for (let c = start; c < x; c++) px.push(...colPix[c]);
          if (px.length >= 6) { px.sort((p, q) => p - q); const g = px[Math.floor(px.length * 0.10)]; rec.glyphs++; if (g < rec.worstGlyphP10) rec.worstGlyphP10 = g; }
          start = -1;
        }
      }
    }
    return out;
  }, { a: normal.toString('base64'), b: hidden.toString('base64'), lines });
  return Object.entries(res).map(([key, v]) => ({ key, worstGlyphP10: Number(v.worstGlyphP10.toFixed(2)), darkestPixel: Number(v.darkestPixel.toFixed(2)), glyphs: v.glyphs }));
}


// ---------------------------------------------------------------- (f) non-text contrast of text controls
// For every visible text control (an input other than hidden, checkbox, radio and the button types, a select or a
// textarea) the in-page pass records the top border colour, the control's own background layers and the layers of
// the surface behind it; the Node side composites them with the same ancestor-and-board method as the text contrast.
function controlBordersInPage() {
  const SKIP_TYPES = ['hidden', 'checkbox', 'radio', 'submit', 'button', 'reset', 'image', 'file', 'range', 'color'];
  const colourRe = /rgba?\([^)]*\)|#[0-9a-fA-F]{3,8}\b/g;
  const isVisible = el => {
    const r = el.getBoundingClientRect();
    if (r.width === 0 || r.height === 0) return false;
    for (let e = el; e && e.nodeType === 1; e = e.parentElement) {
      const cs = getComputedStyle(e);
      if (cs.display === 'none' || cs.visibility === 'hidden' || cs.visibility === 'collapse') return false;
      if (Number(cs.opacity) === 0) return false;
    }
    return true;
  };
  const sel = el => {
    if (el.id) return `${el.tagName.toLowerCase()}#${el.id}`;
    const nm = el.getAttribute('name');
    const cls = [...el.classList].slice(0, 2).join('.');
    return el.tagName.toLowerCase() + (nm ? `[name=${nm}]` : cls ? '.' + cls : '');
  };
  // Layers beneath (and including, when includeSelf) an element, bottom-up; stops at the first opaque layer.
  const layersFrom = (start) => {
    const layers = [];
    let boardImage = false, imageSurface = false;
    for (let e = start; e && e.nodeType === 1; e = e.parentElement) {
      const bs = getComputedStyle(e);
      const bg = bs.backgroundColor;
      if (e === document.body || e === document.documentElement) {
        if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent' && bg !== 'rgb(255, 255, 255)') layers.push(bg);
        boardImage = true;
        break;
      }
      let opaque = false;
      if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent') {
        layers.push(bg);
        opaque = /^rgb\(/.test(bg) || /,\s*1\)$/.test(bg);
      }
      const bi = bs.backgroundImage || '';
      if (!opaque && /gradient\(/.test(bi)) {
        const stops = bi.match(colourRe) || [];
        if (stops.length) { layers.push({ stops }); opaque = stops.every(c => /^rgb\(/.test(c) || /,\s*1\)$/.test(c)); }
      }
      if (!opaque && /url\(/.test(bi)) { imageSurface = true; break; }
      if (opaque) break;
    }
    return { layers: layers.reverse(), boardImage, imageSurface };
  };
  const out = [];
  for (const el of document.querySelectorAll('input, select, textarea')) {
    if (el.tagName === 'INPUT' && SKIP_TYPES.includes((el.getAttribute('type') || 'text').toLowerCase())) continue;
    if (el.classList.contains('visually-hidden')) continue;
    const r = el.getBoundingClientRect();
    if (r.width < 2 || r.height < 2 || !isVisible(el)) continue;
    const cs = getComputedStyle(el);
    const bw = parseFloat(cs.borderTopWidth) || 0;
    const hasBorder = bw > 0 && cs.borderTopStyle !== 'none' && cs.borderTopStyle !== 'hidden';
    const surf = layersFrom(el.parentElement);
    out.push({
      selector: sel(el), inMain: Boolean(el.closest('#main-content')),
      border: hasBorder ? cs.borderTopColor : null, fill: cs.backgroundColor,
      layers: surf.layers, boardImage: surf.boardImage, imageSurface: surf.imageSurface,
      rect: surf.imageSurface ? [r.left + window.scrollX, r.top + window.scrollY, r.width, r.height] : null,
    });
  }
  return out;
}

function surfaceAlternatives(it, sm) {
  if (it.imageSurface) {
    if (!sm) return [];
    return [sm.mean, sm.lo, sm.hi].map(c => ({ board: 'image-sampled', s: { r: c[0], g: c[1], b: c[2], a: 1 } }));
  }
  const boards = it.boardImage ? BLOCKING_BOARDS : ['opaque'];
  const variants = it.layers.reduce((acc, l) => (typeof l === 'string' ? acc.map(v => [...v, l]) : l.stops.flatMap(st => acc.map(v => [...v, st]))), [[]]);
  const out = [];
  for (const b of boards) for (const v of variants) {
    try {
      const base = parse(it.boardImage ? BOARDS[b] : '#ffffff');
      out.push({ board: b, s: v.reduce((under, l) => over(parse(l), under), { ...base, a: 1 }) });
    } catch { /* unparsed colour function: skipped */ }
  }
  return out;
}

export async function controlBordersProbe(page) {
  const items = await page.evaluate(controlBordersInPage);
  const sampled = await sampleImageSurfaces(page, items);
  const out = [];
  items.forEach((it, idx) => {
    let worst = null;
    for (const { board, s } of surfaceAlternatives(it, sampled.get(idx))) {
      let fill, borderPx;
      try {
        fill = over(parse(it.fill), s);
        borderPx = it.border ? over(parse(it.border), fill) : fill;
      } catch { continue; }
      const bvf = ratio(borderPx, fill), fvs = ratio(fill, s), bvs = ratio(borderPx, s);
      const shows = Math.max(fvs, bvs);
      const meets = bvf >= 3 && shows >= 3;
      // The score that ranks surfaces is how far the field is from the bar: its weakest of the two conditions.
      const score = Math.min(bvf, shows);
      if (!worst || score < worst.score) worst = { score, borderVsFill: bvf, fillVsSurface: fvs, borderVsSurface: bvs, meets, board };
    }
    if (worst) out.push({
      selector: it.selector, borderVsFill: Number(worst.borderVsFill.toFixed(2)), fillVsSurface: Number(worst.fillVsSurface.toFixed(2)),
      borderVsSurface: Number(worst.borderVsSurface.toFixed(2)), meets: worst.meets, board: worst.board, inMain: it.inMain,
    });
  });
  return out;
}

// Text-spacing stress: line-height 1.5, letter-spacing 0.12em and word-spacing 0.16em on every element, measured for
// horizontal overflow and then removed.
export async function textSpacingProbe(page) {
  await page.addStyleTag({ content: '*{line-height:1.5 !important;letter-spacing:0.12em !important;word-spacing:0.16em !important}' }).then(h => h.evaluate(e => e.setAttribute('data-probe-spacing', '1')));
  await page.waitForTimeout(80);
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
  await page.evaluate(() => document.querySelectorAll('style[data-probe-spacing]').forEach(e => e.remove()));
  await page.waitForTimeout(40);
  return overflow;
}


// ---------------------------------------------------------------- (f) fit, title band and blur probes
// Calendar fit fields (desktop calendar pages only): pageScrolls is true when the document is taller than the viewport by
// more than the footer's height and top margin plus 1px (the footer and the step above it are excluded, so a page that fits above the footer does not count);
// cellOverflow lists the day numbers of cells whose content scrolls (scrollHeight over clientHeight by more than 1px);
// cellEntryCounts maps a day number to its visible entries. Every page: headerHeight (the first .modern-card-header
// inside main), titleToken (accent, fg or other: the title's computed colour against --qb-accent and --qb-fg resolved on a
// probe element) and blurredRepeats (repeated cards or slips whose computed backdrop-filter is not none).
function fitInPage(wantFit) {
  const out = {};
  const resolveColour = name => {
    const el = document.createElement('div');
    el.style.cssText = `position:absolute;visibility:hidden;color:var(${name})`;
    document.body.appendChild(el);
    const c = getComputedStyle(el).color;
    el.remove();
    return c;
  };
  const main = document.querySelector('#main-content') || document.querySelector('main') || document.body;
  const header = main.querySelector('.modern-card-header');
  out.headerHeight = header ? Number(header.getBoundingClientRect().height.toFixed(1)) : null;
  const title = main.querySelector('h1') || main.querySelector('.modern-card-header :is(h1, h2)');
  if (title) {
    title.setAttribute('data-probe-title', '1');
    const c = getComputedStyle(title).color;
    out.titleTag = title.tagName.toLowerCase();
    out.titleColor = c;
    out.titleToken = c === resolveColour('--qb-accent') ? 'accent' : c === resolveColour('--qb-fg') ? 'fg' : 'other';
  } else { out.titleTag = null; out.titleColor = null; out.titleToken = null; }
  const repeats = ['.avail-card', '.agenda-card', '.agenda-slip', '.agenda-event-entry', '.agenda-quest-entry', '.agenda-linked-entry', '.row-nav-link', '.linked-entry', '.calendar-slip'];
  out.blurredRepeats = repeats.filter(sel => [...document.querySelectorAll(sel)].some(e => {
    const cs = getComputedStyle(e);
    const bf = cs.backdropFilter || cs.webkitBackdropFilter || 'none';
    return bf !== 'none' && bf !== '';
  }));
  const footer = document.querySelector('footer');
  out.footerHeight = footer ? Math.round(footer.getBoundingClientRect().height + (parseFloat(getComputedStyle(footer).marginTop) || 0)) : 0;
  if (wantFit && document.querySelector('.calendar-grid')) {
    out.pageScrolls = document.documentElement.scrollHeight > window.innerHeight + out.footerHeight + 1;
    out.pageScrollBy = document.documentElement.scrollHeight - window.innerHeight - out.footerHeight;
    out.cellOverflow = [];
    out.cellEntryCounts = {};
    for (const cell of document.querySelectorAll('.calendar-day:not(.empty)')) {
      const day = Number(cell.querySelector('.day-number')?.textContent);
      const scroller = cell.querySelector('.day-cell-items');
      const over = [cell, scroller].filter(Boolean).some(e => e.scrollHeight > e.clientHeight + 1);
      if (over) out.cellOverflow.push(day);
      const n = cell.querySelectorAll('.calendar-event, .quest-event, .linked-entry').length;
      if (n) out.cellEntryCounts[day] = n;
    }
  }
  return out;
}

export async function runProbes(page, { ua, noSamples = false, row = null, stack = false }) {
  const measure = row?.measure ?? [];
  const fit = await page.evaluate(fitInPage, ua === 'desktop');
  // The page title's contrast over its own band comes through the measure list, at the lightest board pixel.
  const contrast = await contrastProbe(page, { noSamples, measure: fit.titleTag ? [...measure, '[data-probe-title]'] : measure, stack });
  const titleMeasure = contrast.measured.find(x => x.selector === '[data-probe-title]');
  contrast.measured = contrast.measured.filter(x => x.selector !== '[data-probe-title]');
  const controls = await page.evaluate(controlsInPage, noSamples);
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
  const smallTargets = ua === 'mobile'
    ? controls.filter(c => c.visible && (c.target[0] < 44 || c.target[1] < 44)).map(c => ({ key: c.key, w: c.target[0], h: c.target[1], inline: c.inline }))
    : [];
  const textSpacingOverflow = await textSpacingProbe(page);
  const controlBorders = await controlBordersProbe(page);
  const posterOverflow = await page.evaluate(posterOverflowInPage);
  const posterGlyphs = await posterGlyphProbe(page);
  const focusRingMissing = await focusRingProbe(page, noSamples);
  const editorTab = await editorTabProbe(page);
  return {
    contrastTested: contrast.tested, contrastUnscoredImage: contrast.unscoredImage, contrastFailures: contrast.failures,
    measured: contrast.measured, ...fit, titleContrast: titleMeasure?.minRatio ?? null, overflow, textSpacingOverflow, controlBorders, smallTargets, focusRingMissing, editorTab, posterOverflow, posterGlyphs, controls,
  };
}
