# Phase 105: Event answers and availability follow-up fixes - Context

**Gathered:** 2026-12-17
**Status:** Ready for UI-SPEC (`/gsd-ui-phase 105`), then planning

<domain>
## Phase Boundary

Close the residuals that phases 103 and 104 set aside, so that answering an event and reading Board
Availability behave correctly in every state:

1. A cancelled event refuses every answer and the withdrawal.
2. A past event no longer offers the answer buttons, and the server refuses answers for it.
3. A player who was not selected can fill a free quest seat without the save failing.
4. The answer buttons give saving feedback, submit once, have a group label and share one markup.
5. An unrecognised stored answer is no longer shown as No.
6. Desktop Board Availability's pinned Event column has its intended width, titles don't split
   mid-word, the first member column isn't hidden, and the Arena board's sticky columns no longer
   overlap their headers.
7. The phone roster button's label follows its open or closed state.

Nothing else. No new answer types, no changes to quest seats, the waitlist order, quest date votes
or the calendar feed. This is a UI phase and follows `.claude/ui-phase-standard.md` in full.

</domain>

<decisions>
## Implementation Decisions

### Quest free-seat save error
- **D-01:** The failing path is `QuestService.ChangeVoteAsync` → `PlayerSignupRepository.UpdateAsync`.
  On a Yes or Maybe vote from an unselected Player while a seat is free, the service sets
  `IsSelected = true` on a fresh, untracked domain signup (from `GetQuestWithDetailsAsync`) and calls
  the whole-graph `UpdateAsync`. That method loads the tracked entity, clears `DateVotes` and re-adds
  the mapped votes **with their existing Ids**. Waitlist promotion
  (`PromoteNextWaitlistedPlayerIfSeatFreedAsync`) calls the same method.
  - Working assessment, not yet proven: the relational provider folds a deleted entry and a re-added
    entry with the same key into one UPDATE, so SQL Server probably succeeds. The InMemory provider
    applies them separately and updates a row it has just deleted, which raises
    `DbUpdateConcurrencyException`.
- **D-02:** Establish the SQL Server behaviour with a **failing-first gated SQL Server test**. It
  follows the existing `*SqlServerTests` pattern in `QuestBoard.IntegrationTests`: a scratch
  database on `localhost:1433` reached through the user-secrets connection string, dropped on
  dispose. The real QuestBoard database is never touched. The operator approved running this test
  during execution. Production logs are **not** read.
  - The test drives the free-seat vote, and separately waitlist promotion, through the real services
    on SQL Server. It records whether each one fails before the fix.
  - Either way, the in-memory integration test for the free-seat vote must pass after the fix.
    Phase 104 left a workaround in `QuestSpectatorVoteGuardTests` that seeds the signup as already
    selected. Add a separate test for the real unselected case; the workaround may stay for what it
    pins.
- **D-03:** Fix it in two places, whatever the SQL Server test shows:
  - Seat-filling and waitlist promotion use a narrow repository write that sets only `IsSelected`,
    modelled on `UpdateCharacterAsync`.
  - `PlayerSignupRepository.UpdateAsync` updates date votes in place, matched by `ProposedDateId`:
    it updates the matched votes, adds new ones and removes the missing ones. It no longer clears
    and re-adds.
  - `EnsureQuestVotes` stays in front of every write.

### Cancelled events
- **D-04:** `EventsController.SetAvailability` and `EventsController.Withdraw` refuse a cancelled
  event with `400 "This session has been cancelled."`. That covers Yes, Maybe, No and Spectate, and
  Withdraw. Answers already given stay stored and visible as history. The page keeps removing the
  answer controls on a cancelled event, as today.

### Past events
- **D-05:** An event is past from the **day after its date**, judged on the board's own clock
  (`IBoardClock`), never `DateTime.Now`, `UtcNow` or the container date. The event's own day stays
  answerable.
  - The comparison is wall-clock date against board-local today; nothing is converted between
    time zones.
