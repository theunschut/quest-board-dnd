// Usage: node stop-app.mjs <port> [--root <phase-dir>]   (or QBR=<phase-dir>)
// Stops only an instance this toolset started (pid file written by run-app.mjs): the recorded `dotnet run`
// process and whatever listens on the port when that process is its ancestor. Never touches another listener.
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readlinkSync, realpathSync, rmSync } from 'node:fs';
import { join } from 'node:path';

import { ROOT as QBR } from './qbr.mjs';
const port = process.argv[2];
if (!port) { console.error('usage: node stop-app.mjs <port>'); process.exit(2); }
const pidFile = join(QBR, 'logs', `app-${port}.pid`);
if (!existsSync(pidFile)) { console.log(`stop-app: no pid file for port ${port} (not started by this toolset); nothing stopped`); process.exit(0); }
const [rootPid, recordedSrc = ''] = readFileSync(pidFile, 'utf8').split('\n').map(l => l.trim());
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
// The recorded number may be stale after a crash or reboot and belong to an unrelated process (or be empty, and
// process.kill(0) would signal the caller's whole process group). Only a positive integer that is still a `dotnet run`
// started from the recorded source tree is ours to stop.
const isOwnRoot = pid => {
  if (!/^[1-9]\d*$/.test(pid)) return false;
  try {
    const argv = readFileSync(`/proc/${pid}/cmdline`, 'utf8').split('\0');
    if (!/(^|\/)dotnet(\.exe)?$/.test(argv[0]) || argv[1] !== 'run') return false;
    return !!recordedSrc && realpathSync(readlinkSync(`/proc/${pid}/cwd`)) === realpathSync(recordedSrc);
  } catch { return false; }
};
if (!isOwnRoot(rootPid)) {
  rmSync(pidFile, { force: true });
  console.log(`stop-app: recorded pid '${rootPid}' for port ${port} is not this toolset's dotnet-run process any more; stale pid file removed, nothing stopped`);
  process.exit(0);
}
if (listenPid && descends(listenPid)) kill(listenPid);
kill(rootPid);
for (let i = 0; i < 20 && sh('ss', ['-ltnH', `sport = :${port}`]).trim(); i++) await new Promise(r => setTimeout(r, 500));
rmSync(pidFile, { force: true });
console.log(`stop-app: port ${port} stopped`);
