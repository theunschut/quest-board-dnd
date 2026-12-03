---
phase: 103-themed-error-pages
plan: 17
subsystem: error-pages-closing-sweep
tags: [error-pages, sweep, accessibility, focus-ring, keyboard, leak, script-callers, reference, deferred-items]

requires:
  - phase: 103-themed-error-pages
    provides: the finished error pages (103-13 to 103-15) and the closing guards (103-16)
provides:
  - The final AFTER under ~/qb-ui-review/phase-103/after/final/ (report.json, probes.json, clicks.json, fetch.json, leak.json, reference.json, lookcheck.json, submit-lock.json, a11y.md)
  - ~/qb-ui-review/phase-103/contrast-exceptions.json with the two Gate 2 items
  - .planning/phases/103-themed-error-pages/deferred-items.md; the phase 99 deep-link row moved to that file's resolved table
  - A keyboard gap on the revealed Go back, recorded for a gap-closure plan and as WINDOWS entry 34
affects: [103-18]

actuals:
  tokens: 6200
  tasks: 3
  commits: 1

tech-stack:
  added: []
  patterns:
    - "A closing probe that asks for every visible control to be a Tab stop, not only for every Tab stop to show a ring: the reveal-by-script gap was invisible to the per-stop ring check"

key-files:
  created:
    - .planning/phases/103-themed-error-pages/deferred-items.md
    - .planning/phases/103-themed-error-pages/103-17-SUMMARY.md
  modified:
    - .planning/phases/99-shop-and-shop-management-ui-conversion/deferred-items.md
    - .planning/WINDOWS.md
    - .planning/STATE.md
    - .planning/ROADMAP.md

key-decisions:
  - "The revealed Go back with no href is reported as a gap for a gap-closure plan, not fixed here: the plan forbids source changes and routes any regression it finds to the orchestrator"
  - "The aged scheduled-item fixture (its sale start had passed on 2026-11-26) was re-dated through ShopManagement > Edit as its Dungeon Master, so the leak probe again tests an item whose sale has not started"
  - "The Reference probe raised the hosting request line to Information for its own run, because a direct visit to /Error writes no log line at the default level"

requirements-completed: [D-02, D-03, D-04, D-06, D-09, D-10, D-12, D-15, D-16, D-17, D-18]

duration: 35min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 17: Closing Sweep Summary

**The finished error pages hold almost all of the bar on both layouts, with one exception. The sweep found zero regressions against BEFORE. Every click-through, script caller, leak case and the Reference-to-log match passed live, and the look check passed. The exception is a real accessibility gap: when there is no same-site Referer, the script reveals Go back without an `href`, so the keyboard cannot reach it. That gap needs a gap-closure plan before Gate 2 is signed.**

## Performance

- **Tasks:** 3 of 3
- **Completed:** 2026-12-03
- **Repository files changed:** planning files only (the two deferred-items files, WINDOWS.md, this SUMMARY, STATE.md, ROADMAP.md). `git status` over the five project folders is empty.

## The sweep against BEFORE (Tasks 1 and 2)

- **Tracer (Task 1):** `nf-missing-multi` was swept, probed and compared under both User-Agents. Its `<verify>` passed (`ok`, `ok`). The tracer gate was re-run green before expanding to every row.
- **All rows:** 12 manifest rows were swept under both User-Agents at every width the manifest names, giving 42 records. `readability-compare.py` against BEFORE reported **0 failing rows**, and `--zero-contrast phase` found **0 residual in-main contrast failures**. The allow file (`after/final/allow.json`) names only the five intended status changes: 500, 409 and 418 for endpoints that did not exist at BEFORE, and 403 for the access-denied address. It names no contrast, target, focus, overflow or console entry.

## The accessibility bar, measured on the render (probes.json, a11y.md)

24 records: 12 rows, each under the desktop User-Agent at 1440 (narrow at 320) and the phone User-Agent with touch at 390 (also measured at 320).

