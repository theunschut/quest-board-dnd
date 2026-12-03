---
phase: 103-themed-error-pages
plan: 14
subsystem: error-pages-phone-twin
tags: [error-pages, phone, mobile-twin, direction-a, phone-layout, page-sheet, equivalence, guards, sweep, look-check]

requires:
  - phase: 103-themed-error-pages
    provides: Gate 1 answers (103-12, ~/qb-ui-review/phase-103/gate1/answers.json), the desktop look, error.css and error-actions.js (103-13)
provides:
  - ErrorPage.Mobile.cshtml, the phone twin, picked by name for a phone User-Agent
  - _Layout.Error.Mobile.cshtml, a minimal phone layout (static brand-only bar, phone footer, site.js; reads nothing)
  - wwwroot/css/error.mobile.css, the phone deltas only (one pages layer, tokens only, no media query)
  - Phone button matrix and a phone-and-desktop equivalence theory in ErrorPageRenderTests
  - Phone guards in ErrorPagesGuardTests (media-query scanner, phone cascade, phone shell, desktop never links the phone sheet)
  - Phone AFTER sweep, readability comparison, 390 and 320 phone probe and live phone look check under ~/qb-ui-review/phase-103/after/103-14/
affects: [103-15, 103-16, 103-17, 103-18]

actuals:
  tokens: 8400
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A phone twin chosen by name: the view sets Layout to the bare layout name so the phone view expander resolves both the twin and its layout"
    - "Phone page sheet linked after the desktop page sheet from the twin's Styles section; it carries only deltas and no media query"
    - "Content equivalence across User-Agents checked by extracting what a reader takes from each page and comparing the lists"

key-files:
  created:
    - QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml
    - QuestBoard.Service/Views/Shared/_Layout.Error.Mobile.cshtml
    - QuestBoard.Service/wwwroot/css/error.mobile.css
    - .planning/phases/103-themed-error-pages/103-14-SUMMARY.md
  modified:
    - QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPagesGuardTests.cs
    - QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs

key-decisions:
  - "Phone order as drawn at Gate 1 item 12: Home first (Log in first on the signed-out 403, Home then neutral), Switch board when offered, Go back, then Log out or Log in; the DOM order is the visual and focus order"
  - "The phone layout links app, tokens, base, components, shell, shell.mobile and nothing else: no mobile.css, no icon shims, no legacy sheet, no toast partial, no Bootstrap bundle, no injected service"
  - "The phone bar is static (no shell-fixed-nav) and carries only the brand reading Quest Board, as the main phone layout and the drawing do"
  - "error.mobile.css keeps the draft's two rules and adds the 44px minimum height on the action buttons, which the shared phone shell already gives, so the sheet states it where the column is defined"
  - "Equivalence compares the reference by presence and wording, not by value, because the id is each request's own trace identifier"

requirements-completed: [D-03, D-15, D-17, D-18, D-19]

duration: 70min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 14: Phone Error Page Twin Summary

**A phone now gets its own error page: a brand-only static bar, the same glass card with the 64px seal, docket line and 500 reference chip, and the actions in one full-width column with the primary first. The page says exactly what the desktop page says, and a theory over 17 variant and viewer rows proves it.**

## Performance

- **Tasks:** 3 of 3
- **Started / completed:** 2026-12-03
- **Repository files changed:** 6 (3 created, 3 modified), plus this SUMMARY, STATE.md and ROADMAP.md

## What was built

### Twin and layout (from gate1/answers.json, item 12 "ok", phone v1)

| Answer | Built |
|--------|-------|
| one full-width column, primary first | `.error-actions d-grid gap-2`; every `.btn` `inline-size: 100%`, at least `--qb-hit-min` tall |
| card filling the width | the card sits directly in `main.container-fluid.px-2.mt-2` with no root row, as in `Profile.Mobile` |
| brand-only static bar | `header > nav.navbar.navbar-dark.chrome[aria-label=Main]` holding only the brand link to `/`; no toggler, no drawer, no Logout; the body has no `shell-fixed-nav`, so the bar scrolls away |
| footer | `_Footer.Mobile` partial |
| 64px seal | unchanged from `error.css`, which the twin links first |
| copyChanges [] | no copy changed; the heading, docket, sentence, reference and labels are the desktop ones |

