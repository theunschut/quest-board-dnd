---
phase: 104-spectator-event-signup
plan: 02
subsystem: ui-review-fixtures
tags: [fixtures, review-tooling, players-only, p104]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-01 environment contract, operator answers (arena yes, quiet yes), review tooling by symlink"
provides:
  - "Four p104 boards, 27 fantasy-named @example.invalid accounts with passwords in credentials.json (mode 600), every membership"
  - "Fourteen players-only events plus a three-occurrence series on those boards, with every answer given through each account's own button"
  - "register104.mjs and events104.mjs (--create --answer --cancel --check), fixtures.json with ids and plannedAllow for 104-11"
affects: [104-03, 104-04, 104-11, 104-14, 104-15, 104-16, 104-17, 104-18]
tech-stack:
  added: []
  patterns: ["phase-only fixtures created through the app's forms by the reused SuperAdmin and by p104 accounts; idempotent re-runs"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-02-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "A one-shot board's Board Availability lists only members who hold at least one answer on that board (the Dungeon Master, answering nothing, has no column); a campaign board lists every member. The --check pins exactly that reading"
status: complete
actuals:
  tokens: 21000
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 02: Players-only p104 fixtures Summary

The p104 boards, accounts, memberships and players-only events now exist through the app's own forms and buttons, are recorded without secrets in `~/qb-ui-review/phase-104/fixtures.json`, and re-read cleanly under both User-Agents. No repository source file changed and no SQL was run.

## What was created, and through which form

| Kind | Fixture | Created through |
|---|---|---|
| Boards | P104 Audit One-Shot, P104 Audit Campaign (Campaign), P104 Audit Arena, P104 Audit Quiet Table | Platform > Group > Create as the reused SuperAdmin |
| Accounts (27, all `@example.invalid`) | `qb-audit-p104dm` Corvin Lanternwright (Dungeon Master), `qb-audit-p104player` Pippa Marshwillow, `qb-audit-p104long` Thalindraveshkorrimaxillianthornwoode (37 letters, no space), `qb-audit-p104m01` to `m24` (fantasy names, e.g. Aerendyl Brightforge to Xanthe Lightfoot) | Members > Create New User on each account's first board |
| Extra memberships | One-Shot: dm, player, long, m01-m05. Campaign: dm, player, m01-m04. Arena: dm, player, m01-m24. Quiet Table: dm, player, m01, m02 | Members > Add (45 form actions in the full run, including boards and first-board accounts) |
| Passwords | one per account, role key = account key | Admin > Reset Password with the board opened through Open Board; written only to `credentials.json` (mode 600), never printed or put in `fixtures.json` |
| Events | table below | /Events/Create as `qb-audit-p104dm` with the board active (the series through the recurrence inputs) |
| Answers | table below | each account clicking its own Yes/Maybe/No button on Event Details (the page's script posts SetAvailability) |
| Cancelled occurrence | `s-patrol-2` | the Cancel form on Event Details as `qb-audit-p104dm`, confirmation accepted |

## Events, answers and what 104-11 does

Dates are relative to the run date 2026-12-04 and stored wall-clock. Every event starts with spectators not allowed (the form has no such option yet). Nobody holds a Spectator answer and no allow flag exists.

| Key | Board | Id | Date, start | Answers now | plannedAllow (104-11) |
|---|---|---|---|---|---|
| e-duel | One-Shot | 66 | 2026-12-14 19:00 | p104player Yes, m01 Yes, m02 Maybe, m03 No | allow; m04 Spectator |
| e-vault | One-Shot | 65 | 2026-12-16 19:00 | p104player Maybe, m01 Yes, m03 No, p104long Yes | never allows |
| e-gallery | One-Shot | 67 | 2026-12-18 20:00 | m03 Yes, m04 Maybe | allow; m01, m02 and p104player Spectator |
| e-skirmish | One-Shot | 68 | 2026-12-20 19:00 | m02 Yes | allow; p104player and m01 Spectator; then switched off |
| e-empty | One-Shot | 69 | 2026-12-22 all day | none | allow |
| e-watchers | One-Shot | 70 | 2026-12-24 19:00 | none | allow; m05 and p104long Spectator |
| e-rehearsal | One-Shot | 71 | 2026-12-26 19:00 | none | allow; used only by the live click-through |
| e-past | One-Shot | 72 | 2026-11-20 19:00 | p104player Yes, m01 Yes | never allows |
| s-patrol (series 8, weekly from +7 days, 18:00, IntervalWeeks 1, CycleMask 1) | One-Shot | 73, 74, 75 (first three occurrences) | 2026-12-11, 12-18, 12-25 | p104player Yes on occurrences 1 and 2; occurrence 2 (`s-patrol-2`) cancelled | never allows |
| c-court | Campaign | 93 | 2026-12-13 19:00 | automatic unconfirmed Yes rows for all six members (DM included); m01 clicked Yes, m02 clicked Maybe | allow; p104player and m03 Spectator |
| a-final | Arena | 94 | 2026-12-15 19:00 | m13, m14, m15 Yes | allow; m01 to m12 Spectator |
| a-melee | Arena | 95 | 2026-12-17 19:00 | p104player and m01-m11 Yes, m12-m14 Maybe | allow; m15 to m24 Spectator |
| q-session | Quiet Table | 96 | 2026-12-12 19:00 | p104player Yes, m01 No, m02 Maybe | never allows |
| q-session2 | Quiet Table | 97 | 2026-12-19 19:00 | p104player No | never allows |

The series generated 20 occurrences on creation; only the first three are recorded (`s-patrol`, `s-patrol-2`, `s-patrol-3`, plus a `kind: series` record `s-patrol-series`). Board ids: One-Shot 33, Campaign 34, Arena 35, Quiet Table 36. Every event record carries kind, key, id, board, date, start time, series, cancelled, past, answers and `plannedAllow`, so manifest rows resolve `{record:KEY}`. `integrationOnly` is empty: no form refused any state.

## Verification

- `events104.mjs --check` passes under both User-Agents (desktop 1440 and Pixel 7): each of the 16 event records shows its recorded roster names with the recorded Yes, Maybe or No badge and no extra rows, answer controls are present on live events (three buttons) and absent on the cancelled occurrence (which shows the cancelled notice), and each board's Board Availability lists each member once (see Decisions).
- Re-running `register104.mjs` and `events104.mjs --create --answer --cancel` creates nothing and changes no password (logs say so). The no-secret check prints ok: no password appears in `fixtures.json`. `credentials.json` is mode 600 with an entry for every p104 role and the reused SuperAdmin.
- `git status --porcelain -- QuestBoard.Service QuestBoard.Domain QuestBoard.Repository tools/ui-review` prints nothing.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The plan's `--check` expectation for Board Availability did not match what the page shows**
- **Found during:** Task 2 (first full `--check` run)
- **Issue:** The plan says each board's Board Availability lists every member once. On the one-shot boards the page lists only members who hold an answer on an event of that board; the Dungeon Master (no answers) and unanswered members such as m05 or m16-m24 have no column. The campaign board lists every member.
- **Fix:** The check now expects exactly that set (campaign: all members; one-shot boards: the members holding at least one recorded answer), each once, and no unexpected column. This is a check-side correction; the app was not changed and nothing was refused.
- **Files modified:** `~/qb-ui-review/phase-104/tools/events104.mjs` (outside the repository)
- **Commit:** none (outside the repository)

### Notes

- The tracer (Task 1) is outside the repository, so it makes no commit by design. Auto mode is off; as in 104-01, the tracer feedback gate was its own `<verify>` re-run, executed end to end a second time (idempotent: nothing created, answer not repeated) and passing, before any expansion task.
- `requirements: [D-03, D-09]` in the plan are decisions, not requirement IDs, so no requirement was marked complete.
- The review app on 8360 was started for this plan and is still running, serving the working tree with email suppression forced on.

## Auth gates

None.

## Known Stubs

None. No repository source file was created or changed.

## Threat Flags

None. No new network endpoint, auth path or schema change; every write went through an existing form on a P104 board and only to P104 boards.

## Self-Check: PASSED

- `~/qb-ui-review/phase-104/` holds `tools/register104.mjs`, `tools/events104.mjs`, `fixtures.json` (4 boards, 27 accounts, 17 records) and `credentials.json` (600).
- Task 1 and Task 2 verifies printed `ok`; `--check` is green under both User-Agents.
