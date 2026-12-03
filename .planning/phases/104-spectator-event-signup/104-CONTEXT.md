# Phase 104: Spectator event signup - Context

**Gathered:** 2026-12-03
**Status:** Ready for planning

<domain>
## Phase Boundary

A board member can answer an **event** as a spectator, beside Yes, Maybe and No, on events whose
organiser has allowed spectators. The event shows spectators apart from players everywhere an answer
is shown: Event Details, the Board Availability grid, My Agenda, the count summary and the calendar
feed.

Quests are **out of scope**: quest signups already have a spectator option, `SignupRole.Spectator`.
It is a role chosen when joining, auto-approved, takes no seat and cannot vote on dates. This phase
must not change quest seats, the waitlist (`WaitlistOrdering`), quest date votes or session
reminders.

</domain>

<decisions>
## Implementation Decisions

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
  **Accepted exception (operator, plan review 2026-12-03, recorded in the ROADMAP planning record):**
  the self-declared `VoteType` tripwire in `CalendarFeedWriterTests` is extended, never loosened:
  the quest-sourced "never appends an answer suffix" theory gains a `VoteType.Spectator` row, its
  member-count assertion goes from 3 to 4, and its comment is reworded to match. No other existing
  pin in that file changes.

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

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project rules
- `CLAUDE.md`: no planning IDs in source comments; branch rules; migrations.
- `.claude/architecture.md`: layer rules, EF migrations auto-applied, the calendar feed contract
  (`FeedRevision`, `SEQUENCE`, byte-identical entries, ETag/304), and the rule that writes to
  `Events` go through the change tracker.
- `.claude/ui-guidelines.md`: card pattern, button layout, `.Mobile.cshtml` twins, colour and
  accessibility checklist. Read before editing any Razor view.

### Phase scope
- `.planning/ROADMAP.md`: the Phase 104 entry (goal and the open questions settled above).

### Existing spectator vocabulary (quests)
- `QuestBoard.Domain/Enums/SignupRole.cs`: the quest spectator role.
- `QuestBoard.Service/Views/Quest/Details.cshtml`: Spectator badge (`bg-info`, `fa-eye`) and the
  separate "Spectators (N)" list.
- `QuestBoard.Service/Views/Quest/Details.Mobile.cshtml`: mobile rendering of the same.

No external specs. The requirements are fully captured in the decisions above.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `QuestBoard.Service/Views/Events/_AvailabilityCell.cshtml`: the single source of the cell look,
  used by the desktop grid and the mobile roster list. Add the Spectator case here.
- `QuestBoard.Service/Views/Events/_AvailabilityCounts.cshtml`: the count summary that gets the
  Spectating figure.
- The quest Spectator badge markup in `Views/Quest/Details.cshtml`, to copy for the event badge and
  cell.

### Established Patterns
- `VoteType` (`QuestBoard.Domain/Enums/VoteType.cs`) is shared by event signups
  (`EventSignup.Availability`, stored as an int on `EventSignupEntity`) and quest date votes
  (`PlayerDateVote.Vote`). `EntityProfile` casts the int to the enum, so an unknown stored value
  would map silently.
- `EventService` builds the totals (`YesCount`, `ConfirmedYesCount`, `MaybeCount`) and `ClassifyCell`
  maps an answer to an `AvailabilityCellState`. Its default branch (`_ => ConfirmedNo`) would
  silently draw a new answer as No if it is not handled.
- `CalendarFeedWriter.BuildSummary` maps answers to suffixes. Its default branch (`_ => ""`) would
  silently draw a new answer as a plain Yes title if it is not handled.
- `EventsController.SetAvailability` rejects values that `Enum.IsDefined` does not accept. The
  allow-spectators check belongs next to it, or below it in the domain.
- Automatic signup rows are written as `(int)VoteType.Yes` in `EventRepository` and
  `GroupRepository`.

### Integration Points
- Answer buttons and the "Who's Coming" table: `Views/Events/Details.cshtml` (no `.Mobile` twin; it
  is responsive) plus `wwwroot/js/event-details.js`.
- Overviews: `Views/Events/Index.cshtml` and `Index.Mobile.cshtml` (Board Availability) and
  `Views/Agenda/Index.cshtml` and `Index.Mobile.cshtml` (My Agenda).
- Event Create and Edit forms (`Views/Events/Create.cshtml`, `Edit.cshtml`, `EventViewModel`),
  `EventEntity` plus a migration for the new option.
- Many existing tests pin the event answer set and the feed (`CalendarFeedWriterTests`,
  `EventsOverviewAggregationTests`, `EntityProfileEnumCastTests`, `EventDetailsAvailabilityRenderTests`,
  Agenda render tests). Expect to extend them, not loosen them.

</code_context>

<specifics>
## Specific Ideas

- The feature request comes from a board user. The motivating case is a 1v1 Warhammer game, where
  watchers are welcome. In a fixed D&D group a spectator adds little, which is why the option is
  opt-in per event.
- "Spectate is a sort of Yes" is why the button sits between Yes and Maybe. It does not mean
  spectators count as Yes: D-07 keeps them out of the totals.

</specifics>

<deferred>
## Deferred Ideas

None. The discussion stayed within the phase scope. The per-event "Allow spectators" option was
judged to be part of how the spectator answer works and was taken into this phase (D-03 to D-05).

</deferred>

---

*Phase: 104-spectator-event-signup*
*Context gathered: 2026-12-03*
