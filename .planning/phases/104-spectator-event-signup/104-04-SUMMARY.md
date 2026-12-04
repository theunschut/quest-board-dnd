---
phase: 104-spectator-event-signup
plan: 04
subsystem: events-storage
tags: [migration, allow-spectators, event-create, integration-tests]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-01 environment and baseline figures (B01, B02, B16); 104-03 frozen baseline, now stopped"
provides:
  - "AllowSpectators (bool, off by default) on EventEntity, EventSeriesEntity, Event, EventSeries and EventViewModel"
  - "AddEventSpectators migration: two AddColumn<bool> (bit NOT NULL default 0) on Events and EventSeries, matching DropColumn calls in Down"
  - "Create one-off facts proving the option reaches the stored event and defaults to off"
affects: [104-05, 104-06, 104-07, 104-10, 104-17]
tech-stack:
  added: []
  patterns: ["a stored option rides the existing by-name AutoMapper maps in both directions, so no profile changes"]
key-files:
  created:
    - QuestBoard.Repository/Migrations/20261204082919_AddEventSpectators.cs
    - QuestBoard.Repository/Migrations/20261204082919_AddEventSpectators.Designer.cs
    - .planning/phases/104-spectator-event-signup/104-04-SUMMARY.md
  modified:
    - QuestBoard.Domain/Models/Event.cs
    - QuestBoard.Domain/Models/EventSeries.cs
    - QuestBoard.Repository/Entities/EventEntity.cs
    - QuestBoard.Repository/Entities/EventSeriesEntity.cs
    - QuestBoard.Repository/Migrations/QuestBoardContextModelSnapshot.cs
    - QuestBoard.Service/ViewModels/EventViewModels/EventViewModel.cs
    - QuestBoard.IntegrationTests/Controllers/EventsControllerIntegrationTests.cs
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "The option belongs to each event and to a series template, never to the board; FeedRevisionStamper is untouched because the feed does not show it"
  - "No VoteType member and no answer path changed: existing answers keep their stored meaning"
status: complete
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 04: Allow-spectators storage Summary

A Dungeon Master's one-off Create post now carries the per-event "Allow spectators" option through the view model, the domain event and the entity into the database, and the schema gains the column on events and series templates in one generated migration, `AddEventSpectators`, with every existing row reading off. No view, stylesheet or controller changed.

## What changed

- **Property on five types.** `public bool AllowSpectators { get; set; }` on `EventEntity`, `EventSeriesEntity`, `Event`, `EventSeries` and `EventViewModel`, each with a plain-words comment (off by default; when on, members may also answer as a spectator, listed apart from players and never counted as attending). `EntityProfile` and `ViewModelProfile` map it by name; `EventsController.cs` is untouched, so an Edit post still leaves the stored option as it was until the Edit copy is added later.
- **Migration `AddEventSpectators`** (`20261204082919`), generated with the pinned local dotnet-ef 9.0.6 (the tools-older-than-runtime warning appeared as expected). Four statements: `Up` has two `AddColumn<bool>` calls (`EventSeries`, `Events`; `type: "bit"`, `nullable: false`, `defaultValue: false`) and `Down` has two `DropColumn` calls. `grep -c "migrationBuilder\."` prints 4. The snapshot gained one `AllowSpectators` property in the `EventEntity` block and one in the `EventSeriesEntity` block; the new Designer and the snapshot both carry `ProductVersion` 10.0.9, as B02 recorded. Nothing hand-edited, no raw SQL, no other scaffolded change.
- **Facts in `EventsControllerIntegrationTests`** (helper `GetEventAsync` reads the entity through the unfiltered seeding context): `Create_OneOff_WithAllowSpectatorsTicked_StoresTheOption` (posts `true` then the hidden `false`), `Create_OneOff_WithTheBoxUnticked_LeavesTheOptionOff`, `Create_OneOff_WithoutTheField_LeavesTheOptionOff`, `Create_TwoEventsOnOneBoard_EachKeepsItsOwnOption`. No existing assertion was edited or removed (125 insertions, 0 deletions in that file).

## Baseline keys compared

| Key | Baseline | Now |
|---|---|---|
| B01 `public bool AllowSpectators` in the five files | 0 each | one line in each of the five files |
| B02 migrations | no `*_AddEventSpectators.cs`; snapshot ProductVersion 10.0.9; no `AllowSpectators` in snapshot | one non-Designer migration file; ProductVersion 10.0.9 in Designer and snapshot; two `AllowSpectators` lines in the snapshot |
| B16 planning-reference scan | prints nothing | prints nothing over the five changed source files and the test file |

## Verification

| Check | Result |
|---|---|
| Task 1 verify, `EventsControllerIntegrationTests` | 30 passed (29 existing plus the tracer fact) |
| Task 1 verify, unit filter `Migrator`, `EntityProfileEnumCastTests`, `FeedRevisionWriteSeamTests` | 100 passed |
| `MigrationPreflightTests` (includes `ShippedModel_HasNoPendingModelChanges`) | 9 passed |
| Task 2 verify, integration filter (`EventsControllerIntegrationTests`, `EventDetails`, `EventsOverview`, `EventFormMarkupTests`) | 100 passed |
| Full `dotnet build QuestBoard.slnx` | 0 errors, 55 warnings (pre-existing xUnit1051 and similar) |
| Full `dotnet test QuestBoard.slnx`, `QuestBoard.UnitTests` | 1826 passed, 0 failed, 0 skipped |
| Full `dotnet test QuestBoard.slnx`, `QuestBoard.IntegrationTests` | 3571 passed, 0 failed, 17 skipped (total 3588) |

The test-run totals count theory rows, so they exceed the `--list-tests` inventory (1815 unit, 3579 integration); the 17 integration skips are pre-existing and none of this plan's facts skips. Port 8360 and 8361 were free throughout; the app was not started, so the migration has not yet been applied to the local database (the first start of the working tree applies it).

## Tracer

Task 1 was the tracer slice. The test was written first and failed (compile error CS1061, `EventEntity` had no `AllowSpectators`); after the property and migration it passed. It is committed as one commit because the red state does not compile. Auto mode is off, so the tracer gate was the tracer's own verify re-run, which passed before Task 2 expanded.

## Task commits

| Task | Commit | Message |
|---|---|---|
| 1 (tracer) | `7ed598ad` | feat(104-04): store the per-event Allow spectators option |
| 2 | `58498451` | test(104-04): pin the unticked, missing and per-event spectator option |
| 3 | docs commit | docs(104-04): complete allow-spectators storage plan |

## Deviations from Plan

None - plan executed exactly as written. Task 2's facts pinned behaviour Task 1 already delivered and passed on first run, so no property or mapping fix was needed.

## Auth gates

None.

## Known Stubs

None. The option is stored and read back but no form shows it yet (the checkbox arrives after Gate 1), which is the plan's stated scope.

## Threat Flags

None beyond the plan's register. The only action that binds `AllowSpectators` is the existing `DungeonMasterOnly` Create action; `Create_Get_PlayerAccess_ShouldBeBlocked` stays green. The migration is AddColumn-only with a default of off.

## Self-Check: PASSED

- Created files exist: both `20261204082919_AddEventSpectators` files and this SUMMARY.
- Commits `7ed598ad` and `58498451` exist on `milestone/v9-rolling-improvements`; no file was deleted by either.
- `git status` shows only the pre-existing untracked `.planning/phases/103-themed-error-pages/.gitkeep` outside this plan's docs files.
