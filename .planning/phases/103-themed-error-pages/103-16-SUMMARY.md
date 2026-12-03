---
phase: 103-themed-error-pages
plan: 16
subsystem: error-pages-closing-guards
tags: [error-pages, guards, census, skip-free, planning-references, untouched-paths, no-writes, no-logging]

requires:
  - phase: 103-themed-error-pages
    provides: the desktop page (103-13), the phone twin (103-14) and the AccessDenied fold (103-15)
provides:
  - NoReproductionFactIsLeftSkipped and its seeded self-test in ErrorPagesGuardTests
  - PhaseSourceFiles complete against the phase diff (57 of 57 QuestBoard.* and docs/ files, the guard file itself excepted by design)
  - ErrorController without its warning log line, so the phase adds no log call
  - ~/qb-ui-review/phase-103/counts-after.json (all zero), tests-after.txt, tools/counts-103.py
affects: [103-17, 103-18]

actuals:
  tokens: 2300
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A skip guard that recognises every xunit way to keep a fact from running (Skip, SkipUnless, SkipWhen, SkipType, Assert.Skip*, Skippable attributes, Explicit), proven by seeding each one"

key-files:
  created:
    - .planning/phases/103-themed-error-pages/103-16-SUMMARY.md
  modified:
    - QuestBoard.IntegrationTests/Tests/ErrorPagesGuardTests.cs
    - QuestBoard.Service/Controllers/ErrorController.cs

key-decisions:
  - "The warning ErrorController logged when the membership side read failed was removed: the phase decision is no new logging, and the closing logging check found it as the one log call added since the baseline. The read still fails safe by leaving Switch board out. Listed for Gate 2."
  - "The 18-route registry is cited, not re-counted: the unit fact CrossBoardLinkRegistryTests.RegisteredRoutes_HasExactly18Entries already pins it"
  - "The operator answered pageGateCounts yes, so the skip guard has no exception: every hidden-record fact, the board-page one included, must run"

requirements-completed: [D-01, D-06, D-13, D-18]

duration: 40min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 16: Closing Guards Summary

**The phase's invariants are now proven. The census is zero, no hidden-record fact can be skipped, the planning-reference scan covers every file the phase changed, every untouched path is byte-identical to the baseline, no write and no EF package were added, and there is no new log call. Getting there meant removing one warning line from ErrorController.**

## Performance

- **Tasks:** 3 of 3
- **Completed:** 2026-12-03
- **Repository files changed:** 2 (ErrorPagesGuardTests.cs, ErrorController.cs), plus this SUMMARY, STATE.md and ROADMAP.md

## Checks and results

### The skip-free guard (Task 1, tracer)

- `NoReproductionFactIsLeftSkipped` reads `CrossBoardHiddenRecordTests.cs`. It requires at least one `[Fact`, strips comments, and fails on any `Skip`, `SkipUnless`, `SkipWhen` or `SkipType` argument, any `Assert.Skip`, `Assert.SkipUnless` or `Assert.SkipWhen` call, a `SkippableFact` or `SkippableTheory`, or `Explicit = true`.
- The reproduction class holds 15 facts and none is skipped. The operator answered `pageGateCounts` yes, so the board-page fact gets no exception.
- `SkipScanner_FlagsEverySeededSkipAndAllowsPlainFactsAndComments` seeds seven skip forms and a clean sample that mentions skips only in comments and a local variable.
- **Tried once:** with `[Fact(Skip = ...)]` seeded on the board-page fact in the real class, and the first seeded sample in the self-test replaced by a plain `[Fact]`, both facts failed (2 failed, 21 passed). Both edits were reverted, and the guard class then passed 23 of 23.
- The registry: `CrossBoardLinkRegistryTests.RegisteredRoutes_HasExactly18Entries` (unit) still pins 18 routes, and the guard's comment cites it. No switch to a non-member board is pinned by the boundary and hidden-record facts, which all pass.

### The test inventory

`tests-after.txt` holds 5387 rows: the sorted `--list-tests` output of both projects, with duplicate display rows kept as in `tests-before.txt`, which has 4713. `tools/tests-compare.py` and the plan's own one-liner both print `ok`.

8 rows of the baseline are missing by exact name. They belong to 6 renamed methods, all recorded in `tests-renamed.md`:

| Old | New |
|-----|-----|
| CrossBoardOracleParity_UnresolvableEntity_Returns404WithEmptyBody | ..._ScriptGetsAnEmptyNotFoundAndANavigationGetsTheFixedPage |
| DungeonMasterOnActiveBoard_PlayerOnTargetBoard_IsRefusedTheQuestEditPage | ..._IsNotSwitchedAndGetsTheAnswerANonexistentIdGets |
| ResolvedDraftShopItem_SwitchesTheBoardAndLetsThePageDecideForItself | ResolvedDraftShopItem_ForAPlayerOfThatBoard_IsNotSwitchedAndGetsTheAnswerANonexistentIdGets |
| AccessDenied_Get_ShouldReturnSuccessWithGeneralizedCopy | AccessDenied_Get_AsANavigation_ShouldReturnForbiddenWithGeneralizedCopy |
| AccessDenied_SignedOut_OffersTheLogInLinkWithTheLayoutOfTheUserAgent (2 rows) | AccessDenied_SignedOut_AnswersForbiddenAndOffersLogInWithTheLayoutOfTheUserAgent |
| AccessDenied_SignedIn_AsksTheMemberToContactAnAdministratorInsteadOfOfferingLogIn (2 rows) | AccessDenied_SignedIn_AnswersForbiddenAndAsksTheMemberToContactAnAdministratorInsteadOfOfferingLogIn |

No other row is missing, even counting duplicates.

### The census (Task 2)

`tools/counts-103.py` (phase scratch root) wrote `counts-after.json`. Every total is 0:

