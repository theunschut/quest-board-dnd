// Usage: node run-app.mjs <src-dir> <port> [--restart] [--env KEY=VALUE ...] [--root <phase-dir>]   (or QBR=<phase-dir>)
// Starts QuestBoard.Service from <src-dir> on <port> (Development, no launch profile), logging to
// $QBR/logs/app-<port>.log with the pid in app-<port>.pid, and waits up to 180s for /health 200.
// With a listener on the port, the first matching outcome wins:
//  1. this tool started it and --restart was given: stop it and start anew from <src-dir>
//  2. it serves <src-dir> and no --restart: exit 0, nothing started
//  3. this tool started it but it serves a different tree, no --restart: print port/expected/actual, exit 1
//  4. this tool did not start it: print port/expected/actual, exit 1 (never stopped, with or without --restart)
// Email can never leave the machine: every start forces EmailSettings__SuppressSending=true and SMTP 127.0.0.1:1025
// (the qb-mailpit sink) after any --env pairs; an --env pair that turns suppression off or names another SMTP host is
// refused (key names compared case-insensitively, and no differently cased twin is passed on), and the listener's /proc
// environment is verified once /health answers. Note: the started app also runs its background-job server against the
// configured database, so a queued job from the shared database can be picked up by a review instance; with suppression
// on it is marked done without sending anything.
// The pid file records the dotnet-run pid on line 1 and the absolute source tree on line 2.
import { execFileSync, spawn } from 'node:child_process';
import { existsSync, mkdirSync, openSync, readFileSync, readlinkSync, realpathSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { ROOT as QBR } from './qbr.mjs';
const argv = process.argv.slice(2);
const restart = argv.includes('--restart');
const envPairs = [];
const pos = [];
for (let i = 0; i < argv.length; i++) {
  if (argv[i] === '--env') envPairs.push(argv[++i]);
  else if (!argv[i].startsWith('--')) pos.push(argv[i]);
}
const [srcIn, portIn] = pos;
const pairKey = p => String(p).slice(0, String(p).indexOf('=')), pairVal = p => String(p).slice(String(p).indexOf('=') + 1);
// Environment variable names are case-insensitive to ASP.NET Core configuration, so every key test is too.
const EMAIL_KEY = /^emailsettings(?:__|:)(suppresssending|smtpserver|smtpport)$/i;
const emailKey = p => (pairKey(p).match(EMAIL_KEY)?.[1] ?? '').toLowerCase();
for (const p of envPairs) {
  if (!String(p).includes('=')) { console.error(`run-app: malformed --env pair "${p}"`); process.exit(2); }
  if (emailKey(p) === 'suppresssending' && pairVal(p).toLowerCase() !== 'true') {
    console.error('run-app: refusing --env EmailSettings__SuppressSending=false (email suppression is always forced on)'); process.exit(1);
  }
  if (emailKey(p) === 'smtpserver' && pairVal(p) !== '127.0.0.1') {
    console.error('run-app: refusing an SMTP host other than 127.0.0.1'); process.exit(1);
  }
  if (emailKey(p) === 'smtpport' && pairVal(p) !== '1025') {
    console.error('run-app: refusing an SMTP port other than 1025'); process.exit(1);
  }
}
const FORCED_EMAIL = { EmailSettings__SuppressSending: 'true', EmailSettings__SmtpServer: '127.0.0.1', EmailSettings__SmtpPort: '1025' };
if (!srcIn || !portIn) { console.error('usage: node run-app.mjs <src-dir> <port> [--restart] [--env KEY=VALUE ...]'); process.exit(2); }
const port = Number(portIn);
let SRC;
try { SRC = realpathSync(srcIn); } catch { console.error(`run-app: source directory ${srcIn} not found`); process.exit(1); }
const logs = join(QBR, 'logs');
mkdirSync(logs, { recursive: true });

const sh = (cmd, args) => { try { return execFileSync(cmd, args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }); } catch { return ''; } };
const link = p => { try { return realpathSync(p); } catch { try { return readlinkSync(p); } catch { return ''; } } };
const inside = p => !!p && `${p}/`.startsWith(`${SRC}/`);
const listenerPid = () => (sh('ss', ['-ltnpH', `sport = :${port}`]).match(/pid=(\d+)/) ?? [])[1];

