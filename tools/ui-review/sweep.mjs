// Sweep of manifest rows under the desktop and mobile User-Agents at every width a row names.
// Usage: node sweep.mjs --pages <comma ids|all|phase|foreign> --out <dir> [--port N] [--before] [--merge] [--concurrency N] [--no-probes]
//        [--root <phase-dir>]   (or QBR=<phase-dir>; reads $QBR/manifest.json and $QBR/fixtures.json)
//   all     every phase and foreign row (selftest rows are only reachable by naming their id)
// Output: <out>/{desktop,mobile}/<id>[--w<width>].png (the UA's default width has no suffix) and <out>/report.json,
// an array with one record per row x UA x width:
//   { id, ua, width, variant, role, board, scope, path, status, finalUrl, mobileLayout, expectMobileLayout,
//     consoleErrors, pageErrors, failedRequests, overflow, scrollWidth, actionsRun, actionFailures[],
//     assertsEvaluated, assertFailures[], contrastFailures[], measured[], smallTargets[], focusRingMissing[],
//     textSpacingOverflow, controlBorders[], editorTab, posterOverflow[], controls[], masks[], screenshot, skipReason?, before? }
//   Row actions (objects): fillEditor {selector,value}, setFile {selector,file}, setValue {selector,length}, click, hover, focus, check, select, fill, press {key, n}, tabPastBar, submit {form}, submitEmpty {form}, waitFor, wait, reload.
// Desktop UA: Chromium at 1440 (or the named width). Mobile UA: devices['Pixel 7'] (Android UA, isMobile, hasTouch);
// a mobile width other than 'pixel7' keeps that UA, isMobile and hasTouch and only changes the viewport width.
import { chromium, devices } from 'playwright';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { stateFor, BOARD_TZ } from './audit-shoot.mjs';
import { runProbes } from './probes.mjs';
import { factsInPage } from './page-facts.mjs';
import { ROOT, DEFAULT_PORT } from './qbr.mjs';
import { captureErrorRow } from './error-rows.mjs';

const args = process.argv.slice(2);
const opt = (n, d) => { const i = args.indexOf(`--${n}`); return i >= 0 ? args[i + 1] : d; };
const pagesSpec = opt('pages');
const out = opt('out');
const port = Number(opt('port', DEFAULT_PORT));
const concurrency = Number(opt('concurrency', 3));
const probes = !args.includes('--no-probes');
const isBefore = args.includes('--before');
const merge = args.includes('--merge'); // merge into an existing report.json (same id and UA replaced), e.g. for the self-test row
if (!pagesSpec || !out) {
  console.error('Usage: node sweep.mjs --pages <ids|all|phase|foreign> --out <dir> [--port N] [--before] [--merge] [--concurrency N] [--no-probes]');
  process.exit(2);
}
const outRoot = resolve(out);
const manifestRaw = JSON.parse(readFileSync(join(ROOT, 'manifest.json'), 'utf8'));
// manifest.json is a flat array of rows (an older shape wrapped it as { rows }).
const manifest = { rows: Array.isArray(manifestRaw) ? manifestRaw : manifestRaw.rows };
const fxRaw = JSON.parse(readFileSync(join(ROOT, 'fixtures.json'), 'utf8'));
// A fixture key names a top-level entry of fixtures.json, or the `key` of an entry in its records or boards arrays (the
// shape fixtures.mjs writes).
const fx = new Proxy(fxRaw, {
  get: (o, k) => o[k] ?? (typeof k === 'string' ? (o.records ?? []).find(r => r.key === k) ?? (o.boards ?? []).find(b => b.key === k) : undefined),
});

function resolvePath(row) {
  let skipReason = null;
  const path = row.path.replace(/\{([^}:]+)(?::([A-Za-z]+))?\}/g, (_, key, kind) => {
    const f = fx[key];
    if (!f) { skipReason = `fixture ${key} missing`; return ''; }
    if (f.unavailable) { skipReason = `fixture ${key} unavailable: ${f.reason}`; return ''; }
    // {key} is the fixture id, {key:url} its url, {key:prop} any other recorded property (year, month, day, ...).
    return kind ? String(f[kind] ?? '') : f.id;
  });
  return skipReason ? { skipReason } : { path };
}

