---
phase: 104
slug: spectator-event-signup
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: 2026-12-04
---

# Phase 104 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Verified against HEAD 1db637da on milestone/v9-rolling-improvements. The register was authored at plan time:
> 78 rows across the 20 plans' `<threat_model>` blocks, merged into 56 unique IDs.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| Browser → `EventsController.SetAvailability` | A member posts an availability value; a forged client can send anything | untrusted enum value |
| Browser → `EventsController.Create` / `Edit` (incl. ThisAndFuture) | A Dungeon Master posts `AllowSpectators` and the edit scope; `DungeonMasterOnly` + antiforgery | event options |
| Browser → `QuestController.ChangeVote` / `UpdateSignup` / open-signup `Details` POST | Members post vote values bound straight from the form | untrusted enum value |
| Other callers → `PlayerSignupService`, `QuestService.ChangeVoteAsync`, `PlayerSignupRepository`, `EventSignupRepository.SetAvailabilityAsync` | Any present or future caller that skips the controller checks | vote values |
| Series sweep → `Events`; board move | The sweep writes many occurrence rows; a SuperAdmin moves an event with its kept signups | event rows, signups |
| Board-scoped reads → Event Details roster, Board Availability, My Agenda | Members read every member's answer on boards they belong to | member names, answers |
| Anonymous calendar client → `/feeds/calendar/{token}.ics` | The bearer token selects one reader's feed, which shows only that reader's own answers | reader's own answers |
| Application startup → production database | The migration is applied automatically on startup | schema |
| Scratch tooling → operator machine | Playwright through a symlink; run-app/stop-app manage local app processes | local processes |
| Local app → mail relay | The local database holds real member addresses | email addresses (high) |
| Harness and fixture scripts → operator database | Fixtures, probes and click-throughs run against a database that also holds real member data | member data (high) |
| Frames, snapshots, mock pages, gate packages → operator desktop / publication | Packages are opened locally from disk | screenshots |
| Operator answers → later plans | The Gate 1 and Gate 2 answers become the build contract | decisions |
| Phase diff → shared code; tests → regressions | The phase must not reach files other phases own; a deleted test would hide a regression | source |
| Release → public container image | Pushing a `v*.*.*` tag publishes the image regardless of the deploy approval | image |
| This phase → phase 103 state | Both phases share this checkout and STATE.md | planning state |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-104-01 | Tampering | EventsController.SetAvailability | high | mitigate | 400 for Spectator when `!AllowSpectators` (EventsController.cs:543-546) after ModelState, `Enum.IsDefined` and the active-board check; the race path is caught at :552-557 with the same 400; EventSpectatorAnswerTests | closed |
| T-104-02 | Tampering | EventSignupRepository.SetAvailabilityAsync | high | mitigate | Filtered read of `AllowSpectators`, throws `InvalidOperationException` (EventSignupRepository.cs:17-32); EventSignupRepositoryTests | closed |
| T-104-03 | Elevation of Privilege | Create `AllowSpectators` binding | medium | mitigate | `DungeonMasterOnly` + antiforgery (EventsController.cs:110-113); only Create/Edit bind EventViewModel | closed |
| T-104-04 | Spoofing | Answer written for another member | medium | mitigate | No user parameter; writes `currentUser.Id` (:550); spoofed-field integration pin | closed |
| T-104-05 | Tampering | Quest endpoints at a plan boundary | high | mitigate | `Spectator = 3` and the quest guards landed in the same plan; backstops landed earlier | closed |
| T-104-06 | Tampering | QuestController.ChangeVote | high | mitigate | `!Enum.IsDefined \|\| !IsQuestVote()` → 400 (QuestController.cs:694); QuestSpectatorVoteGuardTests | closed |
| T-104-07 | Tampering | QuestController.UpdateSignup | high | mitigate | 400 before the service call (QuestController.cs:591); QuestSpectatorVoteGuardTests | closed |
| T-104-08 | Tampering | Open-signup Details POST | high | mitigate | TempData error + redirect before the signup is built (QuestController.cs:461-465); repository backstop | closed |
| T-104-09 | Elevation of Privilege | WaitlistOrdering ranks by `(int)vote` | high | mitigate | Guards on every quest vote writer: controller, service, repository incl. `AddAsync`/`UpdateAsync` via `EnsureQuestVotes`; WaitlistOrdering.cs unchanged | closed |
| T-104-10 | Tampering | Domain and repository callers | medium | mitigate | `ArgumentOutOfRangeException` in PlayerSignupService, QuestService, PlayerSignupRepository; unit facts | closed |
| T-104-11 | Elevation of Privilege | `AllowSpectators` binding on Create and Edit | medium | mitigate | Attributes unchanged; `AllowSpectators` assigned only at :187, :300, :322; no new action | closed |
| T-104-12 | Tampering (CSRF) | Forged Create/Edit post | low | accept | Existing `[ValidateAntiForgeryToken]`; AR-104-01 | closed |
| T-104-13 | Information Disclosure | Board move carries spectator answers | low | accept | Move repositories identical to baseline; AR-104-02 | closed |
| T-104-14 | Information Disclosure | Board Availability and My Agenda | medium | mitigate | No query change; TenantIsolation tests pass | closed |
| T-104-15 | Tampering (display integrity) | ClassifyCell and `_AvailabilityCell` defaults | medium | mitigate | Explicit Spectator arm and case before `default`; tripwire over `Enum.GetValues<VoteType>()` | closed |
| T-104-16 | Information Disclosure | Feed SUMMARY suffix | medium | mitigate | Suffix derived from the reader's own answer (CalendarFeedWriter.cs:275); CalendarSubscriptionService unchanged | closed |
| T-104-17 | Tampering (calendar integrity) | SEQUENCE, stamps, ETag | medium | mitigate | Writer has one hunk inside `BuildSummary`; FeedRevisionStamper identical to baseline | closed |
| T-104-18 | Information Disclosure | Who's Coming roster | low | accept | Board-scoped reads unchanged; AR-104-03 | closed |
| T-104-19 | Tampering (script injection) | Spectator names | low | mitigate | Razor-encoded `@spectator.UserName`; no `Html.Raw`/inline code; guard tests | closed |
| T-104-20 | Tampering | ThisAndFuture sweep across boards | medium | mitigate | `SeriesIsOnActiveBoardAsync` before the sweep; ids from the series' own occurrences | closed |
| T-104-21 | Repudiation | Option written outside the tracker | medium | mitigate | Tracked-entity writes; stamper untouched; FeedRevisionWriteSeamTests | closed |
| T-104-22 | Tampering (answer integrity) | Sweep touching signups | low | mitigate | Loads Events only, no signup Include; EventSeriesSpectatorTests | closed |
| T-104-23 | Tampering (data integrity) | AddEventSpectators migration | medium | mitigate | Two `AddColumn<bool>` with `defaultValue: false`, no `Sql()`; MigrationPreflightTests, AddEventSpectatorsMigrationTests | closed |
| T-104-24 | Elevation of Privilege | Edit `AllowSpectators` binding | medium | mitigate | Edit POST `DungeonMasterOnly`; SetAvailability binds only `id` and `availability` | closed |
| T-104-25 | Tampering | Signup creation with date votes | high | mitigate | `AddAsync` override calls `EnsureQuestVotes`; covers the follow-up import | closed |
| T-104-26 | Tampering | Hidden button treated as enforcement | medium | mitigate | Server refuses in controller and repository; the view only offers the button | closed |
| T-104-27 | Tampering (display integrity) | Count summary | medium | mitigate | `SpectatorCount` shown only when `AllowSpectators`; Yes/confirmed/Maybe unedited | closed |
| T-104-30 | Information Disclosure | Email from the local app | high | mitigate | run-app.mjs forces suppression + SMTP 127.0.0.1:1025, refuses unsafe overrides, verifies `/proc` environ; app logs confirm | closed |
| T-104-31 | Tampering | STATE.md while phase 103 ran | high | mitigate | 104-01 recorded the three phase-103-finished checks; 103 commits precede 104-01 | closed |
| T-104-32 | Information Disclosure | credentials.json and the names list | medium | mitigate | Mode 600, `@example.invalid` only; 0 password occurrences elsewhere | closed |
| T-104-33 | Denial of Service | Operator database | medium | mitigate | Database never started/stopped by the agent; stop-app stops only its own pid | closed |
| T-104-34 | Tampering | Fixture writes (players-only) | high | mitigate | register104.mjs uses only the app's forms, idempotent, limited to the four P104 boards; no SQL | closed |
| T-104-35 | Information Disclosure | Welcome emails | high | mitigate | Suppression forced; every fixture address is `@example.invalid` | closed |
| T-104-36 | Information Disclosure | Generated passwords | medium | mitigate | credentials.json mode 600; no secret keys in fixtures.json; 0 hits in scratch, gates, repo | closed |
| T-104-37 | Tampering | Sweep writes | medium | mitigate | All manifest rows `allowPost:false`; sweep answers POSTs locally with 204 | closed |
| T-104-38 | Information Disclosure | Real data in frames | medium | mitigate | Every row runs as a p104 role on P104 boards; OCR hygiene passes | closed |
| T-104-39 | Tampering | Baseline app vs migrated database | low | mitigate | Baseline log last written before the migration commit; 8361 down | closed |
| T-104-40 | Tampering | Fixture writes (spectator side) | high | mitigate | events104.mjs posts as p104 accounts to P104 event ids with their own antiforgery tokens; no SQL | closed |
| T-104-41 | Tampering | Migration on the operator's database | medium | accept | Defaults to off; operator informed at the opening checkpoint; AR-104-04 | closed |
| T-104-42 | Repudiation | Request the page would never send | low | mitigate | Edit post built from rendered fields + token; Spectate post matches event-details.js | closed |
| T-104-43 | Information Disclosure | Real members in snapshots | medium | mitigate | snapshot-live strips scripts and tokens with a FORBID check; 0 scripts/tokens in packages | closed |
| T-104-44 | Tampering | A mock that cannot ship | low | mitigate | mock-scan 0 hits; lookcheck present | closed |
| T-104-45 | Tampering | Live refusal probe | low | mitigate | Targets a P104 event that never allows spectators; member's row read before and after | closed |
| T-104-46 | Information Disclosure | Gate 1 package | medium | mitigate | OCR hygiene ok (213 JPEGs); no publish branch on origin | closed |
| T-104-47 | Repudiation | Gate 1 answers | low | mitigate | gate1/answers.json holds the verbatim reply, sources and versions | closed |
| T-104-48 | Tampering | D-06 amended by default | medium | mitigate | Item 1 = A with source operator; `d06Amended` only by that answer | closed |
| T-104-49 | Repudiation | Test deleted to pass | high | mitigate | Inventory 5394 → 5487 names, 0 removed; no test method removed in the diff | closed |
| T-104-50 | Tampering | Quest or feed path changed | high | mitigate | Quest, move, stamper, subscription, context, Quest/Agenda views identical to baseline; writer single hunk | closed |
| T-104-51 | Tampering | Shared sheet, layout or config | medium | mitigate | Shared sheets, layouts, calendar views and appsettings.json identical; components.css gains one rule | closed |
| T-104-52 | Tampering | Click-through writes | medium | mitigate | Touches only P104 Rehearsal Bout (+ refusal on P104 Sunken Vault); 20/20 steps pass with restores | closed |
| T-104-53 | Information Disclosure | Real member data in records | medium | mitigate | Captures run as p104 roles on P104 boards; no member data in records | closed |
| T-104-54 | Repudiation | Shortfall silently allowed | medium | mitigate | readability-compare 0 failing rows; 3 named exceptions each with an operator decision; all residuals carry a Gate 2 decision | closed |
| T-104-55 | Information Disclosure | Gate 2 package | medium | mitigate | OCR hygiene ok (258 JPEGs); no publish branch on origin | closed |
| T-104-56 | Tampering | Unreviewed release or image publication | high | mitigate | No tag at HEAD, no v6.7.0 tag, no phase-104 PR; hand-off stops before release | closed |
| T-104-57 | Repudiation | Gate 2 answers | low | mitigate | gate2/answers.json holds the verbatim reply, 25 operator-sourced answers and versions | closed |
| T-104-SC | Tampering | npm and package installs | high | mitigate | No package manifest changed; node_modules are symlinks to the pinned Playwright 1.64.1 install; no lockfile created | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-104-01 | T-104-12 | A forged Create or Edit post is already blocked by the existing antiforgery check on both POSTs; the phase adds a form field, not an endpoint | Plan 104-17 | 2026-12-04 |
| AR-104-02 | T-104-13 | A board move keeps only rows of target-board members; a spectator answer moves like any other answer | Plan 104-07 | 2026-12-04 |
| AR-104-03 | T-104-18 | Who's Coming groups spectators apart but shows the same names and answers board members already see through the board-scoped read | Plan 104-14 | 2026-12-04 |
| AR-104-04 | T-104-41 | The migration adds two columns to the operator's local database, defaulting to off; the operator was informed at the opening checkpoint | Plan 104-11 | 2026-12-04 |

