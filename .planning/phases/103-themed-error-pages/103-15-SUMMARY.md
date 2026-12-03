---
phase: 103-themed-error-pages
plan: 15
subsystem: error-pages-access-denied-fold
tags: [error-pages, access-denied, 403, forbid-redirect, return-url, script-status, guards, sweep, look-check]

requires:
  - phase: 103-themed-error-pages
    provides: the desktop error page (103-13), the phone twin (103-14), Gate 1 answers and the operator's accessDeniedStatus 403
provides:
  - AccountController.AccessDenied answering the shared ErrorPage view's 403 variant at the unchanged /Account/AccessDenied address
  - ErrorPageViewModel.ForRequest, the one model factory both the error endpoint and the access-denied action use
  - Views/Shared/AccessDenied.cshtml deleted and listed as retired
  - Rewritten account facts and guards; 403 facts, matrix rows and equivalence rows in ErrorPageRenderTests
  - Live 403 sweep, readability comparison, look check and script fetch check under ~/qb-ui-review/phase-103/after/103-15/
affects: [103-16, 103-17, 103-18]

actuals:
  tokens: 7300
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "One request-level model factory (ForRequest) shared by every controller that answers an error page, so Go back and the Log in return address follow the same rules everywhere"
    - "Status by caller kind: a document navigation is told 403, a script following a refusal redirect keeps the 200 it always saw"

key-files:
  created:
    - .planning/phases/103-themed-error-pages/103-15-SUMMARY.md
  modified:
    - QuestBoard.Service/Controllers/Admin/AccountController.cs
    - QuestBoard.Service/Controllers/ErrorController.cs
    - QuestBoard.Service/ViewModels/ErrorViewModels/ErrorPageViewModel.cs
    - QuestBoard.IntegrationTests/Controllers/AccountControllerIntegrationTests.cs
    - QuestBoard.IntegrationTests/Tests/AccountPagesRenderTests.cs
    - QuestBoard.IntegrationTests/Tests/AccountConversionGuardTests.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs
    - QuestBoard.IntegrationTests/Tests/ErrorPagesGuardTests.cs
  deleted:
    - QuestBoard.Service/Views/Shared/AccessDenied.cshtml

key-decisions:
  - "AccessDenied answers 403 to a document navigation (operator answer accessDeniedStatus 403) and keeps 200 for every other caller, so a page script that follows a Forbid redirect sees the same ok flag as before"
  - "The 403 model comes from ErrorPageViewModel.ForRequest, which the error endpoint now also uses: sign-in state from the request, Go back only from a same-site Referer, a return address only for a signed-out viewer"
  - "A signed-out viewer's Log in carries the cookie handler's ReturnUrl only when Url.IsLocalUrl accepts it; a signed-in viewer never gets one"
  - "The old view was deleted in the same commit that stopped rendering it, as the plan's truths require, so its deletion moved from Task 2 into Task 1's commit"

requirements-completed: [D-08, D-09, D-15, D-17, D-19]

duration: 75min
completed: 2026-12-03
status: complete
---

# Phase 103 Plan 15: AccessDenied Fold Summary

**/Account/AccessDenied now answers with the shared themed error page's 403 variant at the same address: lock seal, "You Don't Have Permission", today's two sentences, and the approved buttons on both layouts. Browsers get 403, scripts still get 200, the old view is gone, and every guard that listed it now keeps it from coming back.**

## Performance

- **Tasks:** 3 of 3
- **Started / completed:** 2026-12-03
- **Repository files changed:** 9 (8 modified, 1 deleted), plus this SUMMARY, STATE.md and ROADMAP.md

## What was built

### The status rule

| Caller | Status | Body |
|--------|--------|------|
| Document navigation (HTML Accept, Sec-Fetch-Dest document, frame or absent) | 403, from the operator's `accessDeniedStatus` answer | shared error page, 403 variant |
| Anything else, such as a page script's fetch (`Accept: */*`, `Sec-Fetch-Dest: empty`) or a request with `X-Requested-With` | 200, as before | the same page |

The rule reuses `BrowserNavigation.IsDocumentNavigation`, so the access-denied action and the error endpoint decide what a navigation is in the same way. A comment in the action says why scripts keep 200.

### The two cases (Gate 1: M5 and M6, buttonRoles ok, forbiddenHeading keep, copyChanges [])

