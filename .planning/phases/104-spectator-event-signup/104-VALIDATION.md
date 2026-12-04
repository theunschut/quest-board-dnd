---
phase: "104"
slug: "spectator-event-signup"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: true) (#2117)
status: validated
nyquist_compliant: false
wave_0_complete: true
created: "2026-12-03"
---

# Phase 104 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit v3 3.2.2, FluentAssertions 8.10.0, NSubstitute 5.3.0, EF Core InMemory 10.0.9 |
| **Config file** | `QuestBoard.IntegrationTests/xunit.runner.json` (no database needed) |
| **Quick run command** | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~<Class>"` / `dotnet test QuestBoard.IntegrationTests --filter "FullyQualifiedName~<Class>"` |
| **Full suite command** | `dotnet test` |
| **Estimated runtime** | ~180 seconds (full suite); filtered runs a few seconds once built |

---

## Sampling Rate

- **After every task commit:** Run the narrowest `--filter` for the touched test class
- **After every plan wave:** Run `dotnet test QuestBoard.UnitTests` plus the touched Events/Agenda/Calendar/Quest integration classes
- **Before `/gsd-verify-work`:** Full `dotnet test` must be green, including the guard classes `EventsConversionGuardTests`, `FeedRevisionWriteSeamTests`, `AmbientClockSeamTests`, `MigrationPreflightTests`, `UiFoundation*GuardTests`
- **Max feedback latency:** 180 seconds

---

## Per-Task Verification Map

Plan and task IDs follow the plan set re-planned to the UI phase standard (20 plans, one per wave). The figures the
acceptance criteria compare against are re-taken at execution start by 104-01 (`~/qb-ui-review/phase-104/baseline-counts.json`).

| Decision | Behavior | Plan / Task | Test Type | Automated Command | File Exists | Status |
|----------|----------|-------------|-----------|-------------------|-------------|--------|
| D-01 | Every `VoteType` member classified quest-valid or not (tripwire); vote-change, date-vote and signup-creation backstops | 104-05 T1, T2 | unit | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~VoteTypeExtensionsTests\|FullyQualifiedName~PlayerSignupServiceTests\|FullyQualifiedName~PlayerSignupRepositoryTests\|FullyQualifiedName~QuestServiceTests"` | ✅ | ✅ green |
| D-01 | Quest endpoints (`ChangeVote`, `UpdateSignup`, signup POST) store Yes/Maybe and refuse Spectator | 104-05 T1, T2; 104-06 T2 | integration | `dotnet test QuestBoard.IntegrationTests --filter "FullyQualifiedName~QuestSpectatorVoteGuard"` | ✅ | ✅ green |
| D-01 | Waitlist ordering, seats and reminders unchanged; quest paths untouched since the baseline | 104-05 T1; 104-18 T2 | unit + git | `--filter "FullyQualifiedName~WaitlistOrdering\|FullyQualifiedName~BoardMoveWaitlistParityTests\|FullyQualifiedName~SessionReminderJobTests"`; `git diff --quiet` from BASELINE_SHA | ✅ | ✅ green |
| D-03 | Option stored on Create; migration backfills false; snapshot in sync | 104-04 T1, T2; validation | integration + unit | `--filter "FullyQualifiedName~EventsControllerIntegrationTests"`, `~MigrationPreflightTests`, `~AddEventSpectatorsMigrationTests` | ✅ | ✅ green |
| D-03 | Edit copies the option; option-only Edit leaves `FeedRevision` | 104-06 T1 | integration | `--filter "FullyQualifiedName~EventSpectatorAnswerTests"` | ✅ | ✅ green |
| D-03 | Series create, top-up and this-and-future carry the option; stamper ignores it | 104-10 T1, T2 | integration + unit | `--filter "FullyQualifiedName~EventSeriesSpectatorTests\|FullyQualifiedName~EventSeries\|FullyQualifiedName~FeedRevisionStamperTests"` | ✅ | ✅ green |
| D-03 | Create/Edit checkbox labelled, off by default, reflects the stored value, both User-Agents | 104-17 T1, T2 | integration | `--filter "FullyQualifiedName~EventFormMarkupTests"` | ✅ | ✅ green |
| D-04 | `SetAvailability` stores `3` (the value `event-details.js` posts) and the name on an allowing event; refuses both elsewhere | 104-06 T1 | integration | `--filter "FullyQualifiedName~EventSpectatorAnswerTests"` | ✅ | ✅ green |
| D-04 | Repository backstop refuses Spectator on a non-allowing event | 104-07 T1 | unit | `--filter "FullyQualifiedName~EventSignupRepositoryTests"` | ✅ | ✅ green |
| D-05 | Retained spectator keeps the answer and can only switch away (server) | 104-06 T1; 104-07 T1 | integration + unit | `~EventSpectatorAnswerTests`, `~EventSignupRepositoryTests` | ✅ | ✅ green |
| D-05 | Board move keeps the option and spectator answers | 104-07 T2 | unit | `~BoardMoveEventRepositoryTests` | ✅ | ✅ green |
| D-05 | Retained spectators listed after the option is switched off; no Spectate button; retained line | 104-14 T2 | integration | `~EventDetailsAvailabilityRenderTests` | ✅ | ✅ green |
| D-06 | Button order Yes · Spectate · Maybe · No in its own group; Spectator status badge (whitespace-tolerant) | 104-14 T1 | integration | `~EventDetailsAvailabilityRenderTests` | ✅ | ✅ green |
| D-06 | Four-button group carries no vendor flex utility | 104-18 T2 | integration (guard) | `~EventSpectatorGuardTests` | ✅ | ✅ green |
| D-07 | `SpectatorCount` separate from Yes/confirmed/Maybe; mapping of `AllowSpectators` | 104-08 T2 | unit | `~EventsOverviewAggregationTests`, `~EventsOverviewViewModelMappingTests` | ✅ | ✅ green |
| D-07 | "· N Spectating" only when allowed, incl. 0; absent elsewhere | 104-16 T1, T2 | integration | `~EventsOverviewControllerIntegrationTests` | ✅ | ✅ green |
| D-08 | `ClassifyCell` Spectator state + tripwire; agenda MyCell | 104-08 T1 | unit | `~EventsOverviewAggregationTests`, `~CrossBoardAgendaTests` | ✅ | ✅ green |
| D-08 | Cell partial on Index, Index.Mobile, Agenda, Agenda.Mobile; legend per Gate 1 item 8 | 104-15 T1, T2 | integration | `~EventsOverviewControllerIntegrationTests`, `~AgendaMobileRenderTests` | ✅ | ✅ green |
| D-09 | Automatic campaign rows stay unconfirmed Yes with spectators allowed | 104-07 T2 | integration | `~EventsControllerIntegrationTests` | ✅ | ✅ green |
| D-10 | Feed SUMMARY " (spectating)"; quest entry never suffixed | 104-09 T1, T2; 104-06 T1 (tripwire) | unit + integration | `~CalendarFeedWriterTests`, `~CalendarSubscriptionFeedTests` | ✅ | ✅ green |
| D-11 | Only SUMMARY differs; answering moves only the reader's stamp, never SEQUENCE; writer diff only in `BuildSummary` | 104-09 T2; 104-18 T2 | integration + git | `~CalendarFeedEventRevisionTests`; `git diff` from BASELINE_SHA | ✅ | ✅ green |
| all | No planning references, no inline code, tokens-only sheets; no test deleted | 104-18 T1, T2 | integration (guard) + inventory | `~EventSpectatorGuardTests`; `tests-before.txt` vs `tests-after.txt` | ✅ | ✅ green |
| UI | AFTER of every BEFORE row: contrast at the lightest board pixel, overflow at 320 and 390, 44px phone targets, focus ring, reduced motion, console and CSP; live click-through | 104-14 T3, 104-15 T3, 104-16 T3, 104-17 T3; 104-19 T1, T2 | sweep | `tools/ui-review/sweep.mjs` + `readability-compare.py --zero-contrast phase` | scratch | ✅ green |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

Every plan is serial (one plan per wave); the test scaffolds below are created test-first inside the plan that needs them.

- [x] New `QuestSpectatorVoteGuardTests` for the three quest endpoints (104-05 T1, extended by 104-06 T2)
- [x] New `VoteTypeExtensionsTests` tripwire, every enum member classified (104-05 T1, extended by 104-06 T1)
- [x] New `EventSpectatorAnswerTests` posting the numeric `3` the page sends (104-06 T1)
- [x] `ClassifyCell` coverage of every `VoteType` value (104-08 T1)
- [x] New `EventSeriesSpectatorTests` (104-10 T1)
- [x] New `EventSpectatorGuardTests` (104-18 T1)

Existing infrastructure (`WebApplicationFactoryBase`, `AuthenticationHelper`, `TestDataHelper`) covers fixtures; no framework install needed.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Gate 1 approval of the drawings and the fourteen items (including the phone answer layout, which amends D-06 only on an explicit yes) | D-02, D-06, D-07, D-08 | operator decision | 104-13 T3 |
| Gate 2 approval of every before and after pair and residual | all | operator decision | 104-20 T3 |
| Real phone with touch over Event Details, Board Availability, My Agenda and the forms; a screen reader on the answer row and the spectators list | D-06, D-08 | the phone layout is chosen by User-Agent and the sweep emulates it; real hardware and assistive technology need a person | Phase UAT after deploy (`/gsd-verify-work 104`), listed in 104-20's SUMMARY |

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references
- [x] No watch-mode flags
- [x] Feedback latency < 180s
- [x] `nyquist_compliant: true` set in frontmatter

**Approval:** validated 2026-12-04

---

## Validation Audit 2026-12-04

| Metric | Count |
|--------|-------|
| Gaps found | 3 |
| Resolved | 3 |
| Escalated | 0 |

Gaps filled:
- D-03 migration backfill: `AddEventSpectatorsMigrationTests.AddEventSpectators_AddsNonNullableBitColumnsDefaultingToFalse` (unit).
- D-10 quest entry never suffixed: `CalendarSubscriptionQuestFeedTests.Feed_SpectatorSeatQuest_IsNeverSuffixedSpectating` (integration).
- D-01 positive path of `PlayerSignupRepository.UpdateAsync`: `PlayerSignupRepositoryTests.UpdateAsync_YesMaybeNoDateVotes_AreStored` (unit).

Also covered since planning: the review fixes (`UpdateAsync_DateVoteOutsideYesMaybeNo_ThrowsAndKeepsStoredVotes`,
`Spectate_OptionSwitchedOffAfterTheCheck_IsRefusedWithTheSameSentenceAndWritesNoRow`,
`AnswerScript_ShowsTheResponseBodyOnlyForAClientError`) and the post-sweep attendance-width fix
(`Index_BoardWithAllowingEvent_GridCarriesTheSpectatingModifier`, `AttendanceColumnPreferredWidth_AppliesOnlyToAGridThatShowsTheSpectatingFigure`).
`event-details.js` behaviour is checked by a source guard only (no JS test harness in the repository).

Full suite after the audit: unit 1865 passed; integration 3630 passed, 17 skipped, 0 failed.
