---
phase: 104-spectator-event-signup
plan: 06
subsystem: spectator-answer
tags: [vote-type, event-signup, set-availability, quest-guards, integration-tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-04 AllowSpectators storage and migration; 104-05 IsQuestVote predicate, quest backstops and tripwire"
provides:
  - "VoteType.Spectator = 3, an event-only answer appended so No 0, Maybe 1 and Yes 2 keep their stored meaning"
  - "EventSignupEntity answer range widened to 0-3"
  - "EventsController.Edit copies AllowSpectators; SetAvailability refuses Spectator on a non-allowing event with a 400"
  - "ChangeVote, UpdateSignup and the open-signup POST refuse any non-quest vote"
  - "EventSpectatorAnswerTests and the Spectator refusals in QuestSpectatorVoteGuardTests"
affects: [104-07, 104-14]
tech-stack:
  added: []
  patterns: ["one predicate (IsQuestVote) guards the quest edge in the controller and the domain behind it", "an option-only Edit stores the setting without raising the feed revision"]
key-files:
  created:
    - QuestBoard.IntegrationTests/Controllers/EventSpectatorAnswerTests.cs
    - .planning/phases/104-spectator-event-signup/104-06-SUMMARY.md
  modified:
    - QuestBoard.Domain/Enums/VoteType.cs
    - QuestBoard.Repository/Entities/EventSignupEntity.cs
    - QuestBoard.Service/Controllers/Events/EventsController.cs
    - QuestBoard.Service/Controllers/QuestBoard/QuestController.cs
    - QuestBoard.UnitTests/Services/CalendarFeedWriterTests.cs
    - QuestBoard.UnitTests/Extensions/VoteTypeExtensionsTests.cs
    - QuestBoard.IntegrationTests/Controllers/QuestSpectatorVoteGuardTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Spectator is appended to the shared VoteType rather than split into a separate event answer type; quest paths stay three-answer through IsQuestVote at every write"
  - "The refusal on a non-allowing event applies to every Spectator post, including from a member who already spectates, so a stored answer is never altered by the option going off and the member cannot return to it once they switch away"
  - "The option is not added to the calendar feed's revision fields, because the feed does not show it"
status: complete
actuals:
  tokens: 26000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 06: Spectator answer and guards Summary

The spectator answer now exists as a stored value, with every rule that confines it at the edge: events accept it only where the organiser allowed spectators, and no quest form accepts it. No view, stylesheet, script or migration changed; the Spectate button, badge and roster split come after Gate 1.

## What changed

- **Enum.** `VoteType.Spectator = 3` is appended after `Yes` with an XML summary saying it is an event answer only. The existing members were not reordered or given explicit values, so stored 0, 1 and 2 keep their meaning. `EventSignupEntity`'s `[Range]` is now 0 to 3 with its comment reworded.
- **Edit.** `EventsController.Edit` copies `viewModel.AllowSpectators` onto the loaded event right after `StartTime`, because the action copies fields by hand before mapping over the tracked entity. The this-and-future branch was left alone, and `FeedRevisionStamper` was not touched. An Edit that changes only the option stores it and leaves `FeedRevision` as seeded, in both directions.
- **SetAvailability refusal.** After the active-board check and before the service call, a `Spectator` post on an event whose option is off answers 400 "Spectating is not allowed for this event any more. Choose Yes, Maybe or No instead." (the copy contract's sentence, default of the open Gate 1 item; if the operator changes it, the controller string and these facts change together). `event-details.js` shows the server sentence after its own prefix and needs no change.
- **What the page posts.** `event-details.js` line 41 passes `{ availability: button.dataset.answer }`, and the view writes `data-answer` as the numeric `(int)VoteType`, so a real click sends `availability=3`. The framework's enum binder also accepts the name. Both theories in `EventSpectatorAnswerTests` run the `"3"` row first and `"Spectator"` second.
- **Retained spectator.** Switching the option off keeps a stored Spectator row untouched. The member's own post of 3 is then refused, a post of 2 is stored, and a later post of 3 is refused again.
- **Three quest guards.** `ChangeVote` extends its `Enum.IsDefined` check with `!vote.IsQuestVote()` (400 "Invalid vote value."); `UpdateSignup` answers 400 when any posted date vote is not a quest vote, before the service call; the open-signup `Details` POST redirects with `TempData["Error"] = "A date vote can only be Yes, Maybe or No."` before the signup is built, so no row is created. The domain and repository backstops from the previous plan stay beneath them.
- **Tripwires.** `CalendarFeedWriterTests` gained one `[InlineData(VoteType.Spectator)]` row and its length check went from 3 to 4 with its comment reworded to "a fifth member"; this is the single operator-accepted tripwire exception recorded in the phase context under the decision that existing feed pins keep passing unchanged. `VoteTypeExtensionsTests` classifies Spectator as not a quest vote and gained `StoredValues_KeepTheirMeaning`. Neither loosens a check, and every other existing pin passes unedited.

## Verification

- Task 1 verify: integration subset 63 passed; unit subset 254 passed.
- Task 2 verify: integration subset 23 passed; unit subset 65 passed. Before the controller guards were applied, the four new refusal facts failed, as expected.
- Full `dotnet test` with the app on 8360 stopped: unit 1843 passed, 0 failed, 0 skipped; integration 3584 passed, 0 failed, 17 skipped (the existing SQL Server dependent skips).

## Deviations from Plan

None - plan executed exactly as written.

## Known Stubs

None.

## Threat Flags

None. The two entry points that take the new value (SetAvailability and Edit) and the three quest entry points are all in the plan's threat register.

## Self-Check: PASSED

- 689cd431 (enum, event refusal, Edit copy, tripwires, EventSpectatorAnswerTests) and f588d8bf (quest guards) exist on milestone/v9-rolling-improvements.
- `EventSpectatorAnswerTests.cs`, the extended `QuestSpectatorVoteGuardTests.cs` and this file exist.
- No planning references were added to source files.
