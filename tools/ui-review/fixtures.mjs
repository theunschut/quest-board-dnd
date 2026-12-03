// Record fixtures (shop items, contacts, quests) for a phase's review boards, and the --check re-read. Everything goes
// through the app's own forms as the phase's review accounts (normal form posts with antiforgery; no SQL). Fantasy names only.
//
//   node fixtures.mjs --records [--only key,key,...] [--port N] [--spec fixtures-spec.json]   create the records (idempotent by title)
//   node fixtures.mjs --check [--port N] [--spec fixtures-spec.json]                          re-read every fixture under both User-Agents
//   (plus --root <phase-dir>, or QBR=<phase-dir>)
//
// Boards, accounts and memberships are not made here: the phase registers them first (through the app's own forms) and
// writes $QBR/credentials.json (secrets, never in a package) and the boards array of $QBR/fixtures.json
// ([{ key, name, id }]). This tool adds to $QBR/fixtures.json (no secrets): records[], integrationOnly[], lastCheck.
//
// The phase data lives in $QBR/fixtures-spec.json (see examples/fixtures-spec.example.json):
//   {
//     "roles":   ["p104player", ...],                       every role --check signs in as
//     "records": [ { "key", "kind": "shop item"|"contact"|"quest", "by": role, "boardKey", "note"?,
//                    "want"?: state the record must end in ("Draft", "Published", "open", "finalized", ...),
//                    "finalize"?: true (quests: finalize on the first proposed date),
//                    "spec": { ...the form values, see below } } ],
//     "checks":  [ { "role", "boardKey"?, "path", "contains"?: [ref], "lacks"?: [ref], "notUrl"?: "substring", "label"? } ],
//     "integrationOnly": [ { "state", "reason" } ]           states no form can reach, recorded with the reason, never forced
//   }
//   spec for a shop item: { name, type, rarity, price, quantity?, description, availableFrom?: date }
//   spec for a contact:   { name, town, description }
//   spec for a quest:     { title, description, oneShot, dates?: [date], cr?, players? }
//   a date is { "days": n, "hour"?: h } from today in the board's zone
//   a ref in contains/lacks is { "record": key } (its title), { "board": key } (its name) or a literal string
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { devices, chromium } from 'playwright';
import { session, loadFixtures, saveFixtures, idByTitle, fmtLocal, fillMd } from './fixlib.mjs';
import { stateFor, BOARD_TZ } from './audit-shoot.mjs';
import { ROOT, DEFAULT_PORT } from './qbr.mjs';

const args = process.argv.slice(2);
const flag = n => { const i = args.indexOf(n); return i >= 0 ? args[i + 1] : null; };
const PORT = Number(flag('--port') ?? process.env.FIX_PORT ?? DEFAULT_PORT);
const BASE = `http://localhost:${PORT}`;
const ONLY = flag('--only') ? new Set(flag('--only').split(',')) : null;
const want = key => !ONLY || ONLY.has(key);
const SPEC = JSON.parse(readFileSync(join(ROOT, flag('--spec') ?? 'fixtures-spec.json'), 'utf8'));
const fx = loadFixtures();
for (const k of ['boards', 'accounts', 'records', 'integrationOnly']) fx[k] ??= [];
const log = m => console.log(`  ${m}`);
const save = () => saveFixtures(fx);
const boardByKey = k => fx.boards.find(b => b.key === k);
const day = (n, h = 19) => { const d = new Date(); return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n, h, 0); };
const dateOf = d => (d && typeof d === 'object' ? day(d.days ?? 0, d.hour ?? 19) : d);

let s;
const asPage = async role => s.as(role);

const rec = r => {
  r.status ??= r.state;
  const i = fx.records.findIndex(x => x.key === r.key);
  if (i >= 0) fx.records[i] = { ...fx.records[i], ...r, created: fx.records[i].created || r.created }; else fx.records.push(r);
  save();
  console.log(`fixture record ${r.key} = ${r.id} board=${r.board} state=${r.state}`);
};

