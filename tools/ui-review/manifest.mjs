// Emits $QBR/manifest.json from the phase's row definitions in $QBR/manifest-spec.json: one flat array with a row per page
// or state the phase touches, each with a stable id so BEFORE and every AFTER pair by (id, UA, width).
//
//   node manifest.mjs [--spec manifest-spec.json] [--root <phase-dir>]   (or QBR=<phase-dir>)
//
// manifest-spec.json (see examples/manifest-spec.example.json):
//   {
//     "widthSets": { "W": { "desktop": [1440, 320], "mobile": ["pixel7"] }, ... },   named width sets a row can cite
//     "defaults":  { "widths": "W", "scope": "phase", "state": "rest" },            applied to every row unless it sets them
//     "constants": { "MISSING_ID": 2147483647 },                                    {const:NAME} in a path
//     "rows": [ { "id", "kind"?, "method"?, "path", "role", "board"?, "widths"?, "allowPost"?, "post"?, "hosts"?, "note"?, ...any } ]
//   }
// Row fields:
//   path      a route; {record:KEY} and {board:KEY} become that fixture's id (from $QBR/fixtures.json, records and boards
//             arrays) at generation time, {const:NAME} a constant. A bare {KEY} is left for sweep.mjs to resolve at capture time.
//   role      a credentials.json role key, 'anon' (nobody signed in, error rows) or 'none' (no storage state)
//   board     a fixture board key: written out as the board's display name, with boardId alongside
//   widths    a widthSets name or a literal { desktop: [...], mobile: [...] }
//   allowPost true only for a row whose POST is the point; every other row sends no state-changing request
// Every other field (actions, asserts, afterOnly, realData, expectMobileLayout, ...) is copied as given; see sweep.mjs.
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { ROOT } from './qbr.mjs';

const args = process.argv.slice(2);
const si = args.indexOf('--spec');
const specFile = join(ROOT, si >= 0 ? args[si + 1] : 'manifest-spec.json');
const spec = JSON.parse(readFileSync(specFile, 'utf8'));
let fx = {};
try { fx = JSON.parse(readFileSync(join(ROOT, 'fixtures.json'), 'utf8')); } catch { /* a phase with no fixtures yet */ }
const boards = fx.boards ?? [], records = fx.records ?? [];
const sets = spec.widthSets ?? {};
const defaults = spec.defaults ?? {};
const consts = spec.constants ?? {};

const need = (list, key, what) => {
  const v = list.find(x => x.key === key);
  if (!v) throw new Error(`fixture ${what} ${key} missing from fixtures.json`);
  return v;
};
const widthsOf = w => {
  if (w == null) throw new Error('row has no widths and no default');
  if (typeof w === 'string') { if (!sets[w]) throw new Error(`unknown width set ${w}`); return sets[w]; }
  return w;
};
const pathOf = p => String(p).replace(/\{(record|board|const):([^}]+)\}/g, (_, kind, key) => {
  if (kind === 'const') { if (!(key in consts)) throw new Error(`unknown constant ${key}`); return String(consts[key]); }
  return String(need(kind === 'record' ? records : boards, key, kind).id);
});

const ids = new Set();
const rows = (spec.rows ?? []).map(r => {
  if (!r.id) throw new Error('row without an id');
  if (ids.has(r.id)) throw new Error(`duplicate row id ${r.id}`);
  ids.add(r.id);
  const b = r.board ? need(boards, r.board, 'board') : null;
  const { widths, board, ...rest } = { ...defaults, ...r };
  return {
    ...rest, kind: r.kind ?? defaults.kind ?? 'page', method: r.method ?? 'GET', path: pathOf(r.path),
    board: b?.name ?? null, boardId: b?.id ?? null, widths: widthsOf(widths), allowPost: Boolean(r.allowPost), note: r.note ?? '',
  };
});

writeFileSync(join(ROOT, 'manifest.json'), JSON.stringify(rows, null, 2));
console.log(`manifest.json: ${rows.length} rows (${rows.filter(r => r.allowPost).length} allowPost)`);
