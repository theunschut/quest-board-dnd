---
gsd_state_version: 1.0
milestone: v9.0
milestone_name: Rolling Improvements
current_phase: 104
current_phase_name: Spectator event signup
status: verifying
stopped_at: Completed 104-20-PLAN.md
last_updated: "2026-12-04T12:39:27.949Z"
last_activity: 2026-12-04
last_activity_desc: Gate 2 approved; release hand-off v6.7.0
progress:
  total_phases: 33
  completed_phases: 29
  total_plans: 355
  completed_plans: 346
  percent: 88
state_head: 33b56b8461999537961d294feaaf1ba792bcf51e
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-10-21 — after Phase 93)

**Core value:** The quest board must reliably let DMs post quests and players sign up — everything else enhances that loop.
**Current focus:** Phase 104 — Spectator event signup

## Current Position

Phase: 104 (Spectator event signup) — EXECUTION COMPLETE, awaiting release
Plan: 20 of 20
Status: Phase complete — ready for verification
Not complete in this milestone: Phases 78, 79 and 90, and 98 onward.
Last activity: 2026-12-04 — Gate 2 approved with recommendations; release hand-off v6.7.0 (the operator opens the PR; no tag, merge or push by any plan). Next: /gsd-code-review 104 --fix, /gsd-validate-phase 104, /gsd-secure-phase 104, then the operator's UAT after deploy

