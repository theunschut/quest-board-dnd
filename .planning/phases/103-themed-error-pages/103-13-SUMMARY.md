---
phase: 103-themed-error-pages
plan: 13
subsystem: error-pages-desktop-look
tags: [error-pages, desktop, direction-a, seal, layout-chrome, page-sheet, go-back, guards, sweep, look-check]

requires:
  - phase: 103-themed-error-pages
    provides: Gate 1 answers (103-12, ~/qb-ui-review/phase-103/gate1/answers.json), the structural error page and its server slices (103-01 to 103-10)
provides:
  - The approved desktop error page in Direction A (64px seal with the variant glyph, plain title, docket line, 500 reference chip, contract button order)
  - _Layout.Error with brand-only chrome, footer and site.js; no toast, no Bootstrap bundle, no service read
  - wwwroot/css/error.css (one pages layer, tokens only) and wwwroot/js/error-actions.js (Go back reveal and history.back)
  - ErrorPagesGuardTests scanners with seeded self-tests; desktop matrix facts in ErrorPageRenderTests
  - Desktop AFTER sweep, readability comparison and live look check under ~/qb-ui-review/phase-103/after/103-13/
affects: [103-14, 103-15, 103-16, 103-17, 103-18]

actuals:
  tokens: 12800
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Variant modifier on the page wrapper sets one custom property (--error-glyph) read by the seal, so the icon carries no colour utility"
    - "Page script wired by a data attribute (data-history-back), properties only, loaded from the view's Scripts section"
    - "Error layouts' cascade order pinned in the error pages' own guard, not in the shared layout list"

key-files:
  created:
    - QuestBoard.Service/wwwroot/css/error.css
    - QuestBoard.Service/wwwroot/js/error-actions.js
    - .planning/phases/103-themed-error-pages/103-13-SUMMARY.md
  modified:
    - QuestBoard.Service/Views/Shared/_Layout.Error.cshtml
    - QuestBoard.Service/Views/Shared/ErrorPage.cshtml
    - QuestBoard.Service/ViewModels/ErrorViewModels/ErrorPageViewModel.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPagesGuardTests.cs
    - QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPageServerErrorTests.cs

key-decisions:
  - "Desktop error page built in Direction A exactly as drawn: seal on the overlay surface holding the variant glyph, plain h1, docket line, sentence at 40ch, 500 reference chip and hint, hr, action row Go back | Switch board, Log out or Log in, Home"
  - "Anonymous 403: Log in is the one btn-primary in the middle and Home is a neutral btn-secondary at the right (contract order); every other page keeps Home as the primary"
  - "The reference hint takes the card colour (--qb-fg) instead of the muted tone, following the form pages' rule for help lines on glass, because the muted tone measured 4.25:1 over the lightest board pixel"
  - "The Log out form opts into the site script's submit lock (data-disable-on-submit), which is opt-in rather than on every form"

requirements-completed: [D-02, D-03, D-12, D-15, D-16, D-17, D-19]

duration: 75min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 13: Desktop Error Page Look Summary

**The desktop error page now looks as approved at Gate 1: a brand-only bar, one glass card with a 64px seal holding each variant's glyph in its own colour role, the docket line, the 500 reference chip, and the contract action row with exactly one wood primary. A page sheet, a Go back script and five scanners with self-tests guard it.**

## Performance

- **Tasks:** 3 of 3
- **Started / completed:** 2026-12-03
- **Repository files changed:** 9 (2 created, 7 modified), plus this SUMMARY, STATE.md and ROADMAP.md

## What was built

### Direction and roles (from gate1/answers.json)

| Answer | Built |
|--------|-------|
| direction A, seal edge kept, 64px | `.error-seal`: `--qb-space-3xl` disc on `--qb-surface-overlay`, 1px glass-border ring plus a hairline ring 4px in; glyph `aria-hidden`; plain `h1` |
| glyphs as in the table | 404 `fa-compass` (fg), 403 `fa-lock` and 400 `fa-circle-exclamation` (warning text), 429 `fa-hourglass-half` (info text), 500 `fa-triangle-exclamation` (danger text), 409 `fa-layer-group` and generic `fa-circle-question` (neutral text); the glyph name lives in `ErrorPageViewModel.Glyph`, the colour in `.error-page--{variant}` |
| button roles and desktop order | Go back (secondary, left); right group `ms-auto`: Switch board (info, 404 with 2+ boards only), Log out or Log in (secondary), Home (primary). Anonymous 403: Log in primary in the middle, Home secondary at the right |
| reference yes, docket yes | 500 only: `<p class="error-reference">` with label and a `user-select: all` id (the trace identifier), then the hint; `Error {code}` under the title |
| chrome ok | skip link first, `header > nav[aria-label=Main]` holding only the brand link to `/`, `main#main-content tabindex=-1`, `_Footer`, `site.js`, Scripts section; no Logout in the bar, no toast partial, no Bootstrap bundle, no injected service |
| copyChanges [] | no copy changed |

