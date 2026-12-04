---
phase: 104-spectator-event-signup
plan: 18
subsystem: closing-guards
tags: [spectator, guards, census, scanners, test-inventory]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-14 to 104-17 slices: Event Details, the overview cell and legend, the Spectating figure, the Create and Edit checkbox"
provides:
  - "EventSpectatorGuardTests: six facts with scanner self-tests (planning references, inline code, event-details sheet, spectating rule, four-button group)"
  - "counts-after.json (all zero), tests-after.txt, tests-renamed.md (empty) in the phase review folder"
affects: [104-19, 104-20]
tech-stack:
  added: []
  patterns: ["a guard's forbidden shapes are assembled from fragments so the file never matches itself, and every scanner is fed a known-bad and a clean sample in one self-test fact"]
key-files:
  created:
    - QuestBoard.IntegrationTests/Tests/EventSpectatorGuardTests.cs
  modified: []
decisions:
  - "Planning-reference patterns are phase-generic (any decision, question, review, threat or plan id, any 'Phase N' or Gate or item number, any planning document name or the planning folder) rather than tied to one phase number, so they keep guarding after the next phase"
  - "The vendor-utility trap is read token by token from the class list and the group's own closing tag is found by depth counting, so a longer class name or a sibling group that keeps its utilities is never mistaken for the four-button group"
  - "Gate 1 answers (item 1 A, item 9 B) changed nothing in this plan's guard assumptions: none of the guards depend on the dot or the figure's placement beyond the existing components rule"
status: complete
actuals:
  tokens: 14000
  tasks: 3
  commits: 2
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 18: Closing Guards and Census Summary

The phase's code is proven inline-free, literal-free, planning-reference-free and confined to its own files, by a new six-fact guard class with scanner self-tests, a zero census over the answer views and sheets, untouched-path diffs against the baseline, and a test inventory in which nothing vanished.

## What was built

`QuestBoard.IntegrationTests/Tests/EventSpectatorGuardTests.cs`, six facts:

- `PhaseSourceFiles_CarryNoPlanningReferences`: 68 files, every `QuestBoard.*` path `git diff --name-only BASELINE HEAD` lists (migrations included, this file excluded), scanned for decision, question, sign-off, gate or item, review, threat and plan ids, phase numbers and planning document names. The patterns are built from fragments, so the file does not match itself.
- `PhaseViews_CarryNoInlineCode`: Details, Create, Edit, Index, Index.Mobile, `_AvailabilityCell`, `_AvailabilityCounts`; no style attribute, style element, inline script, on-event attribute or `Html.Raw`.
- `EventDetailsSheet_UsesTokensOnly`: opens `@layer pages`, no colour literal (hex, rgb, hsl, named), no important flag, no `order` property, no keyframes, no `transition: all`.
- `SpectatingFigureRule_UsesTokensOnly`: the `.avail-count-spectating` block of `components.css` exists and holds no literal and no important flag.
- `FourButtonGroup_CarriesNoVendorFlexUtility`: the element in `Details.cshtml` whose class list holds `answer-buttons` carries none of `d-flex`, `flex-wrap`, `flex-fill`, and no button inside it carries `flex-fill`.
- `Scanners_FlagWhatTheyForbidAndAllowWhatTheyPermit`: each scanner fires on a known-bad sample and stays quiet on a clean one (commented-out code, a `src` script, a token name, a longer class name, a sibling group that keeps its utilities).

Self-test proof: the known-bad on-event handler sample was replaced by a clean string and the class re-run; `Scanners_FlagWhatTheyForbidAndAllowWhatTheyPermit` failed ("Expected InlineCode(...) to contain 1 item(s), but found 0"), then the file was restored and the class passed (6 of 6).

## Census (`~/qb-ui-review/phase-104/counts-after.json`, script `tools/census-104.py`)

All 15 counts are 0: inline style attribute, style element, inline script, on-event attribute and `Html.Raw` across the seven views; colour literal, important flag, `order` property, keyframes and `transition: all` in `event-details.css`; spectating rule missing, literal and important flag in `components.css`; vendor flex utility on the answer group; planning references across the 68 phase files.

## Checks against the baseline (6f74dbd6)

- **File list:** the verify script found no file the phase changed missing from `PhaseSourceFiles` (`ok`).
- **Untouched paths (`git diff --quiet`, exit 0):** `WaitlistOrdering.cs`, `SessionReminderJob.cs`, `QuestMoveRepository.cs`, `EventMoveRepository.cs`, `FeedRevisionStamper.cs`, `CalendarSubscriptionService.cs`, `Views/Quest`, `Views/Shared/_Calendar.cshtml`, `Views/Calendar/Index.Mobile.cshtml`, `Views/Agenda`, `tokens.css`, `shell.mobile.css`, `event-forms.css`, `legacy-pages.css`, both main layouts, `appsettings.json`.
- **Feed writer:** one hunk, at lines 261 to 278, inside `BuildSummary` (lines 256 to 283): a comment reworded and the `VoteType.Spectator => " (spectating)"` arm.
- **Feed writer tests:** two added facts, the Spectator theory row, and exactly two removed lines: the old comment line and the length `3` line (now `4`, comment saying "fifth member"), the sanctioned tripwire edit.
- **components.css:** one hunk, adding the `.avail-count-spectating` rule (`white-space: nowrap`) and its comment.
- **Tripwires:** `VoteTypeExtensionsTests.cs` and `EventsOverviewAggregationTests.cs` both call `Enum.GetValues<VoteType>()`.

## Test inventory

`tests-before.txt` 5394 lines; `tests-after.txt` 5487 lines (`dotnet test --list-tests`, both projects, sorted). Comparing sorted multisets with `comm`, no starting name is missing from the after list; 93 names were added. `tests-renamed.md` is empty (no rename was made). No test was deleted and no guard list entry removed.

## Verification

- `dotnet build`: succeeded, 0 errors.
- Unit: 1862 passed, 0 failed, 0 skipped.
- Integration: 3624 passed, 17 skipped, 0 failed (3641 total; the 17 skips are the SQL Server migrator facts that already skipped, and the six new guard facts account for the rise from 3618).
- Port 8360 was stopped for the build and tests and restarted on the working tree afterwards.

## Self-Check: PASSED

- `QuestBoard.IntegrationTests/Tests/EventSpectatorGuardTests.cs` exists; commit `1441ff8b` exists.
- `counts-after.json`, `tests-after.txt`, `tests-renamed.md` and `tools/census-104.py` exist in the phase review folder.

## Deviations from Plan

### Auto-fixed Issues

None. The plan executed as written; the three Task 2 guard facts (sheet, components rule, four-button group) were written together with Task 1's class and landed in the same test commit, so Task 2 made no separate repository commit (its artifacts, the census, `tests-after.txt` and `tests-renamed.md`, live outside the repository).

### Gate 1 driven changes

None needed: the guards do not depend on item 1 or item 9 beyond the already-approved Spectating figure rule (own line, no dot).

## Known Stubs

None.

## Threat Flags

None. No endpoint, auth path, file access or schema change was added; the plan adds one test file.

## Commits

- `1441ff8b` test(104-18): guard the spectator answer's sources, views, sheets and answer-button group
