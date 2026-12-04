---
phase: 104-spectator-event-signup
plan: 12
subsystem: ui-review-gate1-mockups
tags: [gate-1, mockups, spectator, p104, look-check, provenance]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-11 spectator fixtures on the P104 boards and the working tree on 8360; 104-03 BEFORE captures of the frozen tree"
provides:
  - "Gate 1 package in the scratch root: 102 mock pages (m1 to m12, desktop and phone) and 155 shot frames, 152 of them beside their BEFORE capture"
  - "Draft stylesheets as they would ship (event-details.css and three delta sheets), tokens only"
  - "snapshot-live.mjs, build-mocks-104.py, check-provenance.py, lookcheck.mjs, mock-scan.py and the live refusal sentence"
affects: [104-13, 104-14, 104-15, 104-16, 104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["live snapshot for structure only, every spectator state redrawn from the contract and fixtures.json with data-drawn markers", "provenance.json with per-region expected counts computed from fixtures.json and an independent re-count by the checker", "look check by computed-style equality against plain components under the same copied stylesheets"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-12-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Pages that are today's pages unchanged (three-button event, Quiet Table board, past event) live in m10 so every page of m1 to m8 and m12 carries drawn markup"
  - "The Spectate button look check drops min-height: a flex or grid item computes auto against 0px for a loose button, a layout context rather than a style"
  - "Item 1 A is drawn with the one-column fallback below 360px and, beside it at 320, the two-column grid without it"
status: complete
actuals:
  tokens: 30000
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 12: Gate 1 mockups Summary

Every page and state the spectator phase changes is drawn as it would ship, desktop and phone, beside today's page: structure
from live P104 snapshots, every spectator state redrawn from the UI-SPEC and fixtures.json, every open Gate 1 item shown as its
options side by side, measured, scanned and provenance-checked. No repository file changed.

## What was built

All work is in the scratch root (`~/qb-ui-review/phase-104/`), outside the repository; `git status` for the three source
projects and `tools/ui-review` stayed empty throughout.

- **Site** (`mockups/v1/site/`): every stylesheet the snapshots link, copied from the repository at HEAD with the commit in
  `PROVENANCE.txt`, plus the drafts `event-details.css` (the four-button group with its own class, the A grid, the B stack, the
  359.98px one-column fallback, the spectator list, the one-line notes), `components.delta.css` (`.avail-count-spectating`),
  `events-overview.delta.css` (attendance width 220px, the uniform 112px variant) and `events-overview.mobile.delta.css` (the 55%
  summary cap). The drafts hold no important flag, no colour literal, no ordering property and nothing that animates.
  `mock-sheet.css` holds mock-only helpers (captions, the open dialog, the stand-in for the browser's alert).
- **Snapshots** (`live/`): 25 manifest rows under both User-Agents, GET only, as each row's P104 account; scripts, antiforgery
  tokens, site addresses, calendar addresses and e-mail addresses removed and the result checked for them.
- **Drawn regions**: the answer row, status badge, spectators list (list, table and interleaved forms), spectator names and badges,
  grid cells and phone roster cells, the Spectating figure, the legend entry, the Agenda chips, the Allow spectators row and the
  save-scope dialog, each marked `data-drawn`, with the expected count of each computed from fixtures.json.
- **Tools**: `snapshot-live.mjs`, `build-mocks-104.py` (with `mocklib104.py` and `css104.py`), `check-provenance.py`,
  `mock-scan.py` and `lookcheck.mjs` (adapted from phase 103's), `look-spec-104.json`, `refusal-probe-104.mjs`.

## Frames and what each mock shows

| Mock | Desktop frames | Phone frames | Shows |
|------|---------------:|-------------:|-------|
| m1 | 21 | 8 | Answer row: item 1 A, B, C (1440, 1024, 320; A also at 320 without its fallback), item 2 A and B, item 3 A and B |
| m2 | 13 | 5 | Your Availability: Spectator badge, item 13 A and B, unanswered, item 7 A and B (retained spectator) |
| m3 | 23 | 13 | Who's Coming: 0, 1, 3 and 12 spectators, spectators only with the long name (320 and 390), retained spectators, items 4 A/B/C, 5 A/B, 6 A/B/C |
| m4 | 2 | 1 | The manager view on an allowing event |
| m5 | 14 | 0 | Board Availability desktop (1440, 1024): cells in several columns, the figure with and without, the legend, items 8 A, 9 A/B, 12 A/B, a crowded Arena board |
| m6 | 0 | 5 | Board Availability phone: the longest summary, legend open, roster open, item 9 B, a one-shot board |
| m7 | 2 | 2 | My Agenda with the viewer's chip, spectator roster, the Campaign badge and the blue button (item 11), roster open on the phone |
| m8 | 11 | 6 | Event Create: item 10 A and B, recurrence off and on, the focused checkbox, the 44px row |
| m9 | 4 | 2 | Event Edit: a single event with the Edit help text, a series occurrence with the scope dialog open |
| m10 | 7 | 5 | Focus on Spectate (and zoomed), the cancelled occurrence, the past event, and the unchanged three-button event and Quiet Table board |
| m11 | 2 | 1 | The look-check tables and the reference elements |
| m12 | 4 | 4 | Every new string in place, item 14 (b) A and B, the refusal alert |

Every Gate 1 item 1 to 14 has frames with its options side by side. Each desktop frame has its phone frame, or names the mock
that holds it (m5 to m6). Phone frames use the Pixel 7 User-Agent with touch at 390.

## Verification results

- Full automated verify (all of snapshots, build, shoot, mock-scan, lookcheck, check-provenance and the frames.json assertions):
  `ok`.
- 155 frames: 0 horizontal overflows, 0 console problems, one h1 each, 0 phone controls under 44px, DOM order equals drawn order
  on every answer row.
- `mock-scan`: 0 hits (self-test passes). `check-provenance`: 0 failures (self-test passes): no frame page under `live/`, every
  `after` frame has a drawn-region entry, every region count equals the fixtures.json expectation and an independent re-count,
  no spectator name in a players table outside the interleaved variant, every before path under `before/`.
- Look check: 48 of 48 checks equal. The drawn Spectate button equals a plain `btn btn-info`, the Spectator badge a plain
  `badge bg-info` on glass, on paper and in an agenda row, and the Allow spectators row, label and help text the recurrence row
  of the live Event Create page, on desktop and phone; only the declared sizes differ.
- The refusal sentence is the body of the live 400 (a Spectate post by a P104 member on the never-allowing event; the member's
  Yes unchanged afterwards), recorded in `refusal.txt` and equal to the sentence drawn in m12:
  `Spectating is not allowed for this event any more. Choose Yes, Maybe or No instead.`
- `git status --porcelain -- QuestBoard.Service QuestBoard.IntegrationTests tools/ui-review`: empty. No real-member name or
  address and no localhost or fixture mail string in any mock page.

## Critic findings fixed, and the taste calls left for the operator

`mockups/v1/critic.md` holds the review. Fixed inside the UI-SPEC's limits: the editor vendor sheet path (a console error on the
form mocks), the look-check property set, the one-column fallback, later generated series occurrences. Left for the operator:
item 1 stack against grid (the stack makes a tall card), item 4 and 5 styles, the hint (item 13), the figure's leading dot on a
wrapped line (item 9), the uniform column minimum (item 12).

## Findings the sheet must carry (they correct or qualify the UI-SPEC)

- Item 1 A needs the one-column fallback below 360px: two columns wrap "Spectate" at 320.
- Item 1 C wraps two plus two with uneven widths; it does not leave an orphan, so the sheet must not promise one.
- Item 2 B puts two red buttons (Withdraw and No) against each other on the phone.
- The refusal is a native `window.alert`, not a styled block; m12 draws a labelled stand-in and the sheet wording should say so.
- Pinned Board Availability columns hide the first member column and show a Spectator chip as a sliver at their edge
  (pre-existing, for Gate 2).

## Deviations from Plan

**1. [Process] Tracer gate stopped as an interactive checkpoint.** Auto mode was off, so the executor stopped after Task 1 with
a human-verify checkpoint. The coordinator verified the tracer frames against the BEFORE captures and told the run to continue.

**2. [Rule 3 - Blocking] Editor vendor sheet and library missing from the copy.** Create and Edit snapshots link a stylesheet
that imports the markdown editor's library; the copy now includes it with the relative import rewritten like `app.css`.

**3. [Rule 1 - Bug] Series occurrences beyond the fixtures.** A later generated Border Patrol date has no fixture record; the
builder and the checker treat it as an event with no answers that never allows spectators.

**4. [Rule 1 - Bug] Look-check property.** `min-height` compared `auto` (flex or grid item) with `0px`; removed from the button set.

**5. [Layout] Unchanged pages placed in m10.** The three-button event and the Quiet Table board (item 8 B) are today's pages
unchanged, so they sit in m10 to keep every m1 to m8 and m12 page carrying drawn markup (the plan's acceptance grep).

**6. [Observation] UI-SPEC wording.** "The existing alert" is a native `alert()`; the predicted orphan of item 1 C is not what
renders. Both are recorded above for the sheet.

The commits carry the attribution line the coordinator specified. No repository source change was needed; Tasks 1 and 2
produced no repository commit (their files are outside the repository); the only commit is the docs commit.

## Known Stubs

None. Every drawn page is a drawing; nothing was wired to data.

## Threat Flags

None. The one live write-shaped call was the refusal probe: a Spectate post by a P104 member on a P104 event that never allows
it, refused with a 400 and writing nothing; the member's row was read before and after.

## Self-Check: PASSED

- `mockups/v1/{site,live,m1..m12}`, `frame-defs.json`, `frames.json` (155), `provenance.json` (102), `lookcheck.json`, `critic.md`, `refusal.txt`
  and the tools listed above exist in the scratch root; the final verify run ended `ok`; no repository source file is modified.
