---
phase: 103-themed-error-pages
plan: 18
subsystem: error-pages-gate2-release-handoff
tags: [error-pages, gate2, review-sheet, operator-decision, gap-closure, keyboard, release-handoff]
status: complete

requires:
  - phase: 103-themed-error-pages
    provides: the final AFTER and the Gate 2 items from the closing sweep (103-17)
provides:
  - The Gate 2 package ~/qb-ui-review/phase-103/gate2/ (v2, approved) with answers.json; v1 kept as gate2-v1/ with its own answers.json
  - ~/qb-ui-review/phase-103/tools/build-gate2.py, the phase-103 before/after sheet builder
  - The Go back keyboard gap closed (rejected at v1, fixed, accepted at v2)
  - The release hand-off for v6.6.0
affects: [release v6.6.0, phase UAT (/gsd-verify-work 103)]

actuals:
  tokens: 33000
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A rejected Gate 2 exception closed by a test-first gap closure, re-captured for the affected rows only and merged into after/final, then shown on the next sheet version with the v1 answers and what happened to each"

key-files:
  created:
    - .planning/phases/103-themed-error-pages/103-18-SUMMARY.md
  modified:
    - QuestBoard.Service/Views/Shared/ErrorPage.cshtml
    - QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml
    - QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs
    - QuestBoard.IntegrationTests/Security/CrossBoardHiddenRecordTests.cs
    - .planning/phases/103-themed-error-pages/deferred-items.md
    - .planning/WINDOWS.md
    - .planning/STATE.md
    - .planning/ROADMAP.md

key-decisions:
  - "Gate 2 v1 rejected e1 (Go back not a Tab stop); the gap closure renders Go back hidden with href=\"#\" when the server has no same-site Referer, on both layouts; error-actions.js unchanged"
  - "Gate 2 v2 approved on 2026-12-03 with every recommendation; release version v6.6.0"
  - "The 500 reference hint keeps --qb-fg (4.68:1) instead of the drawn muted tone (e2 accepted)"
  - "The p103 fixtures are kept in the local database"

requirements-completed: [D-02, D-03, D-04, D-07, D-08, D-09, D-10, D-11, D-12, D-13, D-15, D-16, D-17, D-18, D-19]

duration: 100min
completed: 2026-12-03
---

# Phase 103 Plan 18: Gate 2 and Release Handoff Summary

**Gate 2 approved at v2. The operator rejected one item at v1: Go back could not be reached with Tab. The fix adds an `href="#"` fallback on both layouts, backed by render facts and a live keyboard re-check. Every pair, exception, text change and deviation was accepted at v2. The phase is ready to ship as v6.6.0 through a PR the operator opens.**

## Performance

- **Duration:** about 100 minutes, from the 103-17 docs commit (14:40) to the docs commit (about 16:25), including both gate rounds
- **Completed:** 2026-12-03
- **Tasks:** 3 of 3
- **Commits:** 3 gap-closure commits and this docs commit. Tasks 1 and 2 built a local package and committed nothing.

## Gate 2 decision

| Sheet | Date | Operator's words (verbatim) | Reply line it stands for | Outcome |
|---|---|---|---|---|
| v1 (`~/qb-ui-review/phase-103/gate2-v1/`) | 2026-12-03 | "gate2 go with recommendations" | `reject: e1: render href="#" on Go back when BackHref is null (the script already calls history.back()), add a render test and a live keyboard re-check, re-capture only the affected rows; dv6: fix the stale comment in the same gap closure \| version:v6.6.0 pairs:approved e1:reject e2:accept t1..t9:accept dv1..dv10:accept deferred:accept fixtures:keep` | Rejected. Led to a gap closure. |
| v2 (`~/qb-ui-review/phase-103/gate2/`) | 2026-12-03 | "gate2 go with recommendations" | `approved; version: v6.6.0 pairs:approved e1:accept e2:accept t1:accept t2:accept t3:accept t4:accept t5:accept t6:accept t7:accept t8:accept t9:accept dv1:accept dv2:accept dv3:accept dv4:accept dv5:accept dv6:accept dv7:accept dv8:accept dv9:accept dv10:accept deferred:accept fixtures:keep` | **Approved** |

