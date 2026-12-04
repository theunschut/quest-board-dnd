---
phase: 104-spectator-event-signup
plan: 10
subsystem: event-series
tags: [event-series, spectator, template-sweep, feed-revision, tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-04 AllowSpectators on EventSeriesEntity, EventSeries and the column; 104-06 the Edit copy of the option and the SetAvailability refusal"
provides:
  - "A recurring series created with 'Allow spectators' ticked stores the option on the series and on every occurrence it generates, on the first pass and on every top-up"
  - "'This and future events' carries the option to the series template and to every future occurrence still matching the old template; a separately changed occurrence is skipped"
  - "bool allowSpectators on the three template signatures, with every call site explicit"
affects: [104-17]
tech-stack:
  added: []
  patterns: ["a per-event setting follows the series template exactly like title, description and start time"]
key-files:
  created:
    - QuestBoard.IntegrationTests/Controllers/EventSeriesSpectatorTests.cs
    - .planning/phases/104-spectator-event-signup/104-10-SUMMARY.md
  modified:
    - QuestBoard.Service/Controllers/Events/EventsController.cs
    - QuestBoard.Domain/Services/EventSeriesService.cs
    - QuestBoard.Domain/Interfaces/IEventSeriesService.cs
    - QuestBoard.Domain/Interfaces/IEventSeriesRepository.cs
    - QuestBoard.Domain/Interfaces/IEventRepository.cs
    - QuestBoard.Repository/EventSeriesRepository.cs
    - QuestBoard.Repository/EventRepository.cs
    - QuestBoard.UnitTests/Repository/EventSeriesMaterializationTests.cs
    - QuestBoard.UnitTests/Repository/EventSeriesRepositoryTests.cs
    - QuestBoard.UnitTests/Services/EventSeriesServiceTests.cs
    - QuestBoard.UnitTests/Repository/FeedRevisionStamperTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "The option is compared against the OLD series template in the sweep eligibility predicate, so an occurrence whose option was changed on its own counts as separately edited and is skipped"
  - "FeedRevisionStamper is untouched; the option is proven to be a non-feed field by a new theory row, so a toggle, directly or through the sweep, never raises FeedRevision"
status: complete
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 10: Recurring series option Summary

A recurring series now carries "Allow spectators" the way it carries title, description and start time: set on creation, copied onto every generated occurrence (first pass and nightly top-up), and carried forward by a "this and future events" save with separately edited occurrences skipped. It never rewrites a stored answer and never wakes calendar clients.

## What changed

- **Create and materialisation (Task 1, tracer).** `EventsController.CreateSeriesAsync` stores `viewModel.AllowSpectators` on the new series; `EventSeriesService.BuildOccurrenceFromTemplate` copies `series.AllowSpectators`. The first pass and `TopUpAsync` both go through that method, so nothing else was needed. Red first: the ticked create left the series false and the top-up fact failed; both went green with the two one-line changes.
- **Sweep (Task 2).** `ApplyTemplateToFutureAsync`, `SetTemplateAsync` and `ApplyTemplateToOccurrencesAsync` gained `bool allowSpectators` after `TimeOnly? startTime` with no default. The service eligibility predicate adds `occurrence.AllowSpectators == series.AllowSpectators` against the old template before `SetTemplateAsync` runs; both repositories assign the option on tracked entities and save once. `EventsController.Edit` passes `viewModel.AllowSpectators` in the ThisAndFutureEvents branch and its comment names the option.
- **Call sites touched (B11 re-counted at HEAD, matching the baseline).** `EventSeriesMaterializationTests`: 3 `ApplyTemplateToFutureAsync` calls pass `false`. `EventSeriesRepositoryTests`: 1 `ApplyTemplateToOccurrencesAsync` call passes `false`. `FeedRevisionStamperTests`: 1 `ApplyTemplateToOccurrencesAsync` call passes `false` (only the argument inserted, nothing else in that sweep fact changed). `EventSeriesServiceTests`: the 3 substitute and `Received` lines take `Arg.Any<bool>()` and the `service.ApplyTemplateToFutureAsync(...)` call passes `false`, so 4 signature-changing sites there. No assertion in any pre-existing fact changed.
- **Stamper row.** `AllowSpectators` was added to `Event_ChangingOnlyAFieldTheFeedDoesNotShow_LeavesTheRevisionAndStampUntouched` and to `ChangeEventNonFeedField`; FeedRevision stays 1 and FeedRevisedAt stays as seeded. `FeedRevisionStamper.cs`, `EventMoveRepository.cs` and the views were not touched.
- **Answers kept.** `ThisAndFuture_SwitchingSpectatorsOff_KeepsStoredAnswers` creates a series allowing spectators, seeds a member's Spectator answer on the third occurrence, saves the first with ThisAndFutureEvents and only the hidden false, and asserts the series and every occurrence are false while the answer is still 3.
- **New facts.** Integration: `CreateRecurring_WithSpectatorsAllowed_EveryOccurrenceAllowsSpectators` (also posts `availability=3` and gets 200), `CreateRecurring_Unticked_NoOccurrenceAllowsSpectators`, and the answers-kept fact. Unit: `TopUpAsync_SeriesAllowingSpectators_NewOccurrencesAllowSpectators`, `ApplyTemplateToFutureAsync_CarriesAllowSpectatorsToEligibleOccurrencesAndTemplate`, `ApplyTemplateToFutureAsync_SkipsOccurrenceWhoseOptionWasChangedSeparately`, `SetTemplateAsync_WritesAllowSpectators`, `ApplyTemplateToOccurrencesAsync_WritesAllowSpectatorsOnGivenIdsOnly`, plus the stamper theory row. The seed helpers in `EventSeriesMaterializationTests` gained an optional `allowSpectators = false`, so existing calls are unchanged.

This closes the server work before Gate 1; the form checkbox for creating a series arrives with the 104-17 slice.

## Verification

- Task 1: integration `EventSeriesSpectatorTests` and `EventSeriesTenantIsolationTests` 14 passed; unit `EventSeriesMaterializationTests` and `AmbientClockSeamTests` 92 passed.
- Task 2: unit `EventSeries`, `FeedRevisionStamperTests`, `FeedRevisionWriteSeamTests`, `AmbientClockSeamTests`, `Migrator` 229 passed; integration `EventSeriesSpectatorTests`, `EventSeriesTenantIsolationTests`, `CalendarFeedEventRevisionTests` 26 passed.
- Acceptance greps: `bool allowSpectators` appears once in each of the three interface files; `occurrence.AllowSpectators == series.AllowSpectators` once; `AllowSpectators = series.AllowSpectators` once; no planning IDs in the touched source; `git diff --name-only HEAD` for `FeedRevisionStamper.cs`, `EventMoveRepository.cs` and the Views printed nothing before the task commit.
- `dotnet build`: 0 errors. Full `dotnet test` with 8360 not running: unit 1862 passed, 0 failed, 0 skipped; integration 3590 passed, 0 failed, 17 skipped (previous totals 1856 and 3587, plus 6 and 3 new facts).

## Deviations from Plan

None. The first draft of the ticked-create fact posted the hidden false before the true; a checkbox posts the true first, so the order was corrected in the test before the tracer commit.

## Known Stubs

None.

## Threat Flags

None. The sweep still runs only after `Edit`'s active-board refusal and uses that series' own occurrence ids; no new endpoint, query or write path was added.

## Self-Check: PASSED

- d8f19c5b (tracer) and 0170aa27 (sweep and signatures) exist on milestone/v9-rolling-improvements.
- `EventSeriesSpectatorTests.cs` exists; `grep` confirms the allowSpectators signatures and the eligibility comparison.