// ---- shop items (ShopManagement > Create as a Dungeon Master)
const STATUS_WORDS = { 'Pending Review': 'Draft', Available: 'Published', Archived: 'Archived', Denied: 'Denied' };
async function itemRow(role, name) {
  const page = await asPage(role);
  await s.goto(page, '/ShopManagement');
  const found = await page.evaluate(n => {
    for (const tr of document.querySelectorAll('tbody tr')) {
      if (tr.querySelector('.mgmt-name')?.textContent.trim() !== n) continue;
      const id = tr.querySelector('a[href^="/Shop/Details/"]')?.getAttribute('href').match(/(\d+)$/)?.[1] ?? null;
      return { id, badges: [...tr.querySelectorAll('td .badge')].map(b => b.textContent.trim()) };
    }
    return null;
  }, name);
  await page.close();
  return found;
}
const statusOf = row => {
  for (const b of row.badges) for (const [word, st] of Object.entries(STATUS_WORDS)) if (b.includes(word)) return st;
  return 'Unknown';
};

async function createItem(role, spec) {
  const existing = await itemRow(role, spec.name);
  if (existing) { log(`item "${spec.name}": already present (${existing.id}), not recreated`); return { ...existing, created: false }; }
  const page = await asPage(role);
  await s.goto(page, '/ShopManagement/Create');
  await page.fill('#Name', spec.name);
  await page.selectOption('#Type', spec.type);
  await fillMd(page, 'textarea[name=Description]', spec.description);
  await page.selectOption('#Rarity', spec.rarity);
  await page.fill('#Quantity', String(spec.quantity ?? 1));
  await page.fill('#Price', String(spec.price));
  if (spec.availableFrom) {
    await page.check('#enableAvailabilityWindow');
    await page.fill('#AvailableFrom', fmtLocal(dateOf(spec.availableFrom)));
  }
  await s.submitFormWith(page, '#Name');
  const ok = new URL(page.url()).pathname.toLowerCase() === '/shopmanagement';
  await page.close();
  if (!ok) throw new Error(`item "${spec.name}" was not created`);
  const row = await itemRow(role, spec.name);
  if (!row) throw new Error(`item "${spec.name}" created but not found`);
  log(`item "${spec.name}": created through ShopManagement > Create (${row.id})`);
  return { ...row, created: true };
}

// ---- contact (Contacts > Create as a Dungeon Master)
async function contactId(role, title) {
  const page = await asPage(role);
  await s.goto(page, '/Contacts');
  const id = await idByTitle(page, /\/Contacts\/Details\/(\d+)/, title);
  await page.close();
  return id;
}
async function createContact(role, name, town, description) {
  const existing = await contactId(role, name);
  if (existing) { log(`contact "${name}": already present (${existing}), not recreated`); return { id: existing, created: false }; }
  const page = await asPage(role);
  await s.goto(page, '/Contacts/Create');
  await page.fill('input[name=Name]', name);
  await page.fill('input[name=TownCity]', town);
  await fillMd(page, 'textarea[name=Description]', description);
  await s.submitFormWith(page, 'input[name=Name]');
  const path = new URL(page.url()).pathname;
  await page.close();
  if (/\/Create/i.test(path)) throw new Error(`contact "${name}" was not created`);
  const id = await contactId(role, name);
  if (!id) throw new Error(`contact "${name}" created but not found`);
  log(`contact "${name}": created through Contacts > Create (${id})`);
  return { id, created: true };
}

