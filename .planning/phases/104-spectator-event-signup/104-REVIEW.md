---
phase: 104-spectator-event-signup
reviewed: 2026-12-04T00:00:00Z
depth: standard
files_reviewed: 68
files_reviewed_list:
  - QuestBoard.Domain/Enums/AvailabilityCellState.cs
  - QuestBoard.Domain/Enums/VoteType.cs
  - QuestBoard.Domain/Extensions/VoteTypeExtensions.cs
  - QuestBoard.Domain/Interfaces/IEventRepository.cs
  - QuestBoard.Domain/Interfaces/IEventSeriesRepository.cs
  - QuestBoard.Domain/Interfaces/IEventSeriesService.cs
  - QuestBoard.Domain/Models/Event.cs
  - QuestBoard.Domain/Models/EventAvailabilityRow.cs
  - QuestBoard.Domain/Models/EventSeries.cs
  - QuestBoard.Domain/Services/CalendarFeedWriter.cs
  - QuestBoard.Domain/Services/EventSeriesService.cs
  - QuestBoard.Domain/Services/EventService.cs
  - QuestBoard.Domain/Services/PlayerSignupService.cs
  - QuestBoard.Domain/Services/QuestService.cs
  - QuestBoard.IntegrationTests/Controllers/EventDetailsAvailabilityRenderTests.cs
  - QuestBoard.IntegrationTests/Controllers/EventFormMarkupTests.cs
  - QuestBoard.IntegrationTests/Controllers/EventSeriesSpectatorTests.cs
  - QuestBoard.IntegrationTests/Controllers/EventSpectatorAnswerTests.cs
  - QuestBoard.IntegrationTests/Controllers/EventsControllerIntegrationTests.cs
  - QuestBoard.IntegrationTests/Controllers/EventsOverviewControllerIntegrationTests.cs
  - QuestBoard.IntegrationTests/Controllers/QuestSpectatorVoteGuardTests.cs
  - QuestBoard.IntegrationTests/Tests/AgendaMobileRenderTests.cs
  - QuestBoard.IntegrationTests/Tests/CalendarFeedEventRevisionTests.cs
  - QuestBoard.IntegrationTests/Tests/CalendarSubscriptionFeedTests.cs
  - QuestBoard.IntegrationTests/Tests/EventSpectatorGuardTests.cs
  - QuestBoard.IntegrationTests/Tests/EventsConversionGuardTests.cs
  - QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs
  - QuestBoard.Repository/Entities/EventEntity.cs
  - QuestBoard.Repository/Entities/EventSeriesEntity.cs
  - QuestBoard.Repository/Entities/EventSignupEntity.cs
  - QuestBoard.Repository/EventRepository.cs
  - QuestBoard.Repository/EventSeriesRepository.cs
  - QuestBoard.Repository/EventSignupRepository.cs
  - QuestBoard.Repository/Migrations/20261204082919_AddEventSpectators.cs
  - QuestBoard.Repository/PlayerSignupRepository.cs
  - QuestBoard.Service/Automapper/ViewModelProfile.cs
  - QuestBoard.Service/Controllers/Events/EventsController.cs
  - QuestBoard.Service/Controllers/QuestBoard/QuestController.cs
  - QuestBoard.Service/ViewModels/EventViewModels/EventOverviewRowViewModel.cs
  - QuestBoard.Service/ViewModels/EventViewModels/EventOverviewViewModel.cs
  - QuestBoard.Service/ViewModels/EventViewModels/EventViewModel.cs
  - QuestBoard.Service/Views/Events/Create.cshtml
  - QuestBoard.Service/Views/Events/Details.cshtml
  - QuestBoard.Service/Views/Events/Edit.cshtml
  - QuestBoard.Service/Views/Events/Index.Mobile.cshtml
  - QuestBoard.Service/Views/Events/Index.cshtml
  - QuestBoard.Service/Views/Events/_AvailabilityCell.cshtml
  - QuestBoard.Service/Views/Events/_AvailabilityCounts.cshtml
  - QuestBoard.Service/wwwroot/css/components.css
  - QuestBoard.Service/wwwroot/css/event-details.css
  - QuestBoard.Service/wwwroot/css/events-overview.css
  - QuestBoard.Service/wwwroot/css/events-overview.mobile.css
  - QuestBoard.Service/wwwroot/js/event-details.js
  - QuestBoard.UnitTests/Extensions/VoteTypeExtensionsTests.cs
  - QuestBoard.UnitTests/Repository/BoardMoveEventRepositoryTests.cs
  - QuestBoard.UnitTests/Repository/EventSeriesMaterializationTests.cs
  - QuestBoard.UnitTests/Repository/EventSeriesRepositoryTests.cs
  - QuestBoard.UnitTests/Repository/EventSignupRepositoryTests.cs
  - QuestBoard.UnitTests/Repository/FeedRevisionStamperTests.cs
  - QuestBoard.UnitTests/Repository/PlayerSignupRepositoryTests.cs
  - QuestBoard.UnitTests/Services/CalendarFeedWriterTests.cs
  - QuestBoard.UnitTests/Services/CrossBoardAgendaTests.cs
  - QuestBoard.UnitTests/Services/EventSeriesServiceTests.cs
  - QuestBoard.UnitTests/Services/EventsOverviewAggregationTests.cs
  - QuestBoard.UnitTests/Services/PlayerSignupServiceTests.cs
  - QuestBoard.UnitTests/Services/QuestServiceTests.cs
  - QuestBoard.UnitTests/ViewModels/EventsOverviewViewModelMappingTests.cs
  - tools/ui-review/.gitignore
