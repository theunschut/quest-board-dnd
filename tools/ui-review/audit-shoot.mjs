// Playwright capture wrapper for a UI phase audit (the phase folder comes from QBR or --root, see qbr.mjs).
//
// Usage:
//   node audit-shoot.mjs --routes <json file | /path[,/path...] | http(s)/file URL> --ua desktop|mobile
//        --role <player|dm|admin|superadmin|none|anon> --out <dir> [--width N] [--port N]
//
// - desktop: 1440x900 (or --width N); mobile: devices['Pixel 7'] (412 wide, Android UA, isMobile, hasTouch).
//   A mobile pass at another width (390 reflow check) keeps the same UA, isMobile and hasTouch.
//   Viewport resizing alone renders the desktop views: MobileDetectionMiddleware keys on the User-Agent.
// - --port (default QBR_PORT, else 8350) sets the base URL for relative paths; absolute URLs are used as given.
// - --role none (alias anon) loads no storage state (static pages and anonymous error responses).
// - Routes JSON: ["/", "/Quest"] or [{ "path": "/Quest", "name": "quest-index" }].
// - Output: one PNG per route plus report.json (array) in --out.
//
// Exports stateFor(role, port, { board }) for the sweep and gate tools: returns the role's storage state file for that
// port, running login.mjs once when the file is missing.
import { chromium, devices } from 'playwright';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { stateFile } from './login.mjs';
import { DEFAULT_PORT } from './qbr.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
// BoardClock's code default (TimeZoneOptions.BoardTimeZoneId); fixed so local-time hydration is deterministic.
export const BOARD_TZ = 'Europe/Amsterdam';

function runLogin(role, port, board) {
  execFileSync('node', [join(HERE, 'login.mjs'), role, '--port', String(port), ...(board ? ['--board', board] : [])], { stdio: ['ignore', 'ignore', 'inherit'] });
}

// A role can carry a board suffix ("player@campaign"): the state of that role signed in with that board active.
export function stateFor(role, port = DEFAULT_PORT, opts = {}) {
  if (role === 'none' || role === 'anon') return undefined;
  const { refresh = false, board: optBoard = '' } = typeof opts === 'string' ? { board: opts } : opts;
  let board = optBoard;
  if (!board && role.includes('@')) [role, board] = role.split('@');
  const file = stateFile(role, port, board);
  if (refresh || !existsSync(file)) runLogin(role, port, board);
  return file;
}

