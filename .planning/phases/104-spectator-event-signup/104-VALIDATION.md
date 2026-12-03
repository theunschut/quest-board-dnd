---
phase: "104"
slug: "spectator-event-signup"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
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

Filled per decision; plan task IDs are bound in the PLAN files' `<verify>` blocks.

| Decision | Behavior | Test Type | Automated Command | File Exists | Status |
|----------|----------|-----------|-------------------|-------------|--------|
| D-01 | Quest endpoints (`ChangeVote`, `UpdateSignup`, signup POST) refuse Spectator; domain/repository backstops | integration + unit | `dotnet test QuestBoard.IntegrationTests --filter "FullyQualifiedName~QuestSpectatorVoteGuard"` | ❌ W0 | ⬜ pending |
| D-01 | Every `VoteType` member classified quest-valid or not (tripwire) | unit | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~VoteTypeExtensionsTests"` | ❌ W0 | ⬜ pending |
| D-01 | Waitlist ordering unchanged | unit | `dotnet test QuestBoard.UnitTests --filter "FullyQualifiedName~WaitlistOrdering"` | ✅ | ⬜ pending |
| D-03 | Create/Edit checkbox persists; migration backfills false; snapshot in sync; toggle does not bump `FeedRevision` | integration + unit | `--filter "FullyQualifiedName~EventFormMarkupTests"`, `~MigrationPreflightTests`, `~FeedRevisionStamperTests` | ✅ extend | ⬜ pending |
| D-04 | `SetAvailability` refuses Spectator on non-allowing event; repository backstop | integration + unit | `--filter "FullyQualifiedName~EventsControllerIntegrationTests"`, `~EventSignupRepositoryTests` | ✅ extend | ⬜ pending |
| D-05 | Retained spectators listed after the option is switched off; no Spectate button | integration | `--filter "FullyQualifiedName~EventDetailsAvailabilityRenderTests"` | ✅ extend | ⬜ pending |
| D-06 | Button order Yes · Spectate · Maybe · No; Spectator status badge | integration | same | ✅ extend | ⬜ pending |
| D-07 | `SpectatorCount` separate; "· N Spectating" only when allowed, incl. 0 | unit + integration | `~EventsOverviewAggregationTests`, `~EventsOverviewControllerIntegrationTests` | ✅ extend | ⬜ pending |
| D-08 | `ClassifyCell` Spectator state + tripwire; cell partial on Index, Index.Mobile, Agenda, Agenda.Mobile; legend | unit + integration | `~CrossBoardAgendaTests`, `~AgendaMobileRenderTests`, `~EventsOverviewControllerIntegrationTests` | ✅ extend | ⬜ pending |
| D-09 | Auto-created rows stay unconfirmed Yes | unit | `~GroupRepositoryTests`, `~EventSignupRepositoryTests` | ✅ | ⬜ pending |
| D-10 | Feed SUMMARY " (spectating)"; quest entry no suffix | unit + integration | `~CalendarFeedWriterTests`, `~CalendarSubscriptionFeedTests` | ✅ extend | ⬜ pending |
| D-11 | Only SUMMARY differs; answering moves only reader's stamp, never SEQUENCE | integration | `~CalendarFeedEventRevisionTests` | ✅ extend | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] New `QuestSpectatorVoteGuard*` integration tests for the three quest endpoints
- [ ] New `VoteTypeExtensionsTests` tripwire (every enum member classified)
- [ ] Extend `ClassifyCell` coverage to all `VoteType` values

Existing infrastructure (`WebApplicationFactoryBase`, `AuthenticationHelper`, `TestDataHelper`) covers fixtures; no framework install needed.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Phone layout of Event Details buttons and Board Availability Spectator cell | D-06, D-08 | `.Mobile.cshtml` views are user-agent selected; devtools emulation never serves them | Open Event Details and Board Availability with a real mobile user agent; check Spectate stacks full-width and the cell shows eye icon + "Spectator" |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 180s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
