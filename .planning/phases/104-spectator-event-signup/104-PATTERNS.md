# Phase 104: Spectator event signup - Pattern Map

**Mapped:** 2026-12-03
**Files analyzed:** 22 (modify-heavy; one new migration, one new helper)
**Analogs found:** 21 / 22

All analogs are git-tracked source. Most files are in-place edits, so the "analog" is the sibling branch in the same file. Line numbers are as read this session.

## File Classification

| File | Role | Data Flow | Closest Analog | Match |
|------|------|-----------|----------------|-------|
| `QuestBoard.Domain/Enums/VoteType.cs` | model (enum) | CRUD | itself (append `Spectator = 3`) | exact |
| `QuestBoard.Domain/Enums/AvailabilityCellState.cs` | model (enum) | transform | itself (append `Spectator`) | exact |
| `QuestBoard.Domain/Extensions/VoteTypeExtensions.cs` (new, `IsQuestVote`) | utility | transform | `QuestBoard.Domain/Extensions/WaitlistOrdering.cs` | role-match |
| `QuestBoard.Domain/Services/EventService.cs` (BuildRow, ClassifyCell) | service | transform | itself, lines 160-195 | exact |
| `QuestBoard.Domain/Services/CalendarFeedWriter.cs` (BuildSummary) | service | transform | itself, lines 256-278 | exact |
| `QuestBoard.Domain/Services/EventSeriesService.cs` | service | batch | itself (`BuildOccurrenceFromTemplate`) | exact |
| `QuestBoard.Domain/Models/Event.cs`, `EventSeries.cs`, `EventAvailabilityRow.cs` | model | CRUD | existing properties alongside | exact |
| `QuestBoard.Repository/Entities/EventEntity.cs`, `EventSeriesEntity.cs`, `EventSignupEntity.cs` | model | CRUD | existing bool/int columns | exact |
| `QuestBoard.Repository/Migrations/<stamp>_AddEventSpectators.cs` | migration | batch | `Migrations/20261021112418_AddBoardPageSettings.cs` | exact |
| `QuestBoard.Repository/EventSignupRepository.cs` (backstop) | repository | CRUD | itself (`SetAvailabilityAsync`) | exact |
| `QuestBoard.Service/Controllers/Events/EventsController.cs` | controller | request-response | itself: `SetAvailability` (~500-535), `Edit` (~295) | exact |
| `QuestBoard.Service/Controllers/QuestBoard/QuestController.cs` (3 guards) | controller | request-response | `ChangeVote` existing `Enum.IsDefined` guard (~681) | exact |
| `QuestBoard.Service/ViewModels/EventViewModels/EventViewModel.cs`, `EventOverviewRowViewModel.cs` | model (VM) | request-response | existing props | exact |
| `QuestBoard.Service/Automapper/ViewModelProfile.cs` | config | transform | overview `ForMember` at ~199-203 | exact |
| `Views/Events/Details.cshtml` | view | request-response | itself: buttons 189-197, badges 145-156, roster 243-254 | exact |
| `Views/Events/Create.cshtml`, `Edit.cshtml` | view | request-response | `Create.cshtml:53-57` recurrence checkbox | exact |
| `Views/Events/_AvailabilityCell.cshtml` | view (partial) | transform | itself (switch) | exact |
| `Views/Events/_AvailabilityCounts.cshtml` | view (partial) | transform | itself | exact |
| `Views/Events/Index.cshtml`, `Index.Mobile.cshtml` (legend) | view | transform | existing five-entry legends | exact |
| Tests (CalendarFeedWriterTests tripwire, ClassifyCell, quest guards, Details render, migration) | test | - | sibling tests in the same files | exact |
| `QuestBoard.Service/Views/Quest/Details.cshtml:217-219, 947-966` | view | - | source of the Spectator badge's class list, icon and word, and of the list label | exact |

## Pattern Assignments

