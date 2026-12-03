---
phase: 103-themed-error-pages
plan: 12
subsystem: error-pages-gate1
tags: [error-pages, gate-1, operator-decision, look-check, phone, direction-a, drawings-only]

requires:
  - phase: 103-themed-error-pages
    provides: Gate 1 mockups M1 to M11 and the look check (103-11), the settled opening answers (103-01)
provides:
  - Gate 1 approved by the operator on 2026-12-03, every drawing at version v1, no redraw
  - ~/qb-ui-review/phase-103/gate1/answers.json, the build contract of 103-13, 103-14 and 103-15 (all 17 fixed keys, items 1 to 14 with their source, copyChanges empty)
  - The local Gate 1 package ~/qb-ui-review/phase-103/gate1/ (index.html, README.md, items.md, img/, answers.json), hygiene ok
affects: [103-13, 103-14, 103-15]

actuals:
  tokens: 4600
  tasks: 3
  commits: 1

tech-stack:
  added: []
  patterns:
    - "Gate answers recorded once in a machine-readable answers.json beside the sheet, mirrored by this SUMMARY's Gate 1 answers table"

key-files:
  created:
    - .planning/phases/103-themed-error-pages/103-12-SUMMARY.md
  modified: []

key-decisions:
  - "Gate 1 direction: A, a 64px seal with the status glyph in the card body and a plain title; the seal edge (1px ring plus a 4px inset ring) stays"
  - "Gate 1 button roles: Home is the one wood primary (Log in on the anonymous 403); Go back, Log out and Log in are neutral; Switch board is informational; desktop order Go back, Switch board, Log out or Log in, Home; on the anonymous 403 the contract order holds (Log in in the middle, Home rightmost); phone order primary first"
  - "Gate 1 phone layout: one full-width column, primary first, card filling the width, brand-only static bar, footer, 64px seal"
  - "Gate 1 copy: no copy change; 403 heading kept as You Don't Have Permission, 429 heading Please wait a moment, 500 chip with the hint, docket line Error {code}, tab title equal to the heading"

requirements-completed: [D-02, D-03, D-08, D-12, D-17, D-18, D-19]

duration: 10min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 12: Gate 1 Summary

**The operator approved every Gate 1 drawing at v1 with the recommended line: Direction A with the seal, the contract button order (Log in in the middle on the anonymous 403), the one-column phone layout, and no copy change.**

## Performance

- **Completed:** 2026-12-03
- **Tasks:** 3 of 3 (Tasks 1 and 2 built and hygiene-checked the sheet earlier; it was re-checked on 2026-12-03: hygiene ok, every section, 14 items, all 75 frames from mockups/v1. Task 3 recorded the answers.)
- **Repository files changed:** this SUMMARY, STATE.md and ROADMAP.md only. No source file touched.

## Operator answer

On 2026-12-03 the operator replied "gate1 go with recommendations" after being shown items 1, 2, 3 and 12 by name with the recommended line. That reply is recorded as the explicit operator answer equivalent to:

`approved 1:ok 2:A 3:ok 12:ok 4:ok 5:ok 6:keep 7:wait 8:yes 9:ok 10:yes 11:ok 13:ok 14:ok`

Item 3's sub-question (anonymous 403 order) is answered `ok`, the contract order, not `ok:primary-right`. Every item's source is `operator`: items 1, 2, 3 and 12 were accepted by name; the others were accepted as the recommendation by the same reply. No item took a silent default.

## Gate 1 answers

| # | Item | Answer | Source | answers.json key |
|---|------|--------|--------|------------------|
| 1 | Look check against the live Login card, today's AccessDenied and Players; four intended differences | ok (approved) | operator, answered by name | lookCheck |
| 2 | Direction A (seal in the body) or B (glyph in the title) | A, seal edge kept | operator, answered by name | direction |
| 3 | Button roles, labels and order on both layouts | ok, contract order (anonymous 403: Log in in the middle, Home rightmost) | operator, answered by name | buttonRoles |
| 4 | Labels Go back, Home, Log out, Log in, Switch board | ok | operator, accepted recommendation | labels |
| 5 | The 404 sentence identical for every viewer, anonymous included | ok | operator, accepted recommendation | notFoundSentence |
| 6 | 403 heading "You Don't Have Permission" | keep | operator, accepted recommendation | forbiddenHeading |
| 7 | 429 heading | wait ("Please wait a moment") | operator, accepted recommendation | tooManyHeading |
| 8 | 500 reference chip and hint "Quote this reference if you ask for help." | yes (chip and hint) | operator, accepted recommendation | reference |
| 9 | 400, 409 and generic copy | ok (as written) | operator, accepted recommendation | otherCopy |
| 10 | Docket line "Error {code}" and tab title equal to the heading | yes | operator, accepted recommendation | docketLine |
| 11 | Seal glyph and colour role per variant | ok (as in the UI-SPEC table, not all-parchment) | operator, accepted recommendation | glyphs |
| 12 | Phone: one full-width column, primary first, card filling the width, brand-only static bar, footer, 64px seal | ok (approved) | operator, answered by name | phone |
| 13 | Go back's late reveal | ok (as specified) | operator, accepted recommendation | backReveal |
| 14 | Brand-only bar, footer, no toast area | ok (as drawn) | operator, accepted recommendation | chrome |