const logFile0 = join(logs, `app-${port}.log`), pidFile = join(logs, `app-${port}.pid`);
// Own = the listener descends from the recorded dotnet-run pid of this tool.
const ownRoot = () => { try { return readFileSync(pidFile, 'utf8').split('\n')[0].trim(); } catch { return ''; } };
const descends = (pid, root) => {
  let p = pid;
  while (p && p !== '1' && p !== '0') {
    if (p === root) return true;
    p = sh('ps', ['-o', 'ppid=', '-p', p]).trim();
  }
  return false;
};

const lp = listenerPid();
if (lp) {
  const exe = link(`/proc/${lp}/exe`), cwd = link(`/proc/${lp}/cwd`);
  let dll = '';
  if (exe.split('/').pop() === 'dotnet') {
    try {
      dll = readFileSync(`/proc/${lp}/cmdline`, 'utf8').split('\0').find(a => a.endsWith('.dll')) ?? '';
      if (dll) dll = link(dll) || dll;
    } catch { /* unreadable */ }
  }
  const actual = [dll, exe].find(c => c && c.split('/').pop() !== 'dotnet') ?? '';
  const serves = inside(actual) || (!actual && inside(cwd));
  const root = ownRoot();
  const own = !!root && descends(lp, root);
  if (own && restart) {
    console.log(`run-app: restarting this tool's instance on port ${port}`);
    execFileSync('node', [join(dirname(fileURLToPath(import.meta.url)), 'stop-app.mjs'), String(port)], { stdio: 'inherit' });
  } else if (serves && !restart) {
    console.log(`run-app: port ${port} already served by ${actual || cwd} (inside ${SRC}); nothing started`);
    process.exit(0);
  } else {
    const why = own ? 'started by this tool but serves a different tree' : 'not started by this tool, never stopped';
    console.error(`run-app: port ${port} is served by a different source (${why}).\n  port:     ${port}\n  expected: ${SRC}\n  actual:   ${actual || cwd || `unresolvable (pid ${lp})`}`);
    process.exit(1);
  }
}

const logFile = logFile0;
const out = openSync(logFile, 'w');
// No differently cased twin of a forced key may reach the app, whether it came from --env or from this shell's own
// environment: which twin the configuration provider keeps would otherwise depend on enumeration order.
const withoutEmailKeys = pairs => pairs.filter(([k]) => !EMAIL_KEY.test(k));
const childEnv = {
  ...Object.fromEntries(withoutEmailKeys(Object.entries(process.env))),
  ASPNETCORE_ENVIRONMENT: 'Development',
  ...Object.fromEntries(withoutEmailKeys(envPairs.map(p => [pairKey(p), pairVal(p)]))),
  ...FORCED_EMAIL,
};
const child = spawn('dotnet', ['run', '--project', 'QuestBoard.Service', '--no-launch-profile', '--urls', `http://localhost:${port}`], {
  cwd: SRC, detached: true, stdio: ['ignore', out, out], env: childEnv,
});
child.unref();
writeFileSync(pidFile, `${child.pid}\n${SRC}\n`);
console.log(`run-app: started ${SRC} on port ${port} (dotnet run pid ${child.pid}, log ${logFile})`);

let exited = false;
child.on('exit', () => { exited = true; });
for (let i = 0; i < 180; i++) {
  try {
    const r = await fetch(`http://localhost:${port}/health`);
    if (r.status === 200) {
      const pid = listenerPid();
      let env = '';
      try { env = readFileSync(`/proc/${pid}/environ`, 'utf8'); } catch { /* unreadable */ }
      const have = new Set(env.split('\0'));
      const missing = Object.entries(FORCED_EMAIL).filter(([k, v]) => !have.has(`${k}=${v}`)).map(([k]) => k);
      // Any entry that names a forced setting in another spelling or with another value also fails the check.
      for (const entry of have) {
        const i = entry.indexOf('=');
        if (i > 0 && EMAIL_KEY.test(entry.slice(0, i)) && !Object.entries(FORCED_EMAIL).some(([k, v]) => entry === `${k}=${v}`)) missing.push(entry.slice(0, i));
      }
      if (!pid || missing.length) {
        console.error(`run-app: forced email overrides not present in the listener's environment (${missing.join(', ') || 'no listener pid'})`);
        process.exit(1);
      }
      console.log(`run-app: /health 200 on port ${port}; email overrides verified in pid ${pid}`);
      process.exit(0);
    }
  } catch { /* not up yet */ }
  if (exited) {
    console.error('run-app: dotnet run exited before /health answered; tail of log:');
    console.error(sh('tail', ['-n', '20', logFile]));
    process.exit(1);
  }
  await new Promise(r => setTimeout(r, 1000));
}
console.error(`run-app: /health did not answer 200 within 180s on port ${port}`);
process.exit(1);
