// Error rows of the manifest (kind "error"): a request that answers something other than a normal page, recorded without
// following anything the row is not told to follow. Per row, User-Agent and width one record:
//   { id, ua, width, variant, role, board, scope, path, method, status, finalUrl, redirects[], bodyLength, contentType,
//     boardBefore, boardAfter, bannerNext, statuses?, mobileLayout, screenshot, relogin, consoleErrors, pageErrors, rowState }
// Row fields: id, kind 'error', method 'GET'|'POST', path, role ('anon' signs nobody in), board (the board the role has active
// first, chosen through the picker), ua widths, allowPost and `post`:
//   { type: 'forgot-password-x4', email } the forgot-password form submitted four times, the fourth answer recorded
//   { type: 'plain-form', action }        a form with no antiforgery token posted as a document from a page of the app
// A row with `post` loads and posts once per User-Agent and takes every width by resizing the same page, so a rate-limited
// answer is not asked for again. A GET row loads once per width in a context of its own (a request that moves the active
// board must not leak into the next width).
import { devices } from 'playwright';
import { mkdirSync } from 'node:fs';
import { join } from 'node:path';
import { stateFor, BOARD_TZ } from './audit-shoot.mjs';
import { selectBoard, nextPage } from './board-lib.mjs';

const fileName = (id, ua, variant) => {
  const def = variant === 'pixel7' || (ua === 'desktop' && (variant === 1440 || variant === '1440x900'));
  return `${id}${def ? '' : `--w${variant}`}.png`;
};
const sizeOf = v => (typeof v === 'number' ? { width: v } : {});

