---
phase: 104-spectator-event-signup
plan: 09
subsystem: calendar-feed
tags: [calendar-feed, spectator, summary-suffix, feed-revision, tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-06 VoteType.Spectator and the extended CalendarFeedWriterTests tripwire"
provides:
  - "' (spectating)' suffix on a spectator's own calendar feed entry, in the same style as ' (maybe)' and ' (declined)'"
  - "Pins that a Spectator entry differs from the same Yes entry only in its SUMMARY line"
  - "An HTTP fact that answering Spectator (posted as 3) moves only that reader's stamp and never SEQUENCE"
affects: [104-15, 104-16]
tech-stack:
  added: []
  patterns: ["a guarded writer changes by one switch arm; the contract is pinned by additive tests only"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-09-SUMMARY.md
  modified:
    - QuestBoard.Domain/Services/CalendarFeedWriter.cs
    - QuestBoard.UnitTests/Services/CalendarFeedWriterTests.cs
    - QuestBoard.IntegrationTests/Tests/CalendarSubscriptionFeedTests.cs
    - QuestBoard.IntegrationTests/Tests/CalendarFeedEventRevisionTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Only the event-source switch in BuildSummary gains an arm; the quest-source path is untouched, so a quest entry never carries a suffix"
status: complete
actuals:
  tokens: 6000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 09: Calendar feed suffix Summary

A member who answered Spectator now sees that event in their own calendar feed as `[Board] Title (spectating)`; the entry is otherwise byte-identical to the Yes entry, and the revision rules (SEQUENCE, stamps, ETag, 304) behave exactly as they do for Maybe.

## What changed

- **Writer.** `CalendarFeedWriter.BuildSummary` gains `VoteType.Spectator => " (spectating)"` after the `VoteType.No` arm, inside the existing event-source switch. The comment above the switch was reworded so it stays true: the answer markers are maybe, declined and spectating, each for a chosen answer; every Yes renders plain; there is no marker for the never-answered case. The diff of the file is 5 insertions and 3 deletions, all inside `BuildSummary`.
- **Not edited.** `CalendarSubscriptionService.cs` and `FeedRevisionStamper.cs` were not touched, and no existing test, helper or assertion was edited. The one sanctioned pin edit (the tripwire extension) was made in 104-06 and not repeated.
- **Pins.**
  - `Feed_MarksASpectatorAnswer` fetches the feed through the real subscription endpoint (red first: the title had no suffix) and finds `SUMMARY:[Spectator Suite Board] Spectator Suite Session (spectating)`.
  - `Write_SpectatorAnswer_AppendsSpectatingSuffix` pins the unescaped SUMMARY.
  - `Write_SpectatorAnswer_DiffersFromAYesEntryOnlyInTheSummary` writes the same entry as Yes and as Spectator (with a non-default sequence), unfolds both, and asserts equal line counts and exactly one differing line, which is the SUMMARY.
  - `Feed_ReaderSpectates_MovesOnlyThatReadersStampAndNeverTheSequence` posts `3` (the value the Spectate button sends): reader A keeps the UID, the SUMMARY ends ` (spectating)`, SEQUENCE stays 1, the stamp is on or after the moment before the post, and A's ETag changes. Reader B's body and ETag are unchanged and B's conditional fetch answers 304.
- **Helpers.** `SeedEventAsync` in `CalendarSubscriptionFeedTests` and in `CalendarFeedEventRevisionTests` gained an optional `allowSpectators = false` parameter, so every existing call is unchanged.

## Verification

- Task 1: `CalendarSubscriptionFeedTests` red (1 failed, 29 passed) before the writer arm, then 30 passed; unit `CalendarFeedWriterTests` and `AmbientClockSeamTests` 144 passed.
- Task 2: unit `CalendarFeedWriterTests` and `FeedRevisionStamperTests` 113 passed; integration `CalendarFeedEventRevisionTests` and `CalendarSubscriptionFeedTests` 41 passed. The diff of the unit test file is additions only.
- `grep -nF "(spectating)" QuestBoard.Domain/Services/CalendarFeedWriter.cs` lists one line. `git diff --name-only HEAD` for the subscription service and the stamper printed nothing before the task commit.
- `dotnet build`: 0 errors. Full `dotnet test` with 8360 not running: unit 1856 passed, 0 failed, 0 skipped; integration 3587 passed, 0 failed, 17 skipped.

## Deviations from Plan

None. The Task 2 facts pin behaviour Task 1 already delivered, as the plan states, so they were written and run green rather than run red first.

## Known Stubs

None.

## Threat Flags

None. No query changed: entries stay rooted at the reader's own signup rows, so the suffix can only describe the reader's own answer, and reader B's untouched body is asserted.

## Self-Check: PASSED

- 2620f6e3 (writer arm and tracer fact) and 388a7096 (pins) exist on milestone/v9-rolling-improvements.
- `QuestBoard.Domain/Services/CalendarFeedWriter.cs` contains `VoteType.Spectator => " (spectating)"` once.