### `VoteType.cs` and `VoteTypeExtensions.cs`
Current enum (whole file):
```csharp
public enum VoteType
{
    No,
    Maybe,
    Yes
}
```
Change: add `Spectator = 3`, with a doc comment saying events only. Never reorder existing members.
New helper (analog: static extension style in `Domain/Extensions/`):
```csharp
public static class VoteTypeExtensions
{
    public static bool IsQuestVote(this VoteType vote) =>
        vote is VoteType.No or VoteType.Maybe or VoteType.Yes;
}
```

### `EventService.cs` (service, transform)
**BuildRow** (lines 166-173): follow the count style, add one line.
```csharp
YesCount = eventWithSignups.Signups.Count(s => s.Availability == VoteType.Yes),
ConfirmedYesCount = eventWithSignups.Signups.Count(s => s.Availability == VoteType.Yes && s.HasAnswered),
MaybeCount = eventWithSignups.Signups.Count(s => s.Availability == VoteType.Maybe),
// add: SpectatorCount = eventWithSignups.Signups.Count(s => s.Availability == VoteType.Spectator),
```
**ClassifyCell** (lines 181-195): keep the leading `!HasAnswered && Yes` guard. Add `VoteType.Spectator => AvailabilityCellState.Spectator` and an explicit `VoteType.No => ConfirmedNo` before the `_ =>` default:
```csharp
return signup.Availability switch
{
    VoteType.Yes => AvailabilityCellState.ConfirmedYes,
    VoteType.Maybe => AvailabilityCellState.ConfirmedMaybe,
    _ => AvailabilityCellState.ConfirmedNo
};
```
Also update the comment above it ("sixth state"), with no planning IDs.

### `CalendarFeedWriter.cs` BuildSummary (lines 269-276)
```csharp
var suffix = entry.Source == CalendarFeedSource.Event
    ? entry.Availability switch
    {
        VoteType.Maybe => " (maybe)",
        VoteType.No => " (declined)",
        // add: VoteType.Spectator => " (spectating)",
        _ => string.Empty,
    }
    : string.Empty;
```
Only this arm and the comment at 260-268 ("there is no third marker ... no such literal appears here") change. That comment must be reworded to stay true. High-risk file: touch nothing else.

### `EventsController.SetAvailability` (lines ~500-535)
Insert after the `EventIsOnActiveBoard` check; `existingEvent` is already loaded:
```csharp
if (!EventIsOnActiveBoard(existingEvent)) { return NotFound(); }
// add:
if (availability == VoteType.Spectator && !existingEvent.AllowSpectators)
{
    return BadRequest("Spectating is not allowed for this event.");
}
await eventSignupService.SetAvailabilityAsync(id, currentUser.Id, availability, token);
```
Edit (~295-298): add `existingEvent.AllowSpectators = viewModel.AllowSpectators;` after `existingEvent.StartTime = viewModel.StartTime;`. Without it the flag silently does not persist, because the action copies fields by hand. Also add `AllowSpectators = viewModel.AllowSpectators` in `CreateSeriesAsync` (~182-194). Keep clock reads on `IBoardClock`.

### `QuestController.cs` quest guards (ChangeVote ~663-681, UpdateSignup ~565, Details POST ~470-473)
Analog is the existing guard:
```csharp
if (!Enum.IsDefined(typeof(VoteType), vote))
{
    return BadRequest("Invalid vote value.");
}
```
Replace or extend with `|| !vote.IsQuestVote()` in ChangeVote. In UpdateSignup, reject any `dateVotes` entry whose `Vote` is `VoteType.Spectator` with a 400. In the signup POST, reject it with a TempData error plus redirect, matching that action's own pattern. Backstops (throw): `PlayerSignupService.cs:19-23` (it already throws `InvalidOperationException` for spectator-role votes, so add the vote-value check beside it), `QuestService.cs:257` and `PlayerSignupRepository.cs:43` (`ArgumentOutOfRangeException`).