// ---- quests (Quest > Create and Manage)
async function listedId(role, title) {
  for (const path of ['/quests', '/QuestLog']) {
    const page = await asPage(role);
    await s.goto(page, path);
    const id = await idByTitle(page, /\/Quest(?:Log)?\/(?:Details|Manage)\/(\d+)/, title);
    await page.close();
    if (id) return id;
  }
  return null;
}
async function createQuest(role, title, description, { oneShot, dates = [], cr = 4, players = 5 }) {
  const existing = await listedId(role, title);
  if (existing) { log(`quest "${title}": already present (${existing}), not recreated`); return { id: existing, created: false }; }
  const page = await asPage(role);
  await s.goto(page, '/Quest/Create');
  await page.fill('input[name=Title]', title);
  await fillMd(page, 'textarea[name=Description]', description);
  const hasOneShotFields = (await page.locator('input[name=ChallengeRating]').count()) > 0;
  if (hasOneShotFields !== oneShot) throw new Error(`quest form on the wrong board type for "${title}"`);
  if (oneShot) {
    await page.fill('input[name=ChallengeRating]', String(cr));
    await page.fill('input[name=TotalPlayerCount]', String(players));
    for (let i = 0; i < dates.length; i++) {
      if (await page.locator(`input[name="ProposedDates[${i}]"]`).count() === 0) await page.click('button:has-text("Add Another Date Option")');
      await page.fill(`input[name="ProposedDates[${i}]"]`, fmtLocal(dateOf(dates[i])));
    }
  }
  await s.submitFormWith(page, 'input[name=Title]');
  const ok = new URL(page.url()).pathname === '/quests';
  await page.close();
  if (!ok) throw new Error(`quest "${title}" was not created`);
  const id = await listedId(role, title);
  if (!id) throw new Error(`quest "${title}" created but not found`);
  log(`quest "${title}": created through Quest > Create (${id})`);
  return { id, created: true };
}
async function finalize(role, id) {
  const page = await asPage(role);
  await s.goto(page, `/Quest/Manage/${id}`);
  if (!(await page.locator('input[name=SelectedDateId]').count())) { await page.close(); return 'already-finalized'; }
  await page.locator('input[name=SelectedDateId]').first().check({ force: true });
  await s.submitFormWith(page, 'input[name=SelectedDateId]');
  const landed = new URL(page.url()).pathname;
  await page.close();
  return landed;
}
async function questStatus(role, id) {
  const page = await asPage(role);
  await s.goto(page, `/Quest/Manage/${id}`);
  const t = await page.evaluate(() => document.body.innerText);
  const hasFinalize = (await page.locator('input[name=SelectedDateId]').count()) > 0;
  const hasOpenQuest = (await page.locator('button:has-text("Open Quest")').count()) > 0;
  const hasClose = (await page.locator('button:has-text("Close Quest")').count()) > 0;
  const hasReopen = (await page.locator('button:has-text("Reopen Quest")').count()) > 0;
  await page.close();
  if (hasReopen) return 'closed';
  if (hasOpenQuest) return 'finalized';
  if (hasFinalize || hasClose) return 'open';
  return /finalized/i.test(t) ? 'finalized' : 'unknown';
}

async function stepRecords() {
  for (const it of SPEC.records ?? []) {
    if (!want(it.key)) continue;
    const board = boardByKey(it.boardKey);
    if (!board) throw new Error(`board ${it.boardKey} not recorded in fixtures.json: register the boards first`);
    const sp = it.spec ?? {};
    const base = { key: it.key, kind: it.kind, board: board.name, boardKey: it.boardKey, by: it.by, ...(it.note ? { note: it.note } : {}) };
    if (it.kind === 'shop item') {
      const r = await createItem(it.by, sp);
      const state = statusOf(await itemRow(it.by, sp.name));
      if (it.want && state !== it.want) throw new Error(`item "${sp.name}" is ${state}, wanted ${it.want}`);
      rec({ ...base, title: sp.name, id: Number(r.id), state, created: r.created });
    } else if (it.kind === 'contact') {
      const c = await createContact(it.by, sp.name, sp.town, sp.description);
      rec({ ...base, title: sp.name, id: Number(c.id), state: it.want ?? 'created', created: c.created });
    } else if (it.kind === 'quest') {
      const q = await createQuest(it.by, sp.title, sp.description, sp);
      if (it.finalize) log(`quest "${sp.title}": finalize ended on ${await finalize(it.by, q.id)}`);
      rec({ ...base, title: sp.title, id: Number(q.id), state: await questStatus(it.by, q.id), created: q.created });
    } else throw new Error(`unknown record kind ${it.kind} (${it.key})`);
  }
  if (!ONLY) {
    for (const it of SPEC.records ?? []) {
      if (!it.want || it.kind === 'shop item') continue;
      const got = fx.records.find(x => x.key === it.key)?.state;
      if (got !== it.want) throw new Error(`record ${it.key} is ${got}, wanted ${it.want}`);
    }
    // States the forms cannot reach are recorded with the reason, never forced by SQL.
    const have = new Set(fx.integrationOnly.map(x => x.state));
    for (const e of SPEC.integrationOnly ?? []) if (!have.has(e.state)) fx.integrationOnly.push(e);
    save();
  }
}