findings:
  critical: 0
  warning: 2
  info: 4
  total: 6
status: issues_found
---

# Phase 104: Code Review Report

**Reviewed:** 2026-12-04
**Depth:** standard
**Files Reviewed:** 68
**Status:** issues_found

## Summary

The spectator signup work is carefully built. I traced each of the areas the brief named and found no blocker.

- **Authorization and tenant isolation.** `SetAvailability` takes the acting user only from `currentUser.Id`. It keeps the board-scoped read plus the explicit `EventIsOnActiveBoard` second check. The repository re-reads the event through the ambient filter before any insert.
- **Over-posting.** `AllowSpectators` binds only on `Create` and `Edit`, both `DungeonMasterOnly` and antiforgery-protected. `AllowSpectators` is deliberately not ignored in the `EventViewModel` to `Event` map and flows through `Edit` and `CreateSeriesAsync`; it is not bound anywhere a member can reach.
- **Enum value 3 in quest code.** The value is refused at the controller (`Details` POST, `UpdateSignup`, `ChangeVote`), the service (`UpdatePlayerDateVotesAsync`, `ChangeVoteAsync`) and the repository (`ChangeVoteAsync`, `AddAsync`). One repository writer is left unguarded (WR-01).
- **Feed invariants.** `AllowSpectators` is not an input to `FeedRevisionStamper`, so toggling it never moves `SEQUENCE`. The `(spectating)` suffix is derived from the reader's own answer, and `AnswerWrittenAt` already moves only the reader's stamp. No byte-identity regression found.
- **Change tracker.** `SetTemplateAsync` and `ApplyTemplateToOccurrencesAsync` mutate tracked entities and call `SaveChangesAsync`. There is no bulk write or raw SQL.
- **CSP.** No inline script, style or handler in the changed views; the guard tests enforce this.
- **Migration.** Additive columns with a `false` default, and the snapshot and Designer file are consistent.
- **Series sweep.** Eligibility is computed against the old template before `SetTemplateAsync`, so the new `AllowSpectators` comparison is ordered correctly. No planning IDs found in the changed source.

Two robustness gaps and four minor items remain.

## Warnings

### WR-01: `PlayerSignupRepository.UpdateAsync` is the one vote-bearing writer without the quest-vote guard

**File:** `QuestBoard.Repository/PlayerSignupRepository.cs:139-161`
**Issue:** `AddAsync` and `ChangeVoteAsync` now refuse a `Spectator` vote at the repository layer, and the `AddAsync` comment claims the guard covers every new signup. The overridden `UpdateAsync` still maps `model.DateVotes` straight onto `PlayerDateVoteEntity` rows with no `IsQuestVote()` check. Today it is reached only through `PlayerSignupService.UpdatePlayerDateVotesAsync`, which does check. The repository-layer defence is therefore only partly in place. Any future caller of `IPlayerSignupRepository.UpdateAsync` (or the generic `IBaseRepository.UpdateAsync` on a signup) can store a vote of 3. `WaitlistOrdering.VotePriority` ranks votes by stored number, so a 3 outranks Yes in the waitlist order, which is exactly the hazard the `IsQuestVote` doc comment describes. There is also no database check constraint on `PlayerDateVotes.Vote`, so nothing else stops it.
**Fix:**
```csharp
public override async Task UpdateAsync(PlayerSignup model, CancellationToken token = default)
{
    if (model.DateVotes?.Any(dv => dv.Vote is { } vote && !vote.IsQuestVote()) == true)
    {
        throw new ArgumentOutOfRangeException(nameof(model), "A quest date vote can only be Yes, Maybe or No.");
    }
    // ...existing body
}
```
Better still, extract one private `EnsureQuestVotes(IEnumerable<PlayerDateVote>)` helper and call it from `AddAsync` and `UpdateAsync`. Add a repository test for `UpdateAsync` mirroring the `AddAsync` one.