### `EventSignupRepository.SetAvailabilityAsync` (backstop)
Replace `AnyAsync(e => e.Id == eventId)` with a projection that reads `AllowSpectators`. Throw `InvalidOperationException` when `availability == Spectator` and the flag is off. The not-found `ArgumentException` must stay, because `EventSignupRepositoryTests.SetAvailabilityAsync_EventNotVisibleThroughActiveBoard_ThrowsAndWritesNoRow` pins it. Writes keep going through tracked entities (no `ExecuteUpdate`, `Attach` or `Entry`; `FeedRevisionWriteSeamTests` enforces this).

### Migration `AddEventSpectators`
Analog: `Migrations/20261021112418_AddBoardPageSettings.cs` (AddColumn with `nullable: false, defaultValue`). Generate it, do not hand-write it:
```csharp
migrationBuilder.AddColumn<bool>(name: "AllowSpectators", table: "Events", type: "bit", nullable: false, defaultValue: false);
migrationBuilder.AddColumn<bool>(name: "AllowSpectators", table: "EventSeries", type: "bit", nullable: false, defaultValue: false);
```
Command, from `QuestBoard.Service/`: `dotnet ef migrations add AddEventSpectators --project ../QuestBoard.Repository`. The local tool is 9.0.6 against EF 10.0.9, so check that the Designer and snapshot stamp 10.0.9. `MigrationPreflightTests` is the gate.

### `_AvailabilityCell.cshtml` (partial)
Add before `default:`. Reuse the quest badge's class list, icon and word from `Quest/Details.cshtml:217-219` (that view spreads the badge over three lines; the partial writes it on one, so it is the same pattern, not the same string, and tests match it whitespace-tolerantly):
```cshtml
case AvailabilityCellState.Spectator:
    <span class="badge bg-info"><i class="fas fa-eye me-1" aria-hidden="true"></i>Spectator</span>
    break;
```
The `default:` branch draws the "No signup" dash, so a missing case mislabels spectators. Update the header comment ("five-state").

### `_AvailabilityCounts.cshtml`
Current detail span: `(@Model.ConfirmedYesCount confirmed) &middot; @Model.MaybeCount Maybe`. Append, inside the same span and only when `Model.AllowSpectators`: `&middot; @Model.SpectatorCount Spectating` (always shown even at 0). Update the header comment. `EventOverviewRowViewModel` needs `SpectatorCount` (maps by convention) and `AllowSpectators`, which needs `.ForMember(d => d.AllowSpectators, o => o.MapFrom(s => s.Event.AllowSpectators))` in `ViewModelProfile.cs` ~199-203.

### `Details.cshtml`
**Buttons** (189-197): copy the Yes button shape. Insert between Yes and Maybe, wrapped in `@if (Model.AllowSpectators)`:
```cshtml
<button type="button" class="btn btn-info flex-fill flex-md-grow-0" data-answer="@((int)VoteType.Spectator)" data-answer-url="@Url.Action("SetAvailability", "Events", new { id = Model.Id })">
    <i class="fas fa-eye me-2" aria-hidden="true"></i>Spectate
</button>
```
`event-details.js` is data-driven, so it needs no change. **Superseded by `104-UI-SPEC.md`:** the four-button group must not carry `flex-fill`, `d-flex` or `flex-wrap` (the vendor utilities are `!important`); it takes its own class and its phone layout is Gate 1 item 1. Use the snippet for the button's data attributes, icon and label only.
**Your-answer badge** (145-156) and **roster badge chain** (243-254): neither chain has a default, so add the Spectator badge to both.
**Roster**: split players and spectators. Keep one "Who's Coming" card and use `<strong>` markup with no heading, as in `Quest/Details.cshtml:947-966`. `EventDetailsLayoutTests` forbids `<h4` and fixes the set of h2 headings. No inline style, script or handler.