Copy changes: none (`copyChanges` is an empty list). The 404 sentence stays identical for every viewer.

## Drawings approved

Every mock is approved at v1 from `~/qb-ui-review/phase-103/mockups/v1/` (75 frames, shown on the sheet at `~/qb-ui-review/phase-103/gate1/index.html`).

| Mock | Path | Version | Frames |
|------|------|---------|--------|
| M1 404, one board, Directions A and B | mockups/v1/m1 | v1 | 6 (1440, 1024, phone; A and B) |
| M2 404, two boards, Switch board | mockups/v1/m2 | v1 | 5 (1440, 1024, 820, 320, phone) |
| M3 404 signed out | mockups/v1/m3 | v1 | 3 |
| M4 500 with the reference | mockups/v1/m4 | v1 | 8 (1440, 1024, 320, phone) |
| M5 403 signed in | mockups/v1/m5 | v1 | 3 |
| M6 403 signed out, Log in the primary | mockups/v1/m6 | v1 | 3 |
| M7 429 | mockups/v1/m7 | v1 | 3 |
| M8 400, 409 and the generic page | mockups/v1/m8 | v1 | 6 |
| M9 Go back, text spacing, focus and zoom | mockups/v1/m9 | v1 | 20 |
| M10 look-check equality tables | mockups/v1/m10 | v1 | 2 |
| M11 proposals beside their alternatives | mockups/v1/m11 | v1 | 16 |

## Settled at the opening checkpoint

Shown on the sheet for information; none was reopened.

| Key | Answer | Source | What was built from it |
|-----|--------|--------|------------------------|
| pageGateCounts | yes | operator, 2026-11-19 | A deep link to a board that does not offer that page counts as a refusal and does not switch the board; the switch resolver narrows the viewer's boards by whether the board offers the page and the viewer's role there can open it. |
| accessDeniedStatus | 403 | operator, 2026-11-19 | The AccessDenied page answers 403 instead of 200; the address and the cookie path stay. M5 and M6 draw the shared 403 page that replaces it. |
| logScopes | env | operator, 2026-11-19 (amends D-12 and D-13) | No code change and no new log line; the setting `Logging__Console__IncludeScopes=true` is live on the production container through a systemd drop-in (applied and verified by the operator) and the setup guide names it. |
| contactToggle | dm-tier | settled earlier, not asked again | A Dungeon Master or Admin of the target board is entitled to know hidden contacts exist; the resolver never reads session state. |
| superAdminAsMember | yes | operator, 2026-11-19 | The reused SuperAdmin test account was added as a Player of the two phase-103 boards to prove the SuperAdmin-member switch live. |
| preGate1Structural | yes | operator, 2026-11-19 | The server slices shipped the structural error page with shared classes only before this gate. |

## Deviations shown

1. **The logging setting (logScopes, env branch).** The first plan said the 500 reference needed no logging change; the operator chose the deployment-setting branch. Trade-off: env (built) sets the variable where the reference must be found, and every console line then carries its request id; code (not built) would write a scope line on every console line in every environment; none (not built) would leave the reference unfindable in the journal. A self-hosted Docker copy finds the reference only if it sets the same variable. An over-limit upload still shows a handled 500 with no error line.
2. **Log in carries a return URL only for GET originals.** A signed-out visitor refused on a page gets a Log in link that returns them after login only when the refused request was a GET to a local address; a refused POST carries none, and a 404 never carries one.
3. **The error layouts' cascade order is pinned in the phase's own guard.** The shared layout guard requires a legacy sheet the error layouts deliberately do not link, so their order is pinned in the error pages' own guard and the shared guard only gains list entries; nothing it checks is weakened.

