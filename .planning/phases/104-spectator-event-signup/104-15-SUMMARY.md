---
phase: 104-spectator-event-signup
plan: 15
subsystem: ui-overview-cell
tags: [spectator, board-availability, my-agenda, razor, shared-partial, legend]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-08 AvailabilityCellState.Spectator, SpectatorCount and AllowSpectators on the view models; 104-13 Gate 1 answers"
provides:
  - "Spectator case in the shared _AvailabilityCell partial, so Board Availability and My Agenda draw a spectator on both layouts from one source"
  - "Legend entry 'Watching only - not counted as available' on desktop and in the phone collapse, shown only where a displayed row allows spectators or holds a Spectator cell"
  - "EventOverviewViewModel.ShowsSpectatorLegend"
affects: [104-16, 104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["a legend explains only what can be on screen, so a board that never uses an option is unchanged", "new label markup takes the 14px step through a page-sheet class instead of small"]
key-files:
  created: []
  modified:
    - QuestBoard.Service/Views/Events/_AvailabilityCell.cshtml
    - QuestBoard.Service/Views/Events/Index.cshtml
    - QuestBoard.Service/Views/Events/Index.Mobile.cshtml
    - QuestBoard.Service/ViewModels/EventViewModels/EventOverviewViewModel.cs
    - QuestBoard.Service/wwwroot/css/events-overview.css
    - QuestBoard.Service/wwwroot/css/events-overview.mobile.css
    - QuestBoard.IntegrationTests/Controllers/EventsOverviewControllerIntegrationTests.cs
    - QuestBoard.IntegrationTests/Tests/AgendaMobileRenderTests.cs
decisions:
  - "Item 8 B: the legend entry is conditional on ShowsSpectatorLegend (any displayed row allows spectators or holds a Spectator cell)"
  - "Item 12 A and item 11 A: nothing changed; the 90px member-column minimum stays and the Spectator chip shares the info blue with the Campaign badge"
  - "Both page sheets carry an avail-legend-label rule at --qb-text-sm; the legend label is a span, not small"
status: complete
actuals:
  tokens: 14000
  tasks: 3
  commits: 2
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 15: Overview Cell and Legend Slice Summary

A member who spectates now shows as the blue eye-and-word Spectator chip on Board Availability (desktop grid, phone roster) and on My Agenda (own answer and roster, both layouts), drawn by one new case in the shared cell partial, and the legend explains it wherever a displayed row could show it.

## What was built

- **Cell.** `_AvailabilityCell.cshtml` gains `case AvailabilityCellState.Spectator` before `default:`: `badge bg-info`, `fas fa-eye me-1` with `aria-hidden="true"`, the word Spectator. A Razor comment says the icon and word carry the meaning without colour. The header comment no longer says five states. Index, Index.Mobile and both Agenda views are unchanged apart from the legends; none of the Agenda views is edited.
- **Legend rule.** `EventOverviewViewModel.ShowsSpectatorLegend` is a computed property: `Rows.Any(r => r.AllowSpectators || r.Cells.Contains(Spectator))`. Desktop Legend card and the phone "What do these mean?" collapse render the entry after "Counted by default" and before "No signup for this event", wrapped in that flag. The label is a `span.ms-2.avail-legend-label`, styled at `--qb-text-sm` in `@layer pages` of each overview sheet (no `small`, `fs-*`, `text-muted`, no media query in the phone sheet).
- **Query code** is untouched; the tenant-isolation facts for the overview and agenda ran unedited.

## Gate 1 answers applied

| Item | Answer | Applied |
|------|--------|---------|
| 8 | B (default) | legend entry conditional on ShowsSpectatorLegend; the Quiet Table page is unchanged from BEFORE |
| 11 | A (default) | blue collision with the Campaign badge accepted; a render fact proves both appear in the row on both layouts |
| 12 | A (default) | member-column minimum left at 90px |
| 3 | A (default) | info blue as the scoped exception |

## Tests

Written first and seen failing: the Spectator cell fact (RED before the partial case) and the phone legend fact (RED before the phone entry); the legend-rule fact passes before and after by design (it pins the unchanged board).

- `Index_SpectatorAnswer_RendersSpectatorCellAndLegendEntry` (desktop: cell plus legend entry, label once)
- `Index_BoardWithoutSpectators_LegendFollowsTheApprovedRule` (no entry, no label; dash legend still present)
- `Index_MobileUserAgent_SpectatorAnswer_RendersSpectatorCellAndLegendEntry`
- `Index_OptionSwitchedOff_RetainedSpectatorStillShowsAsSpectator`
- `Agenda_SpectatorAnswer_RendersSpectatorCellBesideTheBoardBadge` (theory, desktop and phone User-Agent): the badge renders three times (own answer, own roster entry, the other member's roster entry), the Campaign badge is in the same row, and no dash appears.

All badge assertions use a whitespace-tolerant pattern on the class list, icon and word, never `bg-info` alone.

## Captures and comparison

`~/qb-ui-review/phase-104/after/104-15/` holds the AFTER frames for ba-one-shot, ba-campaign, ba-arena, ba-quiet (desktop 1440, 1024, 320; phone 390) and agenda (1440, 320, phone 390), `report.json`, `pixel-diff.md`, and the phone legend-open frames.

- `readability-compare.py`: 19 compared, 0 failing rows.
- Report: no console error, no page error, no horizontal overflow at 320 (desktop) or 390 (phone), no contrast failure, no small target, no missing focus ring.
- ba-quiet against BEFORE: zero difference in the page content on both layouts; two anti-aliased navigation-bar pixels at 1024 and 320, the same flicker 104-14 recorded (a second capture matched at 1440 and phone).
- My Agenda at 1440 and 320 is pixel-identical to the approved drawing m7. The Board Availability legend and cells match m5 and m6 (the drawing also shows the Spectating count figure and the wider attendance column, which belong to 104-16).
- Critic notes: chip legibility on paper cells, the agenda roster wrap (several chips wrap inside the roster on desktop, one per line on the phone) and the legend order match the drawings.

## Deviations from Plan

None - plan executed as written. (The plan's task-1 verify names `UiFoundationLayerGuardTests`; all of those facts also pass.)

## Known issue for Gate 2 (pre-existing, not fixed here)

The pinned columns on desktop Board Availability hide the first member column; a Spectator chip there shows as a sliver (seen on the Watchers' Gallery row, first member column). Recorded in `after/104-15/pixel-diff.md`.

## Known Stubs

None.

## Threat Flags

None. No query or endpoint changed; the isolation tests ran unedited.

## Verification

- `dotnet build`: 0 errors.
- Full `dotnet test` with 8360 stopped: unit 1862 passed, 0 failed, 0 skipped; integration 3607 passed, 0 failed, 17 skipped (up from 3601 by the six new facts).
- 8360 restarted on the working tree after the run.

## Commits

- 89ffeea7 feat(104-15): draw the Spectator cell on Board Availability and explain it in the legend
- e5d7ba08 feat(104-15): draw the Spectator cell on the phone overview and My Agenda

## Self-Check: PASSED