At both versions, "go with recommendations" selected the reply line the sheet showed as its recommendation. That line is recorded beside the verbatim words. The source of every item is **operator**: `gate2/answers.json` (`approved: true`, `version: v6.6.0`, `versions: v1, v2`, 24 answers including `fixtures`) and `contrast-exceptions.json` (`approved.status`).

`gate-hygiene.py gate2` was re-run after answers.json was written. Result: `hygiene ok: 132 jpeg, entries ['README.md', 'answers.json', 'img', 'index.html']`. answers.json is on the checker's allow-list, so the check was not changed.

### Gap closure for the v1 rejection

| Commit | What |
|---|---|
| `ce711a92` | test: Go back always carries an href on both layouts. With no Referer it is `#` and hidden. With a same-site Referer it is that page and shown. Committed before the fix. |
| `0da39eae` | fix: `ErrorPage.cshtml` and `ErrorPage.Mobile.cshtml` render Go back with `href="#"` when the server has no same-site Referer. `error-actions.js` is unchanged: its click handler already prevents the default and calls `history.back()`. |
| `63a7cc57` | test: the `CrossBoardHiddenRecordTests` section comment now says what the facts pin, not "fail today" (dv6) |

Live re-check (`after/final/goback-keys.json`, merged into `probes.json`): Go back is reached by Tab with the two-tone ring, and Enter goes back, on 24 of 24 records (12 rows, both layouts). The first-entry cases passed 4 of 4. Only the affected rows were re-captured and merged into `after/final`. WINDOWS entry 34 is fixed.

## Exceptions, text changes and deviations

Every answer below has source **operator** and came from the v2 reply.

### Exceptions (`contrast-exceptions.json`)

| Id | Item | v1 | v2 answer | Status |
|---|---|---|---|---|
| e1 | Go back revealed by the script was not a Tab stop (WCAG 2.1.1, bar A-2) | reject | **accept** (the fix as built) | `fixed` |
| e2 | The 500 reference hint reads in `--qb-fg` (4.68:1). The drawn muted tone measured 4.25:1 at the lightest oak stop. | accept | **accept** | `accepted` |

### Visible-text changes

| Id | Change | Answer |
|---|---|---|
| t1 | 404: "Page not found" / "Error 404" / "It may have been removed, or it may belong to a board you're not viewing right now." for every viewer | accept |
| t2 | 403 heading and tab title "You Don't Have Permission". New "Error 403" docket. "You don't have permission to view this page." and "Back to Quest Board" removed. Both sentences kept, and the signed-out log-in link becomes the Log in button. | accept |
| t3 | 429 heading "Please wait a moment" and "Error 429" above the unchanged sentence | accept |
| t4 | 500: "Something went wrong" / "Error 500" / "We hit a problem on our side. Please try again in a moment." / "Reference: <id>" / "Quote this reference if you ask for help." | accept |
| t5 | 400: "That request could not be processed" / "Error 400" / "Something about that request was not valid. Go back and try again." | accept |
| t6 | 409: "Your board session has changed" / "Error 409" / "Pick your board again, then retry. Nothing was saved." | accept |
| t7 | Generic: "Something went wrong" / "Error {code}" / "That request could not be completed. Go back or return home." | accept |
| t8 | Action labels Go back, Home, Switch board, Log out, Log in, each with its icon | accept |
| t9 | Tab titles: the heading followed by " - D&D Quest Board" | accept |

### Deviations and observations

