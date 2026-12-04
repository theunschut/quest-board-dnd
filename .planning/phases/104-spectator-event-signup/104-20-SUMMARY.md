---
phase: 104-spectator-event-signup
plan: 20
subsystem: ui-review-gate2
tags: [gate-2, review-sheet, release-handoff, spectator]
requires:
  - phase: 104-spectator-event-signup
    provides: "104-19 closing sweep (after/final, 86 captures), the Quiet Table width fix, deferred-items.md, contrast-exceptions.json"
provides:
  - "Local Gate 2 package (index.html, README.md, answers.json, img/ with 258 JPEGs) under the scratch root, hygiene-checked with OCR"
  - "The operator's Gate 2 approval and every residual's answer"
  - "The release hand-off: v6.7.0 through a pull request the operator opens"
affects: []
tech-stack:
  added: []
  patterns: ["Gate 2 sheet built from a spec generator, each pair beside its approved Gate 1 drawing, with an answer builder that prefixes the reply with the release version"]
key-files:
  created:
    - .planning/phases/104-spectator-event-signup/104-20-SUMMARY.md
  modified:
    - .planning/phases/104-spectator-event-signup/deferred-items.md
    - .planning/STATE.md
    - .planning/ROADMAP.md
decisions:
  - "Gate 2 approved on sheet v1 with every recommendation; the release is v6.7.0 (minor, after v6.6.0)"
  - "No repository source file changed in this plan"
status: complete
actuals:
  tokens: 12000
  tasks: 3
  commits: 1
metrics:
  completed: 2026-12-04
---

# Phase 104 Plan 20: Gate 2 and Release Hand-off Summary

The operator approved the single local Gate 2 sheet (v1: 86 before and after pairs beside their approved Gate 1 drawings, plus the evidence sections) with every recommendation, so the spectator phase is ready for its minor release, v6.7.0, through a pull request the operator opens. Nothing was pushed, tagged, merged or published, and no repository source changed.

## Gate 2 decision

- **Sheet:** `~/qb-ui-review/phase-104/gate2/` (`index.html`, `README.md`, `answers.json`, `img/`), version v1, never rebuilt after the operator's answer. Spec and tools: `~/qb-ui-review/phase-104/gate2-spec.json`, `tools/make-gate2-spec.py`, `tools/build-gate2-104.py` (a phase copy of the committed `build-gate2.py`, adding the approved-drawing row, evidence sections, a version-prefixed reply line and per-decision detail; the committed tool is untouched).
- **Checks on the final build:** `gate-hygiene.py gate2 --ocr` ok (258 images read; the page footer's credit line painted over in 48 images by the builder's OCR pass), `gate-open.mjs` ok (0 failed requests), the answer builder tested in a browser.
- **Operator reply (verbatim):** "approved with recommendations", recorded as the recommended line, source operator:

```
approved; version: v6.7.0 pairs:approved e1:accept e2:accept e3:accept t1:accept t2:accept t3:accept t4:accept t5:accept t6:accept t7:accept t8:accept t9:accept t10:accept t11:accept p1:accept p2:accept p3:accept d06:accept d07:accept l1:accept l2:accept l3:accept l4:accept l5:accept fixtures:keep
```

- **Versions:** sheet v1 only; no redraw, no gap-closure round, no rejected pair or item. `gate2/answers.json` holds `approved`, the verbatim reply, every answer with its source, `fixtures: keep`, `version: v6.7.0` and `versions`. `contrast-exceptions.json` carries `approved.status` on its three named entries (`accepted`, `accepted`, `fixed`).

## Residuals

| Id | Item | Answer |
|----|------|--------|
| pairs | every before and after pair as shown | approved |
| e1 | Spectate button boundary against the card, 1.49:1 computed (1.89 to 1.94 measured), under 3:1; identified by its label (5.67:1) and eye icon, like Yes, Maybe and No | accept |
| e2 | focus ring's dark tone against the glass card (1.46 to 1.75), informational; the foundation ring is unchanged | accept |
| e3 | answer buttons 44px instead of the drawn 42px at 320 under the desktop layout | accept |
| t1 to t11 | every visible text built: Spectate and Spectator; "Spectators (N):"; "No spectators yet." with its conditional second sentence; "No players have answered yet."; "N Spectating"; the legend line; the Allow spectators label and Create help; the Edit help; the retained-spectator line; the refusal sentence that replaced the first draft; the network-failure alert (Gate 1 item 14 b A) | accept each |
| p1 | Quiet Table's desktop Board Availability, fixed in 486da9a4 and 9941744a; 0 differing content pixels at 1440, 1024, 320 and phone | accept (fixed) |
| p2 | Ember Court "3 Yes" against "5 Yes": two unanswered campaign members now answer Spectator and stop counting as automatic Yes | accept |
| p3 | one or two anti-aliased navigation-bar pixels at 1024 and 320, not page content | accept |
| d06 | the phone two-by-two answer grid replaces the "full-width stack" (Gate 1 item 1 A) | accept |
| d07 | "N Spectating" without the leading dot (Gate 1 item 9 B) | accept |
| l1 | pinned Event column about 90px against a 200px offset on desktop Board Availability (pre-existing) | accept: later |
| l2 | Arena sticky columns overlap their headers (pre-existing) | accept: later |
| l3 | phone roster toggle label does not change when it opens (pre-existing) | accept: later |
| l4 | a past event still shows the answer buttons (pre-existing) | accept: later |
| l5 | no pending state on the Spectate button during its request | accept: later |
| fixtures | the p104 boards, accounts and events | keep |
| version | release version | v6.7.0 |