- `ErrorPage.Mobile.cshtml` sets `Layout = "_Layout.Error"` by name, so the phone view expander resolves `_Layout.Error.Mobile.cshtml`. Its Styles section links `~/css/error.css` then `~/css/error.mobile.css`, both with `asp-append-version`; its Scripts section loads `error-actions.js`. The Log out form keeps `data-disable-on-submit`, and the Go back link keeps the server-filled href or `hidden` exactly as on the desktop.
- `_Layout.Error.Mobile.cshtml` keeps the desktop error layout's head, adds `shell.mobile.css` after `shell.css`, then renders Styles. It has the skip link first, `main#main-content tabindex=-1`, the phone footer, `site.js` and the Scripts section. It reads no service and renders no toast partial or Bootstrap bundle.
- `error.mobile.css` has a header that says it holds only the phone deltas and why it has no media query. It is one `@layer pages` block with two rules and tokens only: a smaller top gap (`--qb-space-lg`, since the bar no longer stays fixed), and the full-width column with the touch-target floor.

### Phone order per variant

| Page and viewer | Column, top to bottom |
|-----------------|-----------------------|
| 404, two or more boards | Home (primary), Switch board (info), Go back, Log out |
| 404, one board / 400 / 403 / 409 / 429 / 500 / generic, signed in | Home (primary), Go back, Log out |
| 404 / 400 / 409 / 429 / 500 / generic, signed out | Home (primary), Go back, Log in |
| 403, signed out | Log in (primary), Home, Go back |

### Facts and guards

- `ErrorPageRenderTests`:
  - The tracer pair: the phone 404 renders `body.mobile-layout` and links shell.mobile, error and error.mobile (error.mobile after error). It does not link `mobile.css`, has no root row, and its column starts with Home as primary. A desktop 404 gets neither phone sheet.
  - The phone button matrix (16 rows, mirroring the desktop matrix): the order, exactly one `btn-primary`, one `h1`, the reference only on the 500, and the `hr` before the column.
  - The equivalence theory (17 rows). Every variant and both viewers are covered, plus the two-board 404, a 404 with a same-site Referer (Go back shown with its href) and a signed-out 405 whose Log in carries a return URL. Each row renders both User-Agents with the same client and compares the status, title, heading, docket, sentence, variant, glyph, the reference (presence and wording), the button set (label, role and starting visibility) and every href and form action in the actions.
- `ErrorPagesGuardTests`:
  - The twin, the phone layout and the phone sheet joined `ErrorViews`, `ErrorLayouts` and `ErrorSheets`, so the inline-code, layout-reads and sheet scanners now cover them.
  - Added `PhoneTwinAndSheet_CarryNoMediaQuery` with `MediaQueryScanner_FlagsASeededRuleAndStyleBlockAndStaysQuietOnACleanFile`. The scanner catches an `@media` rule in a sheet, an `@@media` in a view's style block and a `media=` attribute on a link.
  - Added `PhoneErrorLayout_LinksFoundationInCascadeOrder` with `PhoneCascadeScanner_FlagsOrderLegacyShimsAndLateStylesAndAllowsThePhoneFoundation`. The cascade scanner is now shared by the desktop and phone checks, and it also flags any stylesheet linked from outside the foundation, such as the icon shims.
  - Added `PhoneErrorLayout_IsTheStaticBrandOnlyShell`, `DesktopViewNeverLinksThePhoneSheet` and `PhoneView_LinksBothSheetsInStylesInOrderAndItsScriptInScripts`. `PhaseSourceFiles` gained the three new source files.
- **Self-test tried once against a broken scanner:** the guard file was copied aside and the media-query pattern replaced with one that never matches. `MediaQueryScanner_...` then failed (`Failed: 1, Passed: 20`), and the original file was restored byte for byte (`cmp` clean).
- `UiFoundationLayerGuardTests`: the only change is that `("error.mobile.css", "pages")` was appended to `LayeredFiles` and `"error.mobile.css"` to `NoLiteralFiles`.
- `MobileViewsTests` was not edited: it keeps no inventory of twins that the new view would have to join.

## Verification

