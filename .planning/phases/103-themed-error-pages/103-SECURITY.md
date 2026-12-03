---
phase: 103
slug: themed-error-pages
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: 2026-12-03
---

# Phase 103 — Security

> Per-phase security contract for the themed error pages and the cross-board deep-link leak closure: threat register, accepted risks and audit trail.
> Built from the `<threat_model>` blocks of plans 103-01 to 103-18 and verified by the gsd-security-auditor on 2026-12-03 at HEAD `ce66e6e1` (baseline `d9e581b8`). All 66 threats are closed (63 mitigated, 3 accepted), so `threats_open` is 0. Paths: `S` = `QuestBoard.Service`, `Q` = `~/qb-ui-review/phase-103` (local only), `P` = this phase directory.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| browser -> error endpoint | any client may request `/Error/{code}` directly with any verb and headers | status code (int, clamped) |
| failing request -> error page | the original path, id and route values are attacker-chosen | none: the page model never holds them |
| Referer / ReturnUrl -> Go back and Log in links | client-controlled, may name any site | local path only, after authority match or `Url.IsLocalUrl` |
| error page -> Account/Logout | a state change offered on every page | POST with antiforgery token |
| unhandled exception -> response | exception detail must not reach the client | trace identifier only |
| rate limiter -> client | the refusal must keep its status for every caller | 429 status |
| script callers -> bare statuses | existing JS reads response text and checks `response.ok` | status and body for non-navigations unchanged |
| User-Agent -> view selection | client-controlled; chooses the phone twin | layout only |
| deep link -> resolver -> session | attacker-chosen kind and id; a positive answer moves the active board | board id (membership-pinned) |
| tenant query filters -> cross-board repository | the one file allowed to read past them | ids, role, board type, disabled pages |
| board clock -> visibility predicates | scheduled and played rules depend on board-local time | `IBoardClock` now and today |
| local tooling -> operator database and mail relay | fixtures, sweeps and probes run against a database holding real members | p103 fixtures only; email suppressed to 127.0.0.1:1025 |
| scratch gate packages -> operator desktop / public repo | review sheets opened locally; repository is public | fixture data only; never pushed |
| release -> public container image | a tag push publishes the image | nothing: no PR, tag or push by any plan |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-103-SC | Tampering | npm and NuGet packages | high | mitigate | No package added; `Q/tools/node_modules` symlinks the phase 94 Playwright (unchanged since before the baseline); no new `PackageReference` (the HtmlSanitizer bump in `74ce2a6a` is an out-of-phase security update of an existing package, recorded in 103-16-SUMMARY) | closed |
| T-103-01 | Information disclosure | email to real addresses from the local app | high | mitigate | `tools/ui-review/run-app.mjs:33-47` refuses unsafe overrides, `:101-109` forces suppression and SMTP 127.0.0.1:1025, `:119-138` reads the listener's environment; live processes on 8350 and 8351 verified | closed |
| T-103-02 | Tampering | STATE.md while phase 100 executed | high | mitigate | Phase 100 finished (`7338e165`, `a0d4277d`) before the first phase 103 STATE commit (`ee62716b`); checks recorded in 103-01-SUMMARY | closed |
| T-103-03 | Information disclosure | credentials.json | medium | mitigate | Mode 600; no credential value found in any file under Q, `.planning` or `tools` | closed |
| T-103-04 | Denial of service | the operator's database | medium | mitigate | `run-app.mjs:86-96` and `stop-app.mjs:28-42` only stop instances they started; deviation noted below | closed |
| T-103-05 | Tampering | fixture writes on a real-data database | high | mitigate | Fixtures created through app forms only, idempotently, against p103 names; no SQL in any scratch script | closed |
| T-103-06 | Information disclosure | welcome emails for p103 accounts | high | mitigate | Every fixture address is `@example.invalid`; suppression verified live | closed |
| T-103-07 | Information disclosure | generated passwords | medium | mitigate | Passwords only in credentials.json (600); fixtures.json holds no secret keys or values | closed |
| T-103-08 | Elevation of privilege | reused SuperAdmin gaining memberships | low | mitigate | Added only on the operator's yes, as Player, to the two P103 One-Shot boards | closed |
| T-103-09 | Tampering | the sweep writing to the database | medium | mitigate | Only the two allowPost rows (no-account forgot-password, token-less Logout) post; `sweep.mjs:142-144` answers every other POST locally | closed |
| T-103-10 | Information disclosure | password-reset email from the too-many row | high | mitigate | No-account `@example.invalid` address; 8351 runs with suppression and SMTP 127.0.0.1:1025 | closed |
| T-103-11 | Repudiation | a reproduction fact that never failed | low | mitigate | `Q/audit/red/` holds 7 failing outputs matching the 7 skipped facts; no skips remain | closed |
| T-103-12 | Tampering | the baseline app migrating the database | low | mitigate | No migration change since the baseline; `run-app.mjs:89-96` refuses a port another tree serves | closed |
| T-103-13 | Information disclosure | 404 body differing by id or echoing the path | high | mitigate | Fixed copy per status (`S/ViewModels/ErrorViewModels/ErrorPageViewModel.cs:94-127`); no return URL on a 404 (`S/Controllers/ErrorController.cs:78`); facts `MissingRecord_NeverEchoesTheIdOrThePath`, `TwoMissingRecords_AnswerIdenticalBodies` | closed |
| T-103-14 | Tampering | fetch callers receiving HTML | medium | mitigate | `S/Middleware/ErrorPageGateMiddleware.cs:23-31`, `S/Helpers/BrowserNavigation.cs:17-30`; `ErrorPageNavigationRuleTests`; live fetch checks pass | closed |
| T-103-15 | Denial of service | the error page erroring on the error path | medium | mitigate | Error layouts inject nothing (`ErrorPagesGuardTests`); fresh scopes at `S/Program.cs:358`, `:369` | closed |
| T-103-16 | Spoofing | `/Error/{code}` showing arbitrary status pages | low | accept | Route `Error/{code:int?}`, clamped to 400-599 else 404 (`ErrorController.cs:20,94-105`); see Accepted Risks | closed |
| T-103-17 | Spoofing | open redirect through Referer or returnUrl | high | mitigate | `BrowserNavigation.cs:40-66` (authority match, local path only, rejects `//`, `/\` and `/Error`); `ErrorController.cs:76-87` (GET only, not on 404, `Url.IsLocalUrl`); `BrowserNavigationTests` rows for off-site, protocol-relative, `javascript:` and garbage | closed |
| T-103-18 | Tampering | logout CSRF | high | mitigate | `S/Controllers/Admin/AccountController.cs:191-193` POST + `ValidateAntiForgeryToken`, `bool toLogin`; fact `Logout_Get_NeverSignsAnyoneOut` | closed |
| T-103-19 | Information disclosure | Switch board revealing the record | medium | mitigate | `ErrorController.cs:39,51-68` reads only the viewer's memberships, only on a 404; parity fact | closed |
| T-103-20 | Information disclosure | cached page with a per-session token | medium | mitigate | `ErrorController.cs:23` `ResponseCache(NoStore = true)`; fact `EveryThemedPage_IsAnsweredWithNoStoreCaching` | closed |
| T-103-21 | Denial of service | membership read failing on the error path | medium | mitigate | `ErrorController.cs:53-67` fails closed; throwing-stub facts | closed |
| T-103-22 | Information disclosure | exception detail on a 500 | high | mitigate | Reference is only `TraceIdentifier` (`ErrorController.cs:42`); sentinel, type and stack-frame facts in `ErrorPageServerErrorTests`; placement guard keeps the developer page Development-only | closed |
| T-103-23 | Denial of service | error page on a failed scope | medium | mitigate | `CreateScopeForErrors` (`Program.cs:355-359`) and status-page scope (`:369`); `ErrorPageFallbackLayoutTests` | closed |
| T-103-24 | Denial of service | themed page weakening the limiter | medium | mitigate | `Program.cs:165-176` always sets 429; no limiter metadata on the error endpoint; `ErrorPageRateLimitTests`; live check 429 | closed |
| T-103-25 | Information disclosure | request paths in console scope lines | low | accept | Operator chose the option; no query or body added; documented in `docs/server-setup.md`; see Accepted Risks | closed |
| T-103-26 | Information disclosure | existence oracle across a member's boards | high | mitigate | `QuestBoard.Domain/Services/CrossBoardLinkResolverService.cs:33-51` narrows by role and page before the pinned query; one null for hidden and missing; `CrossBoardHiddenRecordTests` | closed |
| T-103-27 | Elevation of privilege | SuperAdmin flag reaching non-member boards | high | mitigate | Memberships read first and mandatory (resolver l.33-37); flag only raises role on member boards (l.76-77) | closed |
| T-103-28 | Information disclosure | picker skip leaking where the middleware does not | high | mitigate | Both callers use `CrossBoardRouteTarget` over the registry entry; picker falls through on null (`GroupPickerController.cs:51-56`) | closed |
| T-103-29 | Tampering | over-refusal breaking legitimate switches | medium | mitigate | Positive pins in `CrossBoardHiddenRecordTests`, `CrossBoardPickerSkipTests`, `BoardPageCoverageTests`; green in 103-VALIDATION | closed |
| T-103-30 | Information disclosure | projection selecting record data | low | mitigate | `QuestBoard.Repository/CrossBoardLinkRepository.cs:36` projects ids, role, type, disabled pages only | closed |
| T-103-31 | Information disclosure | existence of hidden items on another member board | high | mitigate | Predicates inside the pinned query (repository quest, contact, shop rules); facts; live `leak.json` 14/14 identical masked bodies | closed |
| T-103-32 | Tampering | page rule and switch rule drifting | medium | mitigate | `ShopController.cs:82` uses the shared `ShopItemAvailability.IsVisibleToMembers`; parity facts in `CrossBoardLinkVisibilityTests` | closed |
| T-103-33 | Tampering | timezone mistake opening items early | medium | mitigate | Resolver uses `IBoardClock` only; both files added to `AmbientClockSeamTests` | closed |
| T-103-34 | Information disclosure | repository leaking record fields | low | mitigate | Every resolve projects only the board id; IgnoreQueryFilters seam list unchanged | closed |
| T-103-35 | Information disclosure | a future page-rule change reopening an oracle | high | mitigate | `CrossBoardVisibilityMatrixTests` judged by the real pages; `EveryRegisteredRoute_HasMatrixRows` | closed |
| T-103-36 | Information disclosure | themed 404 differing hidden vs missing | high | mitigate | Masked comparison (`ErrorPageComparison.cs`); live under both User-Agents | closed |
| T-103-37 | Information disclosure | picker path leaking | high | mitigate | Hidden/nonexistent and openable pairs in `CrossBoardPickerSkipTests` | closed |
| T-103-38 | Repudiation | a disagreeing row bent to pass | medium | mitigate | Expectations only from the oracle; no disagreement reported (103-10-SUMMARY) | closed |
| T-103-39 | Information disclosure | real members in reference frames | medium | mitigate | Frames use p103 accounts and anonymous only; no SuperAdmin or picker capture | closed |
| T-103-40 | Tampering | a mock that cannot ship | low | mitigate | mock-scan and look-check run; 32/32 pass | closed |
| T-103-41 | Information disclosure | Gate 1 package content | medium | mitigate | `tools/ui-review/gate-hygiene.py:26-83`; gate1 clean; no review branch on the remote | closed |
| T-103-42 | Repudiation | Gate 1 answers | low | mitigate | Recorded verbatim with source in `Q/gate1/answers.json` and 103-12-SUMMARY | closed |
| T-103-43 | Tampering | a defaulted no-default item | medium | mitigate | Items 1, 2, 3 and 12 answered by name by the operator | closed |
| T-103-44 | Tampering | script injection | medium | mitigate | `S/wwwroot/js/error-actions.js` toggles `hidden` and calls `history.back()` only; module and inline-code scanners with self-tests | closed |
| T-103-45 | Denial of service | error layout erroring | medium | mitigate | Guard `ErrorLayouts_ReadNothingAndRenderNoToast` with self-test | closed |
| T-103-46 | Information disclosure | reference or request value echoed | low | mitigate | Reference set on the 500 only, Razor-encoded; facts | closed |
| T-103-47 | Information disclosure | phone twin drifting | medium | mitigate | Equivalence theory over 20 variant/viewer rows; phone-UA parity proven live | closed |
| T-103-48 | Denial of service | phone layout erroring | medium | mitigate | `_Layout.Error.Mobile.cshtml` in the layout guard; `PhoneErrorLayout_IsTheStaticBrandOnlyShell` | closed |
| T-103-49 | Spoofing | crafted User-Agent | low | accept | Changes only the layout; equivalence theory; see Accepted Risks | closed |
| T-103-50 | Spoofing | open redirect through ReturnUrl on the anonymous 403 | high | mitigate | `AccountController.cs:58` `Url.IsLocalUrl`; facts for absolute, protocol-relative, backslash and `javascript:` | closed |
| T-103-51 | Tampering | script error handling changing | medium | mitigate | `AccountController.cs:62` sets 403 only for navigations; fact; live fetch checks | closed |
| T-103-52 | Information disclosure | 403 revealing roles or resource | low | mitigate | Fixed copy; facts for no "Dungeon Master" and no forbidden-path echo | closed |
| T-103-53 | Repudiation | a leak fact skipped or test deleted | high | mitigate | `NoReproductionFactIsLeftSkipped` with self-test; inventory diff fully explained by recorded renames | closed |
| T-103-54 | Tampering | unintended write or filter bypass | high | mitigate | No write call added under Domain or Repository since the baseline; seam list unchanged | closed |
| T-103-55 | Tampering | shared sheet, layout or calendar file changed | medium | mitigate | `git diff --quiet d9e581b8 HEAD` exits 0 over every listed untouched path, including the calendar feed files | closed |
| T-103-56 | Information disclosure | leak reopening unnoticed | high | mitigate | `Q/after/final/leak.json` 24/24 pass under both User-Agents | closed |
| T-103-57 | Tampering | script caller behaviour changing | medium | mitigate | `Q/after/final/fetch.json` four checks pass | closed |
| T-103-58 | Information disclosure | real member data in records | medium | mitigate | Records use p103 accounts and anonymous only; no email addresses | closed |
| T-103-59 | Repudiation | a shortfall silently allowed | medium | mitigate | Two entries in `Q/contrast-exceptions.json`, decided at Gate 2 | closed |
| T-103-60 | Information disclosure | Gate 2 package content | medium | mitigate | gate2 holds only allowed entries; hygiene clean; not pushed | closed |
| T-103-61 | Tampering | unreviewed release or image publication | high | mitigate | No tag points at HEAD; branch is the milestone branch; no PR, tag or push by any plan | closed |
| T-103-62 | Repudiation | Gate 2 answers | low | mitigate | Recorded verbatim with source in `Q/gate2/answers.json` and 103-18-SUMMARY | closed |
| T-103-63 | Information disclosure | registry page drifting from the controller | high | mitigate | `CrossBoardLinkRegistryTests` reflection drift fact and 18-route access table | closed |
| T-103-64 | Elevation of privilege | SuperAdmin flag widening reach | high | mitigate | `CrossBoardLinkResolverServiceTests`: non-member SuperAdmin gets null with no repository call; Admin only on the member board | closed |
| T-103-65 | Repudiation | a pin bent to match a bug | medium | mitigate | 103-08 commits touched tests only; no mismatch reported | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-103-01 | T-103-16 | `/Error/{code}` can be requested directly, but the copy is fixed per status, the code is an int clamped to 400-599 (else 404) and the page carries no user input | plan threat model (103-04) | 2026-12-03 |
| AR-103-02 | T-103-25 | Request paths appear in console scope lines; hosting diagnostics already log them, no query string or body is added, and the operator chose this option | operator (103-01 answer) | 2026-12-03 |
| AR-103-03 | T-103-49 | A crafted User-Agent only selects the phone layout; the same model, copy and actions render on both | plan threat model (103-14) | 2026-12-03 |

*Accepted risks do not resurface in future audit runs.*

---

## Non-blocking Notes

1. **T-103-04 deviation:** 103-01-SUMMARY records that the orchestrator started the existing `mssql-dev` container on the operator's authorisation, which departs from the literal "never starts it" wording. `docker start` of an existing container on request is allowed by the release workflow; nothing was provisioned or torn down. The authorisation is recorded only in the SUMMARY.
2. **T-103-24:** the limiter never set `Retry-After`, before or after the phase, so "keeps Retry-After" holds vacuously; nothing in the phase strips headers.
3. **T-103-47:** the integration-level two-id 404 parity facts send the default User-Agent only; phone parity is proven by the live leak probe rather than by an integration fact.
4. **AccessDenied caching:** the folded `/Account/AccessDenied` action has no explicit `NoStore` and no fact for it. For signed-in viewers the Log out form's antiforgery token makes ASP.NET Core send `no-cache, no-store`. Outside T-103-20's declared scope.
5. 103-12-SUMMARY and 103-18-SUMMARY have no `## Threat Flags` section; every other SUMMARY reports no new flags.

## Unregistered Flags (non-blocking)

- **UF-1 — `tools/ui-review/` committed to the public repository.** No plan register covers it. `publish-review.sh` can push a review commit to a branch of the public repository; its controls are in code (gate-hygiene before publishing, refusal of main/master/checked-out branches, required sensitive-names deny-list). `run-app.mjs` runs the background-job server against the operator's database, so a queued local job can be picked up and marked done without sending while suppression is on. No review branch exists on the remote.
- **UF-2 — `tools/ui-review/package.json`** pins `playwright` 1.64.1 exactly with no lockfile, and the README tells users to run `npm install`. Nothing was installed in this phase, but the repository now carries a dependency manifest that Dependabot will track.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-03 | 66 | 66 | 0 | gsd-security-auditor (ASVS L1, block on high), HEAD `ce66e6e1` |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-03