| Id | Deviation | Consequence | Answer |
|---|---|---|---|
| dv1 | logScopes is env (amends D-12 and D-13 by one setting). `Logging__Console__IncludeScopes=true` lives in the deployment environment, not in code. | Every journal console line carries the scope prefix. A self-hoster who leaves it out still sees the Reference on the page but cannot find it in the log. | accept |
| dv2 | AccessDenied answers 403 to a document navigation and keeps 200 for script callers | Scripts checking `response.ok` after a Forbid redirect keep working | accept |
| dv3 | Log in carries a return URL only for a signed-out viewer, never on a 404, and only for a local GET original | A POST address is never offered as a return target | accept |
| dv4 | The error layouts' cascade is pinned in `ErrorPagesGuardTests`, not in the shared layout guard | The shared guard is not weakened. The phase guard is stricter. | accept |
| dv5 | `ErrorController`'s warning on a failed membership read was removed (`3b36f6af`) | A failed read leaves only the missing Switch board button | accept (stays removed) |
| dv6 | Stale "fail today" comment in `CrossBoardHiddenRecordTests` | Fixed in the gap closure (`63a7cc57`) | accept |
| dv7 | AFTER footers read `v0.0.0-dev` on a local build | Information. The release tag supplies the number. | accept |
| dv8 | A direct `/Error` visit writes no log line, so its Reference matches nothing | A real failure's Reference is found through the exception handler's Error line | accept |
| dv9 | The scheduled fixture item P103 Dawn Tonic was re-dated through the app's form (sale 2026-12-10 09:00 to 2026-12-17 18:00) | It ages out again after 2026-12-10 | accept |
| dv10 | `Views/Shared/AccessDenied.cshtml` was deleted and listed as retired. The signed-out Log in on the 403 now carries the local ReturnUrl. Three account facts were renamed with the same intent. | One page for every refusal | accept |

`deviations.json` was absent: the operator answered `pageGateCounts: yes` at the opening checkpoint.

### General

| Id | Item | Answer |
|---|---|---|
| pairs | Every before and after pair, desktop and phone, against its approved Gate 1 frame | approved |
| deferred | The six rows of `deferred-items.md` stay known limitations | accept |
| fixtures | The p103 boards, accounts and records | keep |

## Server facts shipped

- **Pipeline:** the status-code pages re-execute `/Error/{0}` with a fresh scope, followed by the error page gate. This runs directly after static files and before mobile detection and routing, in every environment. A response that already has a body or a content type keeps it.
- **Navigation rule:** a request counts as a document navigation only when all three hold: Accept holds `text/html`, there is no `X-Requested-With: XMLHttpRequest`, and `Sec-Fetch-Dest` is absent or `document`/`iframe`/`frame`. Everything else, plus every path under `/hangfire` and `/health`, keeps its bare status and body (17-row unit theory and integration facts).
- **Status choice:** the page answers the re-executed status when it is 400 to 599. Otherwise it answers the route code when that is 400 to 599, otherwise 404 (500 for a bare `/Error`). The page never echoes the path, the id or a route value. Two missing ids give byte-identical bodies.
- **Exception handler fixed:** outside Development it uses `ExceptionHandlingPath = "/Error"` with `CreateScopeForErrors = true`. The old path pointed at no endpoint. The page renders even when the user, board-page and group services throw.
- **429 path:** the limiter's rejection always sets 429. It writes its plain text only for a non-navigation. A navigation gets the themed 429. No policy, limit or window changed.
- **Reference:** shown on the 500 only. It is `HttpContext.TraceIdentifier`, which equals the RequestId in the service log, and the live check confirmed this. Nothing from the exception reaches the page.
- **AccessDenied:** same address, cookie paths and policies. A navigation gets 403 and other callers get 200. The page is the shared 403 variant.
- **Switch board:** shown only on a 404, and only to a signed-in viewer with two or more memberships. It never depends on the requested record.
- **Visibility-aware resolver:** it reads memberships fresh. It keeps only boards that offer the route's page and whose role can open it. It applies the target page's record rule inside one membership-pinned query. Exists-but-hidden and missing both return null. Membership is mandatory for everyone, SuperAdmin included. Still 18 routes and 8 lookup kinds. Both callers (the deep-link middleware and the board picker) pass access level, page and the SuperAdmin flag.
- **Agreement matrix:** `CrossBoardVisibilityMatrixTests`, 232 rows, all agreeing with the real page. The masked bodies of a hidden record's 404 and a missing id's 404 are byte-identical under both User-Agents.
- **Census:** 0 inline styles, style elements, inline scripts, handlers, colour literals and `!important` flags in the error views, layouts, sheets and script. No write, EF package or log call was added.

## Release handoff

