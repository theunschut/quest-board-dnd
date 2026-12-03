# Phase 104: Spectator event signup - Research

**Researched:** 2026-12-03
**Domain:** ASP.NET Core 10 MVC + EF Core 10 (SQL Server) feature slice: a fourth event answer, a per-event opt-in column, and the guarded calendar feed
**Confidence:** HIGH (every finding below comes from reading the source in this checkout this session; the few `[ASSUMED]` items are listed in the Assumptions Log)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

### Scope: events only
- **D-01:** The spectator answer applies to events only. A quest date vote can never hold a spectator
  value, whatever storage is chosen (see Claude's Discretion). Quest paths that treat Yes and Maybe
  as attending (`WaitlistOrdering`, `QuestService`, `SessionReminderJob`, the quest vote UI in
  `_Calendar.cshtml`) must behave exactly as before.
- **D-02:** Reuse the quest's spectator look so spectators look the same on quests and events: the
  `fa-eye` icon, the word "Spectator" and the blue `bg-info` badge, as on `Views/Quest/Details.cshtml`.

### Allow spectators, per event
- **D-03:** Events get an **"Allow spectators"** option on Create and Edit. It is **off by default**,
  so existing events and regular D&D sessions keep their three answers. The organiser turns it on
  for games where watching makes sense, such as a 1v1 Warhammer game. It is set per event, not per
  board, because one board can host both kinds of game. — **Reversibility:** one-way — it adds a
  stored column to `Events` with an EF Core migration, and existing rows are backfilled to off.
- **D-04:** The Spectate button and the spectator count are offered only on events that allow
  spectators. The server must refuse a spectator answer for an event that does not allow it, not
  just hide the button: `EventsController.SetAvailability` already validates the posted value.
- **D-05:** Switching the option off later **keeps** existing spectator answers. Those members are
  still listed as spectators and can change to another answer, but nobody new can pick Spectate.
  Nobody's answer is ever changed automatically.

### Answer buttons (Event Details)
- **D-06:** Button order is **Yes · Spectate · Maybe · No**. The user sees spectating as a kind of
  Yes, so it sits next to Yes and No stays last. Spectate is a blue button with the eye icon and
  stacks full-width on phones like the others. The "Your Availability" status badge gains the
  matching Spectator badge.

### Counting and overviews
- **D-07:** Spectators **never** add to the Yes headline, the confirmed-Yes figure or the Maybe count.
  They get their own figure in the count summary (`_AvailabilityCounts.cshtml`), worded
  **"· N Spectating"**, after Maybe. The figure shows only on events that allow spectators, and then
  always, even at 0, the same way Maybe always shows.
- **D-08:** The Board Availability grid and My Agenda get a **new Spectator cell state** next to the
  five in `AvailabilityCellState`. It is drawn like the quest badge (blue `bg-info`, eye icon,
  "Spectator"), so the icon and the text tell it apart without colour. It is drawn through the
  shared `_AvailabilityCell.cshtml` partial so desktop and mobile cannot drift apart.
- **D-09:** Rows created automatically for campaign members stay an unconfirmed **Yes**. A spectator
  answer is only ever a member's own explicit choice.

### Calendar feed
- **D-10:** A spectator's feed entry gets the title suffix **" (spectating)"**, in the same style as
  " (maybe)" and " (declined)", for example `[Board] Session 12 (spectating)`.
- **D-11:** Only the title changes. The entry stays a normal timed entry with the same start and end,
  zone handling, `SEQUENCE` and stamps as any other answer. `CalendarFeedWriter.cs` is guarded by
  tests and high-risk, so the change is limited to the suffix mapping in `BuildSummary`, and the
  existing pins must keep passing unchanged.

### Claude's Discretion
- **Storage of the spectator answer:** either append a new member to `VoteType` (stored as an int;
  `No = 0, Maybe = 1, Yes = 2`, so appending keeps stored values meaning the same) and guard every
  quest path against it, or give event signups their own answer type. Research and planning decide.
  The hard rules are D-01 and that existing stored values keep their meaning.
- **"Who's Coming" roster layout:** how spectators are shown apart from players on Event Details,
  either as a separate "Spectators (N)" list like Quest Details or in the same table with their own
  badge. Left to research and the mockup step; the frontend-design skill is now installed and can be
  used there.
- Whether events created from an event series (`EventSeriesEntity`) carry the option, and how a
  board move (`EventMoveRepository`) copies it. Follow how other per-event settings behave today.

### Deferred Ideas (OUT OF SCOPE)
None. The discussion stayed within the phase scope. The per-event "Allow spectators" option was
judged to be part of how the spectator answer works and was taken into this phase (D-03 to D-05).
</user_constraints>

<phase_requirements>
## Phase Requirements

No requirement IDs are mapped to this phase (ROADMAP: `Requirements: TBD`). The decisions D-01 to D-11 serve as the requirement set.

| ID | Description | Research Support |
|----|-------------|------------------|
| D-01 | Events only; quests never hold a spectator value | Storage recommendation (VoteType append) plus the three quest write endpoints that need a guard (Pitfall 1) |
| D-02 | Reuse quest spectator look | Quest markup verified at `Quest/Details.cshtml:217-219`; reuse its class list, icon and word (not a byte copy: the quest view spreads it over three lines) in the cell partial, Details badge and roster |
| D-03 | Per-event "Allow spectators", off by default, migration | New `Events.AllowSpectators` column flow (Architecture Pattern 3) |
| D-04 | Server refuses Spectator on a non-allowing event | Controller check beside `Enum.IsDefined` plus repository backstop (Pattern 4) |
| D-05 | Switching off keeps answers | No code path rewrites answers; roster shows spectators whenever any exist (Pattern 6) |
| D-06 | Buttons Yes, Spectate, Maybe, No; badge | `Details.cshtml` edit points; JS needs no change (data-driven) |
| D-07 | Own "· N Spectating" figure | `EventAvailabilityRow.SpectatorCount`, `_AvailabilityCounts.cshtml` |
| D-08 | New cell state via shared partial | `AvailabilityCellState.Spectator`, `ClassifyCell`, `_AvailabilityCell.cshtml` default-branch hazard |
| D-09 | Auto rows stay unconfirmed Yes | Three `(int)VoteType.Yes` write sites verified unchanged |
| D-10 | Feed suffix " (spectating)" | `CalendarFeedWriter.BuildSummary` one-line mapping |
| D-11 | Only the title changes; pins keep passing | `FeedRevisionStamper` untouched; one self-declared tripwire test must be extended (Pitfall 2) |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- Never commit to `main`; work stays on `milestone/v9-rolling-improvements` (or a feature branch cut from it). No git tags.
- Source comments carry no planning references: no `D-06`, no phase or plan numbers, no `RESEARCH.md`/`CONTEXT.md` names, in comments, XML docs or string literals. `EventsConversionGuardTests.PhaseSourceFiles_CarryNoPlanningReferences` scans the Events views and related files. Commit messages may reference phase IDs.
- Layering is Service -> Domain -> Repository, strictly one way. EF packages only in `QuestBoard.Repository`. Migrations are auto-applied on startup (`context.Database.Migrate()`).
- Writes to `Events` and `Quests` must go through the change tracker (no `ExecuteUpdate`, `ExecuteSql`, `.Attach`, `.Update(`, `.Entry(`, state assignment); `FeedRevisionWriteSeamTests` fails the build on those shapes in production source.
- Server-side "what day is it" goes through `IBoardClock`; never `DateTime.Now/UtcNow/Today` in the guarded files (`AmbientClockSeamTests` closed list includes `EventsController.cs`, `EventSeriesService.cs`, `EventMoveRepository.cs`, `CalendarFeedWriter.cs`).
- `CalendarFeedWriter.cs`, `CalendarSubscriptionService.cs` and `FeedRevisionStamper.cs` are high-risk; their tests pin the contract.
- Before editing any Razor view read `.claude/ui-guidelines.md`: card pattern, filled buttons with icon `me-2`, no inline `style`/`<style>`/inline script/handlers, tokens only (no colour literals), `.Mobile.cshtml` twins, dates via `Html.WallClock`/`Html.LocalTime`.
- Local SQL Server at `localhost:1433` is the user's business: do not install, start or tear it down. Integration tests use EF Core InMemory and need no database.
- `.claude/skills/` does not exist in this repo (checked); no project skills to load.

## Summary

The feature is a small vertical slice with one risky decision (how the answer is stored) and a long tail of places that silently mis-handle an unknown value. The recommendation is to **append `Spectator = 3` to the shared `VoteType` enum** and close the quest side with explicit guards plus one tripwire test, rather than introducing a separate event answer type. The decisive reasons, all verified in source: a separate type would force edits to roughly 230 `VoteType` references across about 28 existing event-related test files and to the `MakeEntry(... VoteType availability ...)` helper that every `CalendarFeedWriterTests` pin goes through (D-11 says those pins must keep passing unchanged), whereas the shared-enum option changes exactly two lines in `CalendarFeedWriterTests` (a theory row and a `Length` assertion that the test itself declares is meant to fail when a fourth member appears).

The shared-enum option's cost is that quests become able to receive the value. Reading the controllers shows **three** quest endpoints that bind a `VoteType` straight from a form (`QuestController.ChangeVote`, `QuestController.UpdateSignup`, and the signup POST `QuestController.Details` which copies `v.Vote`), and today only `ChangeVote` has an `Enum.IsDefined` check. Once `Spectator` is a defined member, all three would accept `3` and store it on a quest date vote, where `WaitlistOrdering.VotePriority` would then rank it above Yes (`(int)vote`). The plan must add a guard at each of those three entry points, a backstop in the domain/repository, and a tripwire test that enumerates `Enum.GetValues<VoteType>()` so a future fifth member must be classified as quest-valid or not.

The new `AllowSpectators` column flows through the ordinary per-event path (entity, domain model, view model, Create/Edit forms) by AutoMapper convention, with two explicit spots: `EventsController.Edit` copies fields by hand, and the series template. Series-generated occurrences are built from the `EventSeries` template (`BuildOccurrenceFromTemplate`), so a nightly top-up would silently produce spectator-less events unless the series carries the flag too; this research recommends carrying it on the series template in the same migration, at the cost of a trailing parameter on three template methods and about nine mechanical test call-site edits. Board moves need no change (the move mutates the tracked event row in place and only reassigns `GroupId`). `FeedRevisionStamper` must **not** react: its `EventFeedFields` allow-list does not include the new property, and the spectator answer is a per-reader signup row the stamper never inspects.

**Primary recommendation:** Append `Spectator = 3` to `VoteType`; guard `ChangeVote`, `UpdateSignup` and the signup POST on the quest side with one shared domain predicate plus a tripwire test; add `AllowSpectators` to `Events` and `EventSeries` in one migration; split the Details roster into a players table and a quest-styled "Spectators (N)" list inside the existing "Who's Coming" card (no new card, no new `h2`/`h4`, because layout tests pin the heading set).

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Persist the answer (int 3) and the per-event flag | Database / Storage (`QuestBoard.Repository`) | — | `EventSignupEntity.Availability` int column already holds the answer; new `bit` column on `Events` (and `EventSeries`) |
| Refuse Spectator on a non-allowing event | API / Backend (`EventsController.SetAvailability`) | Repository backstop in `EventSignupRepository.SetAvailabilityAsync` | Server is the enforcement point; hidden markup is never enforcement (existing code comments say the same) |
| Keep quest votes free of Spectator | API / Backend (`QuestController` x3 endpoints) | Domain service and repository backstop | Model binding admits the value once the enum member exists |
| Classify cell, count spectators | Domain (`EventService.ClassifyCell`, `BuildRow`) | — | Pure functions over signups; Domain owns totals |
| Feed title suffix | Domain (`CalendarFeedWriter.BuildSummary`) | — | Single mapping point; guarded file |
| Render buttons, badges, roster, counts, legend | Frontend Server (Razor views, no phone twin for Details) | Browser (`event-details.js`, data-driven, unchanged) | The shared `_AvailabilityCell`/`_AvailabilityCounts` partials serve desktop and mobile |
| Series carry the option | Domain (`EventSeriesService.BuildOccurrenceFromTemplate`) | Repository (`SetTemplateAsync`, `ApplyTemplateToOccurrencesAsync`) | Occurrences are materialised from the series template |

## Standard Stack

No new packages. Everything below is already referenced by the projects. [VERIFIED: QuestBoard.UnitTests.csproj, QuestBoard.Repository.csproj read this session]

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| .NET SDK | 10.0.400 (`dotnet --version`) | Build and test | Project target `net10.0` |
| Microsoft.EntityFrameworkCore (+SqlServer, Design) | 10.0.9 | Entity, migration | `QuestBoard.Repository.csproj:10-12` |
| AutoMapper | existing | Convention mapping of `AllowSpectators` at both boundaries | `EntityProfile`, `ViewModelProfile` |
| xUnit v3 | 3.2.2 | Test framework | `QuestBoard.UnitTests.csproj` |
| FluentAssertions | 8.10.0 | Assertions | same |
| NSubstitute | 5.3.0 | Mocks | same |
| Microsoft.EntityFrameworkCore.InMemory | 10.0.9 | Repository and integration tests | same |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Append `Spectator = 3` to `VoteType` (recommended) | Separate `EventAnswer` enum for `EventSignup.Availability` | Compile-time impossibility of a quest spectator vote, but about 14 production files and about 28 test files (about 230 references) change, including every `CalendarFeedWriterTests` entry builder that D-11 wants left untouched. Rejected for churn and D-11. |

**Installation:** none. **Package legitimacy:** nothing is installed this phase.

## Package Legitimacy Audit

Not applicable: this phase installs no external packages. `gsd-tools query package-legitimacy check` was not run because there is nothing to check.

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## Architecture Patterns

### System Architecture Diagram

```
Organiser (DungeonMasterOnly)                      Board member (Authorize)
  Create/Edit form                                    Event Details page
  [x] Allow spectators ──POST──┐                      buttons: Yes · (Spectate) · Maybe · No
                               ▼                                   │ data-answer=0..3
              EventsController.Create/Edit                         ▼
              (Edit copies fields by hand)         EventsController.SetAvailability(id, VoteType)
                               │                     ├─ ModelState / Enum.IsDefined        (400)
                               ▼                     ├─ event on active board?             (404)
                  Event.AllowSpectators              └─ Spectator && !existing.AllowSpectators (400)  <── new
                  (+ EventSeries.AllowSpectators                  │
                     template for series)                         ▼
                               │                     EventSignupService → EventSignupRepository
                               ▼                       (backstop: refuse Spectator if flag off)
                    Events.AllowSpectators bit                    │
                                                                  ▼
                                                 EventSignups.Availability int (0 No,1 Maybe,2 Yes,3 Spectator)
                                                                  │
        ┌─────────────────────────────┬───────────────────────────┼─────────────────────────────┐
        ▼                             ▼                           ▼                             ▼
 EventService.BuildRow         EventService.ClassifyCell   EventsController.Details     CalendarSubscriptionService
 YesCount/Confirmed/Maybe      Spectator -> cell state     roster split players/        -> CalendarFeedEntry.Availability
 + SpectatorCount (new)        (never UnconfirmedYes)      spectators                   -> CalendarFeedWriter.BuildSummary
        │                             │                           │                      suffix " (spectating)" (new)
        ▼                             ▼                           ▼
 _AvailabilityCounts           _AvailabilityCell           Details.cshtml
 "· N Spectating" only if      shared by Events Index,     "Your answer" badge,
 AllowSpectators               Index.Mobile, Agenda,       players table,
                               Agenda.Mobile               "Spectators (N)" list

Quest side (must stay unchanged):
 QuestController.ChangeVote / UpdateSignup / Details POST  ──guard──>  VoteType.Spectator rejected (400 / TempData error)
```

### Recommended Project Structure (touch list, no new folders)

```
QuestBoard.Domain/
  Enums/VoteType.cs                    # + Spectator = 3 (doc: events only)
  Enums/AvailabilityCellState.cs       # + Spectator (append, value 5)
  Models/Event.cs, EventSeries.cs      # + bool AllowSpectators
  Models/EventAvailabilityRow.cs       # + SpectatorCount (AllowSpectators read via Event)
  Services/EventService.cs             # BuildRow, ClassifyCell
  Services/CalendarFeedWriter.cs       # BuildSummary suffix
  Services/EventSeriesService.cs       # BuildOccurrenceFromTemplate, ApplyTemplateToFutureAsync
  Services/PlayerSignupService.cs, QuestService.cs   # quest backstops
  Interfaces/IEventSeriesService.cs, IEventSeriesRepository.cs, IEventRepository.cs  # template signatures
QuestBoard.Repository/
  Entities/EventEntity.cs, EventSeriesEntity.cs, EventSignupEntity.cs (Range 0..3, comment)
  EventSignupRepository.cs             # backstop for Spectator on non-allowing event
  EventRepository.cs, EventSeriesRepository.cs       # template sweep carries the flag
  PlayerSignupRepository.cs            # ChangeVoteAsync backstop
  Migrations/<stamp>_AddEventSpectators.cs (+ Designer, snapshot)
QuestBoard.Service/
  Controllers/Events/EventsController.cs             # SetAvailability check, Create series, Edit copy, ThisAndFuture
  Controllers/QuestBoard/QuestController.cs          # three guards
  ViewModels/EventViewModels/EventViewModel.cs, EventOverviewRowViewModel.cs
  Automapper/ViewModelProfile.cs                     # AllowSpectators for overview row
  Views/Events/Details.cshtml, Create.cshtml, Edit.cshtml, Index.cshtml, Index.Mobile.cshtml,
        _AvailabilityCell.cshtml, _AvailabilityCounts.cshtml
  (Agenda views: no markup change; they render the shared cell partial)
```

### Pattern 1: Storage - append `Spectator = 3` to `VoteType`

**What:** One new enum member, stored in the existing `EventSignupEntity.Availability` int column. No schema change for the answer, no data migration: `No = 0, Maybe = 1, Yes = 2` keep their meaning and no row holds 3. [VERIFIED: QuestBoard.Domain/Enums/VoteType.cs:3-8 `No, Maybe, Yes`; QuestBoard.Repository/Migrations/QuestBoardContextModelSnapshot.cs:607-608 `b.Property<int>("Availability").HasColumnType("int")`; QuestBoard.Repository/Migrations/20260826134133_AddCalendarEventsFeature.cs:75 `Availability = table.Column<int>(type: "int", nullable: false)`; no `CheckConstraint` appears in `QuestBoardContext.cs`]

**Complete call-site inventory (Option A).** Every place that touches `VoteType`, with the action:

*Must change (event side):*

| File and lines | Today | Change |
|---|---|---|
| `Domain/Enums/VoteType.cs:3-8` | `No, Maybe, Yes` | append `Spectator` (explicit `= 3` recommended, with a doc comment saying events only) |
| `Repository/Entities/EventSignupEntity.cs:27-30` | `// ... where 0 is No, 1 is Maybe and 2 is Yes.` and `[Range(0, 2)]` | `[Range(0, 3)]`, update comment. EF Core does not enforce `Range` at save, but it is a lie once 3 exists [ASSUMED: EF Core ignores validation attributes on SaveChanges] |
| `Domain/Services/EventService.cs:187-192` | `Yes => ConfirmedYes, Maybe => ConfirmedMaybe, _ => ConfirmedNo` | add `VoteType.Spectator => AvailabilityCellState.Spectator`; make `No` explicit so the default is no longer the only path to `ConfirmedNo`. The first `if` (`!HasAnswered && Yes`) stays Yes-only, so an unanswered row can never classify as Spectator by accident. |
| `Domain/Services/EventService.cs:166-173` (`BuildRow`) | counts `== VoteType.Yes`, `Yes && HasAnswered`, `== VoteType.Maybe` | add `SpectatorCount = Count(s => s.Availability == VoteType.Spectator)`; Yes/Confirmed/Maybe remain structurally unable to include spectators |
| `Domain/Services/CalendarFeedWriter.cs:269-276` | `Maybe => " (maybe)", No => " (declined)", _ => string.Empty` | add `VoteType.Spectator => " (spectating)"` inside the existing `Source == Event` branch |
| `Service/Controllers/Events/EventsController.cs:524` | `Enum.IsDefined(typeof(VoteType), availability)` | keep; add the allow-spectators refusal after the board check (Pattern 4) |
| `Service/Views/Events/Details.cshtml:145-156` | badge chain Yes/Maybe/No, no default | add Spectator badge (bg-info, fa-eye) |
| `Service/Views/Events/Details.cshtml:243-254` | roster badge chain, no default (a Spectator row would render an empty cell today) | roster split (Pattern 6) |
| `Service/Views/Events/Details.cshtml:189-197` | three buttons | add Spectate button between Yes and Maybe, only when `Model.AllowSpectators` |
| `Service/Views/Events/_AvailabilityCell.cshtml` | `switch` with `default:` = "No signup" dash | add `case AvailabilityCellState.Spectator` before `default` (the default would otherwise draw a spectator as "no signup") |
| `Service/Views/Events/_AvailabilityCounts.cshtml` | headline plus `(N confirmed) · M Maybe` | append `· N Spectating` when the row allows spectators |
| `Service/Views/Events/Index.cshtml:120-139` and `Index.Mobile.cshtml:38-57` | five-entry legends | add the Spectator legend entry on both |

*Must add (quest-side guards, needed only because the enum is shared):*

| File and lines | Why it is reachable | Guard |
|---|---|---|
| `Service/Controllers/QuestBoard/QuestController.cs:663,681` (`ChangeVote(int id, VoteType vote)`) | `Enum.IsDefined` will accept 3 | reject `VoteType.Spectator` with the same `BadRequest("Invalid vote value.")` |
| `QuestController.cs:565` (`UpdateSignup(int questId, List<PlayerDateVote> dateVotes)`) | binds `PlayerDateVote.Vote` (`VoteType?`, `Models/QuestBoard/PlayerDateVote.cs:16`) straight from the form; no validation exists today | reject any vote equal to Spectator (400) |
| `QuestController.cs:470-473` (signup POST: `.Select(v => new PlayerDateVote { ..., Vote = v.Vote })`) | copies the posted vote verbatim | reject (TempData error + redirect, matching the action's own pattern) |
| `Domain/Services/PlayerSignupService.cs:19-23` | already throws `InvalidOperationException` for spectator-role votes | add a vote-value check beside it (backstop; controller returns 400 first) |
| `Domain/Services/QuestService.cs:257` and `Repository/PlayerSignupRepository.cs:43` (`ChangeVoteAsync`) | write `(int)vote` unconditionally | throw `ArgumentOutOfRangeException` for Spectator (backstop) |

*Verified safe, no change (positive `Yes`/`Maybe` matches or fixed writes):* `Domain/Extensions/WaitlistOrdering.cs:41`; `QuestService.cs:261`; `PlayerSignupRepository.cs:78,87,106`; `Repository/QuestMoveRepository.cs:148-169` (`is VoteType.Yes or VoteType.Maybe`); `Service/Controllers/QuestBoard/QuestController.cs:553,937`; `Service/Jobs/SessionReminderJob.cs:75`; `Repository/EventRepository.cs:61`, `EventMoveRepository.cs:77`, `GroupRepository.cs:95` (all `(int)VoteType.Yes`, automatic rows, so D-09 holds with no edit). `Domain/Models/BoardMove/QuestMovePlan.cs:38` carries `VoteType?` but only forwards a stored quest vote. `ShopItemDetailsViewModel` uses `VoteType` for a never-populated shop vote list (inert).

*Display code that would mis-render a stored 3 on a quest (unreachable once guarded, listed so nobody "fixes" it):* `Views/Shared/_Calendar.cshtml:217-226,243-252,341-349` (switch defaults), `Views/Calendar/Index.Mobile.cshtml:174` (`_ => "fa-times"`), `Quest/Details(.Mobile).cshtml` and `Quest/Manage(.Mobile).cshtml` if/else chains.

*Hazard worth one comment-free test, not a code change:* `WaitlistOrdering.cs:50-51,60` rank by `(int)vote` ("higher sorts first"). A Spectator (3) would outrank Yes (2). Only the write-side guards prevent it.

**Shared predicate recommendation:** one small static helper in `QuestBoard.Domain` (for example `VoteTypeExtensions.IsQuestVote(this VoteType)` returning true for No, Maybe, Yes) used by all five guards, plus a unit test that enumerates `Enum.GetValues<VoteType>()` and asserts exactly `Spectator` is rejected. A future fifth member then fails that test until classified, mirroring the repo's existing tripwire style.

### Pattern 2: Cell state and counts

`AvailabilityCellState` is documented as "Five states, not three" (`Domain/Enums/AvailabilityCellState.cs`). Append `Spectator` as the last member (existing positional values untouched) and update the comment. `EventAvailabilityRow` and `EventOverviewRowViewModel` gain `SpectatorCount`; the VM also needs `AllowSpectators`. The overview map is explicit (`ViewModelProfile.cs:199-203` `ForMember` for EventId, Title, Date, StartTime), so `AllowSpectators` needs `.ForMember(dest => dest.AllowSpectators, opt => opt.MapFrom(src => src.Event.AllowSpectators))`; `SpectatorCount` maps by convention.

```csharp
// EventService.ClassifyCell (sketch; values verified against the enums read this session)
if (!signup.HasAnswered && signup.Availability == VoteType.Yes)
{
    return AvailabilityCellState.UnconfirmedYes;
}

return signup.Availability switch
{
    VoteType.Yes => AvailabilityCellState.ConfirmedYes,
    VoteType.Maybe => AvailabilityCellState.ConfirmedMaybe,
    VoteType.Spectator => AvailabilityCellState.Spectator,
    VoteType.No => AvailabilityCellState.ConfirmedNo,
    _ => AvailabilityCellState.ConfirmedNo
};
```

Add a tripwire test: for every `VoteType` value, `ClassifyCell` (via `GetAvailabilityOverviewAsync`) yields the expected state, so a new member cannot fall into the default silently.

### Pattern 3: `AllowSpectators` flow

| Hop | Change | Mechanism |
|---|---|---|
| `EventEntity` | `public bool AllowSpectators { get; set; }` | default false; migration `AddColumn<bool>(... type: "bit", nullable: false, defaultValue: false)` backfills existing rows to off |
| `Event` (domain) | same property | `CreateMap<EventEntity, Event>()` and `CreateMap<Event, EventEntity>()` map by name; reverse map has `Ignore` only for Group/Series/Signups/FeedRevision/FeedRevisedAt, so it flows (`EntityProfile.cs:173-181`) |
| `EventViewModel` | same property (form field and display flag) | `CreateMap<Event, EventViewModel>` and `CreateMap<EventViewModel, Event>` map by name; the latter ignores only GroupId, SeriesId, SeriesSlotIndex, CreatedAt, CancelledAt (`ViewModelProfile.cs:167-172`), so Create picks it up |
| `Create.cshtml` / `Edit.cshtml` | checkbox, no `.Mobile` twin exists for either | mirror the recurrence checkbox idiom (`asp-for` plus an explicit `id` and a `<label for>` that targets that id, `Create.cshtml:53-57`), so the label never emits `for="AllowSpectators"` |
| `EventsController.Create` | nothing for a one-off (convention map) | one-off path is `mapper.Map<Event>(viewModel)` (`EventsController.cs:138`) |
| `EventsController.CreateSeriesAsync` | add `AllowSpectators = viewModel.AllowSpectators` to the hand-built `EventSeries` (`:182-194`) | explicit |
| `EventsController.Edit` | add `existingEvent.AllowSpectators = viewModel.AllowSpectators;` | the action copies Title, Description, Date, StartTime by hand (`:295-298`) and then `UpdateAsync` maps the domain model over the entity (`BaseRepository.UpdateAsync` line 67), so without this line an edit would write back the loaded value and the checkbox would silently do nothing |
| Series template | `EventSeriesEntity.AllowSpectators` + `EventSeries.AllowSpectators`; `BuildOccurrenceFromTemplate` sets it (`EventSeriesService.cs:255-263`); `ApplyTemplateToFutureAsync`, `IEventSeriesRepository.SetTemplateAsync`, `IEventRepository.ApplyTemplateToOccurrencesAsync` gain a `bool allowSpectators` parameter; the eligibility predicate (`EventSeriesService.cs:236-247`) adds `occurrence.AllowSpectators == series.AllowSpectators` | recommended, see Open Question 1 |
| `EventMoveRepository.ApplyAsync` | **no change** | it loads the tracked event with its signups, edits signups, and only assigns `evt.GroupId` (`EventMoveRepository.cs:16-82`); every other column, including the flag and kept spectator answers, stays on the same row |
| `FeedRevisionStamper` | **no change** | `EventFeedFields` is `Title, Date, StartTime, CancelledAt, GroupId` and a property left off "can be edited without a calendar client ever hearing of it" (`FeedRevisionStamper.cs:21-32`); the flag is not shown in the feed, and signup rows (`EventSignupEntity`) are never inspected by the stamper (`:59-64`) |

**Why the series template carries it (recommendation):** the nightly top-up materialises occurrences only from the series row (`BuildOccurrenceFromTemplate`), and "ThisAndFutureEvents" propagates title, description and start time. Title, description and start time are the existing per-event settings that behave this way, and CONTEXT says to follow them. Without it, a DM who ticks "Allow spectators" on a recurring series gets it on the first generation pass only if the first pass copies it, and never on top-ups.

### Pattern 4: Refusing Spectator on a non-allowing event (D-04)

Insert after the board check in `SetAvailability`, where `existingEvent` (a domain `Event` that now carries the flag) is already loaded (`EventsController.cs:512`):

```csharp
if (availability == VoteType.Spectator && !existingEvent.AllowSpectators)
{
    return BadRequest("Spectating is not allowed for this event.");
}
```

`event-details.js` already alerts `'Failed to set availability: ' + serverText` for any non-OK response, so the refusal is visible to a user who raced an organiser switching the option off. D-05 reading: refuse **any** Spectator post when the flag is off, including from a member who already spectates (the button is hidden for them, a re-post is a no-op worth refusing, and the rule stays one line). Backstop in `EventSignupRepository.SetAvailabilityAsync`: replace `AnyAsync(e => e.Id == eventId)` with a projection of `AllowSpectators` and throw `InvalidOperationException` when `availability == Spectator` and the flag is off; the existing not-found `ArgumentException` behaviour (pinned by `EventSignupRepositoryTests.SetAvailabilityAsync_EventNotVisibleThroughActiveBoard_ThrowsAndWritesNoRow`) must stay.

### Pattern 5: Calendar feed (D-10, D-11)

One added switch arm. Everything else (source check first, `SEQUENCE`, `DTSTAMP`, zones) is untouched. The reader's own stamp moves through `LaterOf(row.Event.FeedRevisedAt, row.AnswerWrittenAt)` exactly as it does for a Maybe (`CalendarSubscriptionService.cs:113-120`). The comment above the switch at `CalendarFeedWriter.cs:260-268` says "there is no third marker ... no such literal appears here"; reword it in the same change so it stays true, with no planning references.

```csharp
var suffix = entry.Source == CalendarFeedSource.Event
    ? entry.Availability switch
    {
        VoteType.Maybe => " (maybe)",
        VoteType.No => " (declined)",
        VoteType.Spectator => " (spectating)",
        _ => string.Empty,
    }
    : string.Empty;
```

### Pattern 6: "Who's Coming" roster layout - recommendation

**Recommended: keep one "Who's Coming" card; show players in the existing table and add a quest-styled "Spectators (N)" list below it, rendered only when at least one spectator exists.** Reasons, all from source:

1. The phase goal says the list "shows spectators apart from players"; Quest Details already does exactly this (`Quest/Details.cshtml:947-966`: `<strong><i class="fas fa-eye me-1" aria-hidden="true"></i>Spectators (N):</strong>` then a name list), and D-02 asks for the same look.
2. Layout tests pin the heading set. `EventDetailsLayoutTests.Page_HasOneH1AndSectionH2s` asserts exactly one `<h1`, **zero `<h4`**, and h2s equal to `"Actions", "Your Availability", "Description", "Who's Coming"`; `CardWithHeading` matches only `h1`/`h2` cards. A new card with an `h2` would break it, and so would an `h4`. Use the quest's `<strong>`-in-a-div markup (no heading element) inside the existing card.
3. The existing pin `Details_ThreeMembersAnswered_RosterShowsNamesAndBadges` (names plus `badge bg-success/warning/danger`) keeps passing because the players table is unchanged for events without spectators.
4. A same-table alternative would interleave spectators with players alphabetically (the repository orders by name) and would need a fourth badge colour in a table that already uses three; it does not give "apart".

```cshtml
@{
    var players = Model.Roster.Where(s => s.Availability != VoteType.Spectator).ToList();
    var spectators = Model.Roster.Where(s => s.Availability == VoteType.Spectator).ToList();
}
@* existing empty-state stays keyed on Model.Roster.Any(); players table renders when players.Any() *@
@if (spectators.Count > 0)
{
    <div class="mt-3">
        <p class="mb-1" id="event-spectators-label">
            <strong><i class="fas fa-eye me-1" aria-hidden="true"></i>Spectators (@spectators.Count)</strong>
        </p>
        <ul class="list-unstyled mb-0" aria-labelledby="event-spectators-label">
            @foreach (var s in spectators) { <li>@s.UserName</li> }
        </ul>
    </div>
}
```

Edge cases the plan must cover: only spectators and no players (hide the empty table, show a "No players have answered yet." line rather than the "Nobody has answered yet" text, which is keyed on an empty roster); option switched off with spectators present (list still renders, D-05); roster stays name-ordered (repository `OrderBy(es => es.User.Name)`). `Details.cshtml` has no `.Mobile` twin and `event-details.js` needs no change: it binds to `[data-answer]` generically and posts the numeric value, so `data-answer="3"` works as is.

The mockup step (frontend-design skill) can still refine spacing; the structural choice above is what the heading pins allow.

### Anti-Patterns to Avoid

- **Relying on a `default`/`_ =>` branch to handle the new value.** `EventService.ClassifyCell` (`_ => ConfirmedNo`), `_AvailabilityCell.cshtml` (`default:` = "no signup" dash) and `CalendarFeedWriter.BuildSummary` (`_ => string.Empty`) would each render a spectator as something else without any error.
- **Letting `FeedRevisionStamper` see the flag.** Do not add `AllowSpectators` to `EventFeedFields`; toggling it must not raise `SEQUENCE` for anyone.
- **Writing the flag with `ExecuteUpdate`/`Attach`/`Entry`.** `FeedRevisionWriteSeamTests` bans these shapes in production source (`FeedRevisionWriteSeamTests.cs:43-54`); the template sweep must keep assigning properties on tracked entities.
- **A new card or heading for spectators on Details** (see Pattern 6).
- **Inline `style`, inline script, hand-picked colours** in any touched view (`EventsConversionGuardTests.ConvertedViews_CarryNoInlineStyleScriptOrHandler`); reuse `bg-info`/`btn-info`.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Spectator look | New badge classes or colours | `badge bg-info` + `fas fa-eye me-1`, `btn btn-info` | Already tokenised (`components.css:49-51` `--bs-info-rgb: var(--qb-info-rgb)`, `.btn-info` at `:275-282`, `--qb-info: #1f6f8b` white label); on paper surfaces `.table`/`.agenda-row` remap `--bs-info-rgb` to ink (`components.css:72-79`), so the icon and word carry the meaning |
| Button wiring | New JS | Existing `[data-answer]` handler in `event-details.js` | Data-driven; `EventsConversionGuardTests.EventDetailsModule_WritesNoMarkupFromStrings` guards the module |
| Per-event flag storage/migration | Hand-written SQL | `dotnet ef migrations add` (AddColumn) | `MigrationPreflightTests` scans migrations for forbidden non-transactional statements and checks no pending model changes |
| Enum validation | Custom parsing | `ModelState.IsValid` + `Enum.IsDefined` (existing) plus the one explicit Spectator rule | The binder rejects undefined numerics (documented in the existing comment, `EventsController.cs:503-506`) |
| Series propagation | A second sweep mechanism | Existing `ApplyTemplateToFutureAsync` eligibility and `SetTemplateAsync` | Keeps the "separately edited occurrences are skipped" rule consistent |

**Key insight:** the work is mostly *finding every place that silently coerces an unknown value*; almost nothing needs new machinery.

## Runtime State Inventory

Not a rename or refactor phase. For the migration: **Stored data:** `EventSignups.Availability` rows hold 0, 1 or 2 only today, and keep their meaning; `Events` (and `EventSeries`) get a `bit NOT NULL DEFAULT 0` column that backfills every existing row to off, which is the decided behaviour. **Live service config, OS-registered state, secrets, build artifacts:** none. Calendar clients already holding feed entries are unaffected (no existing entry changes bytes).

## Common Pitfalls

### Pitfall 1: Quest endpoints start accepting Spectator
**What goes wrong:** After appending the member, `POST /Quest/ChangeVote` (vote=3 or "Spectator"), `POST /Quest/UpdateSignup` (`dateVotes[0].Vote=Spectator`) and `POST /Quest/Details` (`DateVotes[0].Vote=Spectator`) store a 3 on a quest vote. It sorts above Yes in `WaitlistOrdering.VotePriority`, renders as nothing or as a "No" icon in quest views, and bypasses the "Yes or Maybe is attending" rules.
**Why it happens:** `Enum.IsDefined` and the model binder both accept the new member; only `ChangeVote` has any check at all.
**How to avoid:** guards at all three entry points, backstops in `PlayerSignupService.UpdatePlayerDateVotesAsync`, `QuestService.ChangeVoteAsync`, `PlayerSignupRepository.ChangeVoteAsync`, and the enumerating tripwire test.
**Warning signs:** a quest `PlayerDateVotes.Vote` equal to 3 in any test database; a quest Details page row with an empty vote badge.

### Pitfall 2: The deliberate tripwire in `CalendarFeedWriterTests`
**What goes wrong:** `Write_QuestSourcedEntry_NoMarkerTheoryCoversEveryDeclaredAvailabilityValue` asserts `Enum.GetValues<VoteType>().Length.Should().Be(3)` with the comment "If VoteType ever grows a fourth member, this fails the suite rather than letting the theory above silently leave the new value unproven" (`CalendarFeedWriterTests.cs:711-717`). Appending `Spectator` fails it by design. [VERIFIED: file read lines 691-717]
**How to avoid:** this is the one sanctioned edit to an existing pin: add `[InlineData(VoteType.Spectator)]` to the theory at `:693-697` and change the length to 4, in the same change as the enum member. Every other existing writer test (`Write_YesAnswer_...`, `Write_MaybeAnswer_...`, `Write_NoAnswer_...`, the exact-block tests) stays byte-identical. Say this explicitly in the plan so a reviewer reads D-11 correctly ("existing pins keep passing unchanged" is true for all of them except that self-declared tripwire, which is extended, not loosened).

### Pitfall 3: Edit does not persist the flag
`EventsController.Edit` copies fields by hand and then maps the domain model over the tracked entity. Forgetting `existingEvent.AllowSpectators = viewModel.AllowSpectators` makes the checkbox a no-op on Edit while Create works. Conversely, any client that posts Edit without the field (tests such as `CalendarFeedEventRevisionTests.PostEditAsync`, `CalendarFeedEventRevisionTests.cs:153-177`) switches the option off, the same way it already blanks other omitted fields; the browser form is safe because `asp-for` on a bool renders a hidden "false" companion [ASSUMED: standard tag-helper behaviour, same idiom as `IsRecurring`].

### Pitfall 4: Series occurrences miss the option
See Pattern 3. If the series template does not carry the flag, top-ups create occurrences with spectators off even though the DM ticked the box on a recurring series.

### Pitfall 5: Shared-partial default branch
`_AvailabilityCell.cshtml` renders `default:` as the empty dash `aria-label="No signup for this event"`. A Spectator cell without its own `case` would say "No signup" to screen readers and sighted users alike. The tests for agenda and overview use string `Contain` checks, so only a new targeted assertion will catch it.

### Pitfall 6: Heading pins on Details
`Page_HasOneH1AndSectionH2s` forbids `<h4` and fixes the h2 list; `Cards_FollowTheCardRoles` requires each section card to carry `modern-card--aside`. Do not add a card or heading element for spectators (Pattern 6).

### Pitfall 7: `dotnet-ef` tool version
`dotnet ef --version` in `QuestBoard.Service` reports the local manifest tool `9.0.6` (`.config/dotnet-tools.json`), while the packages and the existing snapshot are 10.0.9 (`...Designer.cs:23`, `QuestBoardContextModelSnapshot.cs:20`). Generate the migration, then confirm the new Designer and the snapshot say `10.0.9`; `MigrationPreflightTests.ShippedModel_HasNoPendingModelChanges` is the gate. If the 9.x tool fails or stamps a different version, use Visual Studio's Package Manager Console (`Add-Migration`, backed by `Microsoft.EntityFrameworkCore.Tools 10.0.9`) or ask the user to update the local tool. [ASSUMED: whether the 9.0.6 tool works against EF 10.0.9]

### Pitfall 8: Spectator count semantics under D-05
The "· N Spectating" figure shows only when the row's flag is on (D-07). After an organiser switches the option off, retained spectators still appear in cells and the roster but the headline figure disappears; this is intended, not a bug.

## Code Examples

### Migration (generated, shown for review; values mirror the established column style)
```csharp
// Source: pattern of QuestBoard.Repository/Migrations/20261021112418_AddBoardPageSettings.cs (AddColumn, nullable: false, defaultValue)
migrationBuilder.AddColumn<bool>(
    name: "AllowSpectators",
    table: "Events",
    type: "bit",
    nullable: false,
    defaultValue: false);

migrationBuilder.AddColumn<bool>(
    name: "AllowSpectators",
    table: "EventSeries",
    type: "bit",
    nullable: false,
    defaultValue: false);
```
Generate with (from `QuestBoard.Service/`): `dotnet ef migrations add AddEventSpectators --project ../QuestBoard.Repository` (`.claude/architecture.md`). Do not add raw SQL.

### Create/Edit checkbox
```cshtml
@* Source: Create.cshtml:53-57 recurrence checkbox idiom *@
<div class="form-check mb-3">
    <input class="form-check-input" type="checkbox" asp-for="AllowSpectators" id="allowSpectators" />
    <label class="form-check-label" for="allowSpectators">Allow spectators</label>
    <div class="form-text">Members can answer as a spectator as well as Yes, Maybe or No. Spectators are listed apart from players and are not counted as Yes.</div>
</div>
```

### Details answer buttons (order Yes, Spectate, Maybe, No)
```cshtml
@if (Model.AllowSpectators)
{
    <button type="button" class="btn btn-info flex-fill flex-md-grow-0" data-answer="@((int)VoteType.Spectator)" data-answer-url="@Url.Action("SetAvailability", "Events", new { id = Model.Id })">
        <i class="fas fa-eye me-2" aria-hidden="true"></i>Spectate
    </button>
}
```
Place it between the Yes button (`Details.cshtml:189-191`) and the Maybe button (`:192-194`).

**Superseded by `104-UI-SPEC.md` (approved after this research):** the four-button group must not carry `flex-fill`, `d-flex` or `flex-wrap` (the vendor utilities are `!important` and beat any page rule); it takes its own class, and its phone layout is Gate 1 item 1. The snippet above shows the button's data attributes, icon and label only.

### Cell partial
```cshtml
case AvailabilityCellState.Spectator:
    <span class="badge bg-info"><i class="fas fa-eye me-1" aria-hidden="true"></i>Spectator</span>
    break;
```
(The same class list, icon and word as the quest badge at `Quest/Details.cshtml:217-219`: `badge bg-info`, `fas fa-eye me-1` with `aria-hidden="true"`, the text "Spectator". It is not the same string: the quest view spreads the badge over three lines and the event partial writes it on one, so tests match it with a whitespace-tolerant pattern, never as an exact multi-line string.) Insert before `default:`.

### Quest guard predicate
```csharp
// QuestBoard.Domain: the only answers a quest date vote can hold.
public static class VoteTypeExtensions
{
    public static bool IsQuestVote(this VoteType vote) =>
        vote is VoteType.No or VoteType.Maybe or VoteType.Yes;
}
```

## State of the Art

Nothing external is time-sensitive here. One in-repo note: the existing code deliberately keeps the answered/unanswered distinction in `HasAnswered` (`UpdatedAt != null`), so a Spectator is always an answered row by construction (only a person's click can write 3).

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | EF Core does not enforce `[Range]` on `EventSignupEntity.Availability` at SaveChanges, so the stale `Range(0, 2)` would not block a 3 but should still be updated | Pattern 1 | If something validates entities with `Validator`, Spectator rows would be rejected; grep found no such use, low risk |
| A2 | The local `dotnet-ef` 9.0.6 tool can scaffold against EF 10.0.9, or the user has another way to generate the migration | Pitfall 7 | Migration generation step blocks; fall back to VS Package Manager Console or a tool update |
| A3 | `asp-for` on a bool checkbox renders a hidden "false" companion so an unticked box posts false | Pitfall 3 | Unticking might not switch the option off; verify with one render test of Create/Edit |
| A4 | Refusing every Spectator post when the flag is off (including from an existing spectator) is the intended reading of D-04/D-05 | Pattern 4 | A retained spectator re-clicking nothing is possible (button hidden), so low impact; confirm in plan review if desired |
| A5 | Always showing the Spectator legend entry on both overview legends (rather than only when some row allows spectators) is acceptable | Open Question 2 | Boards that never use spectators see one extra legend line |

## Open Questions (RESOLVED)

All three were settled during planning; each resolution names the plan that implements it.

**Plan numbers** below follow the plan set re-planned to the UI phase standard: the column 104-04, the quest backstops 104-05, the stored answer and the controller refusal 104-06, the repository backstop 104-07, the overview data 104-08, the series 104-10, the Spectate button 104-14, the cell and legend 104-15, the count figure 104-16, the checkbox 104-17. Resolution 2 (legend always shown) is reopened by the UI-SPEC as Gate 1 item 8, recommended conditional.

1. **Should the series template carry the option? (Claude's Discretion, recommended: yes)**
   - **RESOLVED: yes.** The `EventSeries.AllowSpectators` column is added in the same migration as the event column (104-04), and the series template carries the option through creation, materialisation and "this and future events" edits, with the `bool allowSpectators` parameter (104-10).
   - What we know: occurrences are materialised only from `EventSeries` (`BuildOccurrenceFromTemplate`); ThisAndFuture sweeps title, description, start time; the sweep eligibility compares against the old template.
   - What's unclear: whether the user expects recurring spectator-friendly games. The 1v1 Warhammer motivating case sounds one-off.
   - Recommendation: carry it (one extra column in the same migration). Cost: a `bool allowSpectators` parameter added before `CancellationToken` on `ApplyTemplateToFutureAsync`, `SetTemplateAsync`, `ApplyTemplateToOccurrencesAsync`, which forces about nine mechanical test call-site edits (`EventSeriesMaterializationTests.cs:443,469,494`, `EventSeriesRepositoryTests.cs:343`, `FeedRevisionStamperTests.cs:756`, `EventSeriesServiceTests.cs:178,192,198,201`) because the existing calls pass the token positionally. Leaner fallback: skip the series column and have `CreateSeriesAsync` ignore the flag, then the Create form must say so; not recommended because it is a silent drop.
2. **Legend entry conditional or always?** Recommended: always (the legend is a static vocabulary reference for every cell state). A conditional version needs `Rows.Any(r => r.AllowSpectators || r.Cells.Contains(Spectator))` on both views.
   - **RESOLVED: always shown**, on the desktop legend card and the phone legend toggle, labelled "Watching only — not counted as available" (planned in 104-15). **Reopened:** UI-SPEC Gate 1 item 8 reopens "always shown" and recommends showing the entry only when a displayed row allows spectators or holds a Spectator cell; 104-15 builds whichever the operator answers at Gate 1.
3. **Does the user want the Spectate action to appear for a campaign-board viewer with no signup row?** The existing buttons already create a row on first click for any member; the same holds for Spectate. No change needed unless the user says otherwise.
   - **RESOLVED: no change.** Spectate behaves like the other answers: on an event that allows spectators, the first click creates the member's row (104-06 stores it, 104-14 renders the button). On an event that does not allow spectators every Spectator post is refused, including from a member who still holds a spectator answer, and an existing answer is never rewritten automatically (controller refusal in 104-06, repository backstop in 104-07). This also settles assumption A4.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tests | yes | 10.0.400 | none needed |
| dotnet-ef (local manifest) | migration generation | yes, version mismatch | 9.0.6 vs EF 10.0.9 | VS Package Manager Console or tool update (Pitfall 7) |
| SQL Server localhost:1433 | running the app manually | not probed (user-owned per CLAUDE.md) | — | tests use InMemory and need no database |
| Test run | validation | yes | baseline run: `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~CalendarFeedWriterTests.Write_QuestSourcedEntry"` -> `Passed! - Failed: 0, Passed: 7, Total: 7` | — |

**Missing dependencies with no fallback:** none.

## Validation Architecture

> `workflow.nyquist_validation` is `true` in `.planning/config.json`, so this section applies.

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit v3 3.2.2, FluentAssertions 8.10.0, NSubstitute 5.3.0, EF Core InMemory 10.0.9 |
| Projects | `QuestBoard.UnitTests` (domain, repository, architecture/seam guards, migrator preflight) and `QuestBoard.IntegrationTests` (WebApplicationFactory, rendered-markup and HTTP tests) |
| Config file | `QuestBoard.IntegrationTests/xunit.runner.json` (`parallelizeAssembly: false`, `parallelizeTestCollections: false`); no database needed |
| Quick run command | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~<ClassOrMethod>"` or `dotnet test QuestBoard.IntegrationTests --filter "FullyQualifiedName~<ClassOrMethod>"` |
| Full suite command | `dotnet test` (config `workflow.test_command`; solution `QuestBoard.slnx`) |

### Phase Requirements -> Test Map

Existing tests to keep **byte-identical** (they run against events with the flag off, which is the default):

| Test | Pins | Why it stays green |
|---|---|---|
| `CalendarFeedWriterTests.Write_YesAnswer/Maybe/No...` (`:477-507`) and the exact-block tests | suffixes and bytes | only a new switch arm is added |
| `EventDetailsAvailabilityRenderTests.Details_SignedInMember_SeesAllThreeAnswerButtons` (`:60-80`) | three `data-answer` buttons | seeded event has `AllowSpectators` false |
| `EventDetailsAvailabilityRenderTests.Details_ThreeMembersAnswered_RosterShowsNamesAndBadges` | names plus bg-success/warning/danger | players table unchanged |
| `EventDetailsLayoutTests.Page_HasOneH1AndSectionH2s`, `Cards_FollowTheCardRoles` | headings and card roles | no new card or heading |
| `EventsOverviewControllerIntegrationTests.Index_RendersAllThreeCounts` (`<strong>3</strong> Yes`, `(2 confirmed)`, `2 Maybe`) | count summary substrings | Spectating suffix only when the flag is on |
| `EventsOverviewAggregationTests` (all), `CrossBoardAgendaTests` (all) | counts, classification, roster order | additive logic |
| `EntityProfileEnumCastTests.VoteType_CastRoundTrips` | every declared `VoteType` round-trips | theory data auto-includes Spectator and passes |
| `FeedRevisionStamperTests` (all) | stamper contract | untouched |
| `EventsControllerIntegrationTests` invalid-value test (`availability=99` -> 400) | out-of-range stays refused | `Enum.IsDefined` unchanged |
| `MigrationPreflightTests.ShippedModel_HasNoPendingModelChanges` | snapshot matches model | fails until the migration and snapshot are generated, which is the intended gate |

Tests to **edit** (extend, never loosen):

| Req | Behavior | Test Type | Automated Command | File Exists? |
|-----|----------|-----------|-------------------|-------------|
| D-11 | writer theory covers Spectator; length pin now 4 | unit | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~CalendarFeedWriterTests"` | yes, edit `CalendarFeedWriterTests.cs:693-717` |
| D-03 | non-feed field: add `nameof(EventEntity.AllowSpectators)` to the theory and switch in `FeedRevisionStamperTests.cs:277-302` | unit | `... FullyQualifiedName~FeedRevisionStamperTests` | yes, edit |
| series | `EventSeries*Tests` call sites gain the new argument; add a case that the flag propagates and that a differing occurrence is skipped | unit | `... FullyQualifiedName~EventSeries` | yes, edit |

New tests (Wave 0 or alongside the owning task):

| Req | Behavior | Test Type | Automated Command | File Exists? |
|-----|----------|-----------|-------------------|-------------|
| D-01 | `ChangeVote` vote=3 -> 400, nothing stored; `UpdateSignup` and signup POST with Spectator rejected | integration | `dotnet test QuestBoard.IntegrationTests --filter "FullyQualifiedName~QuestSpectatorVoteGuard"` | no, new (model on `QuestSignupOverpostingTests`) |
| D-01 | every `VoteType` is classified quest-valid or not (tripwire); service/repository backstops throw | unit | `... FullyQualifiedName~VoteTypeExtensionsTests` / `PlayerSignupRepositoryTests` | no, new/extend |
| D-01 | `WaitlistOrdering`, `SelectPromotions` unchanged for Yes/Maybe/No (existing `WaitlistOrderingTests`, `BoardMoveWaitlistParityTests` keep passing) | unit | `... FullyQualifiedName~WaitlistOrdering` | yes |
| D-04 | `SetAvailability` Spectator on allowing event -> 200 and row 3; on non-allowing -> 400, no row; retained spectator can switch to Yes | integration | `... FullyQualifiedName~EventsControllerIntegrationTests` | extend |
| D-04 | repository backstop refuses Spectator when the flag is off, keeps the not-found `ArgumentException` | unit | `... FullyQualifiedName~EventSignupRepositoryTests` | extend |
| D-03 | Create and Edit render a labelled checkbox (`for` matches id, no `for="AllowSpectators"`); post persists true and false; Edit toggling does not bump `FeedRevision`; unchecked posts false | integration | `... FullyQualifiedName~EventFormMarkupTests`, `CalendarFeedEventRevisionTests` | extend |
| D-03 | migration backfills false; snapshot in sync | unit | `... FullyQualifiedName~MigrationPreflightTests` | yes |
| D-05 | roster still lists spectators and "Your current answer" badge after the flag is off; buttons Yes/Maybe/No only | integration | `... FullyQualifiedName~EventDetailsAvailabilityRenderTests` | extend |
| D-06 | allowing event shows four buttons in the order 2,3,1,0 (data-answer values Yes=2, Spectate=3, Maybe=1, No=0); badge for Spectator | integration | same | extend |
| D-07 | `SpectatorCount` separate from Yes/Confirmed/Maybe; summary shows "N Spectating" only when allowed, including 0 | unit + integration | `... FullyQualifiedName~EventsOverviewAggregationTests`, `EventsOverviewControllerIntegrationTests` | extend |
| D-08 | `ClassifyCell` maps Spectator even when `HasAnswered` is false (never `UnconfirmedYes`); tripwire over all `VoteType` values; cell partial renders `badge bg-info` + `fa-eye` + "Spectator" on Events Index, Index.Mobile, Agenda, Agenda.Mobile; legend entry | unit + integration | `... FullyQualifiedName~CrossBoardAgendaTests`, `AgendaMobileRenderTests`, `EventsOverviewControllerIntegrationTests` | extend |
| D-09 | campaign fan-out and `GroupRepository` add-member rows remain unconfirmed Yes | unit | `... FullyQualifiedName~GroupRepositoryTests`, `EventSignupRepositoryTests` | yes (existing) |
| D-10 | feed shows `SUMMARY:[Board] Title (spectating)\r\n`; same entry differs from a Yes entry only in the SUMMARY line; quest-sourced entry with Spectator gets no suffix | unit + integration | `... FullyQualifiedName~CalendarFeedWriterTests`, `CalendarSubscriptionFeedTests` (model on `Feed_MarksAMaybeAnswer`, `:676-699`) | extend |
| D-11 | answering Spectator moves only the reader's stamp, never `SEQUENCE` (model on `Feed_ReaderChangesTheirOwnAnswer_...`, `CalendarFeedEventRevisionTests.cs:482`) | integration | `... FullyQualifiedName~CalendarFeedEventRevisionTests` | extend |
| move | board move keeps `AllowSpectators` and kept Spectator answers | unit | `... FullyQualifiedName~BoardMoveEventRepositoryTests` | extend |
| series | `BuildOccurrenceFromTemplate` copies the flag; top-up and first pass produce allowing occurrences | unit | `... FullyQualifiedName~EventSeriesMaterializationTests` | extend |

### Sampling Rate
- **Per task commit:** the narrowest `--filter` for the touched class (a filtered unit run took about 70 ms once built).
- **Per wave merge:** `dotnet test QuestBoard.UnitTests` plus the Events/Agenda/Calendar/Quest integration classes touched.
- **Phase gate:** full `dotnet test` green before `/gsd-verify-work`. Also run, as the guards that catch silent regressions: `EventsConversionGuardTests`, `FeedRevisionWriteSeamTests`, `AmbientClockSeamTests`, `MigrationPreflightTests`, `UiFoundation*GuardTests`.
- Manual check (cannot be automated): a real mobile user agent on Event Details and Board Availability; devtools emulation never serves the phone views (project memory and `ui-guidelines.md`).

### Wave 0 Gaps
- [ ] New `QuestSpectatorVoteGuard*` integration tests for the three quest endpoints
- [ ] New `VoteTypeExtensionsTests` tripwire (every enum member classified)
- [ ] Extend `ClassifyCell` coverage to all `VoteType` values
- No framework install or fixture work needed; existing `WebApplicationFactoryBase`, `AuthenticationHelper`, `TestDataHelper` cover everything.

## Security Domain

`security_enforcement` is absent in `.planning/config.json`, so it is treated as enabled.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no change | existing `[Authorize]` on `EventsController` |
| V3 Session Management | no | unchanged |
| V4 Access Control | yes | `DungeonMasterOnly` policy on Create/Edit (only place `AllowSpectators` is writable); `SetAvailability` acts only on `currentUser.Id` and re-checks the active board (`EventIsOnActiveBoard`) |
| V5 Input Validation | yes | `ModelState` + `Enum.IsDefined` + the explicit allow-spectators rule on events; the quest predicate on three quest endpoints; bool binding for the checkbox |
| V6 Cryptography | no | none |
| V13 / CSRF | existing | `[ValidateAntiForgeryToken]` already on every touched POST; unchanged |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Forged `availability=3` on an event that does not allow spectators | Tampering | server refusal in `SetAvailability` plus repository backstop |
| Forged vote value 3 on a quest vote (shared enum now admits it) | Tampering | three controller guards plus domain/repository backstops plus tripwire test |
| Mass assignment of `AllowSpectators` by a non-DM | Elevation of Privilege | only DM-only `Create`/`Edit` bind it; `SetAvailability` takes primitives only (existing pin `EventsControllerIntegrationTests` around `:603-608` posts extra `userId` fields) |
| Cross-board answer to another board's event | Information disclosure / Tampering | unchanged `EventIsOnActiveBoard` and query filters (`EventAvailabilityTenantIsolationTests`) |
| Calendar feed leak of spectators to other readers | Information disclosure | unchanged: the feed query is rooted at the reader's own signup rows; only the title text of the reader's own entry changes |

## Sources

### Primary (HIGH confidence): files read this session (paths relative to `C:/Repos/quest-board`)
- `QuestBoard.Domain/Enums/VoteType.cs`, `AvailabilityCellState.cs`; `Models/Event.cs`, `EventSeries.cs`, `EventSignup.cs`, `CalendarFeedEntry.cs`, `EventAvailabilityRow.cs`, `AgendaRow.cs`, `AgendaRosterEntry.cs`
- `QuestBoard.Domain/Services/EventService.cs`, `EventSignupService.cs`, `EventSeriesService.cs`, `CalendarFeedWriter.cs` (235-304), `CalendarSubscriptionService.cs` (85-125), `PlayerSignupService.cs`, `QuestService.cs` (250-280); `Extensions/WaitlistOrdering.cs`
- `QuestBoard.Repository/Entities/EventEntity.cs`, `EventSeriesEntity.cs`, `EventSignupEntity.cs`, `QuestBoardContext.cs` (400-470); `EventRepository.cs`, `EventSeriesRepository.cs`, `EventSignupRepository.cs`, `EventMoveRepository.cs`, `PlayerSignupRepository.cs`, `FeedRevisionStamper.cs`, `BaseRepository.cs`, `Automapper/EntityProfile.cs`; migrations `20260826134133_AddCalendarEventsFeature.cs`, `20260930161610_AddFeedEntryRevisions.cs`, `20261021112418_AddBoardPageSettings.cs`, `QuestBoardContextModelSnapshot.cs`
- `QuestBoard.Service/Controllers/Events/EventsController.cs`, `Controllers/QuestBoard/QuestController.cs` (426-700), `ViewModels/EventViewModels/*`, `Automapper/ViewModelProfile.cs` (130-230), Views `Events/Details, Create, Edit, Index, Index.Mobile, _AvailabilityCell, _AvailabilityCounts`, `Agenda/Index` (100-180), `Quest/Details` (205-235, 935-967), `wwwroot/js/event-details.js`, `wwwroot/css/components.css` (40-80, 265-295, 510-585), `wwwroot/css/tokens.css` (77-79)
- Tests: `CalendarFeedWriterTests`, `EntityProfileEnumCastTests`, `EventsOverviewAggregationTests`, `EventsOverviewViewModelMappingTests`, `FeedRevisionStamperTests` (268-340), `EventDetailsAvailabilityRenderTests`, `EventDetailsLayoutTests`, `EventsOverviewControllerIntegrationTests` (150-390), `EventsControllerIntegrationTests` (grep), `EventFormMarkupTests` (85-135), `EventsConversionGuardTests`, `CalendarSubscriptionFeedTests` (676-730), `CalendarFeedEventRevisionTests`, `QuestSignupOverpostingTests`, `FeedRevisionWriteSeamTests`, `AmbientClockSeamTests`, `MigrationPreflightTests`, both test READMEs and csproj files
- `.claude/ui-guidelines.md`, `.claude/architecture.md`, `CLAUDE.md`, `.planning/config.json`, `.planning/ROADMAP.md` (Phase 104)
- Command run: `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~CalendarFeedWriterTests.Write_QuestSourcedEntry"` -> Passed 7/7; `dotnet --version` -> 10.0.400; `dotnet ef --version` -> 9.0.6

### Secondary / Tertiary
- None. No external web sources were needed; the work is entirely in-repo.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, no new packages, versions read from csproj files
- Architecture and call-site inventory: HIGH, each claim cites a file and lines read this session
- Pitfalls: HIGH for the tripwire test, quest endpoints and heading pins (read directly); MEDIUM for the `dotnet-ef` version behaviour (A2) and bool checkbox binding (A3)

**Research date:** 2026-12-03
**Valid until:** until the files above change (in-repo findings); re-check the call-site inventory if other phases touch `VoteType`, `EventService`, `CalendarFeedWriter` or the Events views first.