| Item | Result |
|------|--------|
| Contrast at the lightest oak stop (#794317) | sentence 4.68; docket 7.31; heading 6.22 desktop (gold, large) and 8.05 phone; buttons 5.67 to 6.09; footer 5.84; 500 hint 4.68. Every pair passes. |
| Seal glyph per variant | 404 12.98, 403 10.02, 400 10.02, 429 9.91, 500 10.05, 409 and generic 10.88 (bar 3). These match the UI-SPEC table. |
| Reference chip (500) | label 11.79, id 12.98 |
| Whole-page text failures | 0 in every record |
| Focus ring | Every Tab stop on every row draws the two-tone ring: an outer dark stroke at 2.23 over the card and an inner gold stroke at 5.18, so the gold stroke holds 3:1. This covers the skip link, brand, Switch board, Log out, Log in, Home, the GitHub link, and Go back when the server filled its `href`. **Gap: Go back revealed by the script is not a Tab stop (see below).** |
| Targets | phone: every control 44px or more; desktop: the smallest is 42px (bar 24) |
| Reflow | no horizontal scroll at 320 desktop, 390 phone or 320 phone |
| 1.4.12 text spacing | every variant, at both widths, on both layouts: no overflow, no clipped element |
| Reduced motion | nothing moving ran with every control hovered and focused, with or without the preference |
| Landmarks and title | exactly one h1 in every record. The title is the heading plus " - D&D Quest Board". The skip link is the first stop, and Enter puts focus on `main#main-content`. |
| Console and CSP | 0 console errors, 0 page errors, 0 CSP violations. The only error line is the document's own status, recorded separately. |
| Look check (D-19) | `lookcheck.json`: the live 404 and 500 pages, desktop and phone, 75 rows each, all equal to the references. The four intended differences are listed. |
| Log out in flight (D-17) | `submit-lock.json`: one held POST per layout. The button is disabled, and its "Log out" label stays at 6.09:1. The crop could not be taken while the navigation was held, so the computed colours stand in for it. |

### The keyboard gap (for a gap-closure plan)

The Go back anchor is rendered with `href="@Model.BackHref"`, and Razor drops the attribute when the value is null. When the request has no same-site Referer, the page therefore ships `<a class="btn btn-secondary" data-history-back hidden>` with no `href`. `error-actions.js` removes `hidden` when `history.length > 1`, so the button appears. An anchor without `href` is not in the sequential focus order and has no link role, so Tab skips it. This holds on 20 of 24 records: every row reached by navigation without a Referer, on both layouts. A mouse or touch click works (`clicks.json` goBack/history), and with scripts off the Referer path works (goBack/noScript).

- **What it breaks:** WCAG 2.1.1 Keyboard, and the bar's A-2 item ("the two-tone ring on every control including the hidden-then-revealed Go back").
- **Why the earlier checks missed it:** the sweep's ring probe only scores elements Tab reaches, and the 103-13 behaviour check clicked with the mouse.
- **Suggested fix:** when the server has no Referer, render `href="#"` on the hidden link (the script already prevents the default and calls `history.back()`). Add a render fact that the link always carries an `href`, and a live keyboard check (Tab reaches Go back, and Enter goes back).
- **Where it is recorded:** `contrast-exceptions.json` (`go-back-not-keyboard-reachable`, recommendation reject), this phase's `deferred-items.md`, and WINDOWS entry 34 (`unmet-truth`, open).

## Click-throughs, both User-Agents (clicks.json: 11 of 11)

| Action | Result |
|--------|--------|
| Go back with a real history | 404 served with the link hidden. The script shows it, and a click returns to /quests. |
| Go back with scripts off | the server filled `href="/quests"` from the same-site Referer, and a click lands there |
| Home | `href="/"`. A click asks for `/` and lands on /quests (where `/` sends a signed-in member). |
| Switch board | shown for p103player (One-Shot, One-Shot Two), p103dm (One-Shot, One-Shot Two) and p103admin (Campaign, One-Shot Two), each landing on `/groups/pick` with exactly their two boards. Absent for p103single. |
| Log out | a throwaway p103player session, signed in through the login form, ends on /Account/Login. The next request is anonymous, no auth cookie is left, and signing in again works. |
| Log in, anonymous 403 with a local ReturnUrl | carries `returnUrl=%2FShopManagement`, and the login page keeps it |
| Log in, anonymous 403 with a foreign ReturnUrl | no return address |
| Log in, anonymous 404 | no return address |

## Script callers (fetch.json: 4 of 4)

- A fetch of a missing quest gets 404 with an empty body.
- The same fetch with `X-Requested-With: XMLHttpRequest` and an HTML Accept header gets the bare 404, with an empty body and no themed page.
- The forgot-password form posted by fetch (no antiforgery token, so no mail) gets 429 with the plain body "Too many requests. Please try again later.".
- A fetch of /ShopManagement as a Player follows the refusal redirect and ends redirected, 200, at /Account/AccessDenied.

## The leak (leak.json: 24 of 24)

Every BEFORE case was run under both User-Agents.

- **Hidden cases (7 per User-Agent):** p103player stays on P103 Audit One-Shot with no switch notice for the Draft item, the scheduled item, the hidden contact, the open quest's log, the future-finalized quest's log, and the Quest Edit and ShopManagement Edit pages on One-Shot Two. Each answer has the same status and the same final address as a nonexistent id on that route, and a byte-identical body once the antiforgery token is masked.
- **Positive switches:** the Published item, p103dm's Draft, and p103dm's Quest Edit and ShopManagement Edit all switch to One-Shot Two with the notice, and answer 200.
- **Controls:** the nonexistent id stays put.

## The Reference (reference.json)

- **Branch:** `env` (operator answer). Scopes were switched on for the probe run with `Logging__Console__IncludeScopes=true`.
- **First attempt, scopes only:** a direct visit to `/Error` wrote **no log line at all**. Nothing failed, the page logs nothing of its own, and `Microsoft.AspNetCore` logs at Warning.
- **Second run:** the hosting request line was raised to Information for this run as well. The page showed `0HNQH87E8PEF2:00000004`, and the line `=> ... => ConnectionId:0HNQH87E8PEF2 => RequestPath:/Error RequestId:0HNQH87E8PEF2:00000004` carries the same value. `referenceEqualsTraceIdentifier` and `logRequestIdMatch` are both true.
- **Afterwards:** 8350 was restarted without either setting (the listener's environment carries no `Logging__` variable).
- After a real unhandled exception, the exception handler logs at Error level under the same request scope, so the reference a member quotes does have a line.

## Deferred items (Task 3)

`deferred-items.md` lists, each with its severity, reason and who decided:

- the open keyboard gap (high);
- BadRequest messages and AdminController 429s that keep their plain bodies (low);
- the over-limit upload Reference with no log line (low);
- the direct `/Error` visit with no log line (informational);
- the anonymous viewer reading the board sentence (low, operator);
- the Contacts show-hidden toggle not modelled (low, settled at 103-01);
- widening the switch's reach (low, operator D-01).

In the phase 99 file, the deep-link row moved to the resolved table. It names 103-07 (`3c7a1f9f`, `76964f29`), 103-09 (`99043240`, `c129aa26`), the `CrossBoardHiddenRecordTests` matrix with its skip guard, and the live re-proof.

## Suites

The plan changes no source. Both suites were re-run at the end: unit **1826 passed**; integration **3560 passed, 17 skipped (the existing SQL-Server-gated facts), 0 failed** (the same counts as at the end of 103-16).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The scheduled shop fixture had aged out of its state**
- **Found during:** Task 2 (leak probe)
- **Issue:** "P103 Dawn Tonic" was created on 2026-11-19 with its sale starting seven days later, so on 2026-12-03 its sale had started. Shop/Details answered 200 to members and the resolver rightly switched them, so the probe was no longer testing an item whose sale has not started.
- **Fix:** the window was re-dated through ShopManagement > Edit as its Dungeon Master (p103dm): from 2026-12-10 09:00 to 2026-12-17 18:00. Nothing else changed. `fixtures.json` records the change under `redated`. The item stays Published and is again absent from p103player's shop list on One-Shot Two. Re-run: 24 of 24.
- **Files modified:** scratch only (`tools/redate-103-17.mjs`, `fixtures.json`). The change to the p103 fixture record went through the app's own form.
- **Note:** `fixtures.mjs --check` also flags "Published item missing from the shop list" because the saved `p103player@one-shot-two` state no longer has a board selected. With the board selected, Plain Rope is listed. This is a stale scratch session, not a fixture problem.

**2. [Rule 3 - Blocking] The Reference has no log line at the default log level**
- **Found during:** Task 2 (Reference probe)
- **Fix:** the probe run also set `Logging__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics=Information`, so the request's own line carries the RequestId scope. This is configuration for the probe only, and 8350 was restarted plain afterwards. Both attempts are in `reference.json`.

**3. [Rule 1 - Bug, tooling] The closing probes are new code in the scratch root**
- `probes.mjs` gained a CLI (`closingProbes`): skip link, h1 and title, contrast of the named parts and the seal and chip, the two-tone ring per stop including Go back reachability, targets, reflow, text spacing at two widths, motion with and without reduced motion, console and CSP.
- New scratch tools: `open-row.mjs` (the sweep's way into a row, without a photo), `clicks-103.mjs`, `fetch-probe.mjs`, `submit-lock-103-17.mjs`, `reference-103-17.mjs` and `a11y-table-103-17.py`.
- `leak-probe.mjs --compare-bodies` now runs every case under both User-Agents with a pass per record. The previous version is kept as `leak-probe.before-103-17.mjs.bak`.
- The first clicks run failed Log out because a freshly signed-in two-board member sits on the picker. The script now always chooses the board first.

### Not fixed (out of scope by the plan's prohibition)

- The Go back keyboard gap above. **A gap-closure plan is requested from the orchestrator.**

## For Gate 2 (full residual list)

1. **Go back revealed by the script is not reachable with the keyboard.** Recommended: reject and close it in a gap plan first.
2. The 500 reference hint uses `--qb-fg` (4.68:1) instead of the drawn muted tone (4.25:1). Recommended: accept.
3. The footer reads `v0.0.0-dev` on a local build. The release tag sets the deployed number.
4. 103-16 removed the `LogWarning` from `ErrorController` to keep the no-new-logging decision. Recommended: keep it removed.
5. A stale "fail today" section comment in `CrossBoardHiddenRecordTests`, a one-line wording fix.
6. A direct `/Error` visit writes no log line at the default level, so only a real failure's Reference is findable in the log. Informational.

## Known Stubs

None.

## Threat Flags

None. T-103-SC: no package installed. T-103-56: the leak was re-proved live over every hidden case with masked bodies under both User-Agents. T-103-57: four live fetch checks. T-103-58: every probe ran as a p103 account or anonymously, and the records hold statuses, sizes, flags and fixture names only. T-103-59: every shortfall is a `contrast-exceptions.json` entry.

## Next

A gap-closure plan for the Go back keyboard gap, then 103-18 (Gate 2 and hand-off).

## Self-Check: PASSED

Every after/final record, contrast-exceptions.json, the new tools and deferred-items.md exist; the commits named (3c7a1f9f, 76964f29, 99043240, c129aa26, d383dacc, 3b36f6af) exist; `git status` over the five project folders is empty.
