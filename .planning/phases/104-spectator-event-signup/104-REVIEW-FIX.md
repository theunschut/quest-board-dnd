---
phase: 104-spectator-event-signup
fixed_at: 2026-12-04T00:00:00Z
review_path: /mnt/Data/repos/quest-board-dnd/.planning/phases/104-spectator-event-signup/104-REVIEW.md
iteration: 1
findings_in_scope: 2
fixed: 2
skipped: 0
status: all_fixed
---

# Phase 104: Code Review Fix Report

**Fixed at:** 2026-12-04
**Source review:** /mnt/Data/repos/quest-board-dnd/.planning/phases/104-spectator-event-signup/104-REVIEW.md
**Iteration:** 1

**Summary:**
- Findings in scope: 2
- Fixed: 2
- Skipped: 0

The four Info findings (IN-01 to IN-04) were out of scope for this run and were not touched.

## Fixed Issues

### WR-01: `PlayerSignupRepository.UpdateAsync` is the one vote-bearing writer without the quest-vote guard

**Files modified:** `QuestBoard.Repository/PlayerSignupRepository.cs`, `QuestBoard.UnitTests/Repository/PlayerSignupRepositoryTests.cs`
**Commit:** 8409ba8f
**Applied fix:** Extracted a private `EnsureQuestVotes` helper (the review's "better still" option) and call it from both `AddAsync` and `UpdateAsync`. `UpdateAsync` now throws `ArgumentOutOfRangeException` before the stored votes are cleared. Added `UpdateAsync_DateVoteOutsideYesMaybeNo_ThrowsAndKeepsStoredVotes`, which seeds an unselected signup with one Yes vote, so it never touches the seat-filling path that fails on EF InMemory. It failed before the fix (no exception thrown) and passes after. No positive-path `UpdateAsync` test was added, as that path clears and re-adds vote rows and is the known InMemory trouble spot.

### WR-02: A concurrent "switch spectators off" produces an unhandled 500 whose HTML body is dumped into an `alert()`

**Files modified:** `QuestBoard.Service/Controllers/Events/EventsController.cs`, `QuestBoard.Service/wwwroot/js/event-details.js`, `QuestBoard.IntegrationTests/Controllers/EventSpectatorAnswerTests.cs`, `QuestBoard.IntegrationTests/Tests/EventSpectatorGuardTests.cs`
**Commit:** a78a78fc
**Applied fix:**
- Controller: `SetAvailability` now wraps the service call in `try`/`catch (InvalidOperationException) when (availability == VoteType.Spectator)` and returns the same 400 as the pre-check. The refusal sentence moved into one private constant used by both returns, so the two paths cannot drift.
- Script: `submitAnswer` reads the response body only when `res.status >= 400 && res.status < 500` (the read is returned into the chain, so the outer `.catch` covers a body-read failure). Any other failing status shows a generic sentence in the existing `window.alert` style. No inline scripts or styles.
- Tests: `Spectate_OptionSwitchedOffAfterTheCheck_IsRefusedWithTheSameSentenceAndWritesNoRow` runs on a variant host whose `IEventSignupService` decorator switches the option off in the database and then calls the real service, so the real repository raises the real refusal. It returned 500 before the fix and returns 400 with the exact sentence and no signup row after. `AnswerScript_ShowsTheResponseBodyOnlyForAClientError` is a source-scan guard (the repo's existing pattern for the front-end modules) that pins the 4xx check ahead of the single body read; it failed before the fix. The script itself has no behavioural test (no JS test harness in the repo), only `node --check` and the guard.

**Status note:** neither finding is a pure logic-condition error, but the WR-02 `catch ... when` filter is a behavioural change, so a quick human look at the 4xx/5xx wording in the alert is reasonable.

## Verification

Build and tests ran in the main checkout on `milestone/v9-rolling-improvements` (no worktree, as instructed), with no app running on port 8360.

- `dotnet build`: succeeded, 0 errors (55 pre-existing warnings).
- Unit tests: 1863 passed, 0 failed, 0 skipped (was 1862; +1).
- Integration tests: 3629 passed, 0 failed, 17 skipped (was 3627 passed; +2).
- No CLR flake (0x80131506) appeared; no re-run was needed.

---

_Fixed: 2026-12-04_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
