---
phase: 104-spectator-event-signup
plan: 01
subsystem: ui-review-environment
tags: [operator-checkpoint, review-tooling, baseline, tracer]
requires:
  - phase: 103-themed-error-pages
    provides: finished checkout and STATE.md ownership handed over (103-18 committed)
provides:
  - "Scratch root ~/qb-ui-review/phase-104 with env.sh, ENVIRONMENT.md, operator-answers.json, baseline-counts.json/.md"
  - "Review tools resolved (Playwright 1.64.1 by symlink), forced email suppression proven, both-layout capture proven"
  - "Every planning-time baseline figure re-measured at HEAD after phase 103"
affects: [104-02, 104-03, 104-04, 104-05, 104-06, 104-07, 104-08, 104-09, 104-10, 104-14, 104-15, 104-16, 104-17, 104-18]
tech-stack:
  added: []
  patterns: ["later plans cite a baseline key from baseline-counts.json instead of a planning-time figure"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-01-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Playwright for the committed review tools is reached through a git-ignored symlink (operator answer: symlink); nothing installed"
  - "The symlink is hidden from git status through the local .git/info/exclude because the tracked .gitignore pattern node_modules/ does not match a symlink"
status: complete
actuals:
  tokens: 3500
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 01: Opening operator checkpoint Summary

Phase 104 is opened: phase 103 confirmed finished, the operator's answers recorded, the review tooling resolved without any install, forced email suppression proven on the running listener, an anonymous Login capture proven under both User-Agents, and 99 baseline figures re-measured at HEAD `426cfc7c` for the later plans. No repository source file changed.

## Phase 103 checks (all passed, run twice: by the orchestrator and again here)

| Check | Result |
|---|---|
| `103-18-SUMMARY.md` exists | yes |
| Unticked `103-NN` plans in ROADMAP | 0 |
| `docs(103-18)` commits in history | 1 |
| Ports 8360 and 8361 free before the app started | yes |
| localhost:1433 accepts a TCP connection (node `net.connect`) | `ok` |
| `QuestBoard.Service/appsettings.json` unchanged | yes |
| Branch | `milestone/v9-rolling-improvements` |
| `run-app.mjs` tracked under `tools/ui-review` | yes |
| `local/sensitive-names.txt` present and non-empty (not printed) | yes |
| Pillow and `tesseract` present | yes |

## Operator answers (all from the operator's message, source `operator`)

Recorded in `~/qb-ui-review/phase-104/operator-answers.json`.

| Key | Answer | Source |
|---|---|---|
| phase103Complete | true | operator |
| sqlUp | true | operator |
| ports | ports ok (8360 working tree, 8361 frozen baseline) | operator |
| fixturesApproved | true | operator |
| arenaBoard | yes | operator |
| quietBoard | yes | operator |
| playwright | symlink | operator |

No Gate 1 item was asked or recorded here.

## Tooling resolution

- `T` is `tools/ui-review` in the checkout (committed at HEAD). `$T/node_modules` and `$QBR/tools/node_modules` are symlinks to the phase 94 install, Playwright 1.64.1, the version `package.json` pins. Nothing was installed with npm and `npx playwright install` was not run.
- `env.sh` exports `QBR`, `QBR_PORT=8360`, `R`, `T` and `GSD` (`grep -c "export T="` prints 1).
- `credentials.json` holds only the reused SuperAdmin entry, mode 600, never printed.
- `run-app.mjs ... --env EmailSettings__SuppressSending=false` exits 1 without starting anything. The started listener's `/proc` environment shows `EmailSettings__SuppressSending=true` and `EmailSettings__SmtpServer=127.0.0.1`. Mailpit is not used.
- Tracer: `/Account/Login` captured anonymously on 8360, desktop 1440 (status 200, `mobileLayout=false`) and Pixel 7 at 390 (status 200, `mobileLayout=true`), no overflow and no console errors. The app on 8360 was stopped afterwards.

## Baseline re-measured at HEAD (after phase 103)

Full table: `~/qb-ui-review/phase-104/baseline-counts.md` and `baseline-counts.json` (99 rows, keys `B01` to `B19`, each `{ key, command, planningValue, observed, matches, affects }`). Later plans read the observed value by key. Test inventory: 1874 unit and 3579 integration test cases listed (`dotnet test --list-tests` lines), sorted names in `baseline-tests-unit.txt` and `baseline-tests-integration.txt`; 104-03 saves them again as its own starting inventory. HEAD at measurement: `426cfc7c`.

Every figure that had a planning value matched except the following, which are notation or counting differences, not tree drift:

| Key | Planning value | Observed | Plan affected | Meaning |
|---|---|---|---|---|
| B07 `AnyAsync(e => e.Id == eventId)` literal in `EventSignupRepository.cs` | 1 | 0 | 104-07 | The call is `AnyAsync(e => e.Id == eventId, token)` (line 17); the existence check is there, the quoted literal just omits `, token`. A grep for the literal without the argument prints 0; with `, token` it prints 1. Cite the actual form. |
| B08 `_ => ConfirmedNo` literal in `EventService.cs` | 1 | 0 | 104-08 | The arm is `_ => AvailabilityCellState.ConfirmedNo` (line 191, inside `ClassifyCell`, line 180); that form prints 1. Nothing changed, the plan quotes a shorthand. |
| B11 `SetTemplateAsync` plus `ApplyTemplateToOccurrencesAsync` lines in `EventSeriesServiceTests.cs` | 4 | 3 | 104-10 | Those two names match three lines (the two substitutes and the `Received` check). The fourth signature-changing site is the `service.ApplyTemplateToFutureAsync(...)` call (line 210). Counting all four patterns gives 4, so 104-10 must touch four sites in that file. |

Other facts later plans should know (not mismatches):

- B05: `if (!EventIsOnActiveBoard(existingEvent))` appears at lines 529 and 555 of `EventsController.cs`; `SetAvailability` starts at 501, so line 529 is the one inside it. `CreateSeriesAsync` appears at lines 135 (call) and 168 (definition); `ThisAndFutureEvents` at 305; `existingEvent.StartTime = viewModel.StartTime;` at 298. In `QuestController.cs`: open-signup POST `Details` 435, `UpdateSignup` 565, `ChangeVote` 663.
- B09: in `Details.cshtml` the answer group is line 188, "Nobody has answered yet -- be the first." line 264, `@section Styles` line 24 linking only `markdown-content.css`; 5 headings; 0 `Spectator`.
- B10: `Edit.cshtml` has no recurrence `form-check` (only `Create.cshtml` does, line 53); `_MarkdownEditor` is at line 44 in Create and 53 in Edit. 104-17 places the Edit row after the partial and before `<hr />`, which is consistent.
- B12: `LayeredFiles` ends with `error.mobile.css` (53 entries), `NoLiteralFiles` with `error.mobile.css` (52), `ConvertedSheets` with `calendar.css` (7), `PhaseSourceFiles` has 36 entries, `ViewSheetLinks` has no `Events/Details.cshtml` key and `event-details.css` is in no list. No `UiFoundationLayerGuardTests` fact requires every sheet under `wwwroot/css` to be listed (the planning scan enumerates the folder itself), so the new `event-details.css` joins `LayeredFiles` and `NoLiteralFiles` by choice in 104-14, not because a fact forces it.
- B13: `.avail-count-detail` at `components.css` lines 570 and 580; `events-overview.css` has `min-width: 90px` once, `.avail-col-attendance` at lines 15 and 41 with `min-width: 170px` once and no `width: 220px`; the mobile rule `.avail-card .avail-count-summary` exists once.
- B16: the planning-reference scan over the 59 existing source and test files named in `files_modified` of plans 104-04 to 104-17 prints nothing; there is no pre-existing debt to record.
- B17: test attribute counts per file are in the table (for example `CalendarFeedWriterTests` 58 Facts and 3 Theories, `EventsControllerIntegrationTests` 29 Facts).
- B02: newest migration `20261021112418_AddBoardPageSettings.cs`, snapshot `ProductVersion` 10.0.9, no `*_AddEventSpectators.cs` yet.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The tracked `.gitignore` does not hide the node_modules symlink**
- **Found during:** Task 2
- **Issue:** `tools/ui-review/.gitignore` lists `node_modules/`, which matches a directory but not a symlink, so `git status --porcelain -- tools/ui-review` printed `?? tools/ui-review/node_modules`, failing the plan's own "prints nothing" acceptance check.
- **Fix:** Added `tools/ui-review/node_modules` to the local `.git/info/exclude` (untracked, never committed). No tracked file, including `tools/ui-review/.gitignore`, was edited, per the plan's prohibition.
- **Files modified:** `.git/info/exclude` (local only)
- **Commit:** none (not tracked)

### Notes

- The first `--list-tests` attempt was started in a detached subshell and stopped early; it was re-run in the foreground and completed (exit 0 for both projects). No test was run beyond listing.
- The tracer slice makes no commit by design, so the tracer feedback gate was its own `<verify>` re-run (passed); auto mode is off, but the tracer's `<verify>` was already satisfied and the checkpoint resolution covered the environment.

## Auth gates

None.

## Known Stubs

None. No repository source file was created or changed.

## Threat Flags

None. No new network endpoint, auth path or schema change.

spec-less probe skipped: no requirement IDs

## Self-Check: PASSED

- `~/qb-ui-review/phase-104/` holds `env.sh`, `ENVIRONMENT.md`, `operator-answers.json`, `baseline-counts.json`, `baseline-counts.md`, `credentials.json` (600), `tracer/desktop/report.json` and `tracer/mobile/report.json`.
- Task 2 verify printed `ok`; Task 3 baseline verify printed `ok`.
- `git status --porcelain -- tools/ui-review QuestBoard.Service QuestBoard.Domain QuestBoard.Repository QuestBoard.IntegrationTests QuestBoard.UnitTests` prints nothing; 8360 stopped.