Also noted on the sheet: the live structural page still draws Home as the primary on the signed-out 403 and one button order for both layouts (the visual build changes it to the approved drawings); Players, not the Shop, gates the look check; the sign-in button's larger font size is outside the compared contract row.

## Planner assumptions

The UI-SPEC planner assumptions 1 to 10, shown verbatim on the sheet:

1. **Server slices may precede Gate 1** (research Open Question 10): the pipeline, the navigation gate, `ErrorController`, `Logout(toLogin)`, `OnRejected`, the logging option and the resolver fix use a structural `ErrorPage` view with shared classes only. `error.css`, `error.mobile.css`, the layouts' chrome and `error-actions.js` wait for Gate 1. The structural view and its tests carry the default copy, so a copy edit after Gate 1 is cheap.
2. **Status of the 403 page is 403**, not 200 (research Open Question 3). `AccessDenied_Get_...` changes from `OK` to `Forbidden`, keeps its text assertions, and the URL and the cookie `AccessDeniedPath` stay. `AccessDenied.cshtml` is deleted when `AccountController.AccessDenied` returns the shared view, and the account guard lists (`AccountConversionGuardTests`) are updated to the same intent, none deleted.
3. **Name-based view and layout** (`View("ErrorPage", model)` from both controllers, `Layout = "_Layout.Error"`), because an app-relative path skips the phone expander; a fact pins that a mobile User-Agent receives the twin and the phone layout.
4. **The parity helper masks the antiforgery token** and primes the cookie (the Log out form adds `__RequestVerificationToken` to every authenticated body); the 404 body must otherwise be identical for a missing id and a foreign id.
5. **Layout guard allowance.** The two new layouts join `UiFoundationLayerGuardTests.Layouts`; the desktop one links no legacy sheet (see "Page sheets"); the phone one links `shell.mobile.css` after `shell.css` and no `mobile.css`.
6. **Concurrent phase.** Phase 100 is executing: this phase does not edit `components.css`, `shell.css`, `shell.mobile.css`, the main or Platform layouts, or any Phase 100 file. If a probe in 100's closing plan changes `shell.css` or `shell.mobile.css`, the error layouts reference the final sheets after that merge.
7. **Required guards** (an `ErrorPagesGuardTests` in the Phase 98 to 100 pattern, with scanner self-tests on seeded bad strings): the view, twin, layouts, sheets and script exist; sheets are layered, token-only, with no `!important`, no `@keyframes`, no `infinite`, no `transition: all`, no `aspect-ratio`, no `object-fit`; the twin and `error.mobile.css` contain no `@media`; no inline `style`, `<style>`, `<script>` or `on*=` in the view, the twin or the layouts; no planning reference in any source, sheet or script; one `h1` per variant; the one `btn-primary` rule; the button matrix per variant and viewer under both User-Agents; no echo of the request path, id or route values in a 404 body; the reference appears only on the 500 and equals the trace identifier; Switch board appears only on a 404 for 2+ memberships; the Log out form is a POST with a token and `toLogin`.
8. **Fixtures and tooling.** p103 accounts and boards through the app's own forms (research fixtures list: a single-board account for M1, a two-board account for M2, a Player with a hidden record on the second board for the leak pair); a throwing service stub for the 500; the `forgot-password` limit (3) for the 429; the mobile User-Agent with touch for every phone frame.
9. **Planning IDs.** No D-xx, Gate 1 item number, phase or plan number is written into any source, CSS, script or test-string comment; the planning-reference scans stay green.
10. **Real data.** None is captured. Everything published to the operator is a p103 fixture render.

## Redraw history

None. Gate 1 was approved on the first presentation; every mock stays at v1 (`redrawHistory` is an empty list in answers.json).

## Deviations from Plan

None. The operator's reply named the recommended line and was shown items 1, 2, 3 and 12 by name, so all four no-default items carry an explicit operator answer.

## Next

103-13 builds the look (error.css, the desktop view and layout chrome) from `answers.json`; 103-14 the phone twin; 103-15 the 403 fold.

## Self-Check: PASSED

- FOUND: ~/qb-ui-review/phase-103/gate1/answers.json (17 fixed keys, items 1 to 14, direction A, lookCheck/buttonRoles/phone approved)
- FOUND: gate-hygiene.py ok with answers.json in the package
