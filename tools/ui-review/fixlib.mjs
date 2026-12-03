// Helpers shared by fixtures.mjs (and a phase's own fixture scripts): one browser context per role, scoped submits, id discovery by title.
import { chromium } from 'playwright';
import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { stateFor } from './audit-shoot.mjs';
import { ROOT, DEFAULT_PORT } from './qbr.mjs';
import { BOARD_TZ } from './audit-shoot.mjs';

export const FIX_FILE = join(ROOT, 'fixtures.json');
export const loadFixtures = () => (existsSync(FIX_FILE) ? JSON.parse(readFileSync(FIX_FILE, 'utf8')) : {});
export const saveFixtures = f => writeFileSync(FIX_FILE, JSON.stringify(f, null, 2));

// role may carry a board suffix ("player@campaign"): a context whose active board is that review board.
export async function session(port = DEFAULT_PORT) {
  const browser = await chromium.launch();
  const base = `http://localhost:${port}`;
  const ctxs = {};
  const as = async role => {
    if (!ctxs[role]) {
      ctxs[role] = await browser.newContext({ storageState: stateFor(role, port), viewport: { width: 1440, height: 900 }, timezoneId: BOARD_TZ });
    }
    const page = await ctxs[role].newPage();
    page.on('dialog', d => d.accept());
    return page;
  };
  const goto = async (page, path) => {
    await page.goto(base + path, { waitUntil: 'networkidle' });
    return page;
  };
  // Submit the form that holds `field` (the nav carries a Logout form with its own submit button).
  const submitFormWith = async (page, fieldSelector, buttonSelector = 'button[type=submit]') => {
    const form = page.locator('form', { has: page.locator(fieldSelector) }).first();
    await Promise.all([page.waitForLoadState('networkidle'), form.locator(buttonSelector).first().click()]);
    await page.waitForTimeout(300);
  };
  return { browser, base, as, goto, submitFormWith, close: () => browser.close() };
}

// Finds the link href (matching hrefRe) whose surrounding card/row mentions `title`; returns the captured id.
export async function idByTitle(page, hrefRe, title) {
  return page.evaluate(({ re, title }) => {
    const rx = new RegExp(re);
    for (const a of document.querySelectorAll('a[href]')) {
      const m = rx.exec(a.getAttribute('href'));
      if (!m) continue;
      let el = a;
      for (let i = 0; i < 6 && el; i++, el = el.parentElement) {
        if (el.textContent.includes(title)) {
          // Stop at the first ancestor that mentions the title, but only if it mentions no other id link.
          const links = [...el.querySelectorAll('a[href]'), ...(el.matches('a[href]') ? [el] : [])].filter(x => rx.test(x.getAttribute('href')));
          const ids = new Set(links.map(x => rx.exec(x.getAttribute('href'))[1]));
          if (ids.size === 1) return m[1];
          break;
        }
      }
    }
    return null;
  }, { re: hrefRe.source, title });
}

export const fmtLocal = d => {
  const p = n => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
};
export const fmtDate = d => fmtLocal(d).slice(0, 10);

// Markdown fields are EasyMDE editors: set the content through the live editor the page stashed on the textarea.
export const fillMd = (page, selector, text) =>
  page.evaluate(([sel, t]) => { const ta = document.querySelector(sel); if (ta.easyMDE) ta.easyMDE.value(t); else ta.value = t; }, [selector, text]);