// Reset tokens never reach a report: every token query value in a recorded URL becomes REDACTED.
export const redact = u => String(u).replace(/([?&]token=)[^&#\s]*/gi, '$1REDACTED');

const slug = s => s.replace(/^[a-z]+:\/\/[^/]+/i, '').replace(/[?#].*$/, '').replace(/[^a-zA-Z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 80) || 'home';

function loadRoutes(spec) {
  if (/^[a-z][a-z0-9+.-]*:\/\//i.test(spec) || spec.startsWith('/')) {
    if (!(spec.startsWith('/') && existsSync(spec) && spec.endsWith('.json'))) return spec.split(',').filter(Boolean).map(path => ({ path }));
  }
  const raw = JSON.parse(readFileSync(spec, 'utf8'));
  return raw.map(r => (typeof r === 'string' ? { path: r } : r));
}

// capture({ routes, ua, role, out, width, port, probes, noShot, noSamples })
//   routes: [{ path, name?, role? (per-route override), noSamples? }]
//   probes: run the rendered-page probes (probes.mjs) and add contrastFailures / interactive / imgNoAlt / focus
//   noShot: measure only (overflow reflow checks); skips the screenshot and the viewport growth
export async function capture({ routes, ua, role, out, width, port = DEFAULT_PORT, probes = false, noShot = false, noSamples = false }) {
  const base = `http://localhost:${port}`;
  mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  const mobile = ua === 'mobile';
  const contexts = new Map();
  const makeContext = async (r, refresh) => {
    const storageState = stateFor(r, port, { refresh });
    const opts = mobile
      ? { ...devices['Pixel 7'], ...(width ? { viewport: { width, height: devices['Pixel 7'].viewport.height } } : {}) }
      : { viewport: { width: width ?? 1440, height: 900 } };
    const c = await browser.newContext({ ...opts, timezoneId: BOARD_TZ, ...(storageState ? { storageState } : {}) });
    // Calendar subscription addresses are secrets: never request them.
    await c.route(u => new URL(u).pathname.startsWith('/feeds/calendar/'), r => r.abort());
    return c;
  };
  const ctxFor = async (r, refresh = false) => {
    if (refresh && contexts.has(r)) { await contexts.get(r).close(); contexts.delete(r); }
    if (!contexts.has(r)) contexts.set(r, await makeContext(r, refresh));
    return contexts.get(r);
  };
  const report = [];

  const visit = async (target, name, ctx, r, route) => {
    const page = await ctx.newPage();
    const consoleErrors = [], pageErrors = [], failedRequests = [], requests = [], dialogs = [];
    // Native dialogs are dismissed and only their type is recorded, never the message text.
    page.on('dialog', d => { dialogs.push({ dialog: true, type: d.type() }); d.dismiss().catch(() => {}); });
    page.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') consoleErrors.push(redact(`${m.type()}: ${m.text()}`)); });
    page.on('pageerror', e => pageErrors.push(redact(String(e))));
    page.on('request', q => requests.push(redact(q.url())));
    page.on('requestfailed', q => failedRequests.push(`${redact(q.url())} ${q.failure()?.errorText ?? ''}`));
    // A 4xx/5xx subresource is a failed request for the audit even though the browser reports no network error.
    page.on('response', q => { if (q.status() >= 400 && q.request().resourceType() !== 'document') failedRequests.push(`${redact(q.url())} HTTP ${q.status()}`); });
    let response = null, navError = null;
    try {
      response = await page.goto(target, { waitUntil: 'networkidle', timeout: 60000 });
      await page.evaluate(() => document.fonts.ready);
      await page.waitForTimeout(200);
    } catch (e) { navError = redact(String(e)).split('\n')[0]; }
    // Length of the response body as received: a bare error response is visible as 0.
    let bodyLength = null;
    if (response) { try { bodyLength = (await response.body()).length; } catch { bodyLength = null; } }
    const vp = page.viewportSize();
    let file = null;
    if (!navError && !noShot) {
      const docHeight = await page.evaluate(() => Math.ceil(document.documentElement.scrollHeight));
      // Grow to document height: content-visibility:auto leaves off-screen parts unpainted otherwise.
      if (docHeight > vp.height) {
        await page.setViewportSize({ width: vp.width, height: docHeight });
        await page.waitForTimeout(200);
      }
      file = join(out, `${name}.png`);
      await page.screenshot({ path: file, fullPage: true, animations: 'disabled', caret: 'hide' });
    }
    const facts = navError ? { overflow: null, mobileLayout: null, masks: [], scrollWidth: null } : await page.evaluate(() => ({
      overflow: document.documentElement.scrollWidth > document.documentElement.clientWidth,
      scrollWidth: document.documentElement.scrollWidth,
      mobileLayout: document.body.classList.contains('mobile-layout'),
      // Dynamic regions (real instants re-formatted in the viewer's zone) as page-coordinate rectangles for diff masks.
      masks: [...document.querySelectorAll('time, .local-time')].map(e => {
        const r = e.getBoundingClientRect();
        return [Math.floor(r.left + window.scrollX) - 2, Math.floor(r.top + window.scrollY) - 2, Math.ceil(r.width) + 4, Math.ceil(r.height) + 4];
      }).filter(m => m[2] > 4 && m[3] > 4),
    }));
    let probeResult = {};
    if (probes && !navError) {
      // The probes module arrives in a later plan; until it exists --probes is a no-op.
      if (existsSync(join(HERE, 'probes.mjs'))) {
        const { runProbes } = await import('./probes.mjs');
        probeResult = await runProbes(page, { ua, outDir: out, id: name, noSamples: noSamples || route.noSamples });
      }
    }
    const finalUrl = redact(page.url());
    await page.close();
    return {
      url: redact(target), finalUrl, dialogs, status: response?.status() ?? null, ua, role: r, viewport: vp, navError,
      consoleErrors, pageErrors, failedRequests, requests, overflow: facts.overflow, scrollWidth: facts.scrollWidth,
      mobileLayout: facts.mobileLayout, bodyLength, masks: facts.masks, screenshot: file, ...probeResult,
    };
  };

  for (const route of routes) {
    const r = route.role ?? role;
    const target = /^[a-z][a-z0-9+.-]*:\/\//i.test(route.path) ? route.path : `${base}${route.path}`;
    const name = route.name ?? slug(route.path);
    let ctx = await ctxFor(r);
    let rec = await visit(target, name, ctx, r, route);
    const wantsAuth = r !== 'none' && r !== 'anon' && !/\/Account\/Login/i.test(route.path);
    if (wantsAuth && rec.finalUrl && /\/Account\/Login/i.test(new URL(rec.finalUrl).pathname)) {
      // Stale or rejected session: sign in again once, then retry the route.
      ctx = await ctxFor(r, true);
      rec = await visit(target, name, ctx, r, route);
      rec.relogin = true;
    }
    rec.name = name;
    report.push(rec);
  }
  for (const c of contexts.values()) await c.close();
  await browser.close();
  writeFileSync(join(out, 'report.json'), JSON.stringify(report, null, 2));
  return report;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const args = process.argv.slice(2);
  const opt = (n, d) => { const i = args.indexOf(`--${n}`); return i >= 0 ? args[i + 1] : d; };
  const routesSpec = opt('routes'), ua = opt('ua'), role = opt('role', 'none'), out = opt('out');
  if (!routesSpec || !['desktop', 'mobile'].includes(ua) || !out) {
    console.error('Usage: node audit-shoot.mjs --routes <json|path|url> --ua desktop|mobile --role <role|none> --out <dir> [--width N] [--port N]');
    process.exit(2);
  }
  const report = await capture({
    routes: loadRoutes(routesSpec), ua, role, out: resolve(out),
    width: opt('width') ? Number(opt('width')) : undefined, port: Number(opt('port', DEFAULT_PORT)),
    probes: args.includes('--probes'), noShot: args.includes('--no-shot'), noSamples: args.includes('--no-samples'),
  });
  for (const r of report) {
    console.log(`${r.status} ${r.ua} mobileLayout=${r.mobileLayout} overflow=${r.overflow} errors=${r.consoleErrors.length + r.pageErrors.length + r.failedRequests.length} ${new URL(r.finalUrl).pathname}`);
  }
}