- **D-06:** For a past event:
  - Event Details hides the answer buttons and the Withdraw button.
  - The page shows the member's stored answer read-only, with a line like "This session has already
    taken place." The final wording is settled in the UI-SPEC and at Gate 1.
  - The server refuses `SetAvailability` and `Withdraw` with a 400 and a matching sentence. Hiding
    the buttons is not enforcement.
  - If an event is both cancelled and past, the cancelled state and sentence take precedence.

### Answer buttons
- **D-07:** While a request is in flight:
  - The whole answer group is disabled.
  - The pressed button shows a spinner and "Saving…".
  - A quick double click sends one request.
- **D-08:** After a response:
  - On success the page reloads, as today.
  - On a refusal (4xx), the server's sentence is shown in an alert, then the page reloads so the
    buttons match the server's state.
  - On a server failure (5xx) or a network failure, the generic sentence is shown and the buttons
    come back so the member can try again.
  - Withdraw gets the same pending state. Its failure string moves to the answer string's wording.
- **D-09:** The button container gets `role="group" aria-label="Your availability"`.
- **D-10:** The answer-button markup is rendered once. The Spectate and no-Spectate variants differ
  only by the wrapper class and the Spectate button. `setAvailabilityUrl` is used everywhere.

### Unrecognised stored answers
- **D-11:** `EventService.ClassifyCell` no longer maps an undefined stored value to `ConfirmedNo`.
  - Such an answer renders as the existing **Empty** ("no answer") cell and is left out of every
    count (Yes, Maybe, No, Spectating).
  - A warning is logged naming the event id and signup id.
  - Nothing throws, so one bad row never breaks the board.
  - The redundant explicit `No` arm stays explicit and the catch-all changes.
  - Event Details' "Your current answer" also shows no badge for an unrecognised value, rather than
    a wrong one.

### Desktop Board Availability
- **D-12:** The pinned Event column is the **200px** that `--avail-event-col-width` already
  declares. The diagnosed root cause: `.avail-grid th, .avail-grid td { min-width: 90px }`
  (specificity 0,1,1) beats `.avail-col-event { min-width: … }` (0,1,0), so the column shrinks to
  about 90px while the Attendance column stays offset by 200px.
  - The fix raises the pinned rules' specificity so width, min-width and offset come from one
    variable.
  - Titles wrap only between words, using `overflow-wrap: break-word` rather than `anywhere`.
  - The Quiet Table board (no spectators) must still match its approved look, apart from the
    intended width change.
- **D-13:** Research diagnoses the Arena board's sticky header overlap, and it is fixed in the same
  slice. The final look of both is approved at Gate 1 against the BEFORE captures.

### Phone roster toggle
- **D-14:** The toggle reads **"Show players"** with a down chevron when closed and
  **"Hide players"** with an up chevron when open.
  - It is driven by Bootstrap's collapse events (`shown.bs.collapse` / `hidden.bs.collapse`) from a
    page JS file. No inline script, so the CSP stays strict.
  - `aria-expanded` stays managed by Bootstrap.

### Claude's Discretion
- Name and shape of the narrow selection write (D-03), and how the in-place vote update is written.
- The partial or helper that de-duplicates the answer buttons (D-10).
- Where the "is past" decision lives (view model flag computed from `IBoardClock` in the service or
  controller), provided the server-side refusal and the page read the same rule.
- Exact refusal sentence for a past event (settled with the UI-SPEC copy).

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Phase standard and rules
- `.claude/ui-phase-standard.md` — required UI phase shape: environment checkpoint, fixtures, BEFORE captures, Gate 1, slices, sweep, Gate 2
- `.claude/ui-guidelines.md` — card pattern, buttons, `.Mobile.cshtml` twins, date helpers
- `.claude/architecture.md` — the board clock, wall-clock rules, and the change-tracker rule for `Events`/`Quests` writes
- `.claude/skills/senior-frontend/` — applies to the UI-SPEC, mockups, view/stylesheet plans and screenshot reviews

