# Phase 104 deferred items

Written by the closing sweep (plan 19) from the final AFTER (`~/qb-ui-review/phase-104/after/final/`) and `contrast-exceptions.json`.

## Gate 1 scope requests

None. Gate 1 recorded `scopeRequests: []`: item 3 was A (the blue Spectate button), item 11 was A, and item 14(b) was A (the network-failure text was replaced), so no kept-old-text accept item exists.

## Residuals and accepts for Gate 2

Gate 2 (sheet v1) was answered by the operator on 2026-12-04 as "approved with recommendations", recorded as the recommended line (every item accepted, `fixtures:keep`, version v6.7.0); see 104-20-SUMMARY.md. The "Decided by" column carries each answer.

| # | Item | Where | Severity | Reason | Proposed disposition | Decided by |
|---|------|-------|----------|--------|----------------------|------------|
| 1 | **FIXED** Quiet Table's Board Availability was no longer pixel-identical on desktop (member columns 12 to 18px to the right at 1440; a 10px dark strip between the pinned Event and Attendance columns from 1024 to about 1100) | `events-overview.css` `.avail-col-attendance` (`width: 220px`) | was medium (a regression of this phase against Gate 1 item 8 B) | the 220px preferred attendance width applied on every board | fixed in 486da9a4 (test) and 9941744a (fix): the width now sits under `.avail-grid--spectating .avail-col-attendance`, a modifier the grid takes only when a displayed row allows spectators (`EventOverviewViewModel.ShowsSpectatingFigure`); every other board keeps the original rule (min-width 170px, no width). Re-captured on 8360: `ba-quiet` against BEFORE is 0 differing content pixels at 1440, 1024, 320 and phone 390 (`after/final/pixel-diff.md`); the allowing boards are unchanged and still match the approved drawing; superseded frames kept in `after/final/superseded-attendance-width/` | closed; operator accepted the fix at Gate 2 (p1, "approved with recommendations") |
| 2 | Desktop Board Availability pins the Event column at about 90px against a 200px pinned offset for the attendance column: a dark strip, event titles broken mid-word, the first member column hidden behind the pinned columns, a Spectator chip there a sliver | `events-overview.css` pinned columns | medium | pre-existing: BEFORE shows the same strip (98px) and the same breaks | later (own phase or fix) | later: operator accepted at Gate 2 (l1) |
| 3 | The Arena board's sticky columns overlap their headers | desktop Board Availability, Arena | low | pre-existing | later | later: operator accepted at Gate 2 (l2) |
| 4 | The phone roster toggle's label does not change when the roster opens | `Index.Mobile.cshtml` roster toggle | low | pre-existing | later | later: operator accepted at Gate 2 (l3) |
| 5 | A past event still shows the answer buttons | Event Details | low | pre-existing; the final AFTER of the past-event row is pixel-identical to BEFORE | later | later: operator accepted at Gate 2 (l4) |
| 6 | At 320 under the desktop layout the answer buttons are 44px tall, against 42px in the approved drawing (8px taller in total across four rows) | `event-details.css` phone rule | low | the phone tap height is kept on purpose | accept | accept: operator accepted at Gate 2 (e3) |
| 7 | Ember Court reads "3 Yes" against "5 Yes" in BEFORE | Board Availability, campaign board | low (intended) | the campaign board counts a member who has not answered as an unconfirmed Yes; two of its six members now answer Spectator (see the fixtures), so they stop counting: 5 Yes less 2 = 3 Yes, shown with "2 Spectating". BEFORE could hold no spectator data | accept | accept: operator accepted at Gate 2 (p2) |
| 8 | The Spectate button's boundary against the card is 1.49:1 computed (1.89 to 1.94 measured on the render), under the 3:1 bar | Event Details | low | same standing as Yes, Maybe and No: the label (5.67:1) and the icon identify it. Named accept in `contrast-exceptions.json` | accept | accept: operator accepted at Gate 2 (e1) |
| 9 | The dark outer tone of the foundation focus ring is 1.46 to 1.75 against the glass card, and the amber tone against the checkbox's own parchment fill is 1.47 | focus ring on Spectate and Allow spectators | informational | one ring is used on every control; the amber tone clears 3:1 against the card (6.6 to 7.9) and the dark tone does on paper. Nothing changed by this phase | accept | accept: operator accepted at Gate 2 (e2) |
| 10 | The Spectate button stays enabled during its request (about 0.65 to 0.8s locally) | `event-details.js` answer handler | low | the page posts and reloads as for Yes, Maybe and No; a second press during the request would post again (the same answer) | later (a shared pending state for all answer buttons) | later: operator accepted at Gate 2 (l5) |

## Backstops left to the phase UAT

| Item | Where | Severity | Reason | Decided by |
|------|-------|----------|--------|------------|
| A real phone with touch over Event Details, Board Availability, My Agenda and the Create and Edit forms | the deployed build | medium | the sweep drives a mobile User-Agent with touch emulation, not a handset | operator UAT (listed in the phase UAT checklist) |
| A screen reader on the answer row (Yes, Spectate, Maybe, No) and on the Spectators list and its label | Event Details | medium | the names and landmarks are verified in the DOM only | operator UAT (listed in the phase UAT checklist) |
| Spectate click-through on a real board's event | deployed build | low | the sweep touched only the fixture event and restored it | operator UAT (listed in the phase UAT checklist) |

## Tooling note (not repository work)

`~/qb-ui-review/phase-104/tools/events104.mjs --check --after` still expects a spectator to have a row in the players table (a comment in the tool says so); since the Spectators list became its own block, its "has no roster row" findings on the events with spectators are the tool's stale expectation, not a page defect (the rehearsal event, which holds no answer, passes). The roster facts are covered by the final AFTER and by `clicks.json`.