| Viewer | Sentence | Desktop row | Phone column |
|--------|----------|-------------|--------------|
| Signed in | If you believe you should have access to this page, please contact an administrator. | Go back, Log out, Home (primary) | Home (primary), Go back, Log out |
| Signed out | Please log in to access this page. | Go back, Log in (primary, middle), Home (neutral, rightmost) | Log in (primary), Home, Go back |

- The heading is "You Don't Have Permission", the docket line reads "Error 403", the seal shows `fa-lock`, and the page never mentions Dungeon Master or echoes the refused path.
- The view is the existing `ErrorPage` (and `ErrorPage.Mobile` on a phone), so no view, sheet or script changed in this plan.
- `ErrorPageViewModel.ForRequest(HttpContext, status, localReturnUrl, showSwitchBoard, reference)` replaces the model building that used to live in `ErrorController`. Both controllers call it.
- `AccessDenied(string? returnUrl)` binds the cookie handler's `ReturnUrl`. It is passed on only for a signed-out viewer and only when `Url.IsLocalUrl` accepts it, so absolute, protocol-relative, backslash and `javascript:` values are dropped.
- The cookie `AccessDeniedPath`, `LoginPath`, every Forbid and every policy are unchanged. A new fact pins `AccessDeniedPath` at `/Account/AccessDenied`.

### The deleted view and the rewritten guards

- `Views/Shared/AccessDenied.cshtml` was removed with `git rm` in `6710958e`, the same commit that stopped rendering it.
- `AccountConversionGuardTests`:
  - The view left `ConvertedViews`, `SheetLinks` and the extra append in `TheWholeAreaIsConverted`, and joined `RetiredFiles`, whose comment and failure message now cover retired files in general.
  - The guard file names it once (`grep -c` prints 1).
  - Tried once: restoring the old file made `RetiredFiles_AreGone` and `TheWholeAreaIsConverted` fail, and the file was then removed again.
- `AccountPagesRenderTests`: both facts were rewritten to the same intent as browser navigations. They assert 403, the title "You Don't Have Permission", `error.css` instead of `account.css`, one `h1`, each User-Agent's layout, and either Log in as the one `btn-primary` linking to `/Account/Login` (signed out) or no Log in link at all (signed in).
- `AccountControllerIntegrationTests`: the old fact is now `AccessDenied_Get_AsANavigation_ShouldReturnForbiddenWithGeneralizedCopy` and keeps both text assertions. `IdentityCookie_StillSendsEveryRefusalToTheAccessDeniedAddress` is new.
- `ErrorPageRenderTests`:
  - New facts cover the signed-in shared page, the script's 200, and a Player's `/ShopManagement` still answering 302 to `/Account/AccessDenied?ReturnUrl=...` and landing on the 403 page without echoing the path.
  - The signed-out page offers Log in as primary and Home as neutral. A local return URL is carried, four off-site shapes are refused, and a signed-in viewer never gets a return URL.
  - The address answers the same masked body as `/Error/403` for both viewers.
  - AccessDenied rows were added to the desktop and phone button matrices and to the phone-and-desktop equivalence theory, including the signed-out row with a local return URL and a same-site Referer.
- `ErrorPagesGuardTests`: `AccountPagesRenderTests.cs` and `AccountConversionGuardTests.cs` joined `PhaseSourceFiles`. The other files in this plan were already listed, and the deleted view is not scanned.
- `tests-renamed.md` records the three renamed facts and the moved guard entry. Every AccessDenied fact name at `BASELINE_SHA` is either still present or recorded as renamed.

## Verification

