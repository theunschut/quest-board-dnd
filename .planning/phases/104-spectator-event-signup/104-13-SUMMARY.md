---
phase: 104-spectator-event-signup
plan: 13
subsystem: ui-review-gate1
tags: [gate-1, review-sheet, answer-builder, spectator, d-06-amendment]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-12 mockups v1 (m1 to m12, 155 frames, 152 beside BEFORE captures), look check, critic notes"
provides:
  - "Local Gate 1 package (index.html, README.md, items.md, img/, answers.json) under the scratch root, hygiene-checked with OCR"
  - "Operator answers to the fourteen Gate 1 items, the build contract of 104-14 to 104-17"
affects: [104-14, 104-15, 104-16, 104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["Gate 1 sheet built from a spec generator so a redraw round rebuilds it unchanged", "answer builder that lists only answers differing from the defaults, so a default is never recorded as an operator answer"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-13-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Item 1 is A: on a phone, an event that allows spectators shows the four answer buttons as a two-by-two grid (Yes, Spectate / Maybe, No) with a one-column fallback below 360px. This amends locked D-06 (full-width stack) with the operator's explicit consent."
  - "Item 9 is B: the Spectating figure sits on its own line with the eye icon and no leading dot. This drops the dot from locked D-07's wording ('· N Spectating') with the operator's explicit consent; the number and the word stay."
  - "Every other item takes its default, which equals the recommendation"
status: complete
actuals:
  tokens: 32600
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 13: Gate 1 Summary

The operator approved the Gate 1 drawings and answered the fourteen items with "approved with recommendations", recorded as
`approved 1:A 9:B`. Item 1 amends D-06 (the two-by-two grid) and item 9 drops the dot from D-07's wording, both on the operator's
explicit yes; everything else takes its default, which equals the recommendation. Nothing in the repository changed.

## What was built

All work is in the scratch root (`~/qb-ui-review/phase-104/`), outside the repository.

- **The sheet** (`gate1/index.html`, with `README.md`, `items.md` and 213 JPEGs in `img/`): every one of the 155 frames in exactly one
  section, 152 of them beside their BEFORE capture, the three option tables per item (idea, good at, phone cost, effort, contract
  conflict, verdict), the look-check tables (48 checks, every computed property equal), the Critic notes, the planner assumptions
  and corrections C1 to C6 verbatim, and an "Outside this phase" section for item 3 C and item 11 B.
- **The answer builder**: one select per item (item 14 as 14a and 14b), a copy-change box, a redraw box. The reply line lists only
  answers that differ from the defaults, so item 1 can only become A by the operator choosing it.
- **Tools**: `tools/make-gate1-spec.py` writes `gate1-spec.json`; `tools/build-gate1-104.py` is a copy of the committed
  `build-gate1.py` (the committed tool is untouched) adapted for a recommendation that differs from its default (item 1, item 9),
  sub-choices (item 14) and the differences-only reply line.
- **Checks**: `gate-hygiene.py gate1 --ocr` ok (213 images read, no address, local host or sensitive name; the footer credit line
  painted over in 142 images by the builder), `gate-open.mjs` ok (0 failed requests), answer-builder behaviour tested in a browser.

## Gate 1 answers

Operator reply: "approved with recommendations", recorded as `approved 1:A 9:B`. Items not named take their default with source
`default`. `answers.json` holds the same table.

| Item | Answer | Source |
|------|--------|--------|
| 1 Phone answer layout on an allowing event | **A**: two-by-two grid, one column below 360px (amends D-06) | operator |
| 2 Withdraw placement | A: left on desktop, own line above the answers on the phone | default |
| 3 `btn-info` for Spectate | A: scoped exception | default |
| 4 Spectator roster layout | A: labelled list under the players table | default |
| 5 Badge on each name | A: none | default |
| 6 Spectators block visibility | A: when the event allows spectators or a spectator exists | default |
| 7 Retained-spectator line | A: the line | default |
| 8 Legend entry | B: only when a displayed row allows spectators or holds a Spectator cell | default |
| 9 The Spectating figure | **B**: its own line with the eye icon, no dot (drops the dot from D-07's wording) | operator |
| 10 Allow spectators row | A: under the Description, before recurrence | default |
| 11 Blue collision on My Agenda | A: accept | default |
| 12 Grid column widths | A: natural widths | default |
| 13 Hint under the answer buttons | A: none | default |
| 14 New copy | (a) as written (default); (b) A: replace the network-failure text (default) | default |

## D-06

Amended. Item 1 is A from the operator: on a phone, when an event allows spectators, the four answer buttons are a two-by-two
grid in DOM order Yes, Spectate / Maybe, No (44px cells, 8px gaps), with one column of four full-width rows below 360px. The
code never stacked the existing buttons (three flex-fill buttons share one row), which is what the question put to the
operator. A three-button event is unchanged. `answers.json` has `d06Amended: true`.

D-07 wording also changes (item 9 B): the figure has no leading dot; it reads with the eye icon, the number and "Spectating" on
its own line. `answers.json` has `d07WordingChanged: true`.

## Drawings approved

All drawings are version v1, under `~/qb-ui-review/phase-104/mockups/v1/`, approved as drawn (no frame was named for redraw).

| Mock | Path | Version |
|------|------|---------|
| m1 answer row (items 1, 2, 3) | `mockups/v1/m1/` | v1 |
| m2 Your Availability (items 7, 13) | `mockups/v1/m2/` | v1 |
| m3 Who's Coming (items 4, 5, 6) | `mockups/v1/m3/` | v1 |
| m4 manager view | `mockups/v1/m4/` | v1 |
| m5 Board Availability desktop (items 8, 9, 12) | `mockups/v1/m5/` | v1 |
| m6 Board Availability phone | `mockups/v1/m6/` | v1 |
| m7 My Agenda (item 11) | `mockups/v1/m7/` | v1 |
| m8 Event Create (item 10) | `mockups/v1/m8/` | v1 |
| m9 Event Edit | `mockups/v1/m9/` | v1 |
| m10 States across pages | `mockups/v1/m10/` | v1 |
| m11 Look check | `mockups/v1/m11/` | v1 |
| m12 Copy (item 14) | `mockups/v1/m12/` | v1 |

Build notes the slices must follow: item 9 B is drawn in m5 (`item9-b`, desktop 1440 and 1024) and m6 (`item9-b`, phone);
item 1 A is drawn with the fallback (`m1-item1-a-320`) and, for the record, without it (`m1-item1-a-twocol-320`).

## Scope requests

None. The operator chose neither item 3 C nor item 11 B (`scopeRequests` is empty).

## Planner assumptions

The UI-SPEC planner assumptions 1 to 8 and corrections C1 to C6 stand as written, with these consequences of the answers:
the four-button group carries its own class and the phone grid applies only to events that allow spectators (assumption 4,
item 1 A); plan 07's "stacking full-width" statement is replaced by the grid; its per-name badge is dropped (item 5 A); its
render-only-when-a-spectator-exists rule is replaced by item 6 A; plan 05's always-shown legend is replaced by item 8 B; the
Spectating figure takes the item 9 B markup (own line, eye icon, no dot), so the 55% phone cap and the 220px attendance width
are re-checked against that shape rather than assumed. No copy change was requested (`copyChanges` empty).

## Redraw history

None. Gate 1 was approved on the first version (v1); no frame was redrawn.

## Deviations from Plan

**1. [Process] Tracer gate.** Auto mode was off, so the tracer rule asks for an interactive human-verify after Task 1. The
coordinator instructed the run to continue to the Gate 1 checkpoint, so the executor inspected the tracer slice itself (m1 in
both layouts beside TODAY, the D-06 note, hygiene) and continued, as in 104-12.

**2. [Rule 3 - Blocking] The committed builder cannot express the items.** `build-gate1.py` selects the first choice as the
default and writes every item into the reply line, so item 1 (recommended A, default B) would have shown A pre-selected and
item 14 has two sub-choices. The executor adapted a copy in the scratch root (`tools/build-gate1-104.py`); the committed tool is
unchanged, as `ENVIRONMENT.md` allows.

**3. [Judgement] Item 9 recommendation.** The UI-SPEC recommends A for item 9 and says "B if the mock shows the leading dot on
a wrapped line reads badly"; the drawings show that, so the sheet recommended B and kept A as the default. The operator took B.

**4. [Record] Sources.** The operator's reply was a blanket "approved with recommendations". Items 1 and 9 differ from their
defaults and are recorded with source `operator`; the rest equal their defaults and are recorded with source `default`, as the
plan's rule states.

## Known Stubs

None. This plan builds a review sheet and records answers; no source file was created or changed.

## Threat Flags

None. No repository file, network surface or schema changed. The package holds fixture data only; the page footer's real name
is covered in the images and was rejected by neither the text nor the OCR hygiene pass.

## Self-Check: PASSED

- `~/qb-ui-review/phase-104/gate1/{index.html,README.md,items.md,answers.json,img/}` and `gate1-spec.json` exist; `answers.json`
  passes the plan's verify (`approved` true, items 1 to 14, `d06Amended` true with item 1 A from the operator, 14 as `{a, b}`).
- `gate-hygiene.py gate1 --ocr` and `gate-open.mjs` passed on the final build; the repository has no source change
  (`git status --porcelain -- QuestBoard.Service QuestBoard.IntegrationTests tools/ui-review` is empty).