| Check | Result |
|-------|--------|
| Task 1 verify (ErrorPageRenderTests, UiFoundationLayerGuardTests, MobileViewLocationExpanderTests) | 104 passed (RED first: 5 failed before the files existed) |
| Tracer gate | re-run green; live phone 404 on 8350 served `mobile-layout`, both phone sheets and the `d-grid` column |
| Task 2 verify (ErrorPage*, UiFoundation*, *Mobile*) | 478 passed (RED first: 6 failed, exactly the signed-out 403 order and the 500 reference, on both the matrix and the equivalence theory) |
| Full unit suite | 1826 passed, 0 failed |
| Full integration suite | 3538 passed, 17 skipped, 0 failed |
| `grep -c error.mobile.css ErrorPage.Mobile.cshtml` | 1 |
| `grep -c shell.mobile.css _Layout.Error.Mobile.cshtml` | 1 |
| shell.mobile.css and _Layout.Mobile.cshtml unchanged | yes (`git diff --quiet` exits 0) |
| Phone sweep, every manifest row (12 records, Pixel 7 with touch) | 0 console errors, 0 page errors, 0 failed sub-requests, 0 overflow, 0 contrast failures, 0 small targets, 0 focused controls without a ring |
| `readability-compare.py --pages all --ua mobile --allow after/103-14/allow.json` | ok, 12 compared, 0 failing |
| Phone probe at 390 and 320 (iPhone UA with touch, 10 error variants, 20 records) | all pass: every visible control at least 44 by 44 (column buttons 324x44 at 390, 254x44 at 320), no overflow, Tab order equal to the DOM order, column order as approved, 0 console errors, 0 failed requests |
| 500 with a 40-character reference id substituted at 390 and 320 | wraps inside the chip, no overflow |
| A long heading substituted into the title at 390 and 320 | wraps to three lines at 20px, no overflow |
| `lookcheck.mjs --live 8350 --pages nf-missing-single,server-error --ua mobile` | pass, 75 rows each, no missing role, against the live Login card, today's AccessDenied and Players |

Evidence: `~/qb-ui-review/phase-103/after/103-14/` (`mobile/*.png`, `report.json`, `allow.json`, `phone-probe.json`, `probe-390/*.png`, `probe-320/*.png` including `server-error--long-id.png`, `lookcheck-live-mobile.json`). The gold box on the footer link in the probe captures is the focus ring left there by the Tab-order walk.

The 44px check ran under touch in this plan's sweep and probe, and runs again at Gate 2.

### Tooling (phase scratch root, not the repository)

- `tools/phone-103-14.mjs`: the 390 and 320 phone probe above. Its two forbidden rows go to `/Error/403` directly, because the manifest's forbidden rows reach today's AccessDenied page, which is not the error view. Those rows render the existing AccessDenied page in BEFORE, in 103-13 and in this sweep.
- `after/103-14/allow.json`: the same three status allowances as 103-13 (`/Error` 500, `/Error/409` 409, `/Error/418` 418), each with its reason. It allows no contrast, overflow, focus, target or console entry.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The Players look reference on 8351 had lost its board**
- **Found during:** Task 3 (live phone look check)
- **Issue:** the saved p103player session for 8351 had no board selected, so the "Players page" reference redirected to the board picker. The picker has a desktop-only layout that carries the 1600 board photo, so the phone backdrop row failed against a page that was not Players. The Login card, today's AccessDenied and the approved mock all carry the 900 phone photo, the same as the live page.
- **Fix:** the session was refreshed with the phase's own `tools/login.mjs p103player --port 8351` (fixture account, scratch state only). After that, /Players rendered in the phone layout and the look check passed for both pages.
- **Files modified:** none in the repository (`~/qb-ui-review/phase-103/state/8351/p103player.json`)

### Small additions inside the plan's scope

- `error.mobile.css` adds `min-block-size: var(--qb-hit-min)` on the action buttons, which the approved draft left to the shared phone shell. The plan's action asks for the 44px minimum in the sheet. The rendered height is the same 44px either way.
- The equivalence theory compares the 500's reference by presence and wording, not by value, because every request has its own trace identifier.

### Visible differences from the approved drawings (for Gate 2)

None found. The live phone pages match the v1 phone drawings: bar, card, seal, sentence, reference chip, hint, rule, column order and roles, and footer. Two carry-overs are not new to this plan:
- The reference hint takes the card colour (`--qb-fg`) instead of the drawn muted tone. This is the 103-13 contrast fix in `error.css`, which the phone shares.
- The footer reads `v0.0.0-dev` on a local build, where the drawing shows a release number.

## Known Stubs

None.

## Threat Flags

None. The phone layout reads nothing and renders no toast or bundle (T-103-48), and a guard pins that. The equivalence theory and the phone matrix cover drift between the twins (T-103-47). The User-Agent changes only the layout, and the theory proves the same model, copy and actions render on both (T-103-49). No package was added (T-103-SC).

## TDD Gate Compliance

Task 2 RED `98ebabaa` (`test(103-14)`), GREEN `db9a0671` (`feat(103-14)`). Task 1 (tracer) wrote its facts first and confirmed them failing before `d7e22b71`.

## Next

103-15 onward. The phone twin and its guards are in place; Gate 2 compares these phone captures against BEFORE.

## Self-Check: PASSED
