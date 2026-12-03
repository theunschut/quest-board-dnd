# Phase 103 deferred items

Known limitations and deferred decisions of the themed error pages, recorded by the closing sweep (103-17). None was changed in 103-17, whose scope is measurement and records only. Each row says how serious it is, why it stays, and who decided. The one gap the sweep found, the Go back that the keyboard could not reach, was rejected at Gate 2 v1 and fixed in the gap closure; it is in the resolved table below, and its Gate 2 entry in `~/qb-ui-review/phase-103/contrast-exceptions.json` is marked fixed.

## Deferred

| Item | Where | Severity | Reason | Decided by |
|---|---|---|---|---|
| BadRequest calls that carry a message, and `AdminController`'s own 429 responses, keep their plain-text bodies | the 20 `BadRequest` calls that carry a message; `AdminController`'s per-target and per-actor email limits | low | The status-code pages middleware only renders over a response with no body, so a response that already has a body keeps it, even for a browser navigation. Those messages are short and were already shown before the phase. Moving each one onto the themed page means changing every call site. | plan (103-06 known limitations; research's rule that a response with a body keeps it) |
| An over-limit upload has a Reference with no log line | the request-size limit on the upload forms (a handled 500) | low | An upload over the request-size limit surfaces as a handled 500 with no error log line, so the Reference on the page cannot be found in the service log. The upload limit itself works. Logging it would add a log call, which the phase decided against. | plan (103-06 known limitations) |
| A direct visit to `/Error` writes no log line, so its Reference matches nothing | `ErrorController` with `Microsoft.AspNetCore` logging at Warning | informational | Nothing failed on that request, and the page writes no log line of its own (103-16 removed the one warning). A real unhandled exception is logged by the exception handler at Error level under the same request scope, so the reference a member quotes after a real failure does have a line. The closing probe proved Reference = TraceIdentifier = the log's RequestId with scopes on and the hosting request line raised for the probe run (`after/final/reference.json`). | executor (closing sweep observation) |
| An anonymous viewer reads the board sentence on a 404 | the 404 copy in `ErrorPageViewModel` | low | "It may have been removed, or it may belong to a board you're not viewing right now." is shown to everyone, including a signed-out viewer who has no board. This keeps the body the same for every viewer, so the page never tells anyone whether an id exists on some board. | operator (discussion: "Same text for everyone") |
| The Contacts show-hidden toggle is not modelled in the cross-board resolver | `CrossBoardLinkRepository` contact rule | low | A Dungeon Master, Admin or SuperAdmin member of the target board is switched to an unrevealed contact whatever their session's show-hidden toggle says, and the Contacts page then applies the toggle. Modelling the toggle would put session state into the Domain resolver, and a tier viewer is entitled to know hidden contacts exist. | settled at 103-01 (`contactToggle` dm-tier, for research's reason) |
| Widening the automatic board switch (more routes in the registry, or boards the viewer is not a member of) | `CrossBoardDeepLinkMiddleware` and the 18-route registry | low | The error page explains the other-board case, and Switch board leads a member of two or more boards to the picker. The switch's reach stays as it was, and only who gets switched to which record changed. This becomes a backlog item if 404s keep coming from unregistered routes. | operator (D-01) |

## Resolved in this phase

| Item | Resolution |
|---|---|
| The Go back that the script reveals could not be reached with the keyboard (found by the 103-17 closing sweep, WCAG 2.1.1 and the bar's A-2 item) | Rejected at Gate 2 v1 (2026-12-03) and fixed in the gap closure: with no same-site Referer the desktop view and the phone twin now render Go back hidden with `href="#"`, so once `error-actions.js` reveals it the link has a link role and is a Tab stop; the script's click handler already prevents the default and calls `history.back()`, and a link the server filled from a same-site page is still followed when there is no history. Commits `ce711a92` (render facts on both layouts), `0da39eae` (the views). Re-checked live on both layouts: Go back is a Tab stop with the two-tone ring wherever it is visible, and Enter goes back (`~/qb-ui-review/phase-103/after/final/goback-keys.json`, `probes.json`). WINDOWS 34 fixed. |
| Phase 99's "a deep link to a Draft, or to an item whose sale has not started, on another of the member's boards switches the board before the 404" | Closed by the board-aware resolver (103-07: `3c7a1f9f`, `76964f29`) and record visibility inside the cross-board query (103-09: `99043240`, `c129aa26`). Guarded by `CrossBoardHiddenRecordTests`, which `NoReproductionFactIsLeftSkipped` keeps runnable, and by the 103-08 resolver pins. Re-proved live in 103-17 with 24 of 24 leak cases under both User-Agents. Moved to the resolved table of the phase 99 `deferred-items.md`. |

## Gate 2 answers (v2, approved 2026-12-03)

The operator approved the v2 sheet with "gate2 go with recommendations", which is the sheet's recommendation line: `approved; version: v6.6.0 pairs:approved e1:accept e2:accept t1:accept t2:accept t3:accept t4:accept t5:accept t6:accept t7:accept t8:accept t9:accept dv1:accept dv2:accept dv3:accept dv4:accept dv5:accept dv6:accept dv7:accept dv8:accept dv9:accept dv10:accept deferred:accept fixtures:keep`. Source: operator, for every item (`~/qb-ui-review/phase-103/gate2/answers.json`; v1 in `gate2-v1/answers.json`).

| Row | Gate 2 answer |
|---|---|
| Every row of the Deferred table above | `deferred:accept` (v1 and v2): all six stay known limitations for this release |
| Go back not reachable with the keyboard (resolved table) | `e1:reject` at v1, fixed in the gap closure; `e1:accept` at v2 for the fix as built; `contrast-exceptions.json` status `fixed` |
| The 500 reference hint uses `--qb-fg` (4.68:1) instead of the drawn muted tone (4.25:1) (103-13, `d383dacc`) | `e2:accept` (v1 and v2); `contrast-exceptions.json` status `accepted` |
| The footer reads `v0.0.0-dev` on a local build | `dv7:accept`: information; the release tag supplies the number |
| A direct `/Error` visit writes no log line | `dv8:accept` (also a Deferred row) |
| `ErrorController`'s `LogWarning` removed (`3b36f6af`) | `dv5:accept`: stays removed |
| The stale "fail today" comment in `CrossBoardHiddenRecordTests` | `dv6:accept`: fixed in the gap closure (`63a7cc57`) |
| The p103 fixtures | `fixtures:keep` |