### Where the residuals come from
- `.planning/ROADMAP.md` § "Phase 105" — goal and the seven items
- `.planning/phases/104-spectator-event-signup/deferred-items.md` — Gate 2 later items l1–l5 (pinned column, Arena overlap, roster label, past event buttons, pending state)
- `.planning/phases/104-spectator-event-signup/104-REVIEW.md` — IN-01 (double submit, reload after 4xx), IN-02 (ClassifyCell catch-all), IN-03 (duplicated markup, group label), IN-04 (cancelled event accepts answers)
- `.planning/phases/104-spectator-event-signup/104-SECURITY.md` — accepted note on cancelled-event answers
- `.planning/phases/104-spectator-event-signup/104-05-SUMMARY.md` — first sighting of the InMemory `DbUpdateConcurrencyException` and the test workaround
- `.planning/phases/104-spectator-event-signup/104-UI-SPEC.md` — the approved Event Details and Board Availability design this phase must not regress

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `PlayerSignupRepository.UpdateCharacterAsync` — the model for a narrow single-field write.
- `QuestBoard.IntegrationTests/Tests/*SqlServerTests.cs` (for example `QuestDeleteSqlServerTests`) and `Migrator/MigratorSqlServer.cs` — gated SQL Server tests on scratch databases (`QUESTBOARD_MIGRATOR_TEST_CONNECTION`, `QUESTBOARD_MIGRATOR_TEST_REQUIRED=1`).
- `IBoardClock` (`QuestBoard.Domain`) — board-local today; `AmbientClockSeamTests` guards ambient reads.
- `wwwroot/js/event-details.js` `submitAnswer` — single shared fetch path for answer and withdraw; the 4xx/5xx split already exists.
- `Html.WallClock` for any past-event date text.

### Established Patterns
- "Hiding a button is not enforcement": every UI-hidden action is also refused in the controller with a 400 and a plain sentence (the Spectate refusal in `SetAvailability` is the model).
- Front-end modules are tested with source-scan guard tests (no JS harness); `node --check` for syntax.
- No inline styles or scripts; strict CSP.

### Integration Points
- `QuestBoard.Service/Controllers/Events/EventsController.cs` — `SetAvailability`, `Withdraw`.
- `QuestBoard.Service/Views/Events/Details.cshtml` — answer card (no `.Mobile` twin; one responsive view).
- `QuestBoard.Service/Views/Events/Index.cshtml` / `Index.Mobile.cshtml` — Board Availability grid and phone roster toggle.
- `QuestBoard.Service/wwwroot/css/events-overview.css` — pinned columns.
- `QuestBoard.Domain/Services/EventService.cs` — `ClassifyCell`. Note: its upcoming lists compute "today" from `TimeProvider` UTC rather than `IBoardClock`. Research must check whether that is a permitted exception before past-event logic relies on anything there.
- `QuestBoard.Domain/Services/QuestService.cs` — `ChangeVoteAsync`, `PromoteNextWaitlistedPlayerIfSeatFreedAsync`.
- `QuestBoard.Repository/PlayerSignupRepository.cs` — `UpdateAsync`.

</code_context>

<specifics>
## Specific Ideas

- Cancelled refusal sentence: "This session has been cancelled."
- Past-event page line, draft: "This session has already taken place."
- Group label: "Your availability".
- Roster toggle: "Show players" / "Hide players".

</specifics>

<deferred>
## Deferred Ideas

- Reading production logs for `DbUpdateConcurrencyException`: not done. The SQL Server scratch test settles the question.
- If research finds that `EventService`'s UTC "today" is not a permitted exception, fixing the upcoming lists is a separate fix, unless the past-event rule needs it.

</deferred>

---

*Phase: 105-event-answers-and-availability-follow-up-fixes*
*Context gathered: 2026-12-17*