export async function captureErrorRow({ browser, row, ua, port, outRoot, isBefore }) {
  const variants = row.widths?.[ua] ?? [];
  if (!variants.length) return [];
  const anon = row.role === 'anon';
  const host = row.hosts?.[ua] ?? 'localhost';
  const base = `http://${host}:${port}`;
  const baseLocal = `http://localhost:${port}`;
  const dev = devices['Pixel 7'];
  const dir = join(outRoot, ua);
  mkdirSync(dir, { recursive: true });

  const makeContext = async (variant, refresh = false) => {
    const { width } = sizeOf(variant);
    const opts = ua === 'mobile'
      ? { ...dev, ...(width ? { viewport: { width, height: dev.viewport.height } } : {}) }
      : { viewport: { width: width ?? 1440, height: 900 } };
    const storageState = anon ? undefined : stateFor(row.role, port, { refresh });
    const ctx = await browser.newContext({ ...opts, timezoneId: BOARD_TZ, ...(storageState ? { storageState } : {}) });
    await ctx.route(u => new URL(u).pathname.startsWith('/feeds/calendar/'), r => r.abort());
    return ctx;
  };

  // A signed-in role starts every capture on the board the row names, with no banner pending.
  const prepare = async variant => {
    let ctx = await makeContext(variant);
    let page = await ctx.newPage();
    let relogin = false;
    if (!anon) {
      await page.goto(`${baseLocal}/groups/pick`, { waitUntil: 'load' });
      if (/\/Account\/Login/i.test(new URL(page.url()).pathname)) {
        await ctx.close();
        ctx = await makeContext(variant, true);
        page = await ctx.newPage();
        relogin = true;
      }
      await selectBoard(page, baseLocal, row.board);
      await nextPage(page, baseLocal);
    }
    return { ctx, page, relogin };
  };

  const attach = page => {
    const consoleErrors = [], pageErrors = [];
    page.on('console', m => { if (m.type() === 'error') consoleErrors.push(m.text()); });
    page.on('pageerror', e => pageErrors.push(String(e)));
    page.on('dialog', d => { d.dismiss().catch(() => {}); });
    return { consoleErrors, pageErrors };
  };

  const redirectsOf = response => {
    const list = [];
    for (let r = response?.request().redirectedFrom(); r; r = r.redirectedFrom()) list.unshift(new URL(r.url()).pathname);
    return list;
  };

  const shoot = async (page, variant, fullPage = true) => {
    const file = join(dir, fileName(row.id, ua, variant));
    await page.screenshot({ path: file, fullPage, animations: 'disabled', caret: 'hide' });
    return file;
  };

  const records = [];
  const recordOf = async (page, variant, response, extra, errs) => {
    const vp = page.viewportSize();
    let bodyLength = null;
    try { bodyLength = response ? (await response.body()).length : null; } catch { /* a redirect has no body to read */ }
    const mobileLayout = await page.evaluate(() => document.body?.classList.contains('mobile-layout') ?? null).catch(() => null);
    return {
      id: row.id, ua, width: vp.width, variant, role: row.role, board: row.board, scope: row.scope, path: row.path, method: row.method,
      status: response?.status() ?? null, finalUrl: page.url(), redirects: redirectsOf(response), bodyLength,
      contentType: response?.headers()['content-type'] ?? null, mobileLayout, rowState: row.state ?? null, ...(isBefore ? { before: true } : {}),
      ...extra, consoleErrors: errs.consoleErrors, pageErrors: errs.pageErrors,
    };
  };

  if (!row.post) {
    for (const variant of variants) {
      const { ctx, page, relogin } = await prepare(variant);
      const errs = attach(page);
      let response = null, navError = null;
      try { response = await page.goto(`${base}${row.path}`, { waitUntil: 'load', timeout: 60000 }); await page.waitForTimeout(300); }
      catch (e) { navError = String(e).split('\n')[0]; }
      const boardBefore = row.board;
      const rec = await recordOf(page, variant, response, { relogin, navError, boardBefore }, errs);
      rec.screenshot = await shoot(page, variant);
      if (!anon && !navError) {
        const next = await nextPage(page, baseLocal);
        rec.boardAfter = next.board; rec.bannerNext = next.banner;
      } else { rec.boardAfter = null; rec.bannerNext = null; }
      records.push(rec);
      await ctx.close();
    }
    return records;
  }

  // One load and one set of posts for the User-Agent; every width is the same page resized.
  const { ctx, page, relogin } = await prepare(variants[0]);
  const errs = attach(page);
  const statuses = [];
  const isPost = r => r.request().method() === 'POST';
  let response = null;
  if (row.post.type === 'forgot-password-x4') {
    await page.goto(`${base}/Account/ForgotPassword`, { waitUntil: 'load' });
    for (let i = 0; i < 4; i++) {
      await page.locator('#Email').fill(row.post.email);
      const form = page.locator('form', { has: page.locator('#Email') }).first();
      const waiting = page.waitForResponse(isPost, { timeout: 20000 });
      await form.locator('button[type=submit]').click();
      response = await waiting;
      statuses.push(response.status());
      await page.waitForLoadState('load');
      await page.waitForTimeout(300);
      if (i < 3 && !/\/Account\/ForgotPassword/i.test(new URL(page.url()).pathname)) break;
    }
  } else if (row.post.type === 'plain-form') {
    await page.goto(`${baseLocal}/quests`, { waitUntil: 'load' });
    await page.setContent(`<!doctype html><html><body><form id="plain" method="post" action="${row.post.action}"><button type="submit">Send</button></form></body></html>`);
    const waiting = page.waitForResponse(isPost, { timeout: 20000 });
    await page.evaluate(() => document.getElementById('plain').submit());
    response = await waiting;
    statuses.push(response.status());
    await page.waitForLoadState('load');
    await page.waitForTimeout(300);
  } else throw new Error(`unknown post type ${row.post.type}`);

  let first = true;
  for (const variant of variants) {
    if (!first) {
      const { width } = sizeOf(variant);
      await page.setViewportSize({ width: width ?? dev.viewport.width, height: ua === 'mobile' ? dev.viewport.height : 900 });
      await page.waitForTimeout(200);
    }
    const rec = await recordOf(page, variant, response, { relogin, statuses, boardBefore: row.board }, errs);
    rec.screenshot = await shoot(page, variant);
    rec.boardAfter = null; rec.bannerNext = null;
    records.push(rec);
    first = false;
  }
  // The next page is read once, after the last width, from the same session.
  if (!anon) {
    const next = await nextPage(page, baseLocal);
    for (const r of records) { r.boardAfter = next.board; r.bannerNext = next.banner; }
  }
  await ctx.close();
  return records;
}
