// The phase working folder (outside the repository) every tool reads and writes: gate sheets, screenshots, credentials,
// fixtures and answers live there, never in the checkout.
//
// Resolved from `--root <dir>` on the command line, else the QBR environment variable. Neither set: the tool stops.
// `--root <dir>` is removed from process.argv on import so the tool's own argument parsing never sees it, and QBR is
// set in process.env so child tools (login.mjs started by audit-shoot.mjs, stop-app.mjs started by run-app.mjs) inherit it.
import { existsSync, statSync } from 'node:fs';
import { resolve } from 'node:path';

function resolveRoot() {
  const i = process.argv.indexOf('--root');
  let dir = null;
  if (i >= 0) {
    dir = process.argv[i + 1];
    if (!dir || dir.startsWith('--')) { console.error('--root needs a directory'); process.exit(2); }
    process.argv.splice(i, 2);
  } else if (process.env.QBR) dir = process.env.QBR;
  if (!dir) {
    console.error('No phase working folder: set QBR=<dir> or pass --root <dir> (for example the folder ~/qb-ui-review/phase-<N>).');
    process.exit(2);
  }
  dir = resolve(dir);
  if (!existsSync(dir) || !statSync(dir).isDirectory()) { console.error(`phase working folder ${dir} does not exist`); process.exit(2); }
  process.env.QBR = dir;
  return dir;
}

export const ROOT = resolveRoot();
// Default app port for the AFTER tree; a phase sets its own with QBR_PORT or --port on each tool.
export const DEFAULT_PORT = Number(process.env.QBR_PORT ?? 8350);
