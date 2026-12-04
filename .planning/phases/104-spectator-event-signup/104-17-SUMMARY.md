---
phase: 104-spectator-event-signup
plan: 17
subsystem: ui-event-forms
tags: [spectator, event-create, event-edit, razor, checkbox, accessibility]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-04 and 104-06 AllowSpectators binding on Create and Edit; 104-10 series carry the option; 104-13 Gate 1 answers (item 10 A, item 14 a as written)"
provides:
  - "The Allow spectators checkbox row on Create (off by default) and Edit (reflects the stored value), desktop and phone, with the approved help texts"
  - "Facts Edit_AllowSpectatorsCheckbox_IsLabelledAndReflectsTheStoredValue, Create_AllowSpectatorsCheckbox_IsLabelledOffByDefaultAndPlaced and Edit_TickingAllowSpectators_LetsMembersSpectate"
affects: [104-18, 104-19, 104-20]
tech-stack:
  added: []
  patterns: ["the recurrence row's idiom: form-check mb-3 holding the input, a label whose for targets an explicit id, and a form-text help block described by aria-describedby"]
key-files:
  created: []
  modified:
    - QuestBoard.Service/Views/Events/Create.cshtml
    - QuestBoard.Service/Views/Events/Edit.cshtml
    - QuestBoard.IntegrationTests/Controllers/EventFormMarkupTests.cs
    - QuestBoard.IntegrationTests/Controllers/EventsControllerIntegrationTests.cs
decisions:
  - "Item 10 A as applied: on Create the row sits after the Description editor and before the recurrence row, so it does not move when recurrence opens; on Edit it sits after the editor and before the hr and the button row"
  - "No stylesheet, script or controller change: the foundation form-check and phone rules carry the look and the 44px target"
status: complete
actuals:
  tokens: 3000
  tasks: 3
  commits: 4
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 17: Allow Spectators Form Slice Summary

The Create and Edit event forms now carry a labelled "Allow spectators" checkbox under the Description editor, off by default on Create and faithful to the stored value on Edit, and the stored option decides whether a member's Spectate answer is accepted.

## What was built

- **Markup.** Both forms gain `<div class="form-check mb-3">` holding `<input class="form-check-input" type="checkbox" asp-for="AllowSpectators" id="allowSpectators" aria-describedby="allowSpectatorsHelp" />`, `<label class="form-check-label" for="allowSpectators">Allow spectators</label>` and `<div id="allowSpectatorsHelp" class="form-text">`. The explicit id and matching `for` mean the label never targets the property name; the tag helper renders the hidden `false` companion so unticking posts false. No inline style, script or handler, and no colour literal.
- **Placement (Gate 1 item 10, A).** Create: after the `_MarkdownEditor` partial, before the recurrence row. Edit: after the partial, above the `<hr />` (Edit has no recurrence row, baseline B10).
- **Copy (Gate 1 item 14 a, as written, `copyChanges` empty).** Create: "Members can answer Spectate as well as Yes, Maybe or No. Spectators are listed apart from players and are not counted as Yes." Edit: the same plus "Turning this off later keeps the spectators who already answered."
- **Nothing else.** `event-forms.css`, the controllers, the save-scope dialog and its copy are untouched; no validation rule or error state was added.

## Tests

- `Edit_AllowSpectatorsCheckbox_IsLabelledAndReflectsTheStoredValue` (desktop and phone User-Agents, stored true and false): checkbox id, name, value, `aria-describedby`, `checked` exactly when stored, the hidden `false` companion, the label with `for="allowSpectators"`, the help text equal to the approved Edit text, and no label `for="AllowSpectators"`. Seen failing before the view change.
- `Edit_TickingAllowSpectators_LetsMembersSpectate`: a Dungeon Master posts the ticked pair (`true` then hidden `false`); the stored option is true, the next Edit shows the box ticked, a member's `availability=3` post returns 200 and their row holds 3; the Dungeon Master then posts only the hidden `false`, the option is false, the member's next `3` post returns 400 and their stored Spectator answer is unchanged. Seen failing before the view change.
- `Create_AllowSpectatorsCheckbox_IsLabelledOffByDefaultAndPlaced` (both User-Agents): the same markup assertions with no `checked`, the Create help text, and the order Description editor, then `allowSpectators`, then `enableRecurrence`. Committed failing first (RED), then made green.
- Unedited and green: `Create_RecurrenceLabelTargetsTheCheckbox`, `Create_LoadsTheSeriesModuleAndNoInlineScript`, `Create_CycleControlsAreNamed`, `Forms_HaveOnePrimaryActionAndAnH1`, `Edit_SeriesOccurrence_KeepsTheSafeScopeDefaultAndNoInlineScript`, the conversion guard and the view-library guard facts.