| Check | Result |
|-------|--------|
| Task 1 RED (AccountController* and ErrorPageRenderTests) | 11 failed before the change: the navigation status, the shared page, the Forbid landing, the return URL rules and the same-body facts |
| Task 1 verify | 154 passed |
| Tracer gate | re-run green after the commit; live landing confirmed in the Task 3 sweep |
| Task 2 RED (old account facts and guard against the folded page) | 5 failed: three guard facts and the signed-out render fact on both User-Agents |
| Task 2 verify (`test ! -e` the view, then Account* and ErrorPage*) | view gone; 323 passed |
| `grep -c "\"ErrorPage\"" AccountController.cs` | 1 |
| `grep -c 'AccessDeniedPath = "/Account/AccessDenied"' Program.cs` | 1 |
| `grep -c AccessDenied.cshtml AccountConversionGuardTests.cs` | 1 |
| Full unit suite | 1826 passed, 0 failed |
| Full integration suite | 3558 passed, 17 skipped, 0 failed (20 more than after 103-14) |
| Sweep of forbidden-auth and forbidden-anon on 8350 (desktop 1440 and 320, Pixel 7) | 6 records, all 403; 0 console errors, 0 page errors, 0 failed requests, 0 overflow, 0 contrast failures, 0 small targets, 0 missing focus rings |
| `readability-compare.py --pages forbidden-auth,forbidden-anon --allow after/103-15/allow.json` | ok, 6 compared, 0 failing |
| `lookcheck.mjs --live 8350 --pages forbidden-auth,forbidden-anon` (desktop and mobile) | pass, 75 rows each, 0 missing, against the live Login card and the frozen AccessDenied and Players on 8351 |
| Script fetch of /ShopManagement as p103player, from a page context | status 200, ok true, redirected true, final `/Account/AccessDenied?ReturnUrl=%2FShopManagement`, body is the 403 variant; a navigation to the same address answers 403 |
| Captures compared against M5 and M6 (1440 and phone) | same card, seal, sentence, rule, button roles and order |

Evidence: `~/qb-ui-review/phase-103/after/103-15/` (`desktop/*.png`, `mobile/*.png`, `report.json`, `allow.json`, `lookcheck-live-desktop.json`, `lookcheck-live-mobile.json`, `fetch.json`). `allow.json` allows only the two rows' status change to 403, citing the operator's answer, and allows nothing for contrast, overflow, focus, targets or the console. The fetch check is `tools/fetch-103-15.mjs`, in the phase scratch root.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] AccountController lost its CRLF line endings**
- **Found during:** Task 3 (checking the diff size before the SUMMARY)
- **Issue:** the scripted edit wrote `AccountController.cs` back with LF endings. A 20-line change became a 458-line whole-file diff.
- **Fix:** CRLF was restored byte for byte, and the content is unchanged. The other edited files were LF before and still are.
- **Files modified:** QuestBoard.Service/Controllers/Admin/AccountController.cs
- **Commit:** f7f27ccf

### Order of work

- **The deletion moved from Task 2 to Task 1's commit.** The plan's truths say the view is deleted "in the same commit that stops rendering it", and Task 1 is the commit that stops rendering it. As a result, the account render facts and the account guard were red between `6710958e` and `4d81f507`. Task 2 rewrote them, and the full suite ran green after both.
- **Task 1 already carried the signed-out return URL rule**, because its action names it. Task 2's RED therefore came from the old account facts and guard failing against the folded page, not from the signed-out facts. Those facts sit in `ErrorPageRenderTests` and were part of Task 1's RED.

### Visible differences from the approved drawings (for Gate 2)

None new. The live pages match M5 and M6 on both layouts. Two carry-overs come from earlier plans:
- The 500 reference hint uses `--qb-fg` (103-13). It does not appear on the 403.
- The footer reads `v0.0.0-dev` on a local build.

### Changes to existing user-facing behaviour (all approved)

- A browser that is refused a page now gets status 403 instead of 200 (operator answer `accessDeniedStatus` 403). Scripts still get 200.
- The page title changes from "Access Denied" to "You Don't Have Permission". The page now uses the error page's look and buttons (Gate 1 M5 and M6) instead of the account card's "Back to Quest Board" button. The signed-out sentence's inline "log in" link becomes the Log in button, with the same sentence.
- A signed-out viewer's Log in now carries a local ReturnUrl when the address has one. It had none before.

## Known Stubs

None.

## Threat Flags

None. The return URL is the only request value that reaches the page, and only after `Url.IsLocalUrl` accepts it, with facts for absolute, protocol-relative, backslash and `javascript:` values (T-103-50). Non-navigations keep 200, which a fact and the live fetch check confirm (T-103-51). The copy is fixed, never names the Dungeon Master role, and never echoes the refused path (T-103-52). No package was added (T-103-SC).

## TDD Gate Compliance

Task 1 (tracer) wrote its facts first and confirmed 11 failing before `6710958e` (`feat`). Task 2 is `4d81f507` (`test`). Its RED was shown by running the HEAD versions of the old account facts and guard against the folded page (5 failed), and the retired-file guard was shown failing once with the old view restored.

## Next

103-16 onward. The forbidden rows of the manifest now reach the shared page, so Gate 2's before-and-after sheet can pair them with their BEFORE captures directly.

## Self-Check: PASSED