**Phases 96 and 97 complete 2026-11-13.** Shipped as v6.1.0 (PR #170) and v6.2.0 (PR #171); the post-deploy UAT items (96: 7, 97: 5) were confirmed by the operator against production ("i think everything works. so mark as completed").

**Phase 95 complete 2026-11-12.** Local UAT 11/11 passed; the two real-device items (real-phone checklist incl.
WINDOWS #32, and the WINDOWS #3 calendar subscription) were confirmed by the operator against production after the
v6.0.0 deploy.

`phase.complete` reported Phase 89 as the milestone's last phase only because it is the highest
phase number. It is not: Phase 78 — Link Preview Foundation and Quest Cards (9 plans written,
none executed) and Phase 79 — Character and Contact Link Cards (not yet planned) are still open.
Every other phase in the 72–89 range is complete with a verification report, including Phase 81 —
Contact Tags and Filtering (executed 2026-08-31; review fixes and security audit closed 2026-10-19, v5.6.3). Phase 90 (Server OS and Database Platform Upgrade) is not yet discussed, and
Phases 91 and 92 are complete. `phase.complete` again reported Phase 92 as the last phase only because it
is the highest number, and it did the same for Phase 93.

Note: `roadmap.analyze` reports `roadmap_complete: false` for all 16 phases, including ones
shipped milestones ago. This ROADMAP.md records completion as `**Plans:** N/N plans complete`
rather than a checkbox on the phase heading, which is what the analyzer reads — so the derived
phase counters understate progress. Pre-existing and consistent across every phase; not
introduced by Phase 87.

## Performance Metrics

**Velocity:**

- Total plans completed (v8.0): 26/26 across 7 phases (65–71)
- Timeline: ~2 days (2026-07-09 → 2026-07-11)

**Recent Trend:**

- v8.0 shipped in ~2 days across 7 phases, 26 plans — no scope growth beyond the original roadmapped phase set (unlike v7.0's 18 ad-hoc additions). A milestone-close audit found and fixed one cross-phase gap (QuestLog Description rendering raw) before shipping. See `.planning/milestones/v8.0-ROADMAP.md` and `.planning/milestones/v8.0-MILESTONE-AUDIT.md` for details.
- v7.0 shipped in ~3.1 days across 22 phases, 59 plans — largest milestone by phase count yet. See `.planning/RETROSPECTIVE.md` for the full cross-milestone trend view.

**Per-Plan Metrics:**

| Plan | Duration | Tasks | Files |
|------|----------|-------|-------|
| Phase 84 P02 | 22 min | 3 tasks | 24 files |
| Phase 84 P03 | 16 min | 3 tasks | 2 files |
| Phase 84 P04 | 23min | 5 tasks | 11 files |
| Phase 84 P05 | 24min | 3 tasks | 3 files |
| Phase 84 P08 | 137min | 4 tasks | 10 files |
| Phase 88 P01 | 6 min | 2 tasks | 10 files |
| Phase 88 P04 | 4 min | 2 tasks | 2 files |
| Phase 88 P05 | 12 min | 2 tasks | 19 files |
| Phase 88 P09 | 8 min | 3 tasks | 2 files |
| Phase 93 P01 | 14 min | 2 tasks | 16 files |
| Phase 93 P10 | 12 min | 2 tasks | 13 files |
| Phase 93 P11 | 18 min | 2 tasks | 4 files |
| Phase 95 P01 | 25min | 3 tasks | 0 files |
| Phase 95 P02 | 2h | 3 tasks | 0 files |
| Phase 95 P04 | 75min | 2 tasks | 6 files |
| Phase 95 P05 | 1h30m | 2 tasks | 8 files |
| Phase 95 P06 | 50min | 2 tasks | 9 files |
| Phase 95 P07 | 90min | 2 tasks | 9 files |
| Phase 95 P10 | 2h | 2 tasks | 11 files |
| Phase 95 P11 | 1 h | 2 tasks | 6 files |
| Phase 95 P08 | 2h | 3 tasks | 28 files |
| Phase 95 P09 | 1h | 2 tasks | 5 files |
| Phase 95 P12 | 1h | 2 tasks | 6 files |
| Phase 95 P13 | 2h | 2 tasks | 8 files |
| Phase 95 P14 | 2h | 3 tasks | 14 files |
| Phase 95 P15 | 1h | 2 tasks | 15 files |
| Phase 95 P16 | 2.5h | 2 tasks | 31 files |
| Phase 95 P17 | 2.5h | 2 tasks | 10 files |
| Phase 95 P18 | about 5 h | 3 tasks | 0 files |
| Phase 96 P01 | 20min | 3 tasks | 0 files |
| Phase 96 P02 | 1.5h | 3 tasks | 0 files |
| Phase 96 P03 | 2.5 h | 3 tasks | 0 files |
| Phase 96 P05 | 1.2h | 2 tasks | 7 files |
| Phase 96 P06 | 2h | 3 tasks | 10 files |
| Phase 96 P07 | 1.7h | 2 tasks | 6 files |
| Phase 96 P08 | 1.5 h | 3 tasks | 12 files |
| Phase 96 P09 | 1h | 2 tasks | 7 files |
| Phase 96 P10 | 25min | 2 tasks | 5 files |
| Phase 96 P11 | 30min | 3 tasks | 0 files |
| Phase 96 P12 | 4h | 3 tasks | 2 files |
| Phase 103 P11 | 80min | 3 tasks | 0 files |
| Phase 103 P13 | 75min | 3 tasks | 9 files |
| Phase 103 P17 | 35min | 3 tasks | 6 files |
| Phase 104 P02 | 20min | 3 tasks | 0 files |
| Phase 104 P03 | 35min | 3 tasks | 0 files |
| Phase 104 P05 | 40min | 3 tasks | 9 files |

## Accumulated Context

### Decisions

v8.0's decision log has been archived — see `.planning/PROJECT.md` Key Decisions table and `.planning/milestones/v8.0-ROADMAP.md` Milestone Summary for the consolidated view. No open decisions carried forward.

- [Phase 87]: D-12 kept -- a SuperAdmin following a deep link to a board they are not a member of gets the same 404 as anyone else. The operator hit it live, questioned it, then reaffirmed it. A SuperAdmin can already reach any board by picking it explicitly, so the 404 costs a click rather than a capability; auto-repointing by an attacker-influenceable link would be unbounded across every board for the highest-authority account; and a role branch would break the structural no-branch parity the oracle tests rest on
- [Phase 87]: The three mobile banner defects found at human verification were fixed inside 87-04 rather than deferred to gap closure -- contained CSS plus one button class, and the executor still held its worktree
- [Phase 87]: The picker-skip path was accepted on 9 integration facts instead of a live browser check, because the branch is gated on `!isSuperAdmin` and so is structurally unreachable from the operator's own account
- [Phase 87, revised 2026-09-28]: The `!isSuperAdmin` gate on the picker skip was removed. It had been read as following from D-12, but D-12 requires a SuperAdmin's board experience to be structurally identical to a regular member's, and the gate did the opposite -- it denied SuperAdmins the skip on their own boards while protecting nothing, since the resolver answers only from `UserGroups` rows either way. The operator hit it live: a lapsed session plus a click on a quest from their own board landed on the picker. The earlier entry above records why the path went unverified at the time; that reason no longer holds.
- [Phase 87]: The security auditor was spawned rather than taking secure-phase's `threats_open: 0` short-circuit -- the short-circuit requires asserting the mitigations exist, which would have rubber-stamped the phase's own claims about a deliberate tenancy-filter bypass
- [Phase 87]: Code review's WR-01 was fixed rather than accepted. The registry documented itself as a table an action could never silently join, but its key omitted the MVC area; the guarantee is now true rather than nearly true. Both Info findings fixed too. `IgnoreQueryFilters()` on `UserGroups` was kept despite bypassing no filter today -- if membership ever gains a board-scoped filter, removing it would break cross-board resolution as a plausible-looking "not a member" rather than as an error
- [Phase 83]: CalendarButtonStyleTests.cs written with post-write CRLF conversion (Write tool emitted LF; converted before running tests) to satisfy CLAUDE.md's Windows/CRLF convention
- [Phase 84]: 84-02's four one-way concretizations approved as specified (table shape with RevokedAt tombstone, 32-byte Base64Url address stored plain, `questboard-event-{eventId}` identifiers, `/feeds/calendar/{feedToken}.ics` on its own anonymous controller)
- [Phase 84]: Revoked-subscription tombstones get a bounded retention window (default 30 days) swept by a nightly Hangfire job. This made the `410` temporary, so CALFEED-04 was reworded and CALFEED-17 minted rather than dropping the sweep; 84-04 grew a fifth task
- [Phase 84]: 84-02: feed query rooted at EventSignups (third instance of the pinned-membership tenant-safety pattern), CalendarSubscriptions carries no GroupId/query filter by design, tracer proven over real anonymous HTTP with no active board.
- [Phase 84]: Vote-marker branches on Availability alone, never HasAnswered -- a campaign auto-created Yes row renders identically to a chosen Yes, an accepted cost (84-CONTEXT.md D-18).
- [Phase 84]: 84-04's amendment: revoked calendar subscriptions get a bounded retention window (RetentionDays, default 30) swept nightly by CalendarSubscriptionRetentionJob; past the window a retired address answers 404 like one that never existed
- [Phase 84]: 84-04: rate limiting on the calendar feed is partitioned by the feedToken route value, not client IP, so several members' clients behind one home network never share a budget
- [Phase 84]: Log-safety fact inlines its own harness smoke test (revoke-then-fetch) rather than depending on run order across facts — xUnit gives no ordering guarantee across facts, each of which clears the database independently
- [Phase 84]: Task 3's real-device subscription checkpoint was deferred to deployment by operator decision, not approved and not failed -- Outlook and Google Calendar fetch server-side and cannot reach a localhost or LAN address — Server-side coverage (104 test methods) and an external RFC 5545 validator pass (0 errors, 0 warnings) independently prove the document; client poll-and-render behaviour remains genuinely unverified and is tracked as an open WINDOWS.md unrun-verify item
- [Phase 84]: 84-08: three UAT-found UI defects fixed centrally during the Task 3 review window -- modals freed from a backdrop-filter stacking-context trap, the subscription row rebalanced to 68px, and the address stopped being displayed on screen (kept in DOM, readonly, revealed only by the clipboard-denied fallback) — CALFEED-03 and 84-UI-SPEC E3/E4 amended accordingly; address is a bearer credential with no expiry and should not be visible on a screen-shared or screenshotted page
- [Phase 88]: Board zone is a required per-document TimeZoneInfo parameter on ICalendarFeedWriter.Write; header, VTIMEZONE and every timed line share one derived tzid — One zone per document makes disagreement structurally impossible and keeps the writer pure
- [Phase 88]: 88-04: Linux calendar byte-pin proof runs from git archive HEAD on stdin in a --rm SDK container with no volume mount — Uncommitted host files cannot leak in and nothing can be written back
- [Phase 88]: 88-05: calendar feed revision is raised inside QuestBoardContext's SaveChanges overrides (not an interceptor); FeedRevision/FeedRevisedAt are store-owned, feed-visible fields are event Title/Date/StartTime/CancelledAt/GroupId and quest Title/FinalizedDate/IsFinalized/GroupId — Every construction path (DI, integration factory re-registration, direct test construction) gets the rule; comparing original to current values keeps unedited entries byte-identical
- [Phase 88]: 88-09: architecture guidance states the revision contract and known limitations; FeedRevisionStamper.cs named high-risk; production re-test left to verify-work
- [Phase 88]: The migration bumped every existing row once (operator choice), so entries calendars already held stale repaired themselves on the first fetch after v5.3.3. Production showed all 41 untouched entries at SEQUENCE:2, stamped at the deploy migration
- [Phase 88]: Board rename dropped from the revision rules (operator choice). Re-signalling every entry on a renamed board needs a new IgnoreQueryFilters site; documented as a known limitation instead
- [Phase 88]: Concurrent saves use an EF concurrency token on FeedRevision plus adopt-stored-and-retry (max 5) inside SaveChanges. A lower SEQUENCE would be a permanent lock-out, and surfacing DbUpdateConcurrencyException would turn a benign race into a 500 at any call site that missed handling it
- [Phase 89]: Production now deploys by pull: a sandboxed systemd timer on the App CT polls the public releases API, verifies checksum, Sigstore attestation (repo, release.yml, tag ref, hosted runners only) and main ancestry, runs the release's own migrator (status, copy-only backup, apply in one caller transaction), switches `current` atomically and confirms `/health` by version header. GitHub has no runner, credential or workflow that reaches the box; publishing needs the operator's `deploy` environment approval and only admins can create `v*` tags
- [Phase 89]: An unreachable verification service (Sigstore/GitHub) and a main-ancestry check with no usable answer are quiet retries — no mail, not remembered — amending D-01's "counts as failed"; a definite answer is still a refusal, and nothing unverified can install on any path
- [Phase 89]: `rollback` marks the release it left `abandoned` so the poll does not reinstall it; an explicit `install vX` clears it. Proven live 2026-10-06 (5.4.2 → 5.4.1 → poll skipped → install 5.4.2)
- [Phase 89]: The operator delegated pushes, merges, tags and GitHub settings to the orchestrator in chat (accepted risk AR-89-07), and granted a same-day, IP-bound temporary root SSH login on CT 102 for the cutover, removed afterwards. The deploy-environment approval always stayed with the operator
- [Phase 88]: Production checks run on a dedicated temporary subscription, revoked afterwards with a 410 confirmed. The "never paste the address" instruction failed twice this phase; the second time the permanent iPhone token was printed into the transcript via a token-named download file (T-88-22)

- [Phase 91]: DM-only sessions now follow the viewer's role on the owning board on every calendar, linked or not (D-20). This is the one visible change on unlinked boards, made deliberately to match the quest board's existing rule
- [Phase 91]: The cross-board read is two narrowed `IgnoreQueryFilters` projections in `QuestRepository`/`EventRepository`, which were already allowlisted, pinned to the linked board ids from a fresh per-request lookup and re-checked row by row in `LinkedCalendarService`. No new file joined the cross-board allowlist
- [Phase 91]: Linked-set board writes use a concurrency token on `Groups.LinkedBoardSetId`, the same pattern as `FeedRevision`, because `FeedRevisionWriteSeamTests` bans `ExecuteUpdate` in all production source. The code reviewer and the verifier had both assumed the ban covered only Events and Quests. Deleting a set relies on the FK's `ON DELETE SET NULL` on relational providers
- [Phase 91]: The operator's SQL Server checkpoint was driven by the orchestrator in the in-app browser against the local `mssql-dev` container, with the operator's explicit permission to start it. Test sets were created and deleted through the real Platform POSTs
- [Phase 92]: A move is one tracked save per repository behind a SuperAdmin-only Move page that previews the consequences; the POST rebuilds the preview and applies only when a SHA-256 stamp of the plan still matches, and the repository re-checks every signup's seat, role, vote and target membership before writing (the last part added by the WR-02 review fix)
- [Phase 92]: A stale Move URL after a move redirects to the board's list with a generic Info toast instead of a bare 404, so Back and resubmit no longer look like failures while a missing id, an other-board id and a just-moved entry still answer identically. Found by the orchestrator's browser UAT through the Back button, which the review had predicted only for resubmits
- [Phase 92]: The operator, working remotely, asked the orchestrator to start the local `mssql-dev` container and to run UAT in the in-app browser. Test data was created through the real UI (two "UAT test link" sets, quests 991001 and 991002, event 1) and left in place at the operator's request
- [Phase 92]: Separate side sessions could not be started from this orchestrator (the app refused the start), so the review fixes ran in-session through `gsd-code-fixer` on the milestone branch
- [Phase 91]: Desktop text inside a `.modern-card` must not be a visible `<span>`: `modern-card.css` forces cream with `!important` on every span in a card. This made linked chip text unreadable, and markup tests and an emulated-browser check both missed it; only the UI audit caught it. Static guard facts now pin it for the linked partial and the day count
- [Phase 93]: Page availability stored as a disabled-pages bit mask on Groups so the CLR default means nothing off and the quest list as home
- [Phase 93]: Page gate is a global resource filter reading [BoardPage] metadata; it passes through when no board type resolves
- [Phase 93]: Quest list is switchable; switching it off is refused while any quest is live (not closed, not yet played) or while it is the home page
- [Phase 93]: Live-quest count only runs on the Quests on-to-off transition and is pinned to HasBeenPlayed by a parity test
- [Phase 93]: 93-11: end-to-end walk posts the Platform Edit form from its rendered fields rather than hand-written names, so a form field rename breaks the walk
- [Phase 93]: The UI safety gate blocked after wave 2 because no UI-SPEC existed; the operator chose to generate one retroactively, and plan 06 followed its refusal markup (red lines with an icon in a role=alert wrapper) over the plan's bare validation summary
- [Phase 93]: A stale Platform Edit form is refused by comparing the posted rendered mask and home with the stored ones (no concurrency token, no migration); the count-then-save window stays an accepted residual
- [Phase 93]: The open-signup POST now builds the signup server-side from CharacterId and this quest's date votes only, closing T-93-28 and a pre-existing hole that let a player post IsSelected, SignupTime and votes on another quest's dates
- [Phase 93]: The operator accepted the real-phone checks as a risk deferred to a todo rather than holding the phase for them
- [Phase 95]: 95-04: Tab released from the Markdown editor with extraKeys false; antiforgery token via meta element; new hint inherits the page sheets' existing form-text contrast debt until each sheet converts
- [Phase 95]: 95-06: vote checked border is ink on desktop and parchment on phone; Details week row 160px; month heading carries a scrim band
- [Phase 95]: 95-10: Quest/Edit merged into one view serving both layouts; required markers and validation messages sit on the overlay surface to hold 4.5:1
- [Phase 95]: 95-08: DM line estimate widened to 0.57 em so no poster overflows at the 304px card floor; p5 breaches its poster-glyph floor at 304px and awaits an operator decision
- [Phase ?]: 95-16: Markdown headings take --qb-fg-heading on every surface; the dark-ink heading rule for card bodies was removed because every card is glass with light text
- [Phase ?]: 95-16: toolbar of the Markdown editor keeps 44px buttons and wraps to two rows at 320 (container is 236px); one row would need sub-44px buttons
- [Phase ?]: 96-01: review environment on Linux ports 8000/8001, bundled Chromium, reused phase-95 Audit accounts; nine roles incl. multi and noboard
- [Phase 96]: 96-02: rate-limited error rows (forgot and set password) split over 127.0.0.1 and [::1]; restart the app before each sweep of them
- [Phase 96]: 96-02: event.single reuses the Phase 94 event, so phase 96 writes no Events or Quests row
- [Phase ?]: 96-03: picker/Home mockups link a copy of the frozen baseline foundation sheets (file:// pages cannot load app fonts); contrast probe gains opt-in stack mode and color-mix parsing; AFTER sweeps must use stack mode or panel muted text reads 4.25 instead of 6.09
- [Phase 96]: Gate 1 approved by operator: all 16 recommendations, Home merge yes
- [Phase 96]: 96-05: picker sheet linked through the view's Styles section (out of the picker layout's global list); landmark and third-party-host facts are theories over both User-Agents
- [Phase ?]: 96-06: Profile address field keeps the approved control-fill look; phone rows share one wrapper so the last row drops its hairline
- [Phase 96]: 96-07: Profile Delete stays a real submit button in its own form; only the shared module opens the dialog, in the submit listener that cancels the post
- [Phase 96]: 96-08: Gate 1 gutter answer shell applied; four credential pages merged into one view each; refusal line summary stays All
- [Phase 96]: 96-11: SetPassword verified with a real token via a local SMTP sink; no mail left the machine
- [Phase 96]: 96-12: Gate 2 approved by the operator (relayed by the orchestrating session); G2-11 changed to 1 member / N members, every other item at its recommendation, no contrast exceptions
- [Phase 99]: 99-07: Gate 1: merchant placement (a), the floating button in the sticky dock
- [Phase 99]: 99-07: Gate 1: legendary chip is amber (--qb-warning on --qb-warning-fg), as the signed-off render draws it; D-09's gold not followed
- [Phase 99]: 99-07: Gate 1: item 20 server quantity validation is fixed in phase 99 by plan 99-21, not deferred
- [Phase 100]: [100-05] O-1 accept: reach rule is exactly D-02; ordinary account on another board stays reachable (G-02 residual)
- [Phase 100]: [100-05] O-3: peer Admin, own name and email, and own password reset are reachable and allowed
- [Phase 100]: [100-05] O-4 toast: limiter before any write; a refusal is a redirect with an Error toast; 429 tests change
- [Phase 100]: [100-05] O-12 toast: failed Platform Create New User redirects with an Error toast
- [Phase 100]: [100-05] O-13 dev-setting: EmailStats capture seam is a Development-only ResendBaseUrl setting
- [Phase 100]: Gate 1 wording: One-Shot (6a yes), Dungeon Master (6b yes), Admin on Admin/Users (6c yes); operator approved all recommendations
- [Phase 100]: Gate 1 copy changes applied: item 8 Remove sentence, 9 password hint, 19 Reset Password cancel relabelled only, 20 Refresh Email Stats; 16 left-aligned slots, 18 outline yes, header Name
- [Phase 103]: [103-12] Gate 1: Direction A approved (64px seal with the status glyph in the card body, plain title, seal edge kept)
- [Phase 103]: [103-12] Gate 1: button roles approved as drawn — Home the one wood primary (Log in on the anonymous 403), Go back/Log out/Log in neutral, Switch board informational; anonymous 403 keeps the contract order (Log in middle, Home rightmost); phone primary first
- [Phase 103]: [103-12] Gate 1: phone layout approved (one full-width column, brand-only static bar, footer); no copy changes; all mocks at v1, answers in gate1/answers.json
- [Phase 103]: [103-13] the reference hint on the error page takes the card colour (--qb-fg), not the muted tone, because the muted tone measured 4.25:1 over the lightest board pixel
- [Phase 103]: [103-13] the error page's Log out form opts into the site script's submit lock (data-disable-on-submit); the lock is opt-in, not on every form
- [Phase 104]: [104-05] signup creation is guarded once in PlayerSignupRepository.AddAsync, since a follow-up import bypasses the service
- [Phase 104]: [104-13] Gate 1 item 1 = A (operator): on a phone, an event that allows spectators shows the four answer buttons as a two-by-two grid (Yes, Spectate / Maybe, No) with one column below 360px; this amends locked D-06 (full-width stack) with the operator's explicit consent
- [Phase 104]: [104-13] Gate 1 item 9 = B (operator): the Spectating figure sits on its own line with the eye icon and no leading dot; this drops the dot from locked D-07's wording with the operator's explicit consent. Other Gate 1 items take their defaults (= recommendations)

### Roadmap Evolution

v8.0 shipped exactly as originally roadmapped: 7 phases (65–71), 26 plans, 100% requirement coverage (21/21), no orphans, no ad-hoc scope additions. Full evolution history archived in `.planning/milestones/v8.0-ROADMAP.md`.

- Phase 78 added 2026-08-26: Link Preview Foundation and Quest Cards — Open Graph / Twitter Card unfurls for quest links, gated behind signed share links.
- Phase 79 added 2026-08-26: Character and Contact Link Cards — extends the signed-link mechanism to characters and contacts, including portrait images and the `IsRevealed` spoiler gate.
- Phase 80 added 2026-08-27: Contact Categories — group NPCs under named headings on the Contacts index. From a board user's feature request relayed by the operator.
- Phase 81 added 2026-08-27: Contact Tags and Filtering — many-to-many free-form tags on contacts plus a filter on the index. Same request; the requester staged it after categories, so it is a separate phase and may stay unplanned.
- Phase 82 added 2026-08-29: Personal Cross-Board Event Agenda — every upcoming event across all boards a member belongs to, board named on every row. Raised during Phase 77's discuss pass and deliberately kept off that page.
- Phase 83 added 2026-08-30: Availability Surface Naming and Placement — rename the pair to "My Agenda" / "Board Availability" and move the board-scoped overview's nav entry under the Dungeon Master menu. Naming and discoverability only; a DM-only permission gate was considered and rejected because it would hide less than the agenda already shows.
- Phase 84 added 2026-09-17: Calendar Feed Foundation and Event Subscription — a personal, token-authenticated `text/calendar` feed carrying every event from every board the reader belongs to, subscribable from the Account Profile page on both layouts. Raised by the operator; one-way subscription only, deliberately not CalDAV.
- Phase 85 added 2026-09-17: One-Shot Quests in the Calendar Feed — adds the reader's quest sessions to the same feed, restricted to boards where `BoardType` is `OneShot` at the operator's instruction. Split from 84 because no cross-board quest read exists yet and the board-type predicate is independent of membership.
- Backlog 999.1 parked 2026-09-18: Voting from a Phone Calendar Entry — operator asked whether a vote could be cast in the phone calendar entry itself and flow back to the board. Answered no for the shipped subscription: an `.ics` URL subscription is one-way and every major client renders it read-only, so no feed property produces an RSVP button. The two routes that would work (iMIP email invitations, which need inbound mail this codebase does not have; or a token-linked tap-through page, which reverses 84 D-10 and makes a leaked feed address write-capable) were both judged disproportionate for now. Quest date voting is unreachable on any route because the feed carries finalized quests only.
- Phase 86 added 2026-09-18: Viewer-Local Times and Correct Job Scheduling — render real instants in the viewer's browser timezone (client-side `<time>` + `Intl`, operator's decision) and give the three Hangfire sweeps an explicit `TimeZoneInfo`. Raised from the UTC "Last fetched" timestamp on the Profile page; investigation also found the container sets no `TZ` and Hangfire cron defaults to UTC, so the sweeps never ran at the CET/CEST hour their comments claim. Both halves ship together because classifying every `DateTime` as a real instant or naive wall-clock is the shared bulk of the work.
- Phase 87 added 2026-09-21: Cross-Board Deep Link Recovery -- a member following a link to another board they belong to should land on the page instead of a 404. Raised by the operator from live two-board use, and explicitly a revision of the strict session-scoped tenancy decision rather than a bug against it. The 18 global query filters keyed on `ActiveGroupId` make a foreign-board read indistinguishable from a nonexistent one, so the controller cannot answer differently today. Phase 82's Agenda confirm-then-switch modal is the pattern to generalise; the non-negotiable constraint is that a non-member must see no new signal, so the recovery flow cannot become a board-membership oracle.
- Phase 88 added 2026-09-30: Calendar Feed Times Anchored to the Board Timezone -- a quest set to 18:00 on the board shows as 19:00 on the operator's phone and 20:00 on a friend's. The feed writes timed entries as floating local time with no zone (Phase 84 D-01), and at least some clients read floating time as UTC. D-01's reason for avoiding a timezone went away once Phase 86 introduced `IBoardClock`'s board zone. This deliberately reverses the test-pinned floating-time contract, so the guard tests get rewritten, not deleted. Proving the fix needs real phones.
- Phase 89 added 2026-10-04: Pull-Based Release Deployment -- move production deploys from a push to a pull, following the operator's `ing-dashboard` project. Today the `deploy` job in `binary-release.yml` runs on a self-hosted GitHub Actions runner on the production App CT, which calls a server-only `deploy.sh`. That script wipes `/opt/questboard` and unzips the release, with no integrity check, health check or rollback. Instead, a systemd timer on the server checks the public releases API, verifies the archive, installs it into a versioned directory, confirms `/health`, and rolls back when it safely can. The runner is then removed so GitHub has no handle on the server. It is a port rather than a copy, because this app migrates on startup rather than from a separate migration bundle.
- Phase 90 added 2026-10-06: Server OS and Database Platform Upgrade -- move the App CT (Ubuntu 24.04) and the SQL CT (Ubuntu 22.04 + SQL Server 2022) to supported OS and database versions, with target versions decided in discuss-phase. Raised by the operator after CI moved to `ubuntu-26.04` (PR #159). Research in `.planning/research/ubuntu-26.04-ct-upgrade.md`: the Proxmox host (PVE 9.2.5, pve-container 6.1.11) already supports 26.04 guests; .NET 10 is in the 26.04 archive; SQL Server 2022 supports only Ubuntu 20.04/22.04 and SQL Server 2025 supports 22.04/24.04 but not 26.04. The hard deadline is the SQL CT leaving 22.04 before its standard support ends (about mid-2027).
- Phase 91 added 2026-10-15: Linked Boards with a Shared Calendar -- a super admin links two or more boards of the same `BoardType` in the Platform area, and `/calendar` on each linked board then shows every linked board's events and quests, marked by board. Raised by the operator: the same players run several campaigns as separate boards, and a new one-shot board must not book a date the existing board already has. Scoping found `_Calendar` rendered by desktop `Calendar/Index` and by the Quest Details date-vote calendar on both layouts, while `Calendar/Index.Mobile.cshtml` builds its own agenda list, so the change reaches past the partial. Same-type-only holds for good because `BoardType` cannot be edited after creation. Visibility for non-members of a linked board, the link model and whether the date-vote calendar also shows linked dates are left to discuss-phase.
- Phase 92 added 2026-10-15: Move a Quest or Event to a Linked Board -- a super admin moves an existing quest or event to another board in the same link group, from its Details page. Raised by the operator at the end of Phase 91's discussion and kept out of Phase 91 on purpose, because that phase is read-only and a move is a cross-board write. Open questions for discuss-phase: signups tied to board-scoped characters and to players who may not be on the target board, events in a recurring series, the feed revision a board change raises, and whether people are notified.
- Phase 93 added 2026-10-20: Per-Board Page Selection and Home Page -- in the Platform area a super admin chooses which pages each board offers (Shop, Contacts, Players, Characters, Quest Log, Events, Calendar and the like) and which page the board opens on. The quest list stays the default, and at least one board can open on `/calendar`. Raised by the operator. Scoping found that boards have no per-board settings yet, and today's board-type gating lives only in the two layouts' menus: `ShopController` and `PlayersController` have no board-type check, so `/shop` and `/players` still open on a Campaign board when typed. The home page has to reach `HomeController.Index`, the navbar brand in both layouts, and the `Quest/Index` fallbacks in `GroupPickerController` and `MoveController`. Open questions for discuss-phase: which pages can be switched off, how toggles relate to board type, what a switched-off URL returns, links and dependent flows (signup characters, gold) that point into a switched-off page, whether the calendar feed and My Agenda follow the toggles, and whether the home page is per board or shared by a linked set.
- Phase 94 added 2026-10-30: Whole-App UI Review and Unification -- run the `senior-frontend` skill over every view, desktop and mobile, to fix, unify and where it pays off upgrade the UI. Raised by the operator. Scoping found 133 `.cshtml` files (55 mobile twins), 48 stylesheets of about 8,900 lines with only 18 custom properties against about 615 hex colours and 814 `!important`, 97 inline `style` attributes, 43 views with inline scripts, and no CSP header, which the skill otherwise assumes. Open questions for discuss-phase: unify within today's look or settle a new visual direction first, how to split the work into per-area phases, Bootstrap and Font Awesome (SRI, self-hosting, v4 shim), whether inline scripts and styles move out ahead of a later CSP phase, whether any mobile twins merge into responsive views, and the accessibility bar.
- Phase 102 added 2026-11-11: Board deletion -- deleting a member-less board currently 500s because quests, characters, events and other board-owned rows have no delete rule; delete what belongs to the board, unlink what must outlive it, keep the no-members guard. Reported by the operator.
- Phase 103 added 2026-11-18: Themed Error Pages -- serve a themed error page for failed requests with Back, Home (`/`) and Log out buttons; prompted by the plain 404 a member gets when a link points to a board other than the active one. Reported by the operator.
- Phase 104 added 2026-12-03: Spectator event signup -- let a member answer an event as a spectator, a fourth choice beside Yes / Maybe / No. Feature request from a board user relayed by the operator. Whether a spectator counts toward attendance totals, quest seats and the waitlist, and how the calendar feed labels it, are left to discuss-phase.
- Phase 105 added 2026-12-17: Event answers and availability follow-up fixes -- close the residuals from phases 103 and 104: cancelled events refuse answers, past events hide the answer buttons, the quest free-seat signup save error, answer-button feedback, double submits and labelling, unrecognised answers shown as No, the narrow pinned column and sticky-header overlap on desktop Board Availability, and the phone roster button label. Recommended by the orchestrator from the phase 104 Gate 2 and review notes.
- Phase 104 planned 2026-12-03: 8 plans in 3 waves (104-01..104-08), plan check passed; ready to execute once Phase 103 is finished. Current Position is left on Phase 103 while it is still executing.

### Pending Todos

None captured for v8.0. Two small deferred toolbar features (EDITOR-07/08/09 — strikethrough, horizontal rule, cheatsheet link) logged in `.planning/PROJECT.md` Requirements → Active for a future milestone to pick up if requested.

### Blockers/Concerns

None open for v8.0. Carried forward from prior milestones, still unresolved:

- `GroupSessionMiddleware` redirects on all HTTP verbs including POST — a POST-body data-loss risk if the session expires mid-submission; flagged by code review during Phase 31, not yet fixed.
- `Areas/Platform/Views/Shared/_Layout.Platform.Mobile.cshtml` appears to be dead code (Platform area's `_ViewStart.cshtml` never selects it) — discovered during Phase 42 research, deliberately left unfixed as out-of-scope for that phase. See PROJECT.md Known Issues.
- `GuildMembersController.Edit` POST's `SetAsMainCharacterAsync` demotion guard can never be true (dead code, predates Phase 56) — found during Phase 56 verification, flagged as a separate follow-up task, not yet actioned. See PROJECT.md Known Issues.

New as of 2026-09-22:

- Several unit tests pin a `FakeBoardClock` to a fixed date but build their fixtures from `DateTime.UtcNow`, so the gap they assert shrinks by a day for every real day that passes. `QuestServiceTests`' three completed-quest tests were fixed after one went red two days after being written; `EventSeriesMaterializationTests`, `GroupRepositoryTests`, `EmailConfirmationJobGuardTests`, `EventSeriesServiceTests` and `DailyReminderJobTests` still carry the construction. Not urgent, but each will fail on its own schedule.
- Phase 87's human verification carries three items the operator accepted conditionally rather than proved: the board-switch banner was checked with a Pixel 8 user-agent override at 375x812 rather than on a physical device; the picker-skip path has not yet been re-checked live since its SuperAdmin gate was removed on 2026-09-28 (the operator's own account now exercises it); and the overall approval was "approved for now, tell me if anything is broken". If friction is reported later, the useful question is which part — the switch being unasked-for reopens a design decision, the banner is styling.

New as of 2026-10-01 (Phase 88):

- **Rolling back v5.3.3 lowers published revisions.** Redeploying v5.3.2 would publish SEQUENCE:1, and running the migration's `Down()` then `Up()` would reset every row to revision 2. Either lowers entries clients already hold at a higher SEQUENCE, so they would ignore every later change. Any rollback must be followed by a forward fix, not left in place.
- **SQL Server concurrency path is unexercised.** The `UPDATE … WHERE FeedRevision = @original` predicate and its rollback have only been proven on the InMemory provider; UAT's optional two-tab check was dropped. The failure mode is narrow and only ever bumps upward.
- **Phase 88 code-review info items are open, all optional:**
  - stale "five-field VEVENT" comment
  - garbled ETag comment
  - availability re-post re-stamps from ambient `DateTime.UtcNow`
  - an unset `LastRevisedAt` would publish year 1
  - the SEQUENCE-only "(maybe)" marker limitation is missing from `.claude/architecture.md`

New as of 2026-10-06 (Phase 89):

- **Phase 89 code-review info items IN-01..IN-08 are open, all optional** (see `89-REVIEW.md`): setup adoption stops the app outside the rescue trap; the release job depends on a live third-party download; the original `build` job in `dotnet.yml` keeps tag-pinned actions and persisted credentials; `Degraded` health is accepted without being reported; migrator exit codes collapse into `database_unreachable`; a poll colliding with a manual install marks the poll unit failed; `mktemp -u` for the link swap and post-extraction symlink checks could be tighter.
- **`ubuntu-latest` moves to Ubuntu 26 from 2026-10-19.** The release pipeline and all Phase 89 jobs are pinned to `ubuntu-24.04`; the original `dotnet.yml` `build` job and `docker-publish.yml` still float. A follow-up task was offered to pin them.
- **Only the installed, idle and manual-rollback paths have run in production.** Unhealthy auto switch-back, halted and refused rows are proven by offline flow tests and the real-SQL CI tests only.

New as of 2026-10-17 (Phase 91):

- **Three Phase 91 checks are held for a human, none blocking:** event chips and the cancelled styling on real data (the local DB has no events); the legend and "Also showing" lines with 4+ linked boards (only 3 One-Shot boards exist locally); a physical phone (checked with an emulated Android UA at 390x844). All three are covered by automated facts.
- **Board edits can now fail in a narrow race.** With the concurrency token, a board-settings edit fails on save if a super admin links or unlinks that same board between the edit's read and its write. No data is lost and resubmitting works.
- **The local test suite can fail en masse with `inotify` errors.** The per-user limit is 256 instances, and other processes (a `Cabinet.BrowserTests` run, desktop sessions) can exhaust it. Re-run with `DOTNET_USE_POLLING_FILE_WATCHER=1`; it is not a code failure.

New as of 2026-10-21 (Phase 93):

- **Resolved 2026-10-22: the four real-phone checks passed** on the operator's phone after v5.7.0 shipped (`93-UAT.md` 4/4). The two mobile colour findings from the local run (dim refusal red, Bootstrap-blue switches) were fixed in `platform-group.mobile.css`.
- **Phase 93 code-review info items IN-01..IN-05 are open, all optional** (see `93-REVIEW.md`); the UI review's three warnings are in `93-UI-REVIEW.md`. Nyquist validation (`/gsd-validate-phase 93`) was not run.

### Quick Tasks Completed

| # | Description | Date | Commit | Directory |
|---|-------------|------|--------|-----------|
| 260713-js8 | Add re-crop trigger for existing profile images (Characters, Contacts, DM Profile) and fix backend gaps that would drop or wipe crop-only submissions | 2026-07-13 | d2f2f95 | [260713-js8-add-re-crop-trigger-for-existing-profile](./quick/260713-js8-add-re-crop-trigger-for-existing-profile/) |
| 260714-b0w | Waitlist table missing on quest details/manage pages when quest is finalized, or 'No' votes not showing in waitlist | 2026-07-14 | 79e76cb | [260714-b0w-waitlist-table-missing-on-quest-details-](./quick/260714-b0w-waitlist-table-missing-on-quest-details-/) |
| Phase 83 P01 | 15min | 3 tasks | 4 files |
| Phase 83 P02 | 20min | 3 tasks | 5 files |
| 260831-hz9 | Fix cross-tenant note-injection in ContactsController.AddNote | 2026-08-31 | f732fb81 | [260831-hz9-fix-cross-tenant-note-injection-in-conta](./quick/260831-hz9-fix-cross-tenant-note-injection-in-conta/) |
| 260831-mcb | Contact tags: show tags only for owned contacts by default; non-owned contacts' tags hidden unless the existing ShowHidden toggle is on (universal rule for all DM-tier viewers) | 2026-08-31 | b8b4da56 | [260831-mcb-contact-tags-show-tags-only-for-owned-co](./quick/260831-mcb-contact-tags-show-tags-only-for-owned-co/) |
| 260831-fast | Hide the contact tag filter bar entirely when no tags are visible to the viewer (follow-up to 260831-mcb) | 2026-08-31 | 355e51d4 | — |
| 261019-gff | Add Move to Linked Board control to the Quest Manage page (desktop and mobile, super admins only, under the visible action row) | 2026-10-19 | ea699408 | [261019-gff-add-move-to-linked-board-control-to-the-](./quick/261019-gff-add-move-to-linked-board-control-to-the-/) |
| 261019-jba | Desktop Quest Manage: "View Public Page" card renamed to "DM Controls" and now holds View Public Page, Create Follow-Up Quest, Send Reminder and Move to Linked Board (desktop only; mobile Manage intentionally unchanged by operator decision) | 2026-10-19 | 5a8a4043 | [261019-jba-dm-controls-card-on-desktop-quest-manage](./quick/261019-jba-dm-controls-card-on-desktop-quest-manage/) |
| 261019-plu | Bound contact tag parsing before validation (closes Phase 81 security finding T-81-12: over-long tag field no longer parsed; linear de-duplication; weak cross-board no-op test fixed) | 2026-10-19 | c9cf438d | [261019-plu-bound-contact-tag-parsing-before-validat](./quick/261019-plu-bound-contact-tag-parsing-before-validat/) |

## Deferred Items

Items acknowledged and carried forward across milestone closes.

| Category | Item | Status | Deferred At |
|----------|------|--------|-------------|
| requirement | EMAIL-04 — digest session reminder (multiple same-day quests → one email) | Still deferred — same-day quests have never occurred in over a year of operation | v4.0 close |
| requirement | REMIND-02 — combined reminder for multi-quest days | Still deferred — same as EMAIL-04 | v4.0 close |
| tech debt | `GroupSessionMiddleware` redirects on POST — data-loss risk if session expires mid-submission | Still deferred — flagged by code review in Phase 31, not yet fixed | v5.0 close |
| requirement | EMAILMD-02 — real Outlook desktop verification for all 3 quest email templates | Deferred — untestable without production access (real relay + real AppUrl); Gmail-confirmed via operator override for Quest Finalized directly, Session Reminder/Waitlist Promoted on shared-engine grounds | v8.0 close |
| requirement | CALFEED real-device subscription check — a real phone actually subscribing via iOS Calendar, Google Calendar and Outlook, what iOS names the calendar, refresh latency, and a camera QR scan | Partly verified 2026-09-30 during Phase 88's production check (v5.3.2; see `88-UAT.md`). **Google Calendar:** a real subscription fetches and renders the board's times. An entry it already held did not correct itself in the time waited, and only a new subscription address fixed it, because Google caches a subscribed calendar per address. **Apple Calendar:** a direct iPhone subscription fetches and renders the zoned entries (confirmed with Time Zone Override). **Still unobserved:** Outlook, what iOS names the calendar, a camera QR scan, and any refresh latency. No latency figure was measured, and none may be promised in copy | v9.0, Phase 84 (updated Phase 88) |
| verification | Phase 87 board-switch banner on a physical phone — the mobile pass used a Pixel 8 user-agent override at 375x812, and this codebase selects mobile views by user agent rather than viewport, so emulation never exercises the real twin | Deferred — operator approved conditionally ("approved for now"); three defects the full suite missed were already found by the UA-override pass, so the surface has a demonstrated history of failing only in the browser | v9.0, Phase 87 |
| verification | Phase 87 group-picker skip path, live, after a lapsed session | Pending operator re-check once the fix deploys. This was recorded as unreachable from the operator's SuperAdmin account because the skip was gated on `!isSuperAdmin`. The operator then reached it anyway on 2026-09-28 — a lapsed session plus a click on a quest from their own board landed on the picker — which exposed the gate as a bug contradicting D-12 rather than a limit of the check. Gate removed; the skip now runs for SuperAdmins on boards they belong to, and a new integration fact confirms a SuperAdmin is still shown the picker for a board they are not a member of. The operator's own account is now a valid test of the path | v9.0, Phase 87 |
| verification | Phase 93 real-phone checks — Platform Edit switch rows, Move picker long names, a trimmed board's menus and pages, and mobile refusal-line legibility | Resolved 2026-10-22 — passed on the operator's real phone after the v5.7.0 release; mobile colour fixes applied | v9.0, Phase 93 |

## Session Continuity

Last session: 2026-12-04T12:39:27.906Z
Stopped at: Completed 104-20-PLAN.md
Resume file: None

## Operator Next Steps

- Run the Phase 102 manual UAT (`/gsd-verify-work 102`, items in `102-UAT.md`): a real delete of two throwaway "UAT …" boards on the local SQL Server, the Users Boards column, phone layout, Back-button state and the no-JS path. Then phase 102 can close
- Run the Phase 95 real-phone UAT (`/gsd-verify-work 95`); Phase 95 is executed (18/18) but stays open until it passes, and v6.0.0 waits on it
- Rotate the iPhone calendar subscription: revoke it on the Profile page, re-subscribe the iPhone with a fresh address, and delete the downloaded `.ics` file from Downloads. Its address was exposed in a session transcript (Phase 88 T-88-22, the only open threat)

- Use the board across two boards for a few minutes and say whether the automatic switch removes friction or is more surprising than the old 404 — Phase 87's approval was explicitly conditional on this
- Check the board-switch banner on a real phone; the mobile pass used a user-agent override, and this codebase selects mobile views by user agent rather than viewport
- Approve the `deploy` environment for v5.6.3 (Phase 81 follow-up — review fixes, security audit, tag-field bound; merged as #164 and tagged on merge commit 0e3d706a); v5.6.2 (#163) is live in production
- `mssql-dev` is running and the local database holds Phase 92 test data (two "UAT test link" sets, quests 991001/991002, event 1) — kept on purpose
- Phase 92 was not run through `/gsd-validate-phase 92` or `/gsd-ui-review 92`; both are optional
- Optionally pin the remaining `ubuntu-latest` CI jobs before 2026-10-19 (follow-up task offered in the Phase 89 session)
- Releases are now cut by tagging `main` and approving the `deploy` environment; the CT installs within ~5 minutes. When an outcome mail says an installer update is available, run `setup` from that release as root (see `docs/deploy.md`)
- Phase 78 (Link Preview Foundation and Quest Cards) is planned with 9 plans and ready to execute; Phases 79 and 90 are roadmapped but unplanned (90: discuss first — `/gsd-discuss-phase 90`)
- v9.0 has no fixed end state — run `/gsd-new-milestone` only when you decide to cut it
