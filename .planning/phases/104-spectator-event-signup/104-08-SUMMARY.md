---
phase: 104-spectator-event-signup
plan: 08
subsystem: overview-data
tags: [availability-overview, my-agenda, spectator, classification, view-model, tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-04 Event.AllowSpectators; 104-06 VoteType.Spectator"
provides:
  - "AvailabilityCellState.Spectator, chosen explicitly by ClassifyCell for answered and unanswered rows"
  - "A classification tripwire over Enum.GetValues<VoteType>()"
  - "EventAvailabilityRow.SpectatorCount and EventOverviewRowViewModel.SpectatorCount, kept apart from the Yes, confirmed and Maybe figures"
  - "EventOverviewRowViewModel.AllowSpectators mapped from the row's event"
affects: [104-15, 104-16]
tech-stack:
  added: []
  patterns: ["every enum answer is named in the classifier; the catch-all only covers undefined stored values, and a table-driven fact fails when a new member is not classified"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-08-SUMMARY.md
  modified:
    - QuestBoard.Domain/Enums/AvailabilityCellState.cs
    - QuestBoard.Domain/Services/EventService.cs
    - QuestBoard.Domain/Models/EventAvailabilityRow.cs
    - QuestBoard.Service/ViewModels/EventViewModels/EventOverviewRowViewModel.cs
    - QuestBoard.Service/Automapper/ViewModelProfile.cs
    - QuestBoard.UnitTests/Services/EventsOverviewAggregationTests.cs
    - QuestBoard.UnitTests/Services/CrossBoardAgendaTests.cs
    - QuestBoard.UnitTests/ViewModels/EventsOverviewViewModelMappingTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "A retained spectator on an event with the option switched off still counts in SpectatorCount; the view model's AllowSpectators tells the view whether to show the figure"
status: complete
actuals:
  tokens: 11000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 08: Overview data Summary

The overviews now know about spectators: a sixth `Spectator` cell state chosen explicitly by `ClassifyCell` (with a tripwire over every `VoteType`), a `SpectatorCount` that never touches the Yes, confirmed or Maybe figures, and `AllowSpectators` on the overview row view model. No view, partial or stylesheet changed.

## What changed

- **Sixth state.** `AvailabilityCellState.Spectator` is appended after `UnconfirmedYes`, so the existing positional values are unchanged; the header comment now describes six states.
- **Explicit classification.** `ClassifyCell` keeps its leading guard (an unanswered row can only become `UnconfirmedYes` when it is a Yes) and now names `Yes`, `Maybe`, `Spectator` and `No` explicitly. The fallback arm `_ => AvailabilityCellState.ConfirmedNo` stays last for undefined stored values only. An answered or unanswered Spectator row classifies as Spectator.
- **Tripwire.** `EventOverviewMapping_EveryAnswer_HasAnExplicitClassification` holds a table of expected states keyed by `VoteType`, asserts its keys equal `Enum.GetValues<VoteType>()` (with a message asking for a new member to be classified), and checks one answered row per member.
- **My Agenda.** `BuildAgendaRow` already routes both the viewer's own cell and each roster entry through `ClassifyCell`, so no agenda code changed; `CrossBoardAgenda_ViewerSpectates_MyCellAndRosterEntryAreSpectator` pins `MyCell` and another member's roster `Cell`.
- **Counts.** `BuildRow` adds `SpectatorCount` (answers equal to Spectator). The Yes, confirmed and Maybe expressions are untouched. `EventOverviewCounts_Spectators_AreCountedSeparatelyAndNeverAsYesOrMaybe` gives YesCount 2, ConfirmedYesCount 1, MaybeCount 1, SpectatorCount 2; a second fact shows a retained spectator on a switched-off event still counts.
- **View model.** `EventOverviewRowViewModel` gains `SpectatorCount` (by name) and `AllowSpectators` (`ForMember` from `src.Event.AllowSpectators`). `EventOverviewMapping_Row_CopiesSpectatorCountAndTheOption` covers the allowing and switched-off cases.

## Interim note

Until the cell markup is built after Gate 1 (104-15), the cell partial's existing default arm draws the new state as the "No signup" dash. The legend entry, the Spectator cell and the "Spectating" figure are not built in this plan.

## Verification

- Task 1: unit subset (aggregation and agenda) 29 passed; integration subset (overview, tenant isolation, agenda) 42 passed.
- Task 2: unit subset 36 passed; integration subset (overview, mobile style, conversion guard) 50 passed.
- `git diff --name-only HEAD -- QuestBoard.Service/Views QuestBoard.Service/wwwroot` printed nothing before each task commit. No GSD IDs in the changed source files.
- `dotnet build`: 0 errors. Full `dotnet test` with 8360 not running: see the counts in the hand-off report.

## Deviations from Plan

None in scope. Two notes on process: the Task 1 red state was a compile failure (the new enum member did not exist yet), and the Task 2 tests were written together with the change rather than run red first; both were then run green. The first full `dotnet test` hit the documented transient `0x80131506` CLR error and was re-run once.

## Known Stubs

None.

## Threat Flags

None. No query changed; rows still come from the board-filtered reads and the agenda's membership re-check, and the tenant isolation facts stay green.

## Self-Check: PASSED

- 9dfbf4f9 (classification and tripwire) and 8b86bf6c (count and view model) exist on milestone/v9-rolling-improvements.
- `grep -nF "VoteType.Spectator => AvailabilityCellState.Spectator" QuestBoard.Domain/Services/EventService.cs` lists one line; `src.Event.AllowSpectators` appears once in `ViewModelProfile.cs`.