T-104-SC was recorded as low/accept in plans 104-04 to 104-10 and 104-14 to 104-17 (no package installed) and is merged
under the high/mitigate disposition above.

---

## Notes

- Post-review fixes confirmed: `PlayerSignupRepository.UpdateAsync` now guards quest votes (8409ba8f), and the
  `SetAvailability` race returns the same 400 instead of a 500, with `event-details.js` showing the body only for a 4xx
  (a78a78fc). The post-sweep attendance-width fix (486da9a4, 9941744a) is layout-only, with no security impact.
- Gate 2 item e3 (answer buttons 44px at 320 against 42px in the drawing) carries an operator decision but is not in
  `contrast-exceptions.json`; it is not a readability shortfall.
- Not covered by any threat ID, left as a follow-up: `SetAvailability` accepts an answer, Spectator included, on a
  cancelled event. This predates the phase for Yes, Maybe and No (review item IN-04).

---

## Security Audit 2026-12-04

| Metric | Count |
|--------|-------|
| Threats found | 56 |
| Closed | 56 |
| Open | 0 |

Severity: 17 high, 28 medium, 11 low. Disposition: 52 mitigate, 4 accept, 0 transfer. Unregistered threat flags: none.
Auditor re-ran the filtered unit (296) and integration (268) classes, gate hygiene on both packages, the untouched-path
diff at HEAD, a password-leak scan and the test inventory; all clean.
