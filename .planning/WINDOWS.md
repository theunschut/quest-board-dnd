---
schema_version: 1
open_count: 5
waived_count: 8
fixed_count: 21
total_count: 34
last_updated: 2026-12-03T15:18:57.879Z
---

# Broken Windows Ledger

> Cross-phase defect register. With `workflow.windows_enforce` enabled, `/gsd-ship` blocks while `open_count > 0`.
> Waive with `gsd-tools windows waive <id> "<reason>"` (reason required).
> Mark fixed with `gsd-tools windows fixed <id>`.

| id | phase | kind | file | line | description | status | reason | recorded_at | resolved_at |
|----|-------|------|------|------|-------------|--------|--------|-------------|-------------|
| 1 | 84 | deviation | .planning/ROADMAP.md |  | 84-01 Task 2 ROADMAP.md edits (Requirements line + 16 Coverage rows) computed and verified but not committed - worktree harness blocks commits touching ROADMAP.md; orchestrator must apply after wave merge (see 84-01-SUMMARY.md) | fixed |  | 2026-09-17T20:23:58.316Z | 2026-09-18T07:10:44.090Z |
| 2 | 84 | deviation | QuestBoard.Service/Controllers/Admin/AccountController.cs |  | Task 3 acceptance criterion 'grep -cE Request.Scheme\|Request.Host outputs 0' is unsatisfiable without touching two pre-existing, unrelated Url.Action(..., Request.Scheme) call sites in ForgotPassword/Edit (email callback URLs) - out of this plan's scope, left as-is | open |  | 2026-09-18T09:38:07.149Z |  |
| 3 | 84 | unrun-verify | .planning/phases/84-calendar-feed-foundation-and-event-subscription/84-08-PLAN.md |  | Task 3's real-device checkpoint (real phone subscribing via iOS Calendar/Google Calendar/Outlook, calendar naming, refresh latency, stale-entry check, camera QR scan) was deferred to deployment by operator decision, not run or approved -- server-side coverage and an external RFC 5545 validator pass do not substitute for it. | open | Needs a person with a real phone and a calendar client (iOS Calendar, Google Calendar, Outlook, camera QR scan); nothing automated can stand in. Reviewed at the phase 95 close-out and left open for the deployment check. | 2026-09-18T13:02:54.169Z |  |
| 4 | 84 | deviation | .planning/ROADMAP.md |  | 84-08 Task 4 acceptance criterion 'grep -c ^**Plans**: 8/8 plans complete$ outputs 1' is unsatisfiable as literally written -- two other completed phases in ROADMAP.md already carry the identical string; Phase 84's own Plans line was correctly set to 8/8 plans complete, verified by content not by the raw whole-file count | fixed |  | 2026-09-18T13:03:05.007Z | 2026-11-09T17:27:24.150Z |
| 5 | 85 | unrun-verify | .planning/phases/85-one-shot-quests-in-the-calendar-feed/85-VALIDATION.md |  | Relational SQL translation of the one-shot-quest predicate (seat-or-Dungeon-Master disjunction + board-type narrowing) has no automated relational coverage -- the third consecutive phase to defer this gap. Every integration fact runs on the EF Core InMemory provider. UPDATE 2026-09-18: the compensating manual check WAS performed against real SQL Server 2022 on the real dev dataset -- the predicate translated and executed relationally, no client-side-evaluation exception, and the served quest-id set matched an independently written SQL query exactly; evidence in 85-VALIDATION.md 'Manual verification performed'. This stays OPEN because the deferred item is relational test INFRASTRUCTURE (a SQL Server test fixture CI can run), not a single hand-run observation of one query shape. | open | Reviewed at the phase 95 close-out. Half of the infrastructure exists: MigratorSqlServer (QuestBoard.IntegrationTests/Migrator) takes a server from QUESTBOARD_MIGRATOR_TEST_CONNECTION and fails instead of skipping when QUESTBOARD_MIGRATOR_TEST_REQUIRED=1, and the 11 tests in MigrationRunnerSqlServerTests skip without it; CI (.github/workflows/dotnet.yml) runs an mssql service container but only with --filter FullyQualifiedName~Migrator. Nothing runs the one-shot predicate relationally. Closing it takes a SQL-backed test class (in the Migrator namespace, or with the CI filter widened) that calls RequireServerConnectionString, builds a throwaway database from the migrations, seeds one-shot quests across the seat, Dungeon Master and board-type cases, and asserts the served quest-id set from the feed query; it needs a SQL Server, which is not provisioned here. | 2026-09-18T17:11:30.295Z |  |
| 6 | 85 | deviation | QuestBoard.IntegrationTests/Tests/CalendarSubscriptionStaticGuardTests.cs |  | NoPlanningOrTrackingReference_ReachedTheSourceTree fails on Linux dev environments: its ResolveRepoFile helper's existence-based repo-root walk stops early because the Linux apphost binary (bare name QuestBoard.Service, no extension) collides with the project-folder name it is looking for. Predates this phase (Phase 84, commit 78aa5286); this plan's Task 1 was explicitly instructed to leave the planning-reference guard exactly as it is, so it was not fixed here. Causes 'dotnet test' to exit 1 for the whole solution on Linux even though every fact this phase added passes individually. See deferred-items.md item 1. | fixed |  | 2026-09-18T17:11:39.383Z | 2026-09-18T18:46:48.793Z |
| 7 | 94 | deviation | QuestBoard.Service/wwwroot/lib/cinzel/cinzel-latin-wght.woff2 |  | 94-11 Task 2 zero-difference gate printed FAIL: all 7 desktop gate pages 0 px, all 7 mobile pages 4.5k-9.5k px confined to the Cinzel brand/heading edges. Google Fonts serves an Android UA a differently hinted build of the same Cinzel than a desktop UA; the self-hosted files are the desktop-UA build. Orchestrator reviewed the overlay at 3x: identical glyph shapes and weight, edge anti-aliasing plus a sub-pixel advance shift only, brand box unchanged 198x46 CSS px - judged not visible and accepted. Strict-zero alternative (both builds, selected by @media (hover:none) and (pointer:coarse), +~40 KB) not taken. Revisit only if the user objects; commit 0a5604ac. | fixed |  | 2026-11-01T14:12:21.045Z | 2026-11-09T17:27:24.251Z |
| 8 | 94 | deviation | ~/qb-ui-review/phase-94/tools/probes.mjs (scratch) |  | 94-16 found the shared contrast probe flattens a multi-layer glass background and orders the colour above its own image, giving 134 false failures on Direction A through audit-shoot --probes. 94-16 used a corrected package-local copy (mockups/package/probe-lib.mjs). The wave-3 area audits scored legacy glass with the shared probe, so any S1/S2 contrast finding measured on a multi-layer glass background may be a false positive; re-check those before an area phase acts on them. | fixed |  | 2026-11-01T15:35:45.120Z | 2026-11-09T17:27:24.350Z |
| 9 | 94 | deviation | QuestBoard.Service/Views/Calendar/Index.cshtml |  | Calendar month view (Events area phase): operator-accepted trade-off of the fit-without-scrolling requirement - compact entry rows and the '+N more' button are 20px tall, under the 24px WCAG 2.5.8 target-size minimum; titles truncate at about 13-16 characters (full title in the hover/focus card); footer sits below the fold. Meeting 2.5.8 would cost one visible entry per day cell. Recorded in the UI-SPEC G1 sign-off record (G1-O3). | waived | Operator decision 2026-11-01: fitting the whole month on one screen takes priority over the 24px target size; accepted after trying the calendar-fit mockup | 2026-11-01T17:34:27.324Z | 2026-11-01T17:34:27.469Z |
| 10 | 94 | unmet-truth | QuestBoard.Service/wwwroot/css/tokens.css |  | Signed-off status text colours (success, danger, warning, info) measure 4.23-4.31:1 on HOVERED glass at B-max (~4.46 at B-99), under 4.5:1; the G1 sign-off never scored status text on the hover surface. 94-18 kept the signed-off values and the token-contrast guard lists these four pairs as an explicit, reasoned exclusion. Resolve in the component layer (94-20): prefer easing the hover glass tint so status text reaches 4.5:1 without changing the signed-off status colours; otherwise lighten the status text tokens minimally (e.g. success ~#8ce4b0 = 4.62) and re-score. Then remove the guard exclusion. | fixed |  | 2026-11-01T17:43:22.717Z | 2026-11-01T19:59:39.260Z |
| 11 | 94 | deviation | QuestBoard.Service/wwwroot/css/base.css |  | Heading and strong type scale (h1 display step, h2-h3 heading step, h4-h6 body step at 600) written in 94-19 as commit 21c68026, then reverted by the orchestrator (14bc9dcb): at the scale's sizes the cream headings on today's unscrimmed legacy glass count as normal text and measure 3.91-4.34:1, so the commit added 132 new readability failures and shrank page titles 32px->20px on every page. Re-land in 94-24 by cherry-picking 21c68026 once modern-card.css is retired and the scrimmed card surface is live, inside that plan's full readability sweep against BEFORE. | fixed |  | 2026-11-01T18:59:59.308Z | 2026-11-09T16:39:09.827Z |
| 12 | 94 | unmet-truth | QuestBoard.Service/wwwroot/css/components.css |  | After 94-19's re-theme, ten failures already present in BEFORE measure lower (e.g. phone form required asterisks 4.34->3.36, Quest/Manage success text 4.34->3.3): the light status-text tokens now reach Bootstrap but were designed for the scrimmed surface, which legacy glass does not have yet. Not new failures, so the comparison passes; resolve when the scrimmed card surface goes live (94-20 component layer, then 94-24 retiring modern-card.css) and confirm in 94-24's sweep against BEFORE. | fixed | Re-checked at the phase 95 close-out. Fixed in the quests area: 0 contrast failures on every Quests, Quest Log and Move page in the phase 95 final sweep (phone required asterisks 3.36 -> 10.05, Quest/Manage success text now passes). Still failing on pages other phases own (final sweep, light status text and muted text on legacy glass): Characters create/details and DM profile/edit profile (phase 98), Contacts details (98), Shop create/details (99), Events create/details and Calendar/agenda (97; the calendar day header also shows on Quest Details, 3.76), the group picker (96), Admin quests phone (100). Each area phase clears its own pages when it retires the legacy glass rules; confirm against its sweep. Closed at the phase 98 close-out: the required marker on the Characters and Contacts forms measures 5.65:1 or better over the lightest painted pixel under the phone User-Agent (char-create 5.71, char-edit 5.90, char-edit-nopic 5.65, contact-create 5.88, contact-edit 5.78, contact-edit-nocat 5.95, error and no-category variants alike) and 6.57:1 or better on desktop; Characters details, Dungeon Master profile and edit profile and Contacts details have zero in-main contrast failures in the phase 98 final sweep. Closed for the Shop at the phase 99 close-out (final sweep after/final, readability-compare against BEFORE: 129 rows compared, 0 failing, 0 residual contrast): the required marker on Shop Create and Edit measures 9.5:1 or better over the lightest painted pixel under the desktop User-Agent (mgmt-create 9.50, mgmt-edit-published 9.50) and 9.3:1 or better under the phone User-Agent (mgmt-create 9.41, mgmt-edit-published 9.30), against 3.63 desktop and 3.36 phone in BEFORE; the Shop index, details, dialog, management and form pages have zero in-main contrast failures on every row and both layouts. | 2026-11-01T18:59:59.408Z | 2026-11-14T13:12:01.327Z |
| 13 | 94 | deviation | QuestBoard.Service/wwwroot/css/modern-card.css |  | modern-card.css:165 keeps an !important blue box-shadow on .modern-card .form-control:focus that beats the base layer's two-tone focus ring's gold inner band on card form inputs (the dark outer stroke still draws, so focus stays visible). Retire with modern-card.css in 94-24 and re-check the ring on a card input. | fixed |  | 2026-11-01T18:59:59.509Z | 2026-11-09T16:39:09.931Z |
| 14 | 94 | deviation | ~/qb-ui-review/phase-94/tools/readability-compare.py |  | Shared readability-compare keyed a contrast failure with no text sample (icon, glyph) by font size AND colour, so an element that already failed and only changed colour read as new (7 false rows on 94-19's layering). The orchestrator re-keyed it by size only (backup readability-compare.py.pre-94-19); bump, layering and base-layer pairs all PASS with it. Distinct from entry 8 (probe flattening multi-layer glass). | fixed |  | 2026-11-01T18:59:59.611Z | 2026-11-01T19:00:03.201Z |
| 15 | 94 | deviation | QuestBoard.Service/wwwroot/css/site.css |  | site.css's bare 'div { background: transparent; }' outranks every layered background on a div on the desktop layouts (Bootstrap alert, modal-content, card, toast). 94-20 restated '.toast { background-color: var(--bs-toast-bg) }' in modern-card.css as a stopgap. 94-23 already deletes the div rule (check the Quest Log exception right below it); the toast restatement goes with modern-card.css in 94-24. | fixed |  | 2026-11-01T19:59:39.366Z | 2026-11-09T16:39:10.036Z |
| 16 | 94 | deviation | QuestBoard.Service/wwwroot/css/components.css |  | The phone 20px page-title step on .modern-card-header ('.mobile-layout .modern-card-header :is(h1, h2) { font-size: var(--qb-text-lg) }') was held back in 94-20: on unscrimmed legacy glass it produced 5 new failures at 3.91 (same cause as entry 11). Re-land in 94-24 together with the heading scale (entry 11). The desktop 28px card title stays (large text, no regression). | fixed |  | 2026-11-01T19:59:39.478Z | 2026-11-09T16:39:10.142Z |
| 17 | 94 | deviation | QuestBoard.Service/wwwroot/css/components.css |  | Alerts ship as a parchment panel with ink text and a status stripe rather than Direction A's dark overlay panel: the unlayered legacy heading colour rules paint alert headings dark (a dark h6.alert-heading measured 1.15:1 on the dark panel). The dark alert can return once 94-23 retires the global heading colour rules; revisit in 94-24's operator review. | fixed |  | 2026-11-01T19:59:39.612Z | 2026-11-09T16:39:10.241Z |
| 18 | 94 | deviation | QuestBoard.Service/wwwroot/css/components.css |  | On paper surfaces (tables, alerts, list rows) a status colour used as TEXT now renders as ink: the status fills measure 4.24-4.32:1 on parchment (amber 1.68:1) and the light text variants are made for glass, so the icon and the word carry the status there. Guard ComponentsCss_MapsBootstrapVariablesPerSurface updated to match. | waived | Accepted by the operator at the 94-24 review (2026-11-09) | 2026-11-01T19:59:39.713Z | 2026-11-09T16:39:10.441Z |
| 19 | 94 | deviation | ~/qb-ui-review/phase-94/tools/readability-compare.py |  | After 94-20, the shared comparison still flagged 10 pre-existing failures whose only change was font size (badges 12->14px, form labels 16->14px; identical ratios). The orchestrator re-keyed sample-less failures by selector and bar only (multiset, so a real new failure on the same selector still raises the count). All pairs so far (bump, layering, base, p20-after, p20-final) PASS. | fixed |  | 2026-11-01T19:59:39.818Z | 2026-11-01T19:59:43.664Z |
| 20 | 94 | deviation | QuestBoard.Service/wwwroot/css/site.css |  | Widens entry 15: besides the bare div rule, site.css's unlayered 'ul, ol, li { background: none }' and 'p, li, span, small { color; text-shadow }' rules also beat the layered shell. 94-21 routed menu fills through --qb-menu-fill painted by one small unlayered '.chrome .navbar-collapse, .chrome .dropdown-menu' rule in site.css, and changed the footer text, GroupPicker brand and Platform user name from span to div. 94-23 must retire the ul/ol/li background reset and the p/li/span/small colour rule with the div rule, and delete that restatement rule in the same change. | fixed |  | 2026-11-01T20:55:12.633Z | 2026-11-06T16:16:26.157Z |
| 21 | 94 | deviation | QuestBoard.Service/Views/Shared/_Layout.cshtml |  | Main desktop navbar collapses below 1200px (navbar-expand-xl, was lg) with a compact link step from 1200 to 1399px: the fullest menu needs about 1326px in one row, and the legacy bar wrapped to 77px at 1200 and 101px at 992, covering content. Windows 992-1199px wide now get the hamburger menu. Also removed text-danger from the Admin and Dungeon Master toggles (it already computed parchment and its important colour blocked the gold hover). Surface in 94-24's operator review. | waived | Accepted by the operator at the 94-24 review (2026-11-09) | 2026-11-01T20:55:12.732Z | 2026-11-09T16:39:10.544Z |
| 22 | 94 | deviation | QuestBoard.Service/wwwroot/css/tokens.css |  | Board image is now '--qb-board-image: var(--qb-board-photo, none)' with shell.css setting ':root { --qb-board-photo: url(notice-board-1600.webp) }' (tokens.css edited, not on 94-21's list) so a Shop theme on <html> is not overridden by a body-level value. 94-22 must set the 900px phone photo through --qb-board-photo on :root, not 'body { --qb-board-image }'. base.css also makes the body fill transparent (Bootstrap's white body had hidden the backdrop), so phone pages already show the board via mobile.css's own 3 MB JPEG until 94-22 replaces it. | fixed | Verified at the phase 95 close-out: shell.mobile.css sets '--qb-board-photo: url(../images/notice-board-900.webp)' on :root, tokens.css reads it through --qb-board-image, mobile.css is 316 bytes with no backdrop or JPEG, and UiFoundationMobileShellGuardTests pins all three. Shop closure at the phase 99 close-out: every Shop view sets the shop theme and both layouts emit it as data-theme on the html element, not the body (ShopConversionGuardTests ThemeSeam_BothLayoutsEmitTheThemeOnHtmlNotBody; render facts ShopDetails_BothLayouts_CarryTheShopThemeOnHtmlNotBody and ShopIndex_Desktop_CarriesTheShopThemeOnHtmlNotBody). The theme replaces the whole board image token with the navy gradient, while the board photo stays behind its own token (--qb-board-photo, read through --qb-board-image), so no body-level value overrides it on the desktop or phone shop pages. | 2026-11-01T20:55:12.835Z | 2026-11-11T14:55:00.000Z |
| 23 | 94 | deviation | QuestBoard.Service/wwwroot/css/mobile.css |  | Phone side of entries 15/20: the phone layouts never load site.css, so only mobile.css's unlayered h1-h6 colour rule beats the layered shell there. 94-22 worked around it by changing the offcanvas title from h5 to div.h5 on both phone layouts (no restatement rule added). 94-23 retires that mobile.css heading rule; the div.h5 may then stay or return to h5. | fixed |  | 2026-11-01T21:28:16.779Z | 2026-11-06T16:16:26.261Z |
| 24 | 94 | deviation | QuestBoard.Service/wwwroot/css/quests.mobile.css |  | Page-owned links under the 44px phone target (the shell's 44px rule covers controls only): /quests has 6 a.row-nav-link quest titles at 27px (quests.mobile.css); /Platform/Users has 43 a.email-link links at 22px. Left to the Quests and Platform area phases; include in the G2 cut's per-area findings. | waived | Accepted by the operator at the 94-24 review (2026-11-09) | 2026-11-01T21:28:16.878Z | 2026-11-09T16:39:10.642Z |
| 25 | 94 | deviation | QuestBoard.Service/Views/Shared/_Layout.Mobile.cshtml |  | Phone shell structure: the top bar is a div inside <header> (not a nav), so each phone layout has exactly one named nav (the offcanvas body); <main> gained flex-grow-1 because the important mt-auto utility beat the footer clearance; site.js gained 13 lines keeping aria-expanded on offcanvas togglers in step (Bootstrap never updates it on the opening button). The 900px backdrop is upscaled about 1.4x on tall phones and looks slightly soft; surface in 94-24's operator review. | waived | Accepted by the operator at the 94-24 review (2026-11-09) | 2026-11-01T21:28:16.980Z | 2026-11-09T16:39:10.744Z |
| 26 | 94 | deviation | QuestBoard.Service/wwwroot/css/legacy-pages.css |  | Entry 15 narrowed by 94-23: the bare div reset, the .container reset and the Quest Log exception are gone (no Quest Log regression in the sweeps). Only modern-card.css's '.toast { background-color: var(--bs-toast-bg) }' restatement remains; delete it with modern-card.css in 94-24, then close entry 15. Also for 94-24: nothing colours .alert-heading any more, so the dark-panel alert (entry 17) may now pass; confirm visually at the operator review. mobile.css keeps 'h1-h6 { font-weight: bold }' as a stopgap until the heading scale (entry 11) lands. | fixed |  | 2026-11-06T16:16:26.365Z | 2026-11-09T16:39:10.344Z |
| 27 | 94 | deviation | QuestBoard.Service/wwwroot/js/site.js |  | Scope proof (94-26) differs from the plan's allowed set: site.js gained a 13-line offcanvas aria-expanded sync (94-22; no date handling touched), and Views/Shared/_Calendar.cshtml and _LinkedDayEntries.cshtml had Razor comment-only edits (94-24) removing references to the retired card rule; nothing renders differently. Emails, Domain, Repository and HtmlHelperExtensions are unchanged against the baseline. | waived | Accepted, documented deviation: verified at the phase 95 close-out that the 94-24 edits to _Calendar.cshtml and _LinkedDayEntries.cshtml are Razor comment rewrites only (git show shows no markup change) and the site.js addition is the aria-expanded sync, which is now pinned by a guard; nothing renders differently. | 2026-11-09T17:27:24.448Z | 2026-11-11T14:55:00.000Z |
| 28 | 94 | deviation | QuestBoard.Service/wwwroot/css/legacy-pages.css |  | Code review WR-01: unlayered !important page rules that target Bootstrap colour utilities (e.g. legacy-pages.css:150-153 .item-name.text-light, quests.mobile.css:26-29, account.mobile.css:48-50, dm-manage.mobile.css:45-48, ~100 more) now lose to Bootstrap's layered !important utilities and are dead; elements take the token/--bs-* colour. The rendered result was swept and operator-reviewed at 94-24. Each area phase (95-100) deletes the dead overrides in its own sheets; the guard comment at UiFoundationLayerGuardTests.cs:229-231 states the opposite premise and must be corrected (first area phase to touch the guard). | open | Quests area done: the quests, Quest Log and Move sheets carry no important flag (the layer guard enforces it), and the guard comment is corrected. Still open for the sheets other phases own, 356 important-flagged declarations at the phase 95 close-out (shop.css 70, calendar.css 52, legacy-pages.css 49, then the contact, shop, platform, account, characters, dm-profile, players, admin and events phone and desktop sheets): the dead overrides of Bootstrap colour utilities go with each area phase's rewrite of its sheet (96-100). Also stale there: the comments in events-overview.css that describe base card rules that no longer exist (phase 97). Shop closure at the phase 99 close-out: shop.css (70 important-flagged declarations at the phase 95 close-out) is deleted, legacy-pages.css (49) is trimmed to one rule with no flag, and the three layered shop sheets (shop-pages.css, shop-pages.mobile.css, shop-form.css) carry none; the phase counts read important 152 to 0, hex 189 to 0, rgb 209 to 0, style attributes 15 to 0, inline scripts 9 to 0, handlers 40 to 0 and endless animation declarations 16 to 0 across the eleven shop views and the shop sheets (counts-after.json), pinned by the shop conversion guards. This entry stays open for the sheets other phases own (the admin area sheets of phase 100 and any not closed at an earlier area close-out). | 2026-11-09T17:42:45.466Z |  |
| 29 | 94 | deviation | QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs |  | Code review WR-02 + info: the planning-reference guard scans only foundation CSS, layouts and ui-guidelines with phase-94/D-01..24 patterns and skips missing files; several guards pass silently when a file is missing (ExistingCssFiles, app.css lib check), the 16px check matches anywhere in base.css, Platform layout test matches bare substrings. Also stale comments naming the deleted card sheet (contacts.css:283, markdown-editor.css:17-30, quests.css:669,909), no guard for the site.js offcanvas sync, uncommitted fa-v4compatibility fonts referenced by all.min.css, unused tokens. Details in 94-REVIEW.md; small test-hardening follow-up. | fixed | Hardened at the phase 95 close-out (test(95): harden the foundation guards): listed stylesheets and app.css fail when missing; the planning-reference scan uses general patterns over every stylesheet, script and view; the body size is pinned to the body rule; the Platform layout stylesheets are matched as link tags; a guard pins the site.js offcanvas aria-expanded sync; a guard pins the committed Font Awesome woff2 files; stale card-sheet comments gone (quests.css and markdown-editor.css were rewritten in phase 95, contacts.css corrected). Left by judgement: the fa-v4compatibility and ttf font files stay uncommitted (no markup uses that family, the guard documents it), the unused tokens stay for the area phases, and the events-overview.css comments go with that sheet (see entry 28). | 2026-11-09T17:42:45.567Z | 2026-11-11T14:55:00.000Z |
| 30 | 95 | unmet-truth | QuestBoard.Service/wwwroot/css/quests.css |  | Poster p5 worst-glyph contrast measures 2.28 at the 304px card (320 window), under its 3.10 poster-glyph floor; operator decision needed (no zone, halo or tuning applied) | waived | User-decided (options c + a): accepted as part of the Gate 1 item 2 heavier-ink exception, held to an explicit Poster5 floor for the 320px window only (2.03 worst glyph / 1.92 darkest pixel, from today's 2.28 / 2.17 minus 0.25); the 3.10 floor still holds at every wider card. Recorded in ~/qb-ui-review/phase-95/contrast-exceptions.json | 2026-11-11T10:41:29.983Z | 2026-11-11T11:27:32.000Z |
| 31 | 95 | deviation | QuestBoard.Service/Controllers/Characters/CharactersController.cs |  | Gate 2 follow-up for the characters phase: a character without an uploaded picture makes Quest Details, Quest Manage and similar pages request /Characters/GetCroppedPicture/{id}, which answers 404 and logs a console error (audit A-quests-017, S3; also present before Phase 95). Accepted at Gate 2 for this release; fix in the controller (placeholder image or 204). | fixed | Fixed in 98-05, in the views, not the controller: the quest queries now report whether each signup character has a picture and the shared avatar partial (_CharacterAvatar) renders the placeholder without a request on Quest Details, Quest Manage and Quest Log Details; the sweep shows the GetCroppedPicture 404 and console error present BEFORE gone AFTER on all three pages, and rendered tests prove the placeholder and the absent URL per page. The controller is unchanged and still answers 404 for a missing picture. The area's own Characters views (Index and its phone twin, Edit and its phone twin, the dead edit branch of Create, and Details) already build their picture URL only behind the repository's has-picture flag, and no Characters view carries an error handler; they are pinned per view by render facts and the CharacterPictureViews guard in the Characters details, forms and list slices (98-11, 98-17, 98-18). | 2026-11-11T13:48:48.598Z | 2026-11-13T23:49:39.397Z |
| 32 | 95 | unrun-verify | .planning/phases/95-quests-and-quest-log-ui-conversion/95-18-PLAN.md |  | Phone UAT line from Gate 2, part of the /gsd-verify-work 95 phone UAT: on a phone, open a quest with Rewards on Manage and expand the Rewards disclosure (no review fixture has Rewards, so no sweep ever opened it); confirm it expands, announces its state and keeps 44px targets. | open | Part of the /gsd-verify-work 95 phone UAT: needs a person on a phone, and no review fixture carries Rewards so no sweep has opened the disclosure. Reviewed at the phase 95 close-out and left open for that UAT. | 2026-11-11T13:48:52.467Z |  |
| 33 | 99 | unmet-truth | QuestBoard.Service/Views/Shop/Details.cshtml |  | No shop form opts in to the site.js submit lock (data-disable-on-submit), at the baseline or now: with the POST held back the Purchase, Save Changes and other primary buttons stay enabled, so a double click can post twice and the in-flight disabled look the UI considerations name does not exist. Gate 2 decision decision-99-no-submit-lock; one attribute per form in a follow-up. | waived | Accepted by the operator at the phase 99 Gate 2 review (2026-11-17, d1:accept, decision decision-99-no-submit-lock): the shop forms keep the baseline behaviour with no submit lock for this release. Still a candidate follow-up: opt each shop form in with data-disable-on-submit (one attribute per form) plus a test. | 2026-11-17T14:52:57.702Z | 2026-11-17T16:43:45.484Z |
| 34 | 103 | unmet-truth | QuestBoard.Service/Views/Shared/ErrorPage.cshtml |  | The Go back that error-actions.js reveals has no href, so it is not reachable with Tab (WCAG 2.1.1, accessibility bar A-2); found by the 103-17 closing sweep, both layouts, every variant reached without a same-site Referer | fixed |  | 2026-12-03T13:36:00.795Z | 2026-12-03T15:18:57.879Z |

````json
[
  {
    "id": 1,
    "kind": "deviation",
    "phase": "84",
    "file": ".planning/ROADMAP.md",
    "line": null,
    "description": "84-01 Task 2 ROADMAP.md edits (Requirements line + 16 Coverage rows) computed and verified but not committed - worktree harness blocks commits touching ROADMAP.md; orchestrator must apply after wave merge (see 84-01-SUMMARY.md)",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-09-17T20:23:58.316Z",
    "resolved_at": "2026-09-18T07:10:44.090Z"
  },
  {
    "id": 2,
    "kind": "deviation",
    "phase": "84",
    "file": "QuestBoard.Service/Controllers/Admin/AccountController.cs",
    "line": null,
    "description": "Task 3 acceptance criterion 'grep -cE Request.Scheme|Request.Host outputs 0' is unsatisfiable without touching two pre-existing, unrelated Url.Action(..., Request.Scheme) call sites in ForgotPassword/Edit (email callback URLs) - out of this plan's scope, left as-is",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-09-18T09:38:07.149Z",
    "resolved_at": null
  },
  {
    "id": 3,
    "kind": "unrun-verify",
    "phase": "84",
    "file": ".planning/phases/84-calendar-feed-foundation-and-event-subscription/84-08-PLAN.md",
    "line": null,
    "description": "Task 3's real-device checkpoint (real phone subscribing via iOS Calendar/Google Calendar/Outlook, calendar naming, refresh latency, stale-entry check, camera QR scan) was deferred to deployment by operator decision, not run or approved -- server-side coverage and an external RFC 5545 validator pass do not substitute for it.",
    "status": "open",
    "reason": "Needs a person with a real phone and a calendar client (iOS Calendar, Google Calendar, Outlook, camera QR scan); nothing automated can stand in. Reviewed at the phase 95 close-out and left open for the deployment check.",
    "recorded_at": "2026-09-18T13:02:54.169Z",
    "resolved_at": null
  },
  {
    "id": 4,
    "kind": "deviation",
    "phase": "84",
    "file": ".planning/ROADMAP.md",
    "line": null,
    "description": "84-08 Task 4 acceptance criterion 'grep -c ^**Plans**: 8/8 plans complete$ outputs 1' is unsatisfiable as literally written -- two other completed phases in ROADMAP.md already carry the identical string; Phase 84's own Plans line was correctly set to 8/8 plans complete, verified by content not by the raw whole-file count",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-09-18T13:03:05.007Z",
    "resolved_at": "2026-11-09T17:27:24.150Z"
  },
  {
    "id": 5,
    "kind": "unrun-verify",
    "phase": "85",
    "file": ".planning/phases/85-one-shot-quests-in-the-calendar-feed/85-VALIDATION.md",
    "line": null,
    "description": "Relational SQL translation of the one-shot-quest predicate (seat-or-Dungeon-Master disjunction + board-type narrowing) has no automated relational coverage -- the third consecutive phase to defer this gap. Every integration fact runs on the EF Core InMemory provider. UPDATE 2026-09-18: the compensating manual check WAS performed against real SQL Server 2022 on the real dev dataset -- the predicate translated and executed relationally, no client-side-evaluation exception, and the served quest-id set matched an independently written SQL query exactly; evidence in 85-VALIDATION.md 'Manual verification performed'. This stays OPEN because the deferred item is relational test INFRASTRUCTURE (a SQL Server test fixture CI can run), not a single hand-run observation of one query shape.",
    "status": "open",
    "reason": "Reviewed at the phase 95 close-out. Half of the infrastructure exists: MigratorSqlServer (QuestBoard.IntegrationTests/Migrator) takes a server from QUESTBOARD_MIGRATOR_TEST_CONNECTION and fails instead of skipping when QUESTBOARD_MIGRATOR_TEST_REQUIRED=1, and the 11 tests in MigrationRunnerSqlServerTests skip without it; CI (.github/workflows/dotnet.yml) runs an mssql service container but only with --filter FullyQualifiedName~Migrator. Nothing runs the one-shot predicate relationally. Closing it takes a SQL-backed test class (in the Migrator namespace, or with the CI filter widened) that calls RequireServerConnectionString, builds a throwaway database from the migrations, seeds one-shot quests across the seat, Dungeon Master and board-type cases, and asserts the served quest-id set from the feed query; it needs a SQL Server, which is not provisioned here.",
    "recorded_at": "2026-09-18T17:11:30.295Z",
    "resolved_at": null
  },
  {
    "id": 6,
    "kind": "deviation",
    "phase": "85",
    "file": "QuestBoard.IntegrationTests/Tests/CalendarSubscriptionStaticGuardTests.cs",
    "line": null,
    "description": "NoPlanningOrTrackingReference_ReachedTheSourceTree fails on Linux dev environments: its ResolveRepoFile helper's existence-based repo-root walk stops early because the Linux apphost binary (bare name QuestBoard.Service, no extension) collides with the project-folder name it is looking for. Predates this phase (Phase 84, commit 78aa5286); this plan's Task 1 was explicitly instructed to leave the planning-reference guard exactly as it is, so it was not fixed here. Causes 'dotnet test' to exit 1 for the whole solution on Linux even though every fact this phase added passes individually. See deferred-items.md item 1.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-09-18T17:11:39.383Z",
    "resolved_at": "2026-09-18T18:46:48.793Z"
  },
  {
    "id": 7,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/lib/cinzel/cinzel-latin-wght.woff2",
    "line": null,
    "description": "94-11 Task 2 zero-difference gate printed FAIL: all 7 desktop gate pages 0 px, all 7 mobile pages 4.5k-9.5k px confined to the Cinzel brand/heading edges. Google Fonts serves an Android UA a differently hinted build of the same Cinzel than a desktop UA; the self-hosted files are the desktop-UA build. Orchestrator reviewed the overlay at 3x: identical glyph shapes and weight, edge anti-aliasing plus a sub-pixel advance shift only, brand box unchanged 198x46 CSS px - judged not visible and accepted. Strict-zero alternative (both builds, selected by @media (hover:none) and (pointer:coarse), +~40 KB) not taken. Revisit only if the user objects; commit 0a5604ac.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T14:12:21.045Z",
    "resolved_at": "2026-11-09T17:27:24.251Z"
  },
  {
    "id": 8,
    "kind": "deviation",
    "phase": "94",
    "file": "~/qb-ui-review/phase-94/tools/probes.mjs (scratch)",
    "line": null,
    "description": "94-16 found the shared contrast probe flattens a multi-layer glass background and orders the colour above its own image, giving 134 false failures on Direction A through audit-shoot --probes. 94-16 used a corrected package-local copy (mockups/package/probe-lib.mjs). The wave-3 area audits scored legacy glass with the shared probe, so any S1/S2 contrast finding measured on a multi-layer glass background may be a false positive; re-check those before an area phase acts on them.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T15:35:45.120Z",
    "resolved_at": "2026-11-09T17:27:24.350Z"
  },
  {
    "id": 9,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/Views/Calendar/Index.cshtml",
    "line": null,
    "description": "Calendar month view (Events area phase): operator-accepted trade-off of the fit-without-scrolling requirement - compact entry rows and the '+N more' button are 20px tall, under the 24px WCAG 2.5.8 target-size minimum; titles truncate at about 13-16 characters (full title in the hover/focus card); footer sits below the fold. Meeting 2.5.8 would cost one visible entry per day cell. Recorded in the UI-SPEC G1 sign-off record (G1-O3).",
    "status": "waived",
    "reason": "Operator decision 2026-11-01: fitting the whole month on one screen takes priority over the 24px target size; accepted after trying the calendar-fit mockup",
    "recorded_at": "2026-11-01T17:34:27.324Z",
    "resolved_at": "2026-11-01T17:34:27.469Z"
  },
  {
    "id": 10,
    "kind": "unmet-truth",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/tokens.css",
    "line": null,
    "description": "Signed-off status text colours (success, danger, warning, info) measure 4.23-4.31:1 on HOVERED glass at B-max (~4.46 at B-99), under 4.5:1; the G1 sign-off never scored status text on the hover surface. 94-18 kept the signed-off values and the token-contrast guard lists these four pairs as an explicit, reasoned exclusion. Resolve in the component layer (94-20): prefer easing the hover glass tint so status text reaches 4.5:1 without changing the signed-off status colours; otherwise lighten the status text tokens minimally (e.g. success ~#8ce4b0 = 4.62) and re-score. Then remove the guard exclusion.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T17:43:22.717Z",
    "resolved_at": "2026-11-01T19:59:39.260Z"
  },
  {
    "id": 11,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/base.css",
    "line": null,
    "description": "Heading and strong type scale (h1 display step, h2-h3 heading step, h4-h6 body step at 600) written in 94-19 as commit 21c68026, then reverted by the orchestrator (14bc9dcb): at the scale's sizes the cream headings on today's unscrimmed legacy glass count as normal text and measure 3.91-4.34:1, so the commit added 132 new readability failures and shrank page titles 32px->20px on every page. Re-land in 94-24 by cherry-picking 21c68026 once modern-card.css is retired and the scrimmed card surface is live, inside that plan's full readability sweep against BEFORE.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T18:59:59.308Z",
    "resolved_at": "2026-11-09T16:39:09.827Z"
  },
  {
    "id": 12,
    "kind": "unmet-truth",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/components.css",
    "line": null,
    "description": "After 94-19's re-theme, ten failures already present in BEFORE measure lower (e.g. phone form required asterisks 4.34->3.36, Quest/Manage success text 4.34->3.3): the light status-text tokens now reach Bootstrap but were designed for the scrimmed surface, which legacy glass does not have yet. Not new failures, so the comparison passes; resolve when the scrimmed card surface goes live (94-20 component layer, then 94-24 retiring modern-card.css) and confirm in 94-24's sweep against BEFORE.",
    "status": "fixed",
    "reason": "Re-checked at the phase 95 close-out. Fixed in the quests area: 0 contrast failures on every Quests, Quest Log and Move page in the phase 95 final sweep (phone required asterisks 3.36 -> 10.05, Quest/Manage success text now passes). Still failing on pages other phases own (final sweep, light status text and muted text on legacy glass): Characters create/details and DM profile/edit profile (phase 98), Contacts details (98), Shop create/details (99), Events create/details and Calendar/agenda (97; the calendar day header also shows on Quest Details, 3.76), the group picker (96), Admin quests phone (100). Each area phase clears its own pages when it retires the legacy glass rules; confirm against its sweep. Closed at the phase 98 close-out: the required marker on the Characters and Contacts forms measures 5.65:1 or better over the lightest painted pixel under the phone User-Agent (char-create 5.71, char-edit 5.90, char-edit-nopic 5.65, contact-create 5.88, contact-edit 5.78, contact-edit-nocat 5.95, error and no-category variants alike) and 6.57:1 or better on desktop; Characters details, Dungeon Master profile and edit profile and Contacts details have zero in-main contrast failures in the phase 98 final sweep. Closed for the Shop at the phase 99 close-out (final sweep after/final, readability-compare against BEFORE: 129 rows compared, 0 failing, 0 residual contrast): the required marker on Shop Create and Edit measures 9.5:1 or better over the lightest painted pixel under the desktop User-Agent (mgmt-create 9.50, mgmt-edit-published 9.50) and 9.3:1 or better under the phone User-Agent (mgmt-create 9.41, mgmt-edit-published 9.30), against 3.63 desktop and 3.36 phone in BEFORE; the Shop index, details, dialog, management and form pages have zero in-main contrast failures on every row and both layouts.",
    "recorded_at": "2026-11-01T18:59:59.408Z",
    "resolved_at": "2026-11-14T13:12:01.327Z"
  },
  {
    "id": 13,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/modern-card.css",
    "line": null,
    "description": "modern-card.css:165 keeps an !important blue box-shadow on .modern-card .form-control:focus that beats the base layer's two-tone focus ring's gold inner band on card form inputs (the dark outer stroke still draws, so focus stays visible). Retire with modern-card.css in 94-24 and re-check the ring on a card input.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T18:59:59.509Z",
    "resolved_at": "2026-11-09T16:39:09.931Z"
  },
  {
    "id": 14,
    "kind": "deviation",
    "phase": "94",
    "file": "~/qb-ui-review/phase-94/tools/readability-compare.py",
    "line": null,
    "description": "Shared readability-compare keyed a contrast failure with no text sample (icon, glyph) by font size AND colour, so an element that already failed and only changed colour read as new (7 false rows on 94-19's layering). The orchestrator re-keyed it by size only (backup readability-compare.py.pre-94-19); bump, layering and base-layer pairs all PASS with it. Distinct from entry 8 (probe flattening multi-layer glass).",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T18:59:59.611Z",
    "resolved_at": "2026-11-01T19:00:03.201Z"
  },
  {
    "id": 15,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/site.css",
    "line": null,
    "description": "site.css's bare 'div { background: transparent; }' outranks every layered background on a div on the desktop layouts (Bootstrap alert, modal-content, card, toast). 94-20 restated '.toast { background-color: var(--bs-toast-bg) }' in modern-card.css as a stopgap. 94-23 already deletes the div rule (check the Quest Log exception right below it); the toast restatement goes with modern-card.css in 94-24.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T19:59:39.366Z",
    "resolved_at": "2026-11-09T16:39:10.036Z"
  },
  {
    "id": 16,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/components.css",
    "line": null,
    "description": "The phone 20px page-title step on .modern-card-header ('.mobile-layout .modern-card-header :is(h1, h2) { font-size: var(--qb-text-lg) }') was held back in 94-20: on unscrimmed legacy glass it produced 5 new failures at 3.91 (same cause as entry 11). Re-land in 94-24 together with the heading scale (entry 11). The desktop 28px card title stays (large text, no regression).",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T19:59:39.478Z",
    "resolved_at": "2026-11-09T16:39:10.142Z"
  },
  {
    "id": 17,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/components.css",
    "line": null,
    "description": "Alerts ship as a parchment panel with ink text and a status stripe rather than Direction A's dark overlay panel: the unlayered legacy heading colour rules paint alert headings dark (a dark h6.alert-heading measured 1.15:1 on the dark panel). The dark alert can return once 94-23 retires the global heading colour rules; revisit in 94-24's operator review.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T19:59:39.612Z",
    "resolved_at": "2026-11-09T16:39:10.241Z"
  },
  {
    "id": 18,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/components.css",
    "line": null,
    "description": "On paper surfaces (tables, alerts, list rows) a status colour used as TEXT now renders as ink: the status fills measure 4.24-4.32:1 on parchment (amber 1.68:1) and the light text variants are made for glass, so the icon and the word carry the status there. Guard ComponentsCss_MapsBootstrapVariablesPerSurface updated to match.",
    "status": "waived",
    "reason": "Accepted by the operator at the 94-24 review (2026-11-09)",
    "recorded_at": "2026-11-01T19:59:39.713Z",
    "resolved_at": "2026-11-09T16:39:10.441Z"
  },
  {
    "id": 19,
    "kind": "deviation",
    "phase": "94",
    "file": "~/qb-ui-review/phase-94/tools/readability-compare.py",
    "line": null,
    "description": "After 94-20, the shared comparison still flagged 10 pre-existing failures whose only change was font size (badges 12->14px, form labels 16->14px; identical ratios). The orchestrator re-keyed sample-less failures by selector and bar only (multiset, so a real new failure on the same selector still raises the count). All pairs so far (bump, layering, base, p20-after, p20-final) PASS.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T19:59:39.818Z",
    "resolved_at": "2026-11-01T19:59:43.664Z"
  },
  {
    "id": 20,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/site.css",
    "line": null,
    "description": "Widens entry 15: besides the bare div rule, site.css's unlayered 'ul, ol, li { background: none }' and 'p, li, span, small { color; text-shadow }' rules also beat the layered shell. 94-21 routed menu fills through --qb-menu-fill painted by one small unlayered '.chrome .navbar-collapse, .chrome .dropdown-menu' rule in site.css, and changed the footer text, GroupPicker brand and Platform user name from span to div. 94-23 must retire the ul/ol/li background reset and the p/li/span/small colour rule with the div rule, and delete that restatement rule in the same change.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T20:55:12.633Z",
    "resolved_at": "2026-11-06T16:16:26.157Z"
  },
  {
    "id": 21,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/Views/Shared/_Layout.cshtml",
    "line": null,
    "description": "Main desktop navbar collapses below 1200px (navbar-expand-xl, was lg) with a compact link step from 1200 to 1399px: the fullest menu needs about 1326px in one row, and the legacy bar wrapped to 77px at 1200 and 101px at 992, covering content. Windows 992-1199px wide now get the hamburger menu. Also removed text-danger from the Admin and Dungeon Master toggles (it already computed parchment and its important colour blocked the gold hover). Surface in 94-24's operator review.",
    "status": "waived",
    "reason": "Accepted by the operator at the 94-24 review (2026-11-09)",
    "recorded_at": "2026-11-01T20:55:12.732Z",
    "resolved_at": "2026-11-09T16:39:10.544Z"
  },
  {
    "id": 22,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/tokens.css",
    "line": null,
    "description": "Board image is now '--qb-board-image: var(--qb-board-photo, none)' with shell.css setting ':root { --qb-board-photo: url(notice-board-1600.webp) }' (tokens.css edited, not on 94-21's list) so a Shop theme on <html> is not overridden by a body-level value. 94-22 must set the 900px phone photo through --qb-board-photo on :root, not 'body { --qb-board-image }'. base.css also makes the body fill transparent (Bootstrap's white body had hidden the backdrop), so phone pages already show the board via mobile.css's own 3 MB JPEG until 94-22 replaces it.",
    "status": "fixed",
    "reason": "Verified at the phase 95 close-out: shell.mobile.css sets '--qb-board-photo: url(../images/notice-board-900.webp)' on :root, tokens.css reads it through --qb-board-image, mobile.css is 316 bytes with no backdrop or JPEG, and UiFoundationMobileShellGuardTests pins all three. Shop closure at the phase 99 close-out: every Shop view sets the shop theme and both layouts emit it as data-theme on the html element, not the body (ShopConversionGuardTests ThemeSeam_BothLayoutsEmitTheThemeOnHtmlNotBody; render facts ShopDetails_BothLayouts_CarryTheShopThemeOnHtmlNotBody and ShopIndex_Desktop_CarriesTheShopThemeOnHtmlNotBody). The theme replaces the whole board image token with the navy gradient, while the board photo stays behind its own token (--qb-board-photo, read through --qb-board-image), so no body-level value overrides it on the desktop or phone shop pages.",
    "recorded_at": "2026-11-01T20:55:12.835Z",
    "resolved_at": "2026-11-11T14:55:00.000Z"
  },
  {
    "id": 23,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/mobile.css",
    "line": null,
    "description": "Phone side of entries 15/20: the phone layouts never load site.css, so only mobile.css's unlayered h1-h6 colour rule beats the layered shell there. 94-22 worked around it by changing the offcanvas title from h5 to div.h5 on both phone layouts (no restatement rule added). 94-23 retires that mobile.css heading rule; the div.h5 may then stay or return to h5.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-01T21:28:16.779Z",
    "resolved_at": "2026-11-06T16:16:26.261Z"
  },
  {
    "id": 24,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/quests.mobile.css",
    "line": null,
    "description": "Page-owned links under the 44px phone target (the shell's 44px rule covers controls only): /quests has 6 a.row-nav-link quest titles at 27px (quests.mobile.css); /Platform/Users has 43 a.email-link links at 22px. Left to the Quests and Platform area phases; include in the G2 cut's per-area findings.",
    "status": "waived",
    "reason": "Accepted by the operator at the 94-24 review (2026-11-09)",
    "recorded_at": "2026-11-01T21:28:16.878Z",
    "resolved_at": "2026-11-09T16:39:10.642Z"
  },
  {
    "id": 25,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/Views/Shared/_Layout.Mobile.cshtml",
    "line": null,
    "description": "Phone shell structure: the top bar is a div inside <header> (not a nav), so each phone layout has exactly one named nav (the offcanvas body); <main> gained flex-grow-1 because the important mt-auto utility beat the footer clearance; site.js gained 13 lines keeping aria-expanded on offcanvas togglers in step (Bootstrap never updates it on the opening button). The 900px backdrop is upscaled about 1.4x on tall phones and looks slightly soft; surface in 94-24's operator review.",
    "status": "waived",
    "reason": "Accepted by the operator at the 94-24 review (2026-11-09)",
    "recorded_at": "2026-11-01T21:28:16.980Z",
    "resolved_at": "2026-11-09T16:39:10.744Z"
  },
  {
    "id": 26,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/legacy-pages.css",
    "line": null,
    "description": "Entry 15 narrowed by 94-23: the bare div reset, the .container reset and the Quest Log exception are gone (no Quest Log regression in the sweeps). Only modern-card.css's '.toast { background-color: var(--bs-toast-bg) }' restatement remains; delete it with modern-card.css in 94-24, then close entry 15. Also for 94-24: nothing colours .alert-heading any more, so the dark-panel alert (entry 17) may now pass; confirm visually at the operator review. mobile.css keeps 'h1-h6 { font-weight: bold }' as a stopgap until the heading scale (entry 11) lands.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-06T16:16:26.365Z",
    "resolved_at": "2026-11-09T16:39:10.344Z"
  },
  {
    "id": 27,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/js/site.js",
    "line": null,
    "description": "Scope proof (94-26) differs from the plan's allowed set: site.js gained a 13-line offcanvas aria-expanded sync (94-22; no date handling touched), and Views/Shared/_Calendar.cshtml and _LinkedDayEntries.cshtml had Razor comment-only edits (94-24) removing references to the retired card rule; nothing renders differently. Emails, Domain, Repository and HtmlHelperExtensions are unchanged against the baseline.",
    "status": "waived",
    "reason": "Accepted, documented deviation: verified at the phase 95 close-out that the 94-24 edits to _Calendar.cshtml and _LinkedDayEntries.cshtml are Razor comment rewrites only (git show shows no markup change) and the site.js addition is the aria-expanded sync, which is now pinned by a guard; nothing renders differently.",
    "recorded_at": "2026-11-09T17:27:24.448Z",
    "resolved_at": "2026-11-11T14:55:00.000Z"
  },
  {
    "id": 28,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.Service/wwwroot/css/legacy-pages.css",
    "line": null,
    "description": "Code review WR-01: unlayered !important page rules that target Bootstrap colour utilities (e.g. legacy-pages.css:150-153 .item-name.text-light, quests.mobile.css:26-29, account.mobile.css:48-50, dm-manage.mobile.css:45-48, ~100 more) now lose to Bootstrap's layered !important utilities and are dead; elements take the token/--bs-* colour. The rendered result was swept and operator-reviewed at 94-24. Each area phase (95-100) deletes the dead overrides in its own sheets; the guard comment at UiFoundationLayerGuardTests.cs:229-231 states the opposite premise and must be corrected (first area phase to touch the guard).",
    "status": "open",
    "reason": "Quests area done: the quests, Quest Log and Move sheets carry no important flag (the layer guard enforces it), and the guard comment is corrected. Still open for the sheets other phases own, 356 important-flagged declarations at the phase 95 close-out (shop.css 70, calendar.css 52, legacy-pages.css 49, then the contact, shop, platform, account, characters, dm-profile, players, admin and events phone and desktop sheets): the dead overrides of Bootstrap colour utilities go with each area phase's rewrite of its sheet (96-100). Also stale there: the comments in events-overview.css that describe base card rules that no longer exist (phase 97). Shop closure at the phase 99 close-out: shop.css (70 important-flagged declarations at the phase 95 close-out) is deleted, legacy-pages.css (49) is trimmed to one rule with no flag, and the three layered shop sheets (shop-pages.css, shop-pages.mobile.css, shop-form.css) carry none; the phase counts read important 152 to 0, hex 189 to 0, rgb 209 to 0, style attributes 15 to 0, inline scripts 9 to 0, handlers 40 to 0 and endless animation declarations 16 to 0 across the eleven shop views and the shop sheets (counts-after.json), pinned by the shop conversion guards. This entry stays open for the sheets other phases own (the admin area sheets of phase 100 and any not closed at an earlier area close-out).",
    "recorded_at": "2026-11-09T17:42:45.466Z",
    "resolved_at": null
  },
  {
    "id": 29,
    "kind": "deviation",
    "phase": "94",
    "file": "QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs",
    "line": null,
    "description": "Code review WR-02 + info: the planning-reference guard scans only foundation CSS, layouts and ui-guidelines with phase-94/D-01..24 patterns and skips missing files; several guards pass silently when a file is missing (ExistingCssFiles, app.css lib check), the 16px check matches anywhere in base.css, Platform layout test matches bare substrings. Also stale comments naming the deleted card sheet (contacts.css:283, markdown-editor.css:17-30, quests.css:669,909), no guard for the site.js offcanvas sync, uncommitted fa-v4compatibility fonts referenced by all.min.css, unused tokens. Details in 94-REVIEW.md; small test-hardening follow-up.",
    "status": "fixed",
    "reason": "Hardened at the phase 95 close-out (test(95): harden the foundation guards): listed stylesheets and app.css fail when missing; the planning-reference scan uses general patterns over every stylesheet, script and view; the body size is pinned to the body rule; the Platform layout stylesheets are matched as link tags; a guard pins the site.js offcanvas aria-expanded sync; a guard pins the committed Font Awesome woff2 files; stale card-sheet comments gone (quests.css and markdown-editor.css were rewritten in phase 95, contacts.css corrected). Left by judgement: the fa-v4compatibility and ttf font files stay uncommitted (no markup uses that family, the guard documents it), the unused tokens stay for the area phases, and the events-overview.css comments go with that sheet (see entry 28).",
    "recorded_at": "2026-11-09T17:42:45.567Z",
    "resolved_at": "2026-11-11T14:55:00.000Z"
  },
  {
    "id": 30,
    "kind": "unmet-truth",
    "phase": "95",
    "file": "QuestBoard.Service/wwwroot/css/quests.css",
    "line": null,
    "description": "Poster p5 worst-glyph contrast measures 2.28 at the 304px card (320 window), under its 3.10 poster-glyph floor; operator decision needed (no zone, halo or tuning applied)",
    "status": "waived",
    "reason": "User-decided (options c + a): accepted as part of the Gate 1 item 2 heavier-ink exception, held to an explicit Poster5 floor for the 320px window only (2.03 worst glyph / 1.92 darkest pixel, from today's 2.28 / 2.17 minus 0.25); the 3.10 floor still holds at every wider card. Recorded in ~/qb-ui-review/phase-95/contrast-exceptions.json",
    "recorded_at": "2026-11-11T10:41:29.983Z",
    "resolved_at": "2026-11-11T11:27:32.000Z"
  },
  {
    "id": 31,
    "kind": "deviation",
    "phase": "95",
    "file": "QuestBoard.Service/Controllers/Characters/CharactersController.cs",
    "line": null,
    "description": "Gate 2 follow-up for the characters phase: a character without an uploaded picture makes Quest Details, Quest Manage and similar pages request /Characters/GetCroppedPicture/{id}, which answers 404 and logs a console error (audit A-quests-017, S3; also present before Phase 95). Accepted at Gate 2 for this release; fix in the controller (placeholder image or 204).",
    "status": "fixed",
    "reason": "Fixed in 98-05, in the views, not the controller: the quest queries now report whether each signup character has a picture and the shared avatar partial (_CharacterAvatar) renders the placeholder without a request on Quest Details, Quest Manage and Quest Log Details; the sweep shows the GetCroppedPicture 404 and console error present BEFORE gone AFTER on all three pages, and rendered tests prove the placeholder and the absent URL per page. The controller is unchanged and still answers 404 for a missing picture. The area's own Characters views (Index and its phone twin, Edit and its phone twin, the dead edit branch of Create, and Details) already build their picture URL only behind the repository's has-picture flag, and no Characters view carries an error handler; they are pinned per view by render facts and the CharacterPictureViews guard in the Characters details, forms and list slices (98-11, 98-17, 98-18).",
    "recorded_at": "2026-11-11T13:48:48.598Z",
    "resolved_at": "2026-11-13T23:49:39.397Z"
  },
  {
    "id": 32,
    "kind": "unrun-verify",
    "phase": "95",
    "file": ".planning/phases/95-quests-and-quest-log-ui-conversion/95-18-PLAN.md",
    "line": null,
    "description": "Phone UAT line from Gate 2, part of the /gsd-verify-work 95 phone UAT: on a phone, open a quest with Rewards on Manage and expand the Rewards disclosure (no review fixture has Rewards, so no sweep ever opened it); confirm it expands, announces its state and keeps 44px targets.",
    "status": "open",
    "reason": "Part of the /gsd-verify-work 95 phone UAT: needs a person on a phone, and no review fixture carries Rewards so no sweep has opened the disclosure. Reviewed at the phase 95 close-out and left open for that UAT.",
    "recorded_at": "2026-11-11T13:48:52.467Z",
    "resolved_at": null
  },
  {
    "id": 33,
    "kind": "unmet-truth",
    "phase": "99",
    "file": "QuestBoard.Service/Views/Shop/Details.cshtml",
    "line": null,
    "description": "No shop form opts in to the site.js submit lock (data-disable-on-submit), at the baseline or now: with the POST held back the Purchase, Save Changes and other primary buttons stay enabled, so a double click can post twice and the in-flight disabled look the UI considerations name does not exist. Gate 2 decision decision-99-no-submit-lock; one attribute per form in a follow-up.",
    "status": "waived",
    "reason": "Accepted by the operator at the phase 99 Gate 2 review (2026-11-17, d1:accept, decision decision-99-no-submit-lock): the shop forms keep the baseline behaviour with no submit lock for this release. Still a candidate follow-up: opt each shop form in with data-disable-on-submit (one attribute per form) plus a test.",
    "recorded_at": "2026-11-17T14:52:57.702Z",
    "resolved_at": "2026-11-17T16:43:45.484Z"
  },
  {
    "id": 34,
    "kind": "unmet-truth",
    "phase": "103",
    "file": "QuestBoard.Service/Views/Shared/ErrorPage.cshtml",
    "line": null,
    "description": "The Go back that error-actions.js reveals has no href, so it is not reachable with Tab (WCAG 2.1.1, accessibility bar A-2); found by the 103-17 closing sweep, both layouts, every variant reached without a same-site Referer",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-12-03T13:36:00.795Z",
    "resolved_at": "2026-12-03T15:18:57.879Z"
  }
]
````
