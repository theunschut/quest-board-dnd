---
phase: 104-spectator-event-signup
plan: 03
subsystem: ui-review-baseline
tags: [baseline, before-captures, manifest, answer-row, test-inventory, p104]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-01 environment contract and review tooling; 104-02 players-only p104 fixtures"
provides:
  - "Frozen pre-change tree (git archive of BASELINE_SHA) that served on 8361 and is now stopped"
  - "manifest-spec.json and manifest.json: 25 rows with stable ids shared by BEFORE and every AFTER"
  - "before/: 86 captures (61 desktop, 25 phone), report.json, answer-row.json, ba-counts.json, summary.md"
  - "tests-before.txt: the starting test inventory of both projects"
affects: [104-04, 104-05, 104-06, 104-11, 104-14, 104-15, 104-16, 104-17, 104-18]
tech-stack:
  added: []
  patterns: ["BEFORE frames and records are taken from a frozen git archive, so later plans compare against saved files and never restart the old tree"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-03-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "BASELINE_SHA is 6f74dbd6 (HEAD when the plan started); every commit since phase 104 began is a docs(104-) commit, so the archive carries no phase change"
  - "The phone width set is [390] as a numeric viewport on the Pixel 7 device (User-Agent, isMobile, hasTouch kept); every phone record carries the mobile layout"
status: complete
actuals:
  tokens: 11000
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 03: Baseline and BEFORE captures Summary

The pre-change tree is frozen (`BASELINE_SHA` 6f74dbd6, served from a `git archive` on 8361), 25 manifest rows were captured under both User-Agents (86 captures, every one answering 200, no console error, no overflow, no failed action or assert), today's answer row and count summaries are measured, and the starting test inventory is saved. No repository source file changed, no state-changing request was sent, and the baseline is stopped.

## Baseline

| Item | Value |
|---|---|
| `BASELINE_SHA` | `6f74dbd6209c33659ead083c1d29f083afb0b263` (HEAD at plan start) |
| History check | `git log 426cfc7c..HEAD` holds only `docs(104-02)` and `docs(104-01)`; `git diff --quiet BASELINE_SHA -- QuestBoard.Service QuestBoard.Domain QuestBoard.Repository` exits 0 |
| Tree | `~/qb-ui-review/phase-104/baseline-src/`, extracted with `git archive HEAD`, never edited |
| Served on | 8361 through `run-app.mjs` (email suppression forced and verified); stopped at the end of this plan, 8360 stopped before the test listing |

## Manifest and captures

25 rows (`manifest-spec.json`, then `manifest.mjs`), none with `allowPost`: 15 `det-*` rows (Event Details for a viewer who has not answered, Yes, Maybe, No, the Campaign board, a cancelled occurrence, a past event, the manager view, the five roster fixtures, a board that never allows spectators), 4 `ba-*` rows (Board Availability on each P104 board), `agenda`, `create`, `create-recurring`, `create-focus`, `edit-single` and `edit-series` (save pressed, scope dialog open, never confirmed).

| Width set | Rows | Desktop | Phone |
|---|---|---|---|
| DET (7 `det-*` rows and the 4 `ba-*` rows) | 11 | 1440, 1024, 320 | 390 |
| W (the other 14 rows) | 14 | 1440, 320 | 390 |

61 desktop and 25 phone captures. The phone captures use the Pixel 7 User-Agent with touch at a 390 viewport and every record has `mobileLayout: true`. Row actions that open the phone legend and the first roster (`ba-*`, `agenda`) run under the phone User-Agent only; `create-recurring` ticks the recurrence checkbox, `create-focus` focuses it from the keyboard (viewport shot, so the ring is as the window shows it), `edit-series` presses Save and waits for the scope dialog. Rows marked AFTER in the plan capture today's players-only page at the same address and id.

Fixture notes the later plans need: a one-shot board's grid lists only members who hold an answer (six columns on One-Shot, sixteen on Arena, three on Quiet Table); the campaign board lists all six members; the cancelled `s-patrol-2` shows no answer controls; a past event still shows them.

## Answer row today (UI-SPEC correction C1, D-06)

Measured in `before/answer-row.json`, not assumed. On the phone at 390 the three buttons Yes, Maybe and No share one visual row and stretch across the card (box widths 96, 121 and 91 px, each 44 px tall); they do not stack. Withdraw, where present, sits alone on a row above them (140 px wide, left aligned), so the controls occupy two visual rows. At 1440 and 1024 Withdraw and the three buttons share one row. At 320 the answers wrap (Yes and Maybe on one row, No alone below), three rows with Withdraw. A cancelled occurrence has no answer controls. Every other `det-*` row shows the same phone shape.

## Count summary and cell vocabulary today (D-07, D-08)

Recorded per row in `before/ba-counts.json` and `before/summary.md`. Every event row reads `<n> Yes (<c> confirmed) · <m> Maybe`; the number before Yes includes a campaign board's unconfirmed automatic Yes rows, the parenthesis counts confirmed Yes only, and No answers are not counted. The legend has five entries on desktop and phone: Confirmed available, Confirmed maybe, Confirmed not available, Counted by default (not yet confirmed), No signup for this event.

| Row | Event rows (summary) |
|---|---|
| `ba-one-shot` | Ten rows, for example `1 Yes (1 confirmed) · 0 Maybe`, `2 Yes (2 confirmed) · 1 Maybe`, `0 Yes (0 confirmed) · 0 Maybe`; six member cells on each |
| `ba-campaign` | `5 Yes (1 confirmed) · 1 Maybe` (six members) |
| `ba-arena` | `3 Yes (3 confirmed) · 0 Maybe` and `12 Yes (12 confirmed) · 3 Maybe` (sixteen members, the longest phone summary) |
| `ba-quiet` | `1 Yes (1 confirmed) · 1 Maybe` and `0 Yes (0 confirmed) · 0 Maybe` (three members) |

## Critic notes: what reads poorly today

Reviewed with the senior-frontend skill in Critic mode: `det-yes`, `det-gallery`, `ba-one-shot` and `agenda` on both layouts, plus `ba-arena` and `edit-series`. Full list in `before/summary.md`; these are the pre-existing issues Gate 2 must not count as regressions.

1. Uneven answer row: flex-fill with content-based widths (96, 121, 91 px at 390), No alone on a full-width line at 320, and on desktop a wide gap between Withdraw and the answers.
2. The Arena grid: the sticky Event and Attendance columns overlap their header cells with a ghost column between them, the count summary squeezes into four short lines, and the member columns cut off at the card edge; titles wrap one word per line.
3. Rosters list answered members only, and the phone roster toggles keep the label "Show players" or "Show Roster" after opening.
4. Past events still show Yes, Maybe, No and Withdraw.
5. The footer credit shows a real name in every frame; frames stay local and the gate builders mask it.

## Test inventory

`tests-before.txt`: 5394 lines, 1815 unit and 3579 integration test cases (`dotnet test --list-tests`, sorted; both exited 0). Two display names are shared by two cases, hence 5392 distinct names.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The 104-01 unit inventory file carried 59 duplicate lines**
- **Found during:** Task 2 (comparing the new listing with `baseline-tests-unit.txt`)
- **Issue:** 104-01 reported 1874 unit test cases; `baseline-tests-unit.txt` holds 1874 lines of which only 1815 are distinct (the earlier partial listing was appended twice). The tree has 1815 unit cases.
- **Fix:** `tests-before.txt` was rebuilt from a fresh listing. Its distinct set equals the distinct set of the two 104-01 files (5392 names, empty diff), so no test was added or lost. Later plans should read 1815, not 1874, for the unit count.
- **Files modified:** `~/qb-ui-review/phase-104/tests-before.txt` (outside the repository)
- **Commit:** none (outside the repository)

### Notes

- The tracer (Task 1) is outside the repository, so it makes no commit. Auto mode is off; as in 104-01 and 104-02, the tracer feedback gate was its own `<verify>` re-run (it printed `ok` and the `det-yes` baseline-diff check exited 0) before any expansion row was added.
- The count summary, legend and per-row answer-row records needed small read-only scratch tools beyond the one the plan names: `tools/ba-counts.mjs` (summaries and legend per `ba-*` row) next to `tools/answer-row.mjs` and `tools/before-summary-104.py`. All three live in `~/qb-ui-review/phase-104/tools/`, outside the repository.
- `requirements: [D-06, D-07, D-08]` are decisions, not requirement IDs, so no requirement was marked complete.

## Auth gates

None.

## Known Stubs

None. No repository source file was created or changed.

## Threat Flags

None. No new network endpoint, auth path or schema change. The sweep sent no state-changing request (`POSTs aborted at the network layer: 0`, no row sets `allowPost`, the scope dialog was never confirmed); every row is a p104 account on a P104 board, and `before/summary.md`, `answer-row.json` and `ba-counts.json` hold no name from `local/sensitive-names.txt`.

## Self-Check: PASSED

- `~/qb-ui-review/phase-104/` holds `BASELINE_SHA`, `baseline-src/`, `manifest-spec.json`, `manifest.json`, `before/report.json` (86 records), `before/answer-row.json`, `before/ba-counts.json`, `before/summary.md`, `tests-before.txt`, `tools/answer-row.mjs`, `tools/ba-counts.mjs` and `tools/before-summary-104.py`.
- Task 1 and Task 2 verifies printed `ok`; ports 8360 and 8361 are free.
- `git status --porcelain -- QuestBoard.Service QuestBoard.Domain QuestBoard.Repository QuestBoard.IntegrationTests QuestBoard.UnitTests` prints nothing.