### `Create.cshtml` / `Edit.cshtml`
Analog (`Create.cshtml:53-57`):
```cshtml
<div class="form-check mb-3">
    <input class="form-check-input" type="checkbox" asp-for="IsRecurring" id="enableRecurrence" />
    <label class="form-check-label" for="enableRecurrence">Make this a recurring series</label>
    <div class="form-text">...</div>
</div>
```
Copy with `asp-for="AllowSpectators" id="allowSpectators"` and a `for` that targets that id.

### Series (`EventSeriesService.BuildOccurrenceFromTemplate` ~255-263)
Set `AllowSpectators = series.AllowSpectators`. Add a `bool allowSpectators` parameter before `CancellationToken` on `ApplyTemplateToFutureAsync`, `SetTemplateAsync` and `ApplyTemplateToOccurrencesAsync`. Add `occurrence.AllowSpectators == series.AllowSpectators` to the eligibility predicate at ~236-247. About nine test call sites need mechanical edits (listed in RESEARCH Open Question 1). `EventMoveRepository` and `FeedRevisionStamper`: no change. Do not add the flag to `EventFeedFields`.

### Tests (extend, never loosen)
- `CalendarFeedWriterTests` ~691-717: add `[InlineData(VoteType.Spectator)]` to the theory and change `Enum.GetValues<VoteType>().Length` from 3 to 4. This is the one sanctioned edit to a pin. Add a new test for the " (spectating)" suffix.
- Add a ClassifyCell tripwire over `Enum.GetValues<VoteType>()` and a `VoteType.IsQuestVote` tripwire.
- Add a SetAvailability refusal test, a repository backstop test, and render tests for the Details buttons and roster, `_AvailabilityCell` and `_AvailabilityCounts`.
- `EntityProfileEnumCastTests`, `EventDetailsAvailabilityRenderTests` and the Agenda render tests need extending.
- `EventsConversionGuardTests.PhaseSourceFiles_CarryNoPlanningReferences` scans for planning IDs.

## Shared Patterns

### No default-branch handling
Every switch that consumes `VoteType` or `AvailabilityCellState` must name Spectator explicitly. Hazards: `EventService.ClassifyCell` (`_ => ConfirmedNo`), `_AvailabilityCell` (`default:` draws the empty dash), `CalendarFeedWriter.BuildSummary` (`_ => ""`).

### Spectator look (D-02)
Source: `Views/Quest/Details.cshtml:217-219`. Use `badge bg-info`, `fas fa-eye me-1` with `aria-hidden="true"`, and the word "Spectator". These are the class list, icon and word to reuse, not a byte-identical string (the quest view spreads them over three lines). Buttons use `btn btn-info` with `me-2`. Colour tokens only.

### Source comments
No planning IDs (`D-xx`, phase numbers, document names) in code. Comments explain the reason in plain language.

### Change-tracker writes
No `ExecuteUpdate`, raw SQL, `Attach`, `.Update(` or `.Entry(` on `Events` or `Quests` (`FeedRevisionWriteSeamTests`).

## No Analog Found

| File | Role | Reason |
|------|------|--------|
| `VoteTypeExtensions.cs` | utility | No existing `VoteType` extension. Use the `Domain/Extensions/` folder convention, as in `WaitlistOrdering.cs`. |

## Metadata

**Analog search scope:** `QuestBoard.Domain`, `QuestBoard.Repository`, `QuestBoard.Service` (Controllers, Views/Events, Views/Quest), tests.
**Files read this session:** EventService, CalendarFeedWriter, EventsController (excerpts), `_AvailabilityCell`, `_AvailabilityCounts`, Create/Details view excerpts, `VoteType`, `QuestController.ChangeVote`. Remaining line numbers come from RESEARCH.md, which verified them. The migration analog and the cell partial were confirmed tracked with `git ls-files`.
**Note:** `QuestBoard.UnitTests/CalendarFeedWriterTests.cs` does not sit at that root path, so locate it by name before editing.
**Pattern extraction date:** 2026-12-03