Full-suite counts are under Verification.

## Captures and measurements

AFTER frames: `~/qb-ui-review/phase-104/after/104-17/` (`create`, `create-recurring`, `create-focus`, `edit-single`, `edit-series`; desktop 1440 and 320, phone 390). `readability-compare.py` against BEFORE for those five rows: 15 compared, 0 failing, no problems. The sweep records for all 15 captures show no overflow, no contrast failure, no small target, no focus ring missing and no console or page error.

Targeted probe (`~/qb-ui-review/phase-104/tools/measure-104-17.mjs`, results in `after/104-17/geometry.json`):

| Check | Result |
|-------|--------|
| Phone (390, touch) row and label | the label is 300 by 44px, the whole tap target; the row with its help text is 111px tall; the box itself is 20px and is not the target |
| Desktop (1440) | label 24px tall, box 20 by 20px (above the 24px minimum counting the label as the target) |
| Keyboard focus | one Tab from the Description editor lands on `allowSpectators` on desktop and on the phone; the ring is a 2px dark outline plus a 2px gold shadow (two-tone) |
| Row stability under item 10 A | the row's top is identical before and after recurrence opens on both layouts (733px phone, 626.6px desktop) |
| Scope dialog (`edit-series`) | looks and reads exactly as BEFORE: same title, sentence and three buttons |

## Critic pass

AFTER frames were checked beside the approved drawings and the live recurrence row. The row reads as a sibling of the recurrence row: same box, label size, help text size and colour, and 16px gap below; the help text aligns under the label text; on the phone the help wraps to three lines under the label and stays out of the target. Edit shows the longer two-sentence help on two lines at 1440. Nothing departs from the drawings; no fix was needed.

## Deviations from Plan

None - plan executed exactly as written. Two notes on the plan's wording, neither a change of behaviour:

- The acceptance grep `grep -nF 'for="AllowSpectators"' Edit.cshtml` also matches the tag helper's own `asp-for="AllowSpectators"` attribute in source. What the criterion protects, that no `<label>` or rendered attribute names the capitalised property, is pinned by the markup facts against the rendered page (`NotContain("for=\"AllowSpectators\"")`).
- The plan's tracer gate (re-run the verify before expansion) was satisfied by the Task 1 verify (88 filtered tests across the form, controller and guard classes) passing before Task 2 began; the run was autonomous.

## Known Stubs

None.

## Threat Flags

None. The forms add a field, not an endpoint: only the existing `DungeonMasterOnly` Create and Edit actions bind the view model (T-104-11), and both POSTs keep their anti-forgery attribute (T-104-12).

## Commits

- `4dd3b77e` feat(104-17): offer Allow spectators on the Edit event form
- `9a680cd2` test(104-17): add failing test for the Allow spectators row on Create
- `b6d6f7fe` feat(104-17): offer Allow spectators on the Create event form
- docs commit with this SUMMARY, STATE.md and ROADMAP.md

## Verification

With 8360 stopped: `dotnet build` 0 errors; `dotnet test`:

| Project | Passed | Failed | Skipped |
|---------|--------|--------|---------|
| QuestBoard.UnitTests | 1862 | 0 | 0 |
| QuestBoard.IntegrationTests | 3618 | 0 | 17 |

The integration total rose by 7 over the 3611 after plan 16: four Edit theory rows, two Create theory rows and the round-trip fact. The 17 skips are the pre-existing ones.

## Self-Check: PASSED

- Files: `Create.cshtml` and `Edit.cshtml` each hold one `id="allowSpectators"`; the two test files carry the three new facts; the AFTER folder `~/qb-ui-review/phase-104/after/104-17/` holds 15 captures, `report.json` and `geometry.json`.
- Commits `4dd3b77e`, `9a680cd2` and `b6d6f7fe` exist on `milestone/v9-rolling-improvements`.