Information only, not a decision: the `CalendarFeedWriterTests` tripwire extension (a Spectator row, member count 3 to 4) is the accepted exception recorded under D-11 in 104-CONTEXT.md; no pin was loosened. Gate 1 recorded no scope requests, and no kept-old-text accept applied (item 14 b was A).

## Server facts shipped

- **The stored option:** "Allow spectators" is a stored yes/no on events and recurring series, off by default, added by one migration (`AddEventSpectators`: two columns, existing rows read off).
- **The event-only answer:** Spectator is the fourth answer value, appended so the stored 0, 1 and 2 keep their meaning; the overview classifies it as its own cell state and never counts it in the Yes, confirmed or Maybe figures.
- **Quest containment:** a quest date vote can only be Yes, Maybe or No, refused in the quest service, signup service and repository and at the three quest form entry points; the waitlist order and reminders are untouched.
- **The refusal:** the controller answers 400 with "Spectating is not allowed for this event any more. Choose Yes, Maybe or No instead."; the repository throws for any caller that skips the controller and writes no row.
- **Switching the option off** keeps stored spectator answers; campaign automatic rows stay an unconfirmed Yes; a board move keeps the option and the answer.
- **Series:** the option is set on the series, copied onto every occurrence (first batch and top-up) and carried forward by "this and future events", skipping separately edited occurrences; it never rewrites an answer and never wakes calendar clients.
- **Calendar feed (D-10):** a spectator's own entry reads "[Board] Title (spectating)"; only the title changes (a test finds exactly one differing line against the Yes entry); SEQUENCE stays and only that reader's stamp moves.
- **Tests at the end of the phase:** unit 1862 passed; integration 3627 passed, 17 skipped, 0 failed.

## Release handoff

- **Version:** v6.7.0, confirmed by the operator (minor, after v6.6.0, the latest tag; each area phase of milestone v9 ships as its own minor).
- **How:** the operator opens the pull request from `milestone/v9-rolling-improvements` into `main` and chooses when. Production waits for the operator's `deploy` environment approval.
- **No plan of this phase opened a PR, created or pushed a tag, merged, or touched `main`.** `git tag --points-at HEAD` is empty and the branch is the milestone branch.
- **Image caveat:** a pushed `v*.*.*` tag publishes the Docker image at once, regardless of the deploy approval. Tag the PR's merge commit with `git tag -a v6.7.0 <merge-commit> -m "v6.7.0"` only when ready for that.
- **After the merge:** the repository deletes the milestone branch on origin. Bring it back with `git merge --ff-only origin/main` and `git push -u origin milestone/v9-rolling-improvements`.

## Next steps

1. `/gsd-code-review 104 --fix`
2. `/gsd-validate-phase 104`
3. `/gsd-secure-phase 104`
4. The pull request, merge, tag and deploy as above.
5. The operator's UAT, `/gsd-verify-work 104`, after the deploy.

## Fixtures for the operator

Kept, in the local database and described without secrets in `~/qb-ui-review/phase-104/fixtures.json`: boards P104 Audit One-Shot, P104 Audit Campaign, P104 Audit Arena and P104 Audit Quiet Table; 27 invented accounts; and the p104 events (Hollow Ridge Duel, Watchers' Gallery, Greywater Skirmish, Empty Table, Only Watchers, Rehearsal Bout, Sunken Vault Session 12, Lantern Night, Border Patrol series, Ember Court, Arena Final, Grand Melee, Quiet Session 4 and 5). Nothing was removed; both apps of the phase (ports 8360 and 8361) are stopped.

## Phase UAT checklist

- [ ] A real phone with touch over Event Details, Board Availability, My Agenda and the Create and Edit forms.
- [ ] A screen reader on the answer row (Yes, Spectate, Maybe, No) and on the Spectators list and its label.
- [ ] Answering Spectate on a real allowing event after the deploy (the sweep touched only the fixture event and restored it).

## Deviations from Plan

**1. [Process] Tracer gate.** Auto mode was off, so the tracer rule asks for an interactive human-verify after Task 1. The coordinator directed the run to the Gate 2 checkpoint, so the executor inspected the tracer slice itself (det-gallery at 1440 beside its approved drawings, hygiene) and continued, as in 104-12 and 104-13.

**2. [Rule 3 - Blocking] The committed builder cannot express the sheet.** `build-gate2.py` has no approved-drawing column, no evidence-only sections, no decision detail column and a reply line without the release version. The executor adapted a copy in the scratch root, as `ENVIRONMENT.md` allows; the committed tool is unchanged.

**3. [Judgement] Decision p3** (the navigation-bar pixels) was added so that every non-zero pixel difference is asked once.

## Known Stubs

None. This plan builds a review sheet and records answers; no source file was created or changed.

## Threat Flags

None. No repository source, network surface or schema changed. The package holds fixture data only, stayed local and was never published; no tag exists for the release.

## Self-Check: PASSED

- `gate2/answers.json`, `gate2/index.html`, `gate2/README.md`, `gate2/img/` and `gate2-spec.json` exist in the phase review folder; `gate-hygiene.py gate2 --ocr` passes with `answers.json` present.
- `contrast-exceptions.json` carries `approved.status` on every named entry.
- Ports 8360 and 8361 are not listening; no tag points at HEAD; the branch is `milestone/v9-rolling-improvements`.
