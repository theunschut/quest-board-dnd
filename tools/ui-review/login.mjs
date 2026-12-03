// Usage: node login.mjs <role> [--port N] [--board <name>] [--root <phase-dir>]   (or QBR=<phase-dir>)
// Signs in as the review account for <role> ($QBR/credentials.json: { board?, accounts: [{ role, email, password, board? }] }), picks the review board on /groups/pick
// and saves Playwright storageState to state/<port>/<role>.json.
// --board <name> picks another board by its display name and saves to state/<port>/<role>@<board-key>.json.
// One state serves both User-Agents, but not other ports: the auth cookie is protected with a key ring
// scoped to the app's content root, so each source tree needs its own state.
import { chromium } from 'playwright';
import { readFileSync, mkdirSync, chmodSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

import { ROOT, DEFAULT_PORT } from './qbr.mjs';

export { ROOT };
const boardKey = board => String(board).toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
// Default board states live at state/<port>/<role>.json; another board at state/<port>/<role>@<board-key>.json.
export const stateFile = (role, port = DEFAULT_PORT, board = '') => {
  const name = board ? `${role}@${boardKey(board)}` : role;
  return join(ROOT, 'state', String(port), `${name}.json`);
};
const boardName = (creds, board, acct) => board || acct?.board || creds.board;

export async function login(role, port = DEFAULT_PORT, board = '') {
  const creds = JSON.parse(readFileSync(join(ROOT, 'credentials.json'), 'utf8'));
  const acct = creds.accounts.find(a => a.role === role);
  if (!acct) throw new Error(`no credentials for role "${role}"`);
  const base = `http://localhost:${port}`;
  const browser = await chromium.launch();
  try {
    const context = await browser.newContext();
    const page = await context.newPage();
    await page.goto(`${base}/Account/Login`);
    await page.fill('#Email', acct.email);
    await page.fill('#Password', acct.password);
    // Scope the submit to the form holding the password field: the nav carries a Logout form.
    await Promise.all([
      page.waitForLoadState('networkidle'),
      page.locator('form', { has: page.locator('#Password') }).locator('button[type=submit]').click(),
    ]);
    if (page.url().includes('/Account/Login')) throw new Error(`login failed for role "${role}"`);
    // Active board: pick it on /groups/pick when the app did not already route past the picker.
    const wanted = boardName(creds, board, acct);
    if (wanted) await page.goto(`${base}/groups/pick`);
    // Click the element whose text is the board name: works for today's clickable card and a later submit-button row.
    // An account with no board (the platform account) skips the picker, which would list real boards.
    const target = wanted ? page.getByText(wanted, { exact: true }).locator('visible=true') : null;
    if (target && await target.count() > 0) {
      await Promise.all([page.waitForLoadState('networkidle'), target.first().click()]);
    }
    const file = stateFile(role, port, board);
    mkdirSync(dirname(file), { recursive: true });
    await context.storageState({ path: file });
    chmodSync(file, 0o600);
    return file;
  } finally {
    await browser.close();
  }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const args = process.argv.slice(2);
  const role = args.find(a => !a.startsWith('--'));
  const pi = args.indexOf('--port');
  const port = pi >= 0 ? Number(args[pi + 1]) : DEFAULT_PORT;
  const bi = args.indexOf('--board');
  const board = bi >= 0 ? args[bi + 1] : '';
  if (!role) { console.error('Usage: node login.mjs <role> [--port N] [--board <name>]'); process.exit(2); }
  const file = await login(role, port, board);
  console.log(`state saved: ${file}`);
}
