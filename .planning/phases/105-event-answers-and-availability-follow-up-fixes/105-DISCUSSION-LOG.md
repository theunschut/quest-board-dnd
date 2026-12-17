# Phase 105: Event answers and availability follow-up fixes - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-17
**Phase:** 105-event-answers-and-availability-follow-up-fixes
**Areas discussed:** SQL Server confirmation, seat-fill fix, cancelled events, past events, answer-button behaviour, unrecognised answers, pinned column and Arena overlap, phone roster toggle

All eight questions were asked in one message, each with a recommendation. The operator answered
"approved with recommendations".

---

## 1. Establishing the seat-fill error on SQL Server

| Option | Description | Selected |
|--------|-------------|----------|
| Gated SQL Server scratch test | Failing-first test in the `*SqlServerTests` pattern, scratch DB on localhost:1433, dropped on dispose | ✓ |
| Also read production logs | Read-only grep of the app container logs | |
| Assume InMemory-only | No SQL Server check | |

**User's choice:** Scratch test; production logs not requested.

## 2. Seat-fill fix

| Option | Description | Selected |
|--------|-------------|----------|
| Narrow selection write + in-place vote update | Seat fill and promotion set only IsSelected; UpdateAsync updates votes matched by ProposedDateId | ✓ |
| Fix UpdateAsync only | Keep whole-graph writes for selection | |

**User's choice:** Recommended.

## 3. Cancelled events

| Option | Description | Selected |
|--------|-------------|----------|
| Refuse every answer and Withdraw with 400 | Answers stay as history | ✓ |
| Refuse answers only | Withdraw still allowed | |

**User's choice:** Recommended.

## 4. Past events

| Option | Description | Selected |
|--------|-------------|----------|
| Past from the day after, board clock; server refuses too | Day itself stays answerable; read-only answer + line | ✓ |
| Past from start time | Locks at the session's start | |
| Hide buttons only | No server refusal | |

**User's choice:** Recommended.

## 5. Answer-button behaviour

| Option | Description | Selected |
|--------|-------------|----------|
| Disable group, spinner + "Saving…", reload after 4xx, re-enable after 5xx/network, group label, shared partial | | ✓ |
| Disable pressed button only | | |

**User's choice:** Recommended.

## 6. Unrecognised stored answers

| Option | Description | Selected |
|--------|-------------|----------|
| Render as Empty, exclude from counts, log a warning | | ✓ |
| Visible "Unknown" chip | New visual state | |
| Throw | One bad row breaks the board | |

**User's choice:** Recommended.

## 7. Pinned Event column and Arena overlap

| Option | Description | Selected |
|--------|-------------|----------|
| Intended 200px via specificity fix, word-boundary wrapping, Arena diagnosed in research, Gate 1 approval | | ✓ |

**User's choice:** Recommended.

## 8. Phone roster toggle

| Option | Description | Selected |
|--------|-------------|----------|
| "Show players" / "Hide players" with chevron flip from collapse events in a page JS file | | ✓ |

**User's choice:** Recommended.

---

## Claude's Discretion

- Names and shape of the narrow selection write and the in-place vote update.
- How the answer-button markup is de-duplicated.
- Where the "is past" rule lives, as long as page and server share it.
- Exact past-event refusal sentence (UI-SPEC copy).

## Deferred Ideas

- Production log check for the concurrency exception (not requested).
- `EventService` upcoming lists using UTC "today" via `TimeProvider`: research checks it; fixed separately unless the past-event rule needs it.
