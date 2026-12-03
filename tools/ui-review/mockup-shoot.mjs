// Shoot the Gate 1 mock frames from file:// with the bundled Chromium (no server, no port).
//
//   node mockup-shoot.mjs [--defs frame-defs.json] [--base mockups/v1] [--mocks m1,m2|all] [--widths 1440,390] [--names a,b]
//                         [--probes] [--root <phase-dir>]   (or QBR=<phase-dir>)
//
// --defs (default $QBR/frame-defs.json, usually written by the phase's mockup builder) is an array of frame definitions;
// --base (default $QBR/mockups/v1) is the folder the pages live in. Relative paths are read from the phase folder.
// A definition is { name, page, ua, width, mock?, zoom?, history?, stress?, focus?, focusNth?, state?, target?, clip?,
// actions?, card?, measure?, ...metadata }:
//   page      the HTML file under --base
//   ua        desktop (window `width` x 900, scale 1) or mobile (the Pixel 7 device descriptor with its width set to `width`,
//             scale 2: phone User-Agent, touch, isMobile; never a resized desktop window)
//   zoom      2: a browser at 200 percent: the window width is halved and the pixel density doubled
//   history   true: the page is opened after another page, so the browser has a history entry for a Go back link to use;
//             false: the page is opened as a new window, so its history holds only itself
//   stress    text-spacing: the WCAG 1.4.12 text spacing values are applied to every element before the frame is taken
//   focus     a selector: the real Tab key is pressed until focus is on it (no :focus injection)
//   focusNth  the n-th control matching `actions` takes focus from the real Tab key
//   state     hover | pressed: the real mouse moves onto `target` (pressed holds the button down while the frame is taken)
//   clip      a selector: shoot that element with 24px around it; default the full page
//   actions   the selector of the controls the frame is about (default 'main a[href], main button')
//   card      the selector of the card the controls must sit inside (default 'main .modern-card')
//   measure   selectors for the contrast probe (with --probes)
// Every other field (mock, stem, title, note, before, variant, viewer, direction, look, ...) is copied to the record, which
// is what build-gate1.py reads: `before` is { key, png (relative to --base), width } naming the BEFORE capture to pair with.
// Output <base>/png/<name>.png and a merged entry in <base>/frames.json keyed by name. Every frame is probed for horizontal
// overflow, the h1 count, the layout the page selected, control sizes, whether the controls sit inside the card, and whether
// the DOM order of the controls is the order they are drawn in. --probes also runs the rendered-page probes (probes.mjs).
import { chromium, devices } from 'playwright';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { isAbsolute, join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { ROOT } from './qbr.mjs';
import { BOARD_TZ } from './audit-shoot.mjs';
import { runProbes } from './probes.mjs';

// The keywords MobileDetectionMiddleware matches in the User-Agent.
export const MOBILE_KEYWORDS = /Mobi|Android|iPhone|iPad|Windows Phone|BlackBerry/i;
const DEFAULT_ACTIONS = 'main a[href], main button';
const DEFAULT_CARD = 'main .modern-card';

const SPACING = `* { line-height: 1.5 !important; letter-spacing: 0.12em !important; word-spacing: 0.16em !important; }
p { margin-bottom: 2em !important; }`;

const PROBE = ({ actions, card: cardSel }) => {
  const visible = e => e.getClientRects().length > 0;
  const rect = e => { const r = e.getBoundingClientRect(); return { x: r.x + scrollX, y: r.y + scrollY, w: r.width, h: r.height }; };
  const card = document.querySelector(cardSel);
  const cr = card ? rect(card) : null;
  const btns = [...document.querySelectorAll(actions)].filter(visible);
  const small = (minH, minW) => btns.filter(b => { const r = b.getBoundingClientRect(); return r.height < minH - 0.5 || r.width < minW - 0.5; }).length;
  const rects = btns.map(b => ({ label: b.textContent.trim().replace(/\s+/g, ' '), ...rect(b) }));
  const inside = cr ? rects.every(r => r.x >= cr.x - 0.5 && r.x + r.w <= cr.x + cr.w + 0.5) : null;
  const overlap = rects.some((a, i) => rects.some((b, j) => j > i && a.x < b.x + b.w - 1 && b.x < a.x + a.w - 1 && a.y < b.y + b.h - 1 && b.y < a.y + a.h - 1));
  // DOM order against drawn order: sort by row (top, within 4px) then left.
  const drawn = [...rects].sort((a, b) => (Math.abs(a.y - b.y) < 4 ? a.x - b.x : a.y - b.y)).map(r => r.label);
  const h1 = document.querySelector('main h1');
  return {
    h1Count: document.querySelectorAll('h1').length,
    mobileLayout: document.body.classList.contains('mobile-layout'),
    scrollWidth: document.documentElement.scrollWidth, clientWidth: document.documentElement.clientWidth,
    controls: rects.map(r => r.label), controlsInsideCard: inside, controlsOverlap: overlap,
    domOrderIsDrawnOrder: JSON.stringify(drawn) === JSON.stringify(rects.map(r => r.label)),
    controlsUnder44: small(44, 44), controlsUnder24: small(24, 24),
    h1Text: h1 ? h1.textContent.trim() : null,
    card: cr,
  };
};

const RESERVED = new Set(['name', 'page', 'ua', 'width', 'zoom', 'history', 'stress', 'focus', 'focusNth', 'state', 'target', 'clip', 'actions', 'card', 'measure']);

export async function shootAll(defs, { base, probes = false }) {
  mkdirSync(join(base, 'png'), { recursive: true });
  const browser = await chromium.launch();
  const fp = join(base, 'frames.json');
  const prev = existsSync(fp) ? JSON.parse(readFileSync(fp, 'utf8')) : [];
  const out = [];
  for (const d of defs) {
    const mobile = d.ua === 'mobile';
    const zoom = d.zoom ?? 1;
    const actions = d.actions ?? DEFAULT_ACTIONS;
    const opts = mobile
      ? { ...devices['Pixel 7'], deviceScaleFactor: 2, viewport: { width: d.width, height: devices['Pixel 7'].viewport.height } }
      : { viewport: { width: Math.round(d.width / zoom), height: 900 }, deviceScaleFactor: zoom };
    const ctx = await browser.newContext({ ...opts, timezoneId: BOARD_TZ });
    // Calendar subscription addresses are secrets: never request them.
    await ctx.route(u => { try { return new URL(u).pathname.startsWith('/feeds/calendar/'); } catch { return false; } }, r => r.abort());
    let page = await ctx.newPage();
    const problems = [];
    const attach = p => {
      p.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') problems.push(`${m.type()}: ${m.text()}`); });
      p.on('pageerror', e => problems.push(`pageerror: ${e}`));
      p.on('requestfailed', q => problems.push(`requestfailed: ${q.url().replace(/^file:\/\/.*\/mockups\//, '')}`));
      // Native dialogs are dismissed and their text is never recorded.
      p.on('dialog', dl => { dl.dismiss().catch(() => {}); });
    };
    attach(page);
    const url = pathToFileURL(join(base, d.page)).href;
    if (d.history === false) {
      // A page with no history: opened as a new window, whose history holds only itself (a fresh tab already holds a blank entry).
      await page.goto(url, { waitUntil: 'load' });
      const [popup] = await Promise.all([ctx.waitForEvent('page'), page.evaluate(u => { window.open(u); }, url)]);
      await page.close();
      page = popup;
      attach(page);
      await page.waitForLoadState('load');
    } else {
      if (d.history) await page.goto('about:blank');
      await page.goto(url, { waitUntil: 'load' });
    }
    const historyLength = await page.evaluate(() => history.length);
    await page.evaluate(() => document.fonts.ready);
    if (d.stress === 'text-spacing') await page.addStyleTag({ content: SPACING });
    await page.waitForTimeout(300);
    const userAgent = await page.evaluate(() => navigator.userAgent);
    let focusOk = null, focusOrder = null, focusStyle = null, stateOk = null;
    if (d.focus || d.focusNth) {
      await page.evaluate(() => { document.activeElement?.blur?.(); window.scrollTo(0, 0); });
      focusOk = false; focusOrder = [];
      let seen = 0;
      for (let i = 0; i < 30 && !focusOk; i++) {
        await page.keyboard.press('Tab');
        const st = await page.evaluate(sel => {
          const a = document.activeElement;
          return { text: (a?.textContent ?? '').trim().replace(/\s+/g, ' ').slice(0, 40), isAction: !!a?.matches?.(sel) };
        }, actions);
        focusOrder.push(st.text);
        if (st.isAction) seen++;
        focusOk = d.focus ? await page.evaluate(sel => document.activeElement?.matches?.(sel) ?? false, d.focus) : seen === d.focusNth;
      }
      if (focusOk) focusStyle = await page.evaluate(() => { const c = getComputedStyle(document.activeElement); return { outline: `${c.outlineWidth} ${c.outlineStyle}`, boxShadow: c.boxShadow }; });
      await page.waitForTimeout(250);
    }
    if (d.state === 'hover' || d.state === 'pressed') {
      try {
        await page.locator(d.target ?? actions).first().hover({ timeout: 5000 });
        if (d.state === 'pressed') await page.mouse.down();
        stateOk = true;
      } catch { stateOk = false; }
      await page.waitForTimeout(250); // a short background transition settles
    }
    const probe = await page.evaluate(PROBE, { actions, card: d.card ?? DEFAULT_CARD });
    const file = join(base, 'png', `${d.name}.png`);
    const shot = { path: file, animations: 'disabled', caret: 'hide', fullPage: true };
    const vp = page.viewportSize();
    const docH = await page.evaluate(() => Math.ceil(document.documentElement.scrollHeight));
    if (docH > vp.height && d.state !== 'hover' && d.state !== 'pressed') { await page.setViewportSize({ width: vp.width, height: docH }); await page.waitForTimeout(150); }
    if (d.clip) {
      const c = await page.evaluate(sel => { const el = document.querySelector(sel); if (!el) return null; const r = el.getBoundingClientRect(); return { x: r.x + scrollX, y: r.y + scrollY, w: r.width, h: r.height }; }, d.clip);
      if (c) {
        const m = 24;
        shot.clip = { x: Math.max(0, c.x - m), y: Math.max(0, c.y - m), width: Math.min(vp.width - Math.max(0, c.x - m), c.w + 2 * m), height: c.h + 2 * m };
      } else problems.push(`clip selector not found: ${d.clip}`);
    }
    await page.screenshot(shot);
    // The probes run with the state still in place (the mouse stays where it is, focus stays where it is) so the contrast
    // probe composites the hovered or pressed fill.
    const probeResult = probes ? await runProbes(page, { ua: d.ua, stack: true, row: { measure: d.measure ?? [] } }) : {};
    if (d.state === 'pressed') await page.mouse.up();
    const meta = Object.fromEntries(Object.entries(d).filter(([k]) => !RESERVED.has(k)));
    const rec = {
      ...meta, name: d.name, page: d.page, png: `png/${d.name}.png`, title: d.title ?? null, note: d.note ?? null,
      ua: d.ua, userAgent, userAgentMatchesMobileDetection: MOBILE_KEYWORDS.test(userAgent),
      touch: mobile, width: d.width, cssWidth: Math.round(d.width / zoom), zoom, scale: mobile ? 2 : zoom,
      before: d.before ?? null, history: d.history ?? null, historyLength, stress: d.stress ?? null,
      focus: d.focus ?? d.focusNth ?? null, focusOk, focusOrder, focusStyle, state: d.state ?? 'rest', stateOk,
      overflowX: probe.scrollWidth > probe.clientWidth, scrollWidth: probe.scrollWidth, clientWidth: probe.clientWidth,
      h1Count: probe.h1Count, mobileLayout: probe.mobileLayout, controls: probe.controls, controlsInsideCard: probe.controlsInsideCard,
      controlsOverlap: probe.controlsOverlap, domOrderIsDrawnOrder: probe.domOrderIsDrawnOrder,
      controlsUnder44: probe.controlsUnder44, controlsUnder24: probe.controlsUnder24, problems, ...probeResult,
    };
    out.push(rec);
    console.log(`${d.name} ${d.ua}@${d.width}${zoom > 1 ? ` zoom${zoom}` : ''} overflowX=${rec.overflowX} h1=${rec.h1Count} mobileLayout=${rec.mobileLayout} inside=${rec.controlsInsideCard} order=${rec.domOrderIsDrawnOrder} u44=${rec.controlsUnder44} problems=${problems.length}${d.focus || d.focusNth ? ' focusOk=' + focusOk : ''}${d.before ? ' before=' + (d.before.png ? 'yes' : 'MISSING') : ''}`);
    await ctx.close();
  }
  await browser.close();
  const names = new Set(out.map(r => r.name));
  writeFileSync(fp, JSON.stringify([...prev.filter(r => !names.has(r.name)), ...out], null, 1));
  return out;
}

const inRoot = p => (isAbsolute(p) ? p : join(ROOT, p));

export function selectDefs(args) {
  const opt = n => { const i = args.indexOf(`--${n}`); return i >= 0 ? args[i + 1] : undefined; };
  let defs = JSON.parse(readFileSync(inRoot(opt('defs') ?? 'frame-defs.json'), 'utf8'));
  const mocks = opt('mocks') ?? 'all';
  if (mocks !== 'all') { const s = new Set(mocks.split(',')); defs = defs.filter(d => s.has(d.mock)); }
  if (opt('widths')) { const w = new Set(opt('widths').split(',').map(Number)); defs = defs.filter(d => w.has(d.width)); }
  if (opt('names')) { const n = new Set(opt('names').split(',')); defs = defs.filter(d => n.has(d.name)); }
  return defs;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const args = process.argv.slice(2);
  const bi = args.indexOf('--base');
  const base = inRoot(bi >= 0 ? args[bi + 1] : 'mockups/v1');
  const defs = selectDefs(args);
  if (!defs.length) { console.error('no frame matches'); process.exit(2); }
  await shootAll(defs, { base, probes: args.includes('--probes') });
}
