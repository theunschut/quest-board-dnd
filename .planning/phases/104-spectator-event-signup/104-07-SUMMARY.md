---
phase: 104-spectator-event-signup
plan: 07
subsystem: event-lifecycle-backstop
tags: [event-signup, repository, spectator, campaign-board, board-move, tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-04 AllowSpectators storage; 104-06 VoteType.Spectator, the 0-3 range and the controller refusal"
provides:
  - "EventSignupRepository.SetAvailabilityAsync refuses Spectator on an event that does not allow it, for any caller"
  - "Repository facts for refusal, storage and the retained-spectator switch"
  - "Campaign and board-move facts pinning that automation and moves never invent or alter a spectator answer"
affects: [104-14]
tech-stack:
  added: []
  patterns: ["the existence check and the option read are one projection through the board-filtered Events set, so a cross-board event still reads as not found"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-07-SUMMARY.md
  modified:
    - QuestBoard.Repository/EventSignupRepository.cs
    - QuestBoard.UnitTests/Repository/EventSignupRepositoryTests.cs
    - QuestBoard.IntegrationTests/Controllers/EventsControllerIntegrationTests.cs
    - QuestBoard.UnitTests/Repository/BoardMoveEventRepositoryTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "The repository refuses only a new Spectator write on a non-allowing event; it never rewrites a stored answer, so a retained spectator keeps theirs until they change it themselves"
status: complete
actuals:
  tokens: 16000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 07: Event lifecycle backstop Summary

The repository now refuses a spectator answer on an event that does not allow it for any caller that skips the controller, and two pins prove campaign automation and board moves leave the option and spectator answers alone. No view, no automatic-row write site and no move code changed.

## What changed

- **Backstop.** `SetAvailabilityAsync` replaced its `AnyAsync` existence check with a projection of `AllowSpectators` as a nullable bool through the same board-filtered `Events` set (the original check took the cancellation token, and so does this). A null result still throws `ArgumentException("Event not found", ...)`. A `Spectator` answer on an event where the option is off throws `InvalidOperationException("This event does not allow spectators.")` before any row is read or added. The writes still go through the tracked entity.
- **Three repository facts.** `SetAvailabilityAsync_Spectator_OnEventThatDoesNotAllowIt_ThrowsAndWritesNoRow` failed before the change ("no exception was thrown") and passes after. `SetAvailabilityAsync_Spectator_OnAllowingEvent_StoresSpectatorWithAnsweredStamp` and `SetAvailabilityAsync_RetainedSpectator_OnSwitchedOffEvent_CanChangeToYes` (CreatedAt kept, UpdatedAt advanced) pin storage and the switch-away. The existing not-visible-through-active-board fact is unedited and passes.
- **Campaign pin.** `Create_CampaignBoard_WithSpectatorsAllowed_AutoRowsStayUnconfirmedYes` posts the ticked checkbox pair on a campaign board: three rows, all Yes, none Spectator, all with a null `UpdatedAt`.
- **Board-move pin.** `Apply_KeepsTheOptionAndAKeptSpectatorAnswer` sets the option and a kept answered row to Spectator before the move; afterwards the event still allows spectators and the row is still 3 with both timestamps as seeded.
- **Untouched.** `EventRepository`, `GroupRepository`, `EventMoveRepository` and every view are unchanged (diff check empty). The controller still answers 400 first, so the backstop fires only for a non-controller caller.

## Verification

- Task 1 verify: unit subset 27 passed; integration subset 11 passed. With the repository change reverted, the refusal fact failed and the other 11 repository facts passed.
- Task 2 verify: integration subset 59 passed; unit subset 30 passed. Both new facts passed at once, as planned.
- `dotnet build`: 0 errors. Full `dotnet test` with 8360 not running: unit 1847 passed, 0 failed, 0 skipped; integration 3585 passed, 0 failed, 17 skipped (the existing SQL Server dependent skips).

## Deviations from Plan

None - plan executed exactly as written. The tests and the source change for Task 1 were written together, then the source change was set aside briefly to show the refusal fact failing before restoring it.

## Known Stubs

None.

## Threat Flags

None. The repository entry point, the Create binder and the board move are all in the plan's threat register.

## Self-Check: PASSED

- da450d7d (repository backstop and facts) and e3ac1443 (campaign and board-move pins) exist on milestone/v9-rolling-improvements.
- `EventSignupRepository.cs` contains the refusal sentence once and no planning references.