- **Version: v6.6.0**, confirmed by the operator's reply. The latest tag at hand-off is `v6.5.0`, so this is the next minor.
- **Route:** a pull request **the operator opens** from `milestone/v9-rolling-improvements` into `main`, followed by the existing draft-release deploy approval, at a time the operator chooses. After the merge, the tag `v6.6.0` goes on the PR's merge commit on main (`git tag -a v6.6.0 <merge-commit> -m "v6.6.0"`, then push the tag).
- **No PR, tag, release or push was made by any plan of this phase.** This docs commit is local. No tag points at HEAD, and the branch is still `milestone/v9-rolling-improvements`.
- **Image caveat:** `docker-publish.yml` publishes the container image on every `v*.*.*` tag push, whatever the draft-release deploy approval says. Pushing the tag publishes the image at once.
- **Branch after merge:** the repository deletes the milestone branch on origin when the PR merges. The orchestrator brings it back with `git merge --ff-only origin/main` and `git push -u origin milestone/v9-rolling-improvements`.
- **Environment on CT 102:** no line to add. `Logging__Console__IncludeScopes=true` has been live on CT 102 through a systemd drop-in since it was verified on 2026-11-19. The setup guide (`docs/server-setup.md`) names it for both the environment file and the Docker compose path.

## Fixtures for the operator

The operator chose **kept** (`fixtures:keep`). Everything was created through the app's own forms. No real account, membership or data changed.

- **Boards:** P103 Audit One-Shot Two, P103 Audit One-Shot, P103 Audit Campaign
- **Accounts:**
  - p103dm: DM of One-Shot Two, Player on One-Shot
  - p103player: Player on both One-Shot boards
  - p103single: Player on One-Shot only
  - p103admin: Admin of Campaign and One-Shot Two
  - the SuperAdmin review account, added as a Player on both One-Shot boards
- **Records:**
  - P103 Ember Lantern: shop item, Draft
  - P103 Dawn Tonic: shop item, Published, scheduled; re-dated per dv9 and ages out after 2026-12-10
  - P103 Plain Rope: shop item, Published
  - P103 Veiled Informant: contact, unrevealed
  - P103 Lantern Road: quest, open
  - P103 Quiet Ford: quest, finalized
  - P103 Far Keep: quest, open, on Campaign
- **Integration tests only:** a One-Shot quest finalized on a past date, and a Denied shop item

Details are in `~/qb-ui-review/phase-103/fixtures.json`. Removal, if ever wanted, goes through the app's own forms.

## Phase UAT checklist

For the operator, after deploy (`/gsd-verify-work 103`):

- [ ] A real phone with touch over every variant: 404 with one board, with two boards and signed out; 403 for both viewers; 429; 500; 400; 409; and a generic status. Check that the primary comes first, the targets are 44px and Go back works.
- [ ] A screen reader on the 404 and the 500. Check the keyboard order and how the page is read: heading, docket, sentence, Reference, then the actions. Go back should now be a Tab stop wherever it is shown.
- [ ] In production, force a 500 or wait for a real one, and find its Reference with `journalctl -u questboard` (the RequestId scope on the exception handler's Error line).

## Deviations from Plan

**1. [Gate loop] One rejection round before approval.** The plan anticipates this. At v1 the operator rejected e1 and asked for the dv6 comment fix. Both were done as a small gap closure inside this plan, as separate commits with their tests (`ce711a92`, `0da39eae`, `63a7cc57`), not as a separate plan. Only the affected rows were re-captured, and the sheet was rebuilt as v2.

**2. Docs commit `--files` list extended.** `.planning/WINDOWS.md` was added to the plan's commit list. The gap closure marked WINDOWS entry 34 fixed, so WINDOWS, STATE, ROADMAP, deferred-items and the SUMMARY land together in one commit.

No other deviations. Besides the gap closure the operator chose, no source changed.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: ~/qb-ui-review/phase-103/gate2/answers.json (approved true, version v6.6.0, versions v1 and v2, 24 answers with source operator)
- FOUND: ~/qb-ui-review/phase-103/contrast-exceptions.json (e1 `fixed`, e2 `accepted`)
- FOUND: gate-hygiene.py gate2 passes with answers.json in the package
- FOUND: commits ce711a92, 0da39eae, 63a7cc57
