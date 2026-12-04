---
phase: 104-spectator-event-signup
plan: 16
subsystem: ui-overview-count-summary
tags: [spectator, board-availability, count-summary, razor, shared-partial, css]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-08 SpectatorCount and AllowSpectators on the row view model; 104-13 Gate 1 answers (item 9 B); 104-15 the Spectator cell and legend"
provides:
  - "The Spectating figure in the shared count-summary partial: its own line after Maybe, eye icon, number and the word, no leading dot, only on events that allow spectators, zero included"
  - ".avail-count-spectating no-wrap rule beside .avail-count-detail in components.css"
  - "A 220px preferred width on the desktop attendance column (170px minimum unchanged) and a 55% cap on the phone card summary"
affects: [104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["a second figure carries the detail class as well as its own, so size, weight and the glass and paper colours come from one place", "a flex-column item needs no display rule to sit on its own line"]
key-files:
  created: []
  modified:
    - QuestBoard.Service/Views/Events/_AvailabilityCounts.cshtml
    - QuestBoard.Service/wwwroot/css/components.css
    - QuestBoard.Service/wwwroot/css/events-overview.css
    - QuestBoard.Service/wwwroot/css/events-overview.mobile.css
    - QuestBoard.IntegrationTests/Controllers/EventsOverviewControllerIntegrationTests.cs
decisions:
  - "Item 9 B as applied: the figure is a span with the classes avail-count-detail and avail-count-spectating, holding the fa-eye icon (me-1, aria-hidden), the number and Spectating; no middle dot; rendered only when AllowSpectators"
  - "No display: block on .avail-count-spectating: the summary is a flex column, so the span is already its own block-level line; the drawn delta carries only white-space: nowrap"
status: complete
actuals:
  tokens: 30000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 16: Spectating Figure Slice Summary

On an event that allows spectators the count summary now reads "N Yes / (C confirmed) · M Maybe / eye N Spectating" on desktop and phone, always (zero included), never folded into Yes or Maybe, and absent on an event that does not allow spectators even when it holds a retained spectator.

## What was built

- **Partial.** `_AvailabilityCounts.cshtml` renders, after the detail span and inside `@if (Model.AllowSpectators)`, `<span class="avail-count-detail avail-count-spectating"><i class="fas fa-eye me-1" aria-hidden="true"></i>@Model.SpectatorCount Spectating</span>`. It reads `SpectatorCount` only; the headline, confirmed and Maybe figures are untouched. The header comment now says what renders when and why the figure is never part of the headline. No inline style.
- **Shared rule.** `.avail-count-spectating { white-space: nowrap; }` in `components.css`, beside the other count figures, tokens only (no value that needs one), no `!important`. The figure also carries `.avail-count-detail`, so it takes the 14px step, the 600 weight and the glass colour, and the paper remap (`--qb-ink-muted` inside a table or an agenda row) applies to it without another selector.
- **Desktop width.** `.avail-col-attendance` keeps `min-width: 170px` and gains `width: 220px` with a short comment.
- **Phone cap.** `.avail-card .avail-count-summary` gains `max-inline-size: 55%` inside the existing `@layer pages` block; the phone sheet still has no media query (0 before and after).

## Gate 1 answers applied

| Item | Answer | Applied |
|------|--------|---------|
| 9 | B (operator) | own line, eye icon, no leading dot; the dot is dropped from the earlier "· N Spectating" wording with the operator's consent (recorded in STATE.md by 104-13) |
| 14 | a ok, b A (defaults) | `copyChanges` is empty; the word is Spectating, one form for every number |

## Tests

Written first and seen failing (RED): `Index_AllowingEvent_ShowsSpectatingFigure`, `Index_AllowingEventWithNoSpectators_ShowsZeroSpectating`, `Index_MobileUserAgent_AllowingEvent_ShowsSpectatingFigure`. `Index_EventNotAllowingSpectators_ShowsNoSpectatingFigure` passes before and after by design: it pins the absence rule (retained Spectator row on a switched-off event: no figure and no word "Spectating" in the page, Yes, confirmed and Maybe figures as for the other rows).

All four use one whitespace-tolerant pattern over the class list, icon, number and word; the first also asserts the figure holds no middle dot and that the Yes headline, the confirmed figure and the Maybe figure equal what the same event shows without the spectator. `Index_RendersAllThreeCounts` passes unedited, as do `EventsOverviewAggregationTests` and `EventsOverviewViewModelMappingTests` (21).

## Captures and measurements

`~/qb-ui-review/phase-104/after/104-16/` holds the AFTER frames for ba-one-shot, ba-campaign, ba-arena, ba-quiet (desktop 1440, 1024, 320; phone 390), `report.json`, `ba-counts.json`, `geometry.json` (AFTER against the same pages with this plan's rules neutralised, the BEFORE shape), and two phone frames of the Arena board with the legend closed (`phone-arena-390.png`, `phone-arena-320.png`). The probes are `tools/measure-104-16.mjs` and `shot-104-16.mjs` in the scratch root.

- `readability-compare.py`: 16 compared, 0 failing rows. Report: no horizontal overflow (scroll width equals client width at 320, 390, 1024, 1440), no console or page error, no contrast failure, no small target.
- **Pinned columns at 1024** (event plus attendance header cells): One-Shot 90 + 122.6 = 212.6px, Arena 90 + 130.6 = 220.6px, Campaign 212.6px; BEFORE was 187.3px for all three. All are far under the 420px bound.
- **Phone 390, P104 Grand Melee:** summary is three lines in a 170.8px box (the 55% cap is 193px), "12 Yes" at the top, "(12 confirmed) · 3 Maybe" 28px down, "10 Spectating" (115px wide) alone on a third, right-aligned line 53px down; the figure sits inside the summary and the summary inside the card; no clipping. The title column is 145.2px, the same as BEFORE (the cap does not bind at 390). At 320 the cap makes the title column wider than BEFORE (106px against 75px).
- **Desktop figure:** it stays inside the attendance cell on every row of every board (0 outside).
- **Counts against BEFORE** (`ba-counts.json`): every row of an allowing event gains exactly "N Spectating" after Maybe on desktop and phone (Grand Melee "10", Arena Final "12", Watchers' Gallery "3", Only Watchers "2", Empty Table and Rehearsal Bout "0"); events that do not allow spectators and the whole Quiet Table board keep their BEFORE summaries. Ember Court reads "3 Yes" now against "5 Yes" in BEFORE, a difference that predates this plan (the Yes headline is not edited here; the Spectating figure reads a separate count).
- **Against the approved drawings:** One-Shot at 1024 and 1440 is pixel-identical to `m5-item9-b`; the phone Arena frame at 390 is pixel-identical to `m6-item9-b-phone`. The Arena desktop drawing (`m5-arena`) is the item 9 A frame (dot, no icon), so it differs by design.

### Critic notes

The figure reads cleanly at all widths: the eye icon, number and word hold together as a unit, nothing wraps inside it, and it never reads as a continuation of the Maybe line (the leading-dot problem that Gate 1 item 9 chose B to avoid). Nothing departs from the drawings. Two things for Gate 2 to know, neither introduced by a mistake here:

1. The 220px preferred width applies to the attendance column of every board, so on a board that shows no figure (Quiet Table) the member columns move about 18px to the right and narrow slightly at 1440 and 1024 (the page content differs from BEFORE there; at 320 and on the phone it is identical). The summary text is unchanged. This is the approved column width, not a side effect that can be removed without a per-board class.
2. The pre-existing pinned-column fault is unchanged: the event column's 200px minimum loses to the 90px member-column minimum, so the pinned columns hide the first member column on desktop Board Availability (the Watchers' Gallery and Greywater Skirmish chips show as slivers). Not fixed here.

## Deviations from Plan

**1. [Gate 1 item 9 B] Markup and rule adapted from the plan's default A.** The plan's primary wording (inline unit with a leading middle dot) is replaced by its item 9 B alternative, as the plan allows: a separate figure span after the detail span, eye icon, no dot. The figure also carries the `avail-count-detail` class (as in the drawing) so it inherits the detail colour on glass and paper. The plan's "under item 9 B also `display: block`" was not added: the summary is a flex column, so the span is already a block-level item on its own line, and the approved drawing's delta carries only `white-space: nowrap`. The first acceptance wording about the dot sitting inside the element is not applicable under B and is pinned the other way round (the figure holds no dot).

**2. [Process] Tracer gate.** Auto mode was off, so the tracer rule asks for an interactive human-verify after Task 1. As in 104-12 and 104-13, the executor re-ran the tracer's verify end to end (78 integration, 21 unit, all green), inspected the slice itself and continued.

**3. [Process] Task 3 verify script.** The plan's report check asserts `x['consoleErrors']==0`, but `consoleErrors` is a list in the sweep records, so the comparison always fails. The check was run as `len(x['consoleErrors'])==0` (and `pageErrors`, `overflow`): all 16 records pass.

**4. [Process] Fact order.** The four render facts were written together before the first commit; the two absence and phone facts were held back from the Task 1 commit and committed with Task 2, so each commit carries the facts of its own task.

## Known Stubs

None.

## Threat Flags

None. The figure reads `SpectatorCount` only and shows only where `AllowSpectators` (T-104-27); no query, endpoint or schema changed. No package was installed.

## Verification

- `dotnet build`: 0 errors.
- Task 1 verify: integration 78 passed; unit 21 passed. Task 2 verify: integration 73 passed.
- Full `dotnet test` with 8360 stopped: unit 1862 passed, 0 failed, 0 skipped; integration 3611 passed, 0 failed, 17 skipped (up from 3607 by the four new facts).
- 8360 restarted on the working tree after the run.

## Commits

- f851bdf3 feat(104-16): show the Spectating figure in the count summary
- 6c60707d feat(104-16): size the attendance column and phone summary for the Spectating figure

## Self-Check: PASSED

- `_AvailabilityCounts.cshtml`, `components.css`, `events-overview.css`, `events-overview.mobile.css`, the integration test file, and `~/qb-ui-review/phase-104/after/104-16/{report.json,ba-counts.json,geometry.json,phone-arena-390.png}` exist.
- Commits f851bdf3 and 6c60707d are on the branch; `grep -c "avail-count-spectating" components.css` prints 1, `grep -c "width: 220px" events-overview.css` prints 1, `grep -c "@media" events-overview.mobile.css` prints 0, and no planning reference is in the four source files.