const selectRows = () => {
  // A row marked afterOnly shows something that does not exist yet: it has no BEFORE record.
  const all = manifest.rows.filter(r => !(isBefore && r.afterOnly));
  if (pagesSpec === 'all') return all.filter(r => r.scope === 'phase' || r.scope === 'foreign');
  if (pagesSpec === 'phase' || pagesSpec === 'foreign') return all.filter(r => r.scope === pagesSpec);
  const ids = new Set(pagesSpec.split(',').map(s => s.trim()).filter(Boolean));
  const rows = all.filter(r => ids.has(r.id));
  const missing = [...ids].filter(i => !rows.some(r => r.id === i) && !(isBefore && manifest.rows.some(r => r.id === i && r.afterOnly)));
  if (missing.length) { console.error(`unknown manifest ids: ${missing.join(', ')}`); process.exit(2); }
  return rows;
};

// Actions a manifest row can run before capture. Each is attempted once with a short timeout; a failure is recorded
// (never swallowed) so a step that never ran is visible in the report.
const ACTIONS = {
  async click(page, a) {
    const loc = page.locator(a.selector).first();
    if (a.waitNav) await Promise.all([page.waitForLoadState('networkidle'), loc.click({ timeout: 5000 })]);
    else await loc.click({ timeout: 5000 });
  },
  // Hover the pointer over the first element matching the selector (a card opens after its 120 ms delay) or focus it from the keyboard.
  async hover(page, a) { await page.locator(a.selector).first().hover({ timeout: 5000 }); await page.waitForTimeout(a.ms ?? 450); },
  async focus(page, a) { await page.keyboard.press('Tab'); await page.locator(a.selector).first().focus({ timeout: 5000 }); await page.waitForTimeout(a.ms ?? 300); },
  async check(page, a) { await page.locator(a.selector).first().check({ force: true, timeout: 5000 }); },
  async select(page, a) { await page.locator(a.selector).first().selectOption(a.value, { timeout: 5000 }); },
  async selectFirstEnabled(page, a) {
    const loc = page.locator(a.selector).first();
    const value = await loc.locator('option:not([disabled])').evaluateAll(o => o.map(x => x.value).find(v => v));
    if (!value) throw new Error('no enabled option with a value');
    await loc.selectOption(value, { timeout: 5000 });
  },
  async fill(page, a) { await page.locator(a.selector).first().fill(a.value, { timeout: 5000 }); },
  // Put text into the Markdown editor behind a description textarea (the hidden textarea itself is not what the page reads).
  async fillEditor(page, a) { await page.locator(a.selector).first().evaluate((e, v) => { e.easyMDE.value(v); }, a.value); },
  async focusEditor(page) {
    await page.locator('.EasyMDEContainer .CodeMirror').first().click({ timeout: 5000 });
  },
  // Submit the form holding `form` (a field selector) with every field empty; native validation is switched off so
  // the server-side validation messages render too.
  async submitEmpty(page, a) {
    const form = page.locator('form', { has: page.locator(a.form) }).first();
    await form.evaluate(f => { f.noValidate = true; });
    await Promise.all([page.waitForLoadState('networkidle'), form.locator('button[type=submit]').first().click({ timeout: 5000 })]);
  },
  // The same empty submit for a row whose POST is stopped by abortPosts: the 204 answer commits no navigation, so a
  // Playwright click would wait for one until it times out. The button is clicked from the page and the page given a moment.
  async submitEmptyStopped(page, a) {
    const form = page.locator('form', { has: page.locator(a.form) }).first();
    await form.evaluate(f => { f.noValidate = true; f.querySelector('button[type=submit]').click(); });
    await page.waitForTimeout(900);
  },
  // Sign out through the nav's Logout form, then load the row's path again: the board stays selected in the session,
  // so the page renders as a signed-out visitor sees it (a visitor with no session at all gets a 404 for any quest).
  async logout(page) {
    await page.locator('form[action*="Logout"]').first().evaluate(f => f.submit());
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(300);
  },
  // Press a key n times (default once).
  async press(page, a) { for (let i = 0; i < (a.n ?? 1); i++) await page.keyboard.press(a.key); },
  // Press Tab until focus is neither in the top bar (nav, skip link) nor lost to the document, at most 6 times.
  async tabPastBar(page) {
    for (let i = 0; i < 6; i++) {
      await page.keyboard.press('Tab');
      const inBar = await page.evaluate(() => { const el = document.activeElement; return !!el && el !== document.body && !!el.closest('nav, .skip-link'); });
      if (!inBar) break;
    }
  },
  // Submit the form holding a field selector, as a user would (native validation off so server messages render).
  async submit(page, a) {
    const form = page.locator('form', { has: page.locator(a.form) }).first();
    await form.evaluate(f => { f.noValidate = true; });
    await Promise.all([page.waitForLoadState('networkidle'), form.locator('button[type=submit]').first().click({ timeout: 5000 })]);
  },
  // Click through the DOM (el.click()) for a control Playwright's own scroll-then-click cannot hit while the page smooth-scrolls.
  async domClick(page, a) { await page.locator(a.selector).first().evaluate(e => { e.scrollIntoView({ block: 'center' }); e.click(); }); },
  // Set a file (relative to the scratch root) on a file input: the crop dialog opens client-side, nothing is uploaded.
  async setFile(page, a) { await page.locator(a.selector).first().setInputFiles(join(ROOT, a.file), { timeout: 5000 }); },
  // Set a field's value to a run of words of a given length (a hidden textarea behind an editor cannot be filled).
  async setValue(page, a) { await page.locator(a.selector).first().evaluate((e, n) => { e.value = 'word '.repeat(Math.ceil(n / 5)).slice(0, n); }, a.length ?? 10); },
  async waitFor(page, a) { await page.locator(a.selector).first().waitFor({ state: 'visible', timeout: 5000 }); },
  // Stop every POST this page makes at the network layer, so a row that submits a form saves nothing; the request never
  // reaches the server. It is answered with 204 No Content rather than aborted: an aborted form navigation leaves
  // Chromium's own error page, which cannot be compared, while a 204 keeps the page as it is. The count is printed at
  // the end of the sweep.
  async abortPosts(page) {
    await page.route('**/*', r => { if (r.request().method() === 'POST') { abortedPosts++; return r.fulfill({ status: 204 }); } return r.continue(); });
  },
  async reload(page, a, target) { await page.goto(target, { waitUntil: 'networkidle', timeout: 60000 }); },
  async wait(page, a) { await page.waitForTimeout(a.ms ?? 300); },
  // Untick every checkbox matching the selector (the board filter), whether or not its panel is open.
  async uncheckAll(page, a) {
    const boxes = page.locator(a.selector);
    const n = await boxes.count();
    if (!n) throw new Error('no checkbox matched');
    for (let i = 0; i < n; i++) await boxes.nth(i).setChecked(false, { force: true });
  },
};

