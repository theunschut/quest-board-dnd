---
phase: 104-spectator-event-signup
plan: 05
subsystem: quest-vote-containment
tags: [vote-type, backstops, waitlist, signup, integration-tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-01 baseline keys (B03, B04, B16); 104-04 storage plan, VoteType still No, Maybe, Yes"
provides:
  - "VoteTypeExtensions.IsQuestVote(this VoteType): true exactly for No, Maybe and Yes"
  - "ArgumentOutOfRangeException backstops in QuestService.ChangeVoteAsync, PlayerSignupRepository.ChangeVoteAsync, PlayerSignupService.UpdatePlayerDateVotesAsync and a new PlayerSignupRepository.AddAsync override"
  - "VoteTypeExtensionsTests tripwire that fails when VoteType gains a member nobody classified"
  - "QuestSpectatorVoteGuardTests with Yes and Maybe end-to-end controls for the three quest vote entry points"
affects: [104-06, 104-07]
tech-stack:
  added: []
  patterns: ["one shared predicate in QuestBoard.Domain.Extensions guards every quest write that takes a vote", "the repository AddAsync override is the single choke point for every signup creation"]
key-files:
  created:
    - QuestBoard.Domain/Extensions/VoteTypeExtensions.cs
    - QuestBoard.UnitTests/Extensions/VoteTypeExtensionsTests.cs
    - QuestBoard.UnitTests/Services/PlayerSignupServiceTests.cs
    - QuestBoard.IntegrationTests/Controllers/QuestSpectatorVoteGuardTests.cs
    - .planning/phases/104-spectator-event-signup/104-05-SUMMARY.md
  modified:
    - QuestBoard.Domain/Services/QuestService.cs
    - QuestBoard.Domain/Services/PlayerSignupService.cs
    - QuestBoard.Repository/PlayerSignupRepository.cs
    - QuestBoard.UnitTests/Services/QuestServiceTests.cs
    - QuestBoard.UnitTests/Repository/PlayerSignupRepositoryTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "The shared predicate and every backstop land before VoteType gains a member, so no plan ends with a quest write path that accepts an event-only answer"
  - "Signup creation is guarded once, in the repository AddAsync override, because a follow-up quest's imported players reach the repository without passing the service"
  - "VoteType.cs was not edited; the refusal facts use (VoteType)3, the next value the enum can take, so they keep holding when the member is appended"
status: complete
actuals:
  tokens: 21000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 05: Quest vote containment Summary

A quest date vote can now only hold Yes, Maybe or No at every domain and repository write that takes a vote, and the enum cannot grow without someone classifying the new member. The waitlist order ranks votes by their stored number, so this lands before the spectator answer is appended to `VoteType` in the next plan. No view, controller, stylesheet or migration changed.

## What changed

- **Predicate.** `VoteTypeExtensions.IsQuestVote` in `QuestBoard.Domain/Extensions` is a pattern over `No`, `Maybe` and `Yes`, so any other value, declared or not, is false. Its XML summary says why: an event-only answer would outrank Yes in the waitlist order.
- **Four backstops**, all throwing `ArgumentOutOfRangeException` with "A quest date vote can only be Yes, Maybe or No." before anything is written:
  - `QuestService.ChangeVoteAsync`, as its first statement, so the repository is never called.
  - `PlayerSignupRepository.ChangeVoteAsync`, as its first statement, so no date vote is added and `LastVoteChangeTime` stays as it was.
  - `PlayerSignupService.UpdatePlayerDateVotesAsync`, right after the spectator-role check, when any non-null posted vote is outside the set; the repository update is never called.
  - A new `PlayerSignupRepository.AddAsync` override that checks every date vote of the new signup before calling `base.AddAsync`. The open-signup POST and joining a finalized quest reach it through the service's inherited `AddAsync`, and a follow-up quest's imported players reach it directly from `QuestService`.
- **Seat logic untouched.** Everything in `QuestService` below `ChangeVoteAsync`'s new first statement, `WaitlistOrdering`, the other repository writes and the reminder job are unchanged.
- **`VoteType.cs` not edited.** `git diff --name-only HEAD -- QuestBoard.Domain/Enums/VoteType.cs` printed nothing before the task commit.

## Facts and controls

| Where | Fact |
|---|---|
| `VoteTypeExtensionsTests` | theory over the expectation dictionary (3 rows), `Expectation_CoversEveryDeclaredMember` tripwire, `IsQuestVote_IsFalseOutsideYesMaybeAndNo` over 3, 99 and -1 |
| `QuestServiceTests` | `ChangeVoteAsync_VoteOutsideYesMaybeNo_ThrowsBeforeTheRepositoryIsCalled` |
| `PlayerSignupRepositoryTests` | `ChangeVoteAsync_VoteOutsideYesMaybeNo_ThrowsAndStoresNothing`, `AddAsync_DateVoteOutsideYesMaybeNo_ThrowsAndStoresNothing`, plus an unplanned control `AddAsync_QuestDateVote_IsStored` (Maybe stores 1) |
| `PlayerSignupServiceTests` (new) | `UpdatePlayerDateVotesAsync_VoteOutsideYesMaybeNo_ThrowsAndSavesNothing`, `UpdatePlayerDateVotesAsync_QuestVotes_AreSaved` (Yes, Maybe, No and null) |
| `QuestSpectatorVoteGuardTests` (new, HTTP) | `ChangeVote_Yes_IsAccepted` (200, stored 2), `UpdateSignup_MaybeVote_IsStored` (redirect, stored 1), `SignupPost_MaybeDateVote_CreatesTheSignup` (redirect, one signup, one vote of 1) |

The unit refusal facts failed before the backstops existed and pass now. The HTTP facts are controls: model binding already refuses an undefined numeric, so they prove legitimate votes still flow through the new checks. The plan for the next step extends this class with the Spectator refusals and extends the tripwire dictionary.

## Test counts (8360 stopped, `dotnet build` then full `dotnet test`)

| Project | Passed | Failed | Skipped | Total | Before this plan |
|---|---|---|---|---|---|
| QuestBoard.UnitTests | 1839 | 0 | 0 | 1839 | 1826 |
| QuestBoard.IntegrationTests | 3574 | 0 | 17 | 3591 | 3571 passed, 17 skipped |

`dotnet build`: 0 errors, 55 warnings (none from this plan's files). The unit total rose by 13 (7 extension rows, 1 service, 3 repository, 2 signup service) and the integration total by 3.

## Baseline keys compared

| Key | Baseline | Now |
|---|---|---|
| B03 `IsQuestVote` in the quest service and repository | none | one line in `QuestService.cs`, `PlayerSignupRepository.cs` (twice) and `PlayerSignupService.cs` |
| B03 `override async Task AddAsync` in `PlayerSignupRepository.cs` | none | one line |
| B04 `VoteType` members | No, Maybe, Yes | unchanged |
| B16 planning-reference scan over the changed source files | prints nothing | prints nothing |

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Test seed] The `ChangeVote_Yes_IsAccepted` control seeds a selected signup**
- **Found during:** Task 1
- **Issue:** With an unselected signup and a free seat, the vote change runs the seat-filling update, whose clear-and-re-add of the signup's date votes throws a concurrency error on the EF InMemory provider and the endpoint answered 500. That path is pre-existing and untouched by this plan, and it would have failed before the change too, so it is not a regression.
- **Fix:** the control seeds the signup as already selected, which is the realistic case for a member changing a vote on a finalized quest and keeps the control on what it pins (the vote is stored as 2). A comment in the helper says so.
- **Files modified:** `QuestBoard.IntegrationTests/Controllers/QuestSpectatorVoteGuardTests.cs`
- **Commit:** cd24d7f9

**2. [Rule 2 - Coverage] Added `AddAsync_QuestDateVote_IsStored`**
- **Found during:** Task 2
- **Issue:** the plan pinned only the refusal at the repository; a legitimate vote through the new override was proven only over HTTP.
- **Fix:** one repository control fact storing a Maybe vote as 1.
- **Commit:** 836e3c48

None of these changed a plan outcome.

## Known Stubs

None.

## Threat Flags

None. The changes add refusals only; no endpoint, auth path or schema changed.

## Commits

- cd24d7f9: feat(104-05): refuse a quest vote outside Yes, Maybe and No on the vote-change path
- 836e3c48: feat(104-05): refuse a quest vote outside Yes, Maybe and No on the date-vote update and signup creation

## Self-Check: PASSED

All five created files exist, both task commits are in the log, and the full build and test run is green.
