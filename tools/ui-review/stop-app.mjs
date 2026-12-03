// Usage: node stop-app.mjs <port> [--root <phase-dir>]   (or QBR=<phase-dir>)
// Stops only an instance this toolset started (pid file written by run-app.mjs): the recorded `dotnet run`
// process and whatever listens on the port when that process is its ancestor. Never touches another listener.
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { join } from 'node:path';

import { ROOT as QBR } from './qbr.mjs';
const port = process.argv[2];
if (!port) { console.error('usage: node stop-app.mjs <port>'); process.exit(2); }
const pidFile = join(QBR, 'logs', `app-${port}.pid`);
if (!existsSync(pidFile)) { console.log(`stop-app: no pid file for port ${port} (not started by this toolset); nothing stopped`); process.exit(0); }
const rootPid = readFileSync(pidFile, 'utf8').split('\n')[0].trim();
const sh = (cmd, args) => { try { return execFileSync(cmd, args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }); } catch { return ''; } };
const listenPid = (sh('ss', ['-ltnpH', `sport = :${port}`]).match(/pid=(\d+)/) ?? [])[1];
const descends = pid => {
  let p = pid;
  while (p && p !== '1' && p !== '0') {
    if (p === rootPid) return true;
    p = sh('ps', ['-o', 'ppid=', '-p', p]).trim();
  }
  return false;
};
const kill = pid => { try { process.kill(Number(pid)); } catch { /* already gone */ } };
if (listenPid && descends(listenPid)) kill(listenPid);
kill(rootPid);
for (let i = 0; i < 20 && sh('ss', ['-ltnH', `sport = :${port}`]).trim(); i++) await new Promise(r => setTimeout(r, 500));
rmSync(pidFile, { force: true });
console.log(`stop-app: port ${port} stopped`);