let abortedPosts = 0;
const browser = await chromium.launch();
// Calendar subscription addresses are secrets: never request them. Recorded failed-request URLs carry no query string.
const guardContext = async c => { await c.route(u => new URL(u).pathname.startsWith('/feeds/calendar/'), r => r.abort()); return c; };
const noQuery = u => String(u).replace(/[?#].*$/, '');
const ctxCache = new Map();
const ownContexts = [];
// A variant is a width (number), 'pixel7' (the device's own viewport) or 'WIDTHxHEIGHT' (a named viewport size).
const sizeOf = v => {
  const m = /^(\d+)x(\d+)$/.exec(String(v));
  if (m) return { width: Number(m[1]), height: Number(m[2]) };
  return typeof v === 'number' ? { width: v } : {};
};
const ctxFor = async (role, board, ua, size, refresh = false) => {
  const { width, height } = size;
  const key = `${role}|${board}|${ua}|${width ?? ''}x${height ?? ''}`;
  if (refresh && ctxCache.has(key)) { await ctxCache.get(key).close(); ctxCache.delete(key); }
  if (!ctxCache.has(key)) {
    const storageState = role === 'none' ? undefined : stateFor(role, port, { board: board === 'audit' ? '' : board, refresh });
    const dev = devices['Pixel 7'];
    const opts = ua === 'mobile'
      ? { ...dev, ...(typeof width === 'number' ? { viewport: { width, height: height ?? dev.viewport.height } } : {}) }
      : { viewport: { width: typeof width === 'number' ? width : 1440, height: height ?? 900 } };
    ctxCache.set(key, await guardContext(await browser.newContext({ ...opts, timezoneId: BOARD_TZ, ...(storageState ? { storageState } : {}) })));
  }
  return ctxCache.get(key);
};

const base = `http://localhost:${port}`;
const fileName = (id, ua, variant) => {
  const def = variant === 'pixel7' || (ua === 'desktop' && (variant === 1440 || variant === '1440x900'));
  return `${id}${def ? '' : `--w${variant}`}.png`;
};

async function capture(row, resolved, ua, variant) {
  const size = sizeOf(variant);
  const width = size.width;
  // A row whose actions POST to a rate-limited endpoint (3 requests per 15 minutes per client address) splits its
  // captures over two loopback addresses, one per User-Agent, so a full sweep sends at most two to each address.
  const host = row.hosts?.[ua];
  const target = `${host ? `http://${host}:${port}` : base}${resolved.path}`;
  const attempt = async refresh => {
    // A row that signs out gets a context of its own, so the shared one keeps its session.
    let ctx;
    if (row.freshContext || row.noJs) {
      const dev = devices['Pixel 7'];
      const storageState = stateFor(row.role, port, { board: row.board === 'audit' ? '' : row.board });
      const o = ua === 'mobile'
        ? { ...dev, ...(width ? { viewport: { width, height: size.height ?? dev.viewport.height } } : {}) }
        : { viewport: { width: width ?? 1440, height: size.height ?? 900 } };
      ctx = await guardContext(await browser.newContext({ ...o, timezoneId: BOARD_TZ, storageState, ...(row.noJs ? { javaScriptEnabled: false } : {}) }));
      ownContexts.push(ctx);
    } else ctx = await ctxFor(row.role, row.board, ua, size, refresh);
    const page = await ctx.newPage();
    const consoleErrors = [], pageErrors = [], failedRequests = [], rateLimited = [];
    page.on('console', m => { if (m.type() === 'error') consoleErrors.push(m.text()); });
    page.on('response', q => { if (q.status() === 429) rateLimited.push(`${q.request().method()} ${new URL(q.url()).pathname}`); });
    // Native dialogs are dismissed and their text is never recorded.
    page.on('dialog', d => { d.dismiss().catch(() => {}); });
    page.on('pageerror', e => pageErrors.push(String(e)));
    page.on('requestfailed', q => failedRequests.push(`${noQuery(q.url())} ${q.failure()?.errorText ?? ''}`));
    page.on('response', q => { if (q.status() >= 400 && q.request().resourceType() !== 'document') failedRequests.push(`${noQuery(q.url())} HTTP ${q.status()}`); });
    let response = null, navError = null;
    try {
      response = await page.goto(target, { waitUntil: 'networkidle', timeout: 60000 });
      await page.evaluate(() => document.fonts.ready);
      await page.waitForTimeout(200);
    } catch (e) { navError = String(e).split('\n')[0]; }
    return { page, consoleErrors, pageErrors, failedRequests, rateLimited, response, navError };
  };
  let { page, consoleErrors, pageErrors, failedRequests, rateLimited, response, navError } = await attempt(false);
  let relogin = false;
  if (row.role !== 'none' && !navError && /\/Account\/Login/i.test(new URL(page.url()).pathname)) {
    await page.close();
    ({ page, consoleErrors, pageErrors, failedRequests, rateLimited, response, navError } = await attempt(true));
    relogin = true;
  }
  const rec = {
    id: row.id, ua, width: null, variant, role: row.role, board: row.board, scope: row.scope, path: resolved.path,
    status: response?.status() ?? null, finalUrl: page.url(), navError, relogin, ...(isBefore ? { before: true } : {}),
  };
  if (navError) { await page.close(); return { ...rec, consoleErrors, pageErrors, failedRequests, mobileLayout: null }; }

  // Row actions.
  const actionFailures = [];
  let actionsRun = 0;
  for (const [i, a] of (row.actions ?? []).entries()) {
    if (a.only && a.only !== ua) continue; // a step only one layout has (the phone twin may show the form already)
    actionsRun++;
    try {
      if (!ACTIONS[a.type]) throw new Error(`unknown action ${a.type}`);
      // {fixture.key} in a value resolves to the fixture id (the move rows pick the empty review board by id).
      const act = a.value ? { ...a, value: a.value.replace(/\{([^}]+)\}/g, (_, k) => fx[k]?.id ?? '') } : a;
      await ACTIONS[a.type](page, act, target);
      await page.waitForTimeout(250);
    } catch (e) { actionFailures.push({ index: i, type: a.type, selector: a.selector ?? a.form ?? null, error: String(e).split('\n')[0] }); }
  }
  // Asserts: evaluated in the page after the actions; a thrown error counts as a failure.
  const assertFailures = [];
  let assertsEvaluated = 0;
  for (const entry of row.asserts ?? []) {
    const { expr, only } = typeof entry === 'string' ? { expr: entry } : entry;
    if (only && only !== ua) continue; // an assert about a control only one layout has
    assertsEvaluated++;
    try {
      const v = await page.evaluate(expr);
      if (!v) assertFailures.push({ expr, value: v === undefined ? null : v });
    } catch (e) { assertFailures.push({ expr, error: String(e).split('\n')[0] }); }
  }

  const vp = page.viewportSize();
  const facts = await page.evaluate(() => ({
    overflow: document.documentElement.scrollWidth > document.documentElement.clientWidth,
    scrollWidth: document.documentElement.scrollWidth,
    mobileLayout: document.body.classList.contains('mobile-layout'),
    // Dynamic regions (real instants re-formatted in the viewer's zone) as page-coordinate rectangles for diff masks.
    masks: [...document.querySelectorAll('time, .local-time')].map(e => {
      const r = e.getBoundingClientRect();
      return [Math.floor(r.left + window.scrollX) - 2, Math.floor(r.top + window.scrollY) - 2, Math.ceil(r.width) + 4, Math.ceil(r.height) + 4];
    }).filter(m => m[2] > 4 && m[3] > 4),
  }));
  // The probes run before the page is grown for the screenshot so overflow and target sizes read the real viewport.
  const dir = join(outRoot, ua);
  mkdirSync(dir, { recursive: true });
  const file = join(dir, fileName(row.id, ua, variant));
  // A state the window itself holds (an open card or panel, keyboard focus) is captured as the window shows it, before the
  // probes move focus around and before the viewport is grown: growing it would cross a height band, which re-applies the
  // slots and closes the overlay, and a blur would drop the focus ring.
  if (row.viewportShot) await page.screenshot({ path: file, animations: 'disabled', caret: 'hide' });
  // Read-only DOM facts for the owned findings (never changes the page); a row that lists real people stores no names.
  const facts100 = await page.evaluate(factsInPage, { redact: Boolean(row.realData), actionRows: Boolean(row.actionRows), empty: row.state === 'empty' && !row.realData });
  let probeResult = {};
  if (probes) probeResult = await runProbes(page, { ua, noSamples: Boolean(row.noSamples), row, stack: args.includes('--stack') });

  if (!row.viewportShot) {
    await page.evaluate(() => { document.activeElement?.blur?.(); window.scrollTo(0, 0); });
    const docHeight = await page.evaluate(() => Math.ceil(document.documentElement.scrollHeight));
    // Grow to document height: content-visibility:auto leaves off-screen parts unpainted otherwise.
    if (docHeight > vp.height) { await page.setViewportSize({ width: vp.width, height: docHeight }); await page.waitForTimeout(200); }
    await page.screenshot({ path: file, fullPage: true, animations: 'disabled', caret: 'hide' });
  }
  const finalUrl = page.url();
  await page.close();
  return {
    ...rec, width: vp.width, size: `${vp.width}x${vp.height}`, finalUrl, consoleErrors, pageErrors, failedRequests,
    // The board picker has its own layout with no phone twin: the mobile pipeline is still the one that served it.
    // mobileLayout is the DOM fact (body.mobile-layout); expectMobileLayout is what the row should show under the phone UA
    // (the picker layout serves both User-Agents, so its rows expect none).
    mobileLayout: facts.mobileLayout, expectMobileLayout: row.expectMobileLayout !== false,
    overflow: probeResult.overflow ?? facts.overflow, scrollWidth: facts.scrollWidth,
    actionsRun, actionFailures, rateLimited, assertsEvaluated, assertFailures, masks: facts.masks, screenshot: file, rowState: row.state ?? null, realData: Boolean(row.realData), facts: facts100, ...probeResult,
  };
}

const rows = selectRows();
// A row that shows 'today' needs a record on the board's current date: the phase's own refresh script ($QBR/refresh-today.mjs)
// makes one when the day has moved on. A row asking for it without that script is refused rather than captured stale.
if (rows.some(r => r.refreshToday)) {
  const script = join(ROOT, 'refresh-today.mjs');
  if (!existsSync(script)) { console.error(`rows marked refreshToday need ${script}`); process.exit(2); }
  const { execFileSync } = await import('node:child_process');
  execFileSync('node', [script], { stdio: ['ignore', 'inherit', 'inherit'], env: { ...process.env, FIX_PORT: String(port) } });
}
const tasks = [], records = [];
for (const row of rows) {
  if (row.kind === 'error') continue; // error rows are swept one request at a time below
  const resolved = resolvePath(row);
  for (const ua of ['desktop', 'mobile']) {
    const variants = row.widths?.[ua] ?? [];
    if (resolved.skipReason) {
      if (variants.length) records.push({ id: row.id, ua, width: null, role: row.role, board: row.board, scope: row.scope, path: row.path, status: null, skipReason: resolved.skipReason, mobileLayout: null });
      continue;
    }
    for (const v of variants) tasks.push({ row, resolved, ua, variant: v });
  }
}
console.log(`sweep ${pagesSpec} on port ${port}: ${rows.length} rows, ${tasks.length} captures, concurrency ${concurrency}`);
let next = 0, done = 0;
const worker = async () => {
  for (;;) {
    const t = tasks[next++];
    if (!t) return;
    let rec;
    try { rec = await capture(t.row, t.resolved, t.ua, t.variant); }
    catch (e) { rec = { id: t.row.id, ua: t.ua, width: null, variant: t.variant, role: t.row.role, board: t.row.board, scope: t.row.scope, path: t.resolved.path, status: null, navError: String(e).split('\n')[0], mobileLayout: null }; }
    records.push(rec);
    done++;
    if (done % 10 === 0 || done === tasks.length) console.log(`  ${done}/${tasks.length}`);
  }
};
await Promise.all(Array.from({ length: Math.max(1, concurrency) }, worker));
// Error rows run one after the other: a request can move the member's active board, and every row starts from a known one.
for (const row of rows.filter(r => r.kind === 'error')) {
  for (const ua of ['desktop', 'mobile']) {
    try { records.push(...await captureErrorRow({ browser, row, ua, port, outRoot, isBefore })); }
    catch (e) { records.push({ id: row.id, ua, width: null, role: row.role, board: row.board, scope: row.scope, path: row.path, status: null, navError: String(e).split('\n')[0], mobileLayout: null }); }
  }
  console.log(`  error row ${row.id}: done`);
}
for (const c of [...ctxCache.values(), ...ownContexts]) { try { await c.close(); } catch { /* already gone */ } }
await browser.close();

const order = new Map(manifest.rows.map((r, i) => [r.id, i]));
if (merge) {
  try {
    const old = JSON.parse(readFileSync(join(outRoot, 'report.json'), 'utf8'));
    const mine = new Set(records.map(r => r.id));
    records.push(...old.filter(r => !mine.has(r.id)));
  } catch { /* nothing to merge into */ }
}
records.sort((a, b) => (order.get(a.id) - order.get(b.id)) || a.ua.localeCompare(b.ua) || ((a.width ?? 0) - (b.width ?? 0)));
mkdirSync(outRoot, { recursive: true });
writeFileSync(join(outRoot, 'report.json'), JSON.stringify(records, null, 2));
const bad = records.filter(r => !r.skipReason && r.status !== 200);
console.log(`POSTs aborted at the network layer: ${abortedPosts}`);
console.log(`wrote ${join(outRoot, 'report.json')}: ${records.length} records, ${bad.length} not 200`);
for (const b of bad) console.log(`  NOT 200: ${b.id} ${b.ua} status=${b.status} final=${b.finalUrl ? new URL(b.finalUrl).pathname : ''} ${b.navError ?? ''}`);