| Scope | Metric | Count |
|-------|--------|-------|
| ErrorPage, ErrorPage.Mobile, _Layout.Error, _Layout.Error.Mobile | style attributes, style elements, inline scripts, on-event attributes | 0, 0, 0, 0 |
| error.css, error.mobile.css | hex, rgb(), hsl(), !important | 0, 0, 0, 0 |
| ErrorPage.Mobile, _Layout.Error.Mobile, error.mobile.css | media queries | 0 |
| error-actions.js | markup from strings (innerHTML, insertAdjacentHTML, document.write, on-handler and style attributes, eval) | 0 |

Each pattern was also seeded once against a sample, and each one fired.

### The phase file list

- `git diff --name-status BASELINE_SHA HEAD`, restricted to `QuestBoard.*` and `docs/`, minus the deleted `Views/Shared/AccessDenied.cshtml`, gives 57 files.
- Three were missing from `PhaseSourceFiles` and were appended: `AmbientClockSeamTests.cs`, `QuestBoardEmptyStateTests.cs` and `QuestBoard.Domain.csproj`. Each passed a pre-scan before it was added.
- The 57th is `ErrorPagesGuardTests.cs` itself, which stays out by design because it has to name the shapes it forbids.
- `PhaseSourceFiles_CarryNoPlanningReferences` passes.
- One listed file is unchanged since the baseline (`CrossBoardRouteCoverageTests.cs`). It stays listed, because the list only grows.

### Untouched paths, seam, packages, writes, logging

| Check | Result |
|-------|--------|
| `git diff --quiet` from BASELINE_SHA over tokens.css, components.css, shell.css, shell.mobile.css, legacy-pages.css, _Layout, _Layout.Mobile, _Layout.GroupPicker, Areas/Platform/Views/Shared, GroupService, GroupRepository, IGroupService, IGroupRepository, CalendarFeedWriter, CalendarSubscriptionService, FeedRevisionStamper, appsettings.json, appsettings.Development.json | exit 0 (all exist, all unchanged) |
| HtmlHelperExtensions.cs | unchanged |
| `CrossBoardIgnoreQueryFiltersSeamTests.AllowedCallSites` | file unchanged since the baseline; five entries (EventSignup, Event, Group, Quest and CrossBoardLink repositories), which match the five production callers exactly |
| EF packages in Service or Domain | none added. The only csproj change in the range is the HtmlSanitizer version bump in Domain (74ce2a6a, a dependency fix outside the phase). Service's `Microsoft.EntityFrameworkCore.Tools` was already present at the baseline. |
| Added lines under Domain and Repository that save, add, remove, update, attach, set entity state, run raw SQL or a bulk update | none |
| Added log calls under Service, Domain and Repository | **one found**: `logger.LogWarning(...)` in `ErrorController` (added in 5267ac20). Removed in 3b36f6af, so there are now none. The scope option is configuration only (`Logging__Console__IncludeScopes=true` in the deployment environment and the setup guide), not code. |

### Suites and build (Task 3)

| Check | Result |
|-------|--------|
| `dotnet build` | 0 errors (55 existing warnings) |
| Unit suite | 1826 passed, 0 failed |
| Integration suite | 3560 passed, 17 skipped (the existing SQL-Server-gated facts), 0 failed. That is 2 more than after the previous plan: the skip guard and its self-test. |
| `ErrorPagesGuardTests`, `UiFoundation*` and `ErrorPage*` after the logging fix | 289 passed, including the membership-read-failure facts, which still leave Switch board out |

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] ErrorController added a log call against the phase decision of no new logging**
- **Found during:** Task 2 (logging diff check)
- **Issue:** a failed board-membership read on the error page was logged at warning level. The phase decision and this plan's truth allow no new log call.
- **Fix:** removed the warning line and the controller's logger parameter. The catch still answers false, so Switch board is left out and the page renders. A plain comment says the omission is deliberate. No test pinned the warning.
- **Files modified:** QuestBoard.Service/Controllers/ErrorController.cs
- **Commit:** 3b36f6af

**2. [Rule 2 - Missing coverage] Three changed files missing from PhaseSourceFiles**
- **Found during:** Task 2 (file list check)
- **Fix:** appended them. They come from in-range commits that carry no phase tag (the HtmlSanitizer bump, the empty-state date fix, the ambient-clock allow-list).
- **Commit:** b304cee3

### Process notes

- **Tracer gate:** the run is not in auto mode, but the plan is `autonomous: true`, and the tracer is a test-only guard whose `<verify>` is fully automated. It was re-run green after the commit, without stopping for a human check.
- **No other source edit:** no census finding needed a fix.

## For Gate 2

- **Decision:** keep the warning removed (recommended, because it follows the no-new-logging decision), or restore it by reverting 3b36f6af. With it removed, a membership-read failure on an error page leaves no trace beyond the missing Switch board button.
- `CrossBoardHiddenRecordTests` still has a section comment saying the reproduction facts "fail today". It is stale now that they all pass. This plan only adds guards, so the comment was left alone. A one-line wording fix is left for whoever next edits the file.

## Known Stubs

None.

## Threat Flags

None. T-103-SC: no package added (csproj diff checked). T-103-53: the skip guard has a seeded self-test, and the inventory comparison is clean. T-103-54: no write lines, and the seam list is unchanged. T-103-55: untouched paths verified.

## Next

103-17 (AFTER sweep), then 103-18 (Gate 2 and hand-off).

## Self-Check: PASSED

Commits 88b44fa0, 3b36f6af and b304cee3 exist; counts-after.json, tests-after.txt and tools/counts-103.py exist in the phase scratch root; ErrorPagesGuardTests.cs contains NoReproductionFactIsLeftSkipped.