### Sheet and script

- `error.css`: header comment, one `@layer pages` block, tokens only (every token checked to exist in `tokens.css`), no literal, no `!important`, no keyframes, no `transition: all`, no aspect-ratio or object-fit, no overflow clip. Ported from the approved `mockups/v1/site/error.css`, plus one rule for the hint colour (below).
- `error-actions.js`: for each `[data-history-back]`, shows the link when `history.length > 1` and on click calls `preventDefault()` and `history.back()` only then; otherwise a server-filled same-site href is followed. No markup from strings, nothing global.
- The layout links app, tokens, base, components, shell in that order, then renders the Styles section; `error.css` comes in through the view's Styles section with `asp-append-version`.

### site.js without the Bootstrap bundle

`site.js` calls `bootstrap.Toast` and `bootstrap.Tooltip` only inside `forEach` loops over `.toast` and `[data-bs-toggle="tooltip"]`, neither of which the error page renders, so it runs with no ReferenceError. The sweep confirms zero console and page errors on every desktop row. No guard was needed and `site.js` was not edited.

### Facts and scanners

- `ErrorPageRenderTests`: brand-only chrome and page sheet; compass seal under a plain title; the one-board 404 row; the desktop button matrix (16 rows: 404 one board, two boards, anonymous; 403, 400, 409, 429, 500 and generic for both viewers), each with exactly one `btn-primary` and one `h1`; every variant's modifier and glyph; the 500 chip and hint above the rule, and no reference on any other variant; `error-actions.js` loaded once after `site.js` with Go back hidden without a Referer; the Log out form opted into the submit lock. The older action-order fact is now scoped to the action row, since the brand link also points to `/`.
- `ErrorPagesGuardTests` (added): `ErrorSheets_AreLayeredTokenOnlyAndStill`, `ErrorScripts_BuildNoMarkupFromStrings`, `ErrorViewsAndLayouts_CarryNoInlineCode`, `ErrorLayouts_ReadNothingAndRenderNoToast`, `DesktopErrorLayout_LinksFoundationInCascadeOrder`, `ErrorView_LinksItsSheetInStylesAndItsScriptInScripts`, each scanner with a self-test on seeded bad strings and a clean sample. `PhaseSourceFiles` gained `error.css`, `error-actions.js` and `UiFoundationLayerGuardTests.cs`.
- **Self-tests tried once against broken scanners:** the guard file was copied aside, each scanner was weakened (the important-flag pattern, the insertAdjacentHTML pattern, the inline-handler pattern, the toast-partial pattern, and both the order and legacy checks of the cascade scanner), and the five self-tests all failed (`Failed: 5, Passed: 9`). The original file was then restored byte for byte.
- `UiFoundationLayerGuardTests`: only appended `("error.css", "pages")` to `LayeredFiles` and `"error.css"` to `NoLiteralFiles`; the error layout is not in the shared `Layouts` list (its cascade is pinned in the phase's guard, as shown at Gate 1).

## Verification

| Check | Result |
|-------|--------|
| Task 1 verify (ErrorPageRenderTests, UiFoundationLayerGuardTests, ErrorPagesGuardTests) | 74 passed (RED first: 4 new facts failed before the build) |
| Task 2 verify (ErrorPage*, UiFoundation*, KeyboardScriptGuardTests, AccountPagesRenderTests) | 252 passed (RED first: 8 failed before the build) |
| Full unit suite | 1826 passed, 0 failed |
| Full integration suite | 3496 passed, 17 skipped, 0 failed |
| `grep -c "@layer pages" error.css` | 1 |
| `grep -c "error.css" UiFoundationLayerGuardTests.cs` | 2 |
| tokens.css, components.css, shell.css unchanged | yes (`git diff --quiet` exits 0) |
| `grep -c "btn-primary" ErrorPage.cshtml` | 2 (the anonymous 403 primary is its own branch); render facts prove one per page |
| Desktop sweep, every manifest row, 30 records (1440, 1024, 820, 320 as each row names) | 0 console errors, 0 page errors, 0 failed sub-requests, 0 horizontal overflow, 0 contrast failures, 0 focused controls without a ring |
| `readability-compare.py --pages all --ua desktop --allow after/103-13/allow.json` | ok, 30 compared, 0 failing |
| `lookcheck.mjs --live 8350 --pages nf-missing-single,server-error --ua desktop` | pass, 75 rows each, no missing role, against the live Login card, today's AccessDenied and Players |
| Go back from a real page (Referer and history) | link shown with href /quests; click lands on /quests |
| Go back with history but no Referer | served hidden, revealed by the script, click lands on /quests |
| Go back with no Referer and no history (noreferrer window, history length 1) | stays hidden; the right group's right edge equals the row's (1013 = 1013) |
| Log out submitted with the POST held back | one POST held, button disabled, label "Log out" white on the neutral fill at 6.09:1, opacity 1 |
| Four buttons at 820 and 320 (nf-missing-multi) | wrap onto two lines, right group right, nothing clipped, no overflow; the 500 reference id wraps at 320 |

Evidence: `~/qb-ui-review/phase-103/after/103-13/` (`desktop/*.png`, `report.json`, `allow.json`, `lookcheck-live.json`, `behaviour.json`, `go-back-hidden-row.png`).

### Tooling added to the phase's own tools (scratch root, not the repository)

- `sweep.mjs --ua desktop|mobile`; an AFTER sweep now runs the readability probes on error rows too (contrast, controls, overflow, targets, focus rings, text spacing, failed sub-requests). The browser's own "Failed to load resource: ... status of NNN" line for the error document itself is recorded apart as `documentStatusLines`, because an error page answers that status on purpose; every other console line still counts.
- `readability-compare.py --ua`, `--pages all|phase`, and an absolute bar for rows whose BEFORE was a bare answer with nothing to compare (every error row except the two AccessDenied rows): probes present, no contrast failure, no missing ring, no overflow, no small phone target, no console or page error or failed request, and the BEFORE status unless the allow file names the new one with a reason.
- `lookcheck.mjs --spec ... --live <port> --pages <ids> [--ua] [--out]`: reads the built page as the row's role against the same references and required roles; writes to its own file and leaves the mocks' `lookcheck.json` and the M10 tables alone.
- `goback-logout-103-13.mjs`: the Go back and Log out behaviour checks above.

`allow.json` (the approved look) allows only three status changes, each with a reason: `/Error` 404 to 500, `/Error/409` 404 to 409 and `/Error/418` 404 to 418 (BEFORE had no error endpoint). It allows no contrast, overflow, focus, target or console entry.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The reference hint was 4.25:1 over the lightest board pixel**
- **Found during:** Task 3 (desktop sweep, server-error at 1440 and 320)
- **Issue:** the drawn `form-text` hint takes the muted parchment tone, which measured 4.25:1 against the 4.5 bar at B-max.
- **Fix:** `.error-page .form-text { color: var(--qb-fg); }` in `error.css`, the same rule the foundation applies to help lines on form pages; size, position and wording unchanged. Re-swept: zero contrast failures.
- **Files modified:** QuestBoard.Service/wwwroot/css/error.css
- **Commit:** d383dacc
- **For Gate 2:** a visible tone difference from the drawing (the hint is parchment, not muted parchment).

**2. [Rule 2 - Missing critical] The Log out form did not opt into the submit lock**
- **Found during:** Task 1 (reading site.js for the in-flight truth)
- **Issue:** `site.js` locks only forms carrying `data-disable-on-submit`, so the plan's "locks the button as on every form" did not hold for the error page's Log out form.
- **Fix:** the form carries `data-disable-on-submit`; a render fact pins it, and the live in-flight check confirmed the lock.
- **Files modified:** QuestBoard.Service/Views/Shared/ErrorPage.cshtml
- **Commit:** 2aae6205

**3. [Rule 3 - Blocking] The server-error facts read the reference from the old element**
- **Found during:** Task 2
- **Issue:** `ErrorPageServerErrorTests` (not in the plan's file list) matched `<span class="error-reference">`; the approved chip puts the id in `.error-reference-id`.
- **Fix:** the regex now reads `.error-reference-id`; the trace-identifier equality facts are unchanged and pass.
- **Files modified:** QuestBoard.IntegrationTests/Tests/ErrorPageServerErrorTests.cs
- **Commit:** b67ba792

**4. [Rule 3 - Blocking] The phase tooling could not measure error rows**
- **Found during:** Task 3
- **Issue:** error rows were captured without probes, and `readability-compare.py` skipped every record whose BEFORE was not a 200 and read `--pages all` as an id. The comparison would have passed with nothing compared.
- **Fix:** the tool changes listed under "Tooling added" (scratch root only, nothing in the repository). Checked by seeding a contrast failure, a console error and an overflow into a copy of the report: the comparison printed FAIL.

### Not deviations

- **Tracer feedback gate:** auto mode is off, but the plan is `autonomous: true` and the orchestrator asked for the plan to run in full. The tracer's own `<verify>` was re-run green before Task 2 started, and the live look and behaviour checks in Task 3 cover the slice.
- **`btn-primary` appears twice in the view source:** the acceptance criterion allows 2 when the anonymous 403's primary is its own branch; the render matrix proves exactly one per page.

## Known Stubs

None.

## Threat Flags

None. `error-actions.js` is the surface the plan's threat model already covers (T-103-44): it reads and toggles properties only, and the script and inline-code scanners guard it. No package was added (T-103-SC). The layout reads nothing and renders no toast or bundle (T-103-45). The reference is the only dynamic value, Razor-encoded, on the 500 only (T-103-46).

## Next

103-14 builds the phone twin and `error.mobile.css` from the same contract. The shared hint-colour rule in `error.css` already covers the phone.

## Self-Check: PASSED
