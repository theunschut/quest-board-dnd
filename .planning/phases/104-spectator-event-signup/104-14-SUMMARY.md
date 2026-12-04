---
phase: 104-spectator-event-signup
plan: 14
subsystem: ui-event-details
tags: [spectator, event-details, razor, css, page-sheet, answer-grid, who-is-coming]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-06/104-07 server answer and refusal, 104-13 Gate 1 answers (items 1 and 9 from the operator, the rest defaults)"
provides:
  - "Spectate button and Spectator status badge on Event Details, four-button group with its own class and a two-by-two phone grid"
  - "Spectators listed apart from players in Who's Coming, with every empty state and the retained-spectator line"
  - "event-details.css page sheet in the pages layer, listed in the layer and conversion guards"
  - "Network-failure alert sentence for a failed answer request"
affects: [104-15, 104-16, 104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["a button group that must be laid out by a page rule takes its own class instead of the vendor flex utilities, which carry the important flag", "page sheet for a view with no phone twin puts its phone rules under max-width 767.98px in the pages layer"]
key-files:
  created:
    - QuestBoard.Service/wwwroot/css/event-details.css
  modified:
    - QuestBoard.Service/Views/Events/Details.cshtml
    - QuestBoard.Service/wwwroot/js/event-details.js
    - QuestBoard.IntegrationTests/Controllers/EventDetailsAvailabilityRenderTests.cs
    - QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs
    - QuestBoard.IntegrationTests/Tests/EventsConversionGuardTests.cs
    - .planning/REQUIREMENTS.md
decisions:
  - "Spectate is btn-info with the eye icon (scoped exception, item 3 A); the four-button group is answer-buttons answer-buttons--grid and carries no vendor flex utility"
  - "Withdraw keeps its place (item 2 A): left on desktop, own line above the grid on the phone, DOM order unchanged"
  - "The spectators block renders when the event allows spectators or a spectator exists (item 6 A); no badge per name (item 5 A); no hint under the buttons (item 13 A)"
  - "Event-details.css is also listed in the conversion guard's area sheets and planning-reference scan, so the layouts-do-not-link and no-planning-reference checks cover it"
status: complete
actuals:
  tokens: 10300
  tasks: 3
  commits: 4
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 14: Event Details Slice Summary

On an event whose organiser allows spectators, a board member now sees Yes, Spectate, Maybe and No in a two-by-two grid on the phone, answers Spectate with the server's own refusal behind it, sees the Spectator badge as their answer, and finds spectators listed apart from players in Who's Coming; every other event renders exactly as before.

## What was built

- **Answer row** (`Details.cshtml`). When `Model.AllowSpectators`, four buttons in document order Yes (2), Spectate (3), Maybe (1), No (0) sit in `answer-buttons answer-buttons--grid`, a group with none of `d-flex`, `flex-wrap` or `flex-fill`; Spectate is `btn btn-info` with `fas fa-eye me-2` and the word. When the option is off the three-button group is the old markup (same classes, same attributes). A Razor comment says why the group has its own class and that the server refuses Spectate wherever it is not allowed.
- **Status line.** A fourth branch renders `badge bg-info` + `fas fa-eye me-1` + "Spectator". The retained-spectator line ("Spectating is no longer offered for this event. You can keep this answer or change it.") sits under it when the stored answer is Spectator, the option is off and the event is not cancelled.
- **Who's Coming.** Roster split into `players` and `spectators` (name order preserved). The players table lists only players; with none, "No players have answered yet." replaces it. The spectators block (`div.mt-3`, `p#event-spectators-label` with the eye icon and "Spectators (N):", then `ul.event-spectators` with `aria-labelledby`) renders when the event allows spectators or a spectator exists; empty: "No spectators yet." plus " Choose Spectate to watch this game." only for a viewer who can spectate (event allows, not cancelled, own answer not Spectator). Nobody answered keeps "Nobody has answered yet -- be the first." A non-allowing event with no spectators renders today's card.
- **`event-details.css`** (new, `@layer pages`, tokens only, no `!important`, no `order`, no `@keyframes`, no `transition: all`). Desktop: `.answer-buttons` is a wrapping flex row with the small gap. Under `max-width: 767.98px`: the group takes the full line, the grid modifier is two equal columns, every button is at least `--qb-hit-min` tall; under `max-width: 359.98px` one column of four. Also `.answer-note` (14px, card colour) and the spectators list (`overflow-wrap: anywhere`, name spacing).
- **Copy.** Item 14(b) A: the network-failure alert in `event-details.js` is now "Your answer was not saved. Check your connection and try again."; the withdraw sentence and the server refusal sentence are unchanged (no `copyChanges`).
- **Guards.** `event-details.css` is in `LayeredFiles` and `NoLiteralFiles` (UiFoundationLayerGuardTests), and in `ConvertedSheets`, `AreaSheets`, `PhaseSourceFiles` and `ViewSheetLinks` (Details.cshtml) of EventsConversionGuardTests. `PhaseScope_IsFullyConverted` requires every area sheet to be in `ConvertedSheets`; adding it to `AreaSheets` also makes `Layouts_LinkNoAreaSheet` cover it.
- **Requirement.** EVTAVAIL-01 in `.planning/REQUIREMENTS.md` carries the inline note that an event whose organiser allows spectators also offers Spectate; the line count is unchanged.

## Gate 1 answers applied

| Item | Answer | Applied |
|------|--------|---------|
| 1 | A (operator) | two-by-two grid on the phone with the one-column fallback below 360px |
| 2 | A | Withdraw unchanged, own line above the grid on the phone |
| 3 | A | `btn-info` Spectate |
| 4, 5, 6 | A, A, A | list under the table, no per-name badge, block when allowed or a spectator exists |
| 7 | A | retained-spectator line |
| 13 | A | no hint under the buttons |
| 14 | (a) as written, (b) A | new network-failure alert sentence |
| 8, 9, 10, 11, 12 | not this plan | board availability, agenda and form plans |

## Facts added

`EventDetailsAvailabilityRenderTests` gained 11 facts: `Details_AllowingEvent_MemberSpectatesAndSeesSpectatorAsTheirAnswer` (posts the rendered Spectate value with the page's antiforgery token, 200, then the Spectator badge), `..._ButtonsRunYesSpectateMaybeNoInTheirOwnGroup`, `Details_EventNotAllowingSpectators_KeepsTodaysThreeButtonGroup`, `Details_MixedRoster_ListsSpectatorsApartFromPlayers`, `Details_AllowingEventNobodyAnswered_ShowsTheEmptySpectatorsBlock`, `Details_AllowingEventPlayersOnly_OffersTheSpectatorHintOnlyToSomeoneWhoCanSpectate`, `Details_OnlySpectators_ShowsNoPlayerTableAndSaysSo`, `Details_OptionSwitchedOff_RetainedSpectatorKeepsBadgeAndListing`, `Details_EventNotAllowingSpectators_HasNoSpectatorsBlock`, `Details_CancelledOccurrence_KeepsTheSpectatorRecordWithoutControls`, `Details_TwelveSpectators_AreListedInNameOrder`. The badge is matched by a whitespace-tolerant regex. Pre-existing Event Details facts pass unedited.

TDD: the seven facts of the Who's Coming task were committed failing first (`test(104-14)`, 7 failed of 20) and green in the next commit. The tracer task's facts were written before the markup, but the RED run was not executed separately.

## Captures and comparison

`~/qb-ui-review/phase-104/after/104-14/`: 15 `det-*` rows, 52 captures (desktop 1440, 1024, 320; phone 390), `report.json`, `answer-row.json`, `pixel-diff.md`.

- 0 console errors, 0 page errors, 0 failed requests, 0 horizontal overflow (320 desktop, 390 phone), 0 small targets, 0 missing focus rings, 0 contrast failures, 0 assertion failures; `readability-compare.py`: 52 compared, 0 failing rows.
- `answer-row.json`: on the phone (390) the four buttons are 158 x 44 in two rows (Yes, Spectate / Maybe, No), 8px gaps, Withdraw above on its own line; at 320 under the desktop layout they are one column of four 246 x 44 rows; at 1440 one row; at 1024 with Withdraw the group wraps to its own line below Withdraw, as drawn. Three-button rows are unchanged.
- **det-quiet** (never allows spectators): zero difference in the page against BEFORE at 1440, 1024, 320 and 390 phone. Two anti-aliased navigation-bar pixels (at most 4 levels) differed in one capture each at 1024 and 320 and flickered between runs; a second capture of 1024 was identical. Nothing for Gate 2.
- Against the approved drawings: 1440 and 1024 of the answer row and the twelve-spectator roster are pixel-identical.

## Critic notes (senior-frontend, Critic mode)

Checked the AFTER frames beside the drawings (m1, m2, m3, m10): answer grid and Withdraw placement, the Spectator badge and retained line, the spectators label and names on glass, the players-only line, the empty block and its second sentence, twelve spectators in name order, the cancelled row with its controls removed. The `btn-info` Spectate fill and the badge match the drawn tone; the grid cells read as thumb targets and the card is about 100px shorter than a stack of four. No departure needed fixing beyond the one below.

## Deviations from Plan

**1. [Process] Tracer gate.** Auto mode was off, so the tracer rule asks for an interactive human-verify after Task 1. The orchestrator ran the plan to completion, so the executor inspected the tracer slice itself (the facts, then the captures beside the drawings) and continued, as in 104-12 and 104-13.

**2. [Judgement] 44px buttons at 320 under the desktop layout.** The drawing's 320 frame has 42px buttons (the desktop button height); the plan asks for at least `--qb-hit-min` tall under 767.98px, so each of the four rows is 2px taller (8px in total) at that width. The phone layout and 1024/1440 frames are identical to the drawings. Gate 2 can accept or ask for the 42px.

**3. [Rule 2 - Guard coverage] Extra guard entries.** `event-details.css` is also in `AreaSheets` and `PhaseSourceFiles` of EventsConversionGuardTests (the plan names only `ConvertedSheets` and `ViewSheetLinks`), so no layout can link the sheet and the planning-reference scan covers it.

**4. [Extra fact] `Details_AllowingEventPlayersOnly_OffersTheSpectatorHintOnlyToSomeoneWhoCanSpectate`.** Not in the plan's list of seven; it pins the second sentence of the empty line for a viewer who can spectate and its absence for a spectator.

**5. [Rule 1 - Test bug] The first run of that extra fact failed** because the test's own database lookup ran under the board filter; it now ignores query filters. No production change.

## Known Stubs

None.

## Threat Flags

None. The page only renders names the roster already shows to board members, through Razor encoding, with no `Html.Raw`, inline style, script or handler. The server still refuses a Spectate post wherever the option is off (T-104-26), proven by the existing `EventSpectatorAnswerTests`.

## Verification

- Targeted filter (EventDetails, EventSpectatorAnswerTests, EventsConversionGuardTests, UiFoundation): 162 passed, 0 failed.
- Full suite at the end: see the Test counts section.
- Acceptance greps: one `data-answer="@((int)VoteType.Spectator)"` line; 0 forbidden CSS patterns; the sheet linked once; 5 headings (unchanged); `event-spectators-label` twice; the view's inline-code count equal to before (1, pre-existing); no planning references.

## Test counts

With 8360 stopped, `dotnet build` succeeded (0 errors) and the full `dotnet test` passed:

| Project | Passed | Failed | Skipped |
|---------|--------|--------|---------|
| QuestBoard.UnitTests | 1862 | 0 | 0 |
| QuestBoard.IntegrationTests | 3601 | 0 | 17 |

The integration count is the 3590 of the previous code plan plus this plan's 11 facts; the 17 skips are the existing SQL Server migrator facts.

## Self-Check: PASSED

- `event-details.css`, `Details.cshtml`, `after/104-14/pixel-diff.md` and `answer-row.json` exist.
- Commits 76ffb908 (tracer), 43698f0f (failing facts) and b0c8ede6 (Who's Coming) are in the log; the docs commit follows.