### WR-02: A concurrent "switch spectators off" produces an unhandled 500 whose HTML body is dumped into an `alert()`

**File:** `QuestBoard.Repository/EventSignupRepository.cs:26-29`, `QuestBoard.Service/Controllers/Events/EventsController.cs:538-545`, `QuestBoard.Service/wwwroot/js/event-details.js:21-28`
**Issue:** The controller reads `existingEvent.AllowSpectators` and then calls the service. The repository re-reads the flag and throws `InvalidOperationException("This event does not allow spectators.")` if it flipped in between. Nothing in the controller catches that. The member gets a 500 error page, and `submitAnswer` does `res.text().then(alert)`, so the whole error document is shown in the dialog. The window is narrow, but flipping the option is exactly the action this phase introduces, and the repository check exists because the controller check is not atomic. The repository's own comment says a member can still change their answer, but that stale-button situation is the one where they hit this path.
**Fix:** Catch the refusal in the controller and return the same 400 as the pre-check:
```csharp
try
{
    await eventSignupService.SetAvailabilityAsync(id, currentUser.Id, availability, token);
}
catch (InvalidOperationException) when (availability == VoteType.Spectator)
{
    return BadRequest("Spectating is not allowed for this event any more. Choose Yes, Maybe or No instead.");
}
```
In `submitAnswer`, show the body only for a 4xx and use the generic sentence for anything else (`res.status >= 500`).

## Info

### IN-01: `submitAnswer` leaves a rejected `res.text()` unhandled and allows double submits

**File:** `QuestBoard.Service/wwwroot/js/event-details.js:21-31`
**Issue:** The inner `res.text().then(...)` is not returned into the outer chain, so the outer `.catch` does not cover it, and a body-read failure becomes an unhandled promise rejection. The buttons are not disabled while a request is in flight, so a double tap on the phone sends two posts. The refusal alert leaves the stale Spectate button on screen, because the page is not reloaded after a 400. The withdraw error string was not updated to the new wording the way the answer string was.
**Fix:** `return res.text().then(...)` inside the `.then`, disable the clicked button until the request settles, and reload after a 400 or 404 so the rendered buttons match the server's state.

### IN-02: `ClassifyCell` has a redundant `No` arm and maps undefined stored values to a No nobody chose

**File:** `QuestBoard.Domain/Services/EventService.cs:189-196`
**Issue:** `VoteType.No => ConfirmedNo` and `_ => ConfirmedNo` are identical. The comment says the catch-all covers "undefined stored values", but it silently renders any out-of-range integer (for example 4, if the enum later grows) as a confirmed No. This is the same class of silent misclassification the explicit `Spectator` arm was added to prevent.
**Fix:** Keep the explicit `No` arm and make the default throw (`_ => throw new ArgumentOutOfRangeException(nameof(signup))`), or at least log. If a silent fallback is wanted, drop the redundant arm and say so in the comment.

### IN-03: Answer-button markup is duplicated, and the new `setAvailabilityUrl` is only used in one of the two branches

**File:** `QuestBoard.Service/Views/Events/Details.cshtml:23, 207-241`
**Issue:** The view introduces `setAvailabilityUrl` but the `else` branch still calls `Url.Action("SetAvailability", ...)` three times. The two groups differ only in the Spectate button and the wrapper classes, so a later change to the Yes, Maybe or No button has to be made twice. The group also has no accessible name (`role="group"` with an `aria-label`), so the four answer buttons are announced as unrelated controls.
**Fix:** Render one button list and vary only the wrapper class and the Spectate button. Use `setAvailabilityUrl` everywhere, and add `role="group" aria-label="Your availability"` to the container.

### IN-04: `SetAvailability` still accepts any answer, including a new Spectator one, for a cancelled event

**File:** `QuestBoard.Service/Controllers/Events/EventsController.cs:504-547`
**Issue:** The page removes the controls on a cancelled event, but the action does not refuse the post. This predates the phase for Yes, Maybe and No. It now also lets a crafted request record a spectator on a cancelled session, a state the roster and overview then display as retained history. This is the same "hiding a button is not enforcement" argument the phase applies to `AllowSpectators`.
**Fix:** Return `BadRequest("This session has been cancelled.")` when `existingEvent.IsCancelled` and the caller is changing an answer.

---

_Reviewed: 2026-12-04_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
