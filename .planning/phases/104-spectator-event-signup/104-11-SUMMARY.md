---
phase: 104-spectator-event-signup
plan: 11
subsystem: ui-review-fixtures
tags: [fixtures, review-tooling, spectator, p104]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-02 fixtures and events104.mjs; 104-04 to 104-10 the AllowSpectators server work (column, Edit and series carry the option, SetAvailability accepts availability=3 only on allowing events)"
provides:
  - "Every allowing event of the P104 boards allows spectators, set through the app's own Edit endpoint as the board's Dungeon Master"
  - "Every planned spectator answer stored through SetAvailability exactly as event-details.js posts it"
  - "e-skirmish switched off with both spectators kept; the full AFTER-state fixture set for the Gate 1 drawings and the closing sweep"
  - "events104.mjs --allow, --spectate, --switch-off and --check --after; fixtures.json with allowSpectators, switchedOff and spectator answers"
affects: [104-12, 104-14, 104-15, 104-16, 104-17, 104-18, 104-19]
tech-stack:
  added: []
  patterns: ["fixture writes reproduce the page's own request from the account's own session and antiforgery token; idempotent re-runs read recorded state"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-11-SUMMARY.md
  modified:
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Fixture answers are keyed by the full account key (p104m04, p104player); the shorter mNN keys of 104-02 were renamed on load, and no other tool reads those keys"
  - "A Spectator answer keeps a roster row with an empty badge cell; the check pins that as the structural state before the Event Details slice"
  - "The after-check skips the three-answer-button count (104-14 changes it) and keeps the cancelled-occurrence no-button check"
status: complete
actuals:
  tokens: 4000
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 11: Spectator fixtures Summary

The P104 boards now hold every spectator state the Gate 1 drawings and the closing sweep need, written only through the
app's own Edit and SetAvailability endpoints as the fixture accounts, and proven live: a spectator's further post is
accepted where the option is on and refused with the 400 sentence everywhere else.

## What was built

All work is in the scratch root outside the repository (`events104.mjs`, `fixtures.json`); no repository source file was
created or changed, and `git status` for the three source projects and `tools/ui-review` stayed empty.

- **`--allow <keys|all-planned>`.** As the board's Dungeon Master with the event's board active, opens `/Events/Edit/{id}`,
  reads the form's antiforgery token and every rendered field (the markdown editor's value where the editor is attached),
  and posts them back urlencoded with `AllowSpectators=true` followed by the hidden `AllowSpectators=false` that a ticked
  checkbox sends. `EditScope` stays on the rendered only-this-event default. The post must redirect (302, not to the login
  or the Edit page). An event recorded as allowing, or one that was deliberately switched off, is not posted again.
- **`--spectate <keys|all-planned>`.** As each spectator with the event's board active, opens that event's Details page,
  reads the `request-verification-token` meta and the address on the page's own answer button, and posts a multipart
  `FormData` of `__RequestVerificationToken` and `availability=3`, which is the body `submitAnswer` in `event-details.js`
  builds for a click. Expects 200. An answer already recorded is not posted again.
- **`--switch-off <keys>`.** The same Edit post without any `AllowSpectators` field.
- **`--check --after`.** The existing roster and Board Availability checks, plus the spectator-era posts and the roster
  structure below.

## Fixture state (written to fixtures.json)

| Event | Allows | Spectators | Other answers |
|-------|--------|-----------:|---------------|
| e-empty | yes | 0 | none |
| e-rehearsal | yes | 0 | none (kept for the live click-through) |
| e-duel | yes | 1 (m04) | 2 Yes, 1 Maybe, 1 No |
| e-gallery | yes | 3 (m01, m02, p104player) | 1 Yes, 1 Maybe |
| e-watchers | yes | 2 (m05, p104long) | none: spectators only, the long unbroken name |
| e-skirmish | no (switchedOff) | 2 (p104player, m01) kept | 1 Yes |
| c-court | yes | 2 (p104player, m03) | automatic Yes rows for the other members, plus 1 Yes and 1 Maybe |
| a-final | yes | 12 (m01 to m12) | 3 Yes |
| a-melee | yes | 10 (m15 to m24) | 12 confirmed Yes, 3 Maybe: the longest count summary |
| e-vault, e-past, s-patrol (3 occurrences), q-session, q-session2 | never | 0 | unchanged players-only answers |

The 104-03 manifest was regenerated (`manifest.mjs`: 25 rows) and is byte-for-byte unchanged, so every row still resolves.

## Live results (both User-Agents, working tree on 8360)

- Allowing events that hold a spectator: a further `3` post from that spectator answers 200 and the answer is unchanged
  (e-duel 1, e-gallery 3, e-watchers 2, c-court 2, a-final 12, a-melee 10).
- e-empty and e-rehearsal are not posted to (they must stay unanswered); their flag is proven by the Edit redirect of
  `--allow` and by the four-button render 104-14 will assert.
- Non-allowing events refuse a `3` with 400 and the sentence "Spectating is not allowed for this event any more": e-vault
  (m01, whose Yes badge is still shown), e-past, all three s-patrol occurrences including the cancelled one, q-session and
  q-session2. e-skirmish refuses p104player's `3` after the switch-off while both p104player and m01 still appear in its
  roster. A refused member with no recorded answer (the third patrol occurrence) gets no roster row.
- Structural roster state before the Event Details slice: each spectator's name is in that event's Who's Coming roster with
  an empty badge cell (no Yes, Maybe or No), and every recorded players-only answer still shows its badge. On the campaign
  event the spectators keep a row without a badge while the other members keep their automatic Yes.
- Board Availability: each member is listed once on all four boards. A member whose only answer is a Spectator answer
  counts as holding an answer (the arena board lists 25 columns).

## Migration

The first start of the working tree on 8360 (run through the review runner, email suppression verified) reached
`/health` 200 with no error in its log, and the first Edit post carrying the option then saved, so the
`AddEventSpectators` migration applied cleanly to the local database on that start (the operator was told at 104-01).

## Deviations from Plan

**1. [Process] Tracer gate run as an in-place re-verify.** Auto mode is off, which would make the tracer a human-verify
stop, but the orchestrator ran this plan sequentially as autonomous with the tracer's evidence being its own verify. I
re-ran the tracer's idempotent steps (second `--allow` and `--spectate` logged "already ... not posted again") and the
`--check --after --only e-duel,e-vault`, all green, before the expansion task.

**2. [Rule 1 - Bug] Answer keys.** The plan's verify reads m04's answer under `p104m04` while 104-02 stored short `m04`
keys. The script now normalizes every record to the full account key on load (no other tool reads those keys) and
`events104.mjs` writes `p104mNN`.

No repository source change was needed. No auth gate occurred. Task 1 and Task 2 produced no repository commit (the files
are outside the repository); the only commit is the docs commit.

## Known Stubs

None.

## Threat Flags

None. Only existing endpoints were called, as the P104 accounts, on P104 event ids, each with its own antiforgery token.

## Self-Check: PASSED

- `events104.mjs`, `fixtures.json` and `manifest.json` present in the scratch root; `--check --after` exits 0 on all 16
  event records and 4 boards; the manifest is unchanged; no repository source file is modified.