// ---- --check: every fixture re-read under both User-Agents
async function check() {
  console.log('check');
  const problems = [];
  const bad = m => { problems.push(m); console.log(`  FAIL ${m}`); };
  const ok = m => console.log(`  ok   ${m}`);
  const browser = await chromium.launch();
  const mk = async (role, ua, board = '') => {
    const common = { storageState: stateFor(role, PORT, { board }), timezoneId: BOARD_TZ };
    const ctx = ua === 'mobile' ? await browser.newContext({ ...devices['Pixel 7'], ...common }) : await browser.newContext({ ...common, viewport: { width: 1440, height: 900 } });
    await ctx.route(u => new URL(u).pathname.startsWith('/feeds/calendar/'), r => r.abort());
    return ctx;
  };
  const read = async (ctx, path) => {
    const p = await ctx.newPage();
    p.on('dialog', d => d.dismiss().catch(() => {}));
    const r = await p.goto(BASE + path, { waitUntil: 'networkidle' });
    const out = { status: r.status(), url: p.url(), text: await p.evaluate(() => document.body.innerText) };
    await p.close();
    return out;
  };
  const refText = ref => {
    if (typeof ref === 'string') return ref;
    if (ref.record) return fx.records.find(x => x.key === ref.record)?.title;
    if (ref.board) return boardByKey(ref.board)?.name;
    return undefined;
  };

  for (const ua of ['desktop', 'mobile']) {
    for (const role of SPEC.roles ?? []) {
      const ctx = await mk(role, ua);
      const r = await read(ctx, '/quests');
      r.status === 200 && !r.url.includes('/Account/Login') ? ok(`${ua} ${role} signed in`) : bad(`${ua} ${role} not signed in`);
      await ctx.close();
    }
    // each record opens for its creator on its own board
    for (const rc of fx.records) {
      const board = boardByKey(rc.boardKey);
      const ctxR = await mk(rc.by, ua, board?.name ?? '');
      const path = rc.kind === 'shop item' ? `/Shop/Details/${rc.id}` : rc.kind === 'contact' ? `/Contacts/Details/${rc.id}` : `/Quest/Manage/${rc.id}`;
      const rr = await read(ctxR, path);
      rr.status === 200 && rr.text.includes(rc.title) ? ok(`${ua} ${rc.key} opens for ${rc.by}`) : bad(`${ua} ${rc.key} did not open for ${rc.by} (${rr.status})`);
      await ctxR.close();
    }
    // the phase's own visibility checks (a Draft item absent from a member's list, a picker listing two boards, ...)
    for (const c of SPEC.checks ?? []) {
      const ctx = await mk(c.role, ua, c.boardKey ? boardByKey(c.boardKey)?.name ?? '' : '');
      const r = await read(ctx, c.path);
      const label = c.label ?? `${c.role} ${c.path}`;
      for (const ref of c.contains ?? []) {
        const t = refText(ref);
        t && r.text.includes(t) ? ok(`${ua} ${label}: shows ${JSON.stringify(ref)}`) : bad(`${ua} ${label}: missing ${JSON.stringify(ref)}`);
      }
      for (const ref of c.lacks ?? []) {
        const t = refText(ref);
        t && !r.text.includes(t) ? ok(`${ua} ${label}: no ${JSON.stringify(ref)}`) : bad(`${ua} ${label}: shows ${JSON.stringify(ref)}${t ? '' : ' (unresolved)'}`);
      }
      if (c.notUrl) !r.url.includes(c.notUrl) ? ok(`${ua} ${label}: not routed to ${c.notUrl}`) : bad(`${ua} ${label}: landed on ${c.notUrl}`);
      await ctx.close();
    }
  }
  await browser.close();
  fx.lastCheck = { at: new Date().toISOString(), problems: problems.length };
  save();
  if (problems.length) { console.log(`check FAILED: ${problems.length} problem(s)`); process.exit(1); }
  console.log('check passed under both User-Agents');
}

if (args.includes('--check')) {
  await check();
} else if (args.includes('--records')) {
  s = await session(PORT);
  try { await stepRecords(); } finally { await s.close(); }
} else {
  console.error('Usage: node fixtures.mjs --records [--only key,...] | --check [--port N] [--spec file] [--root <phase-dir>]');
  process.exit(2);
}
