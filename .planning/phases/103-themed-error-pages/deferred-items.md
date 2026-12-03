# Phase 103 deferred items

Known limitations and deferred decisions of the themed error pages, recorded by the closing sweep (103-17). None was changed in 103-17, whose scope is measurement and records only. Each row says how serious it is, why it stays, and who decided. The one open gap found by the sweep is listed first. Its Gate 2 entry is in `~/qb-ui-review/phase-103/contrast-exceptions.json`.

## Open gap (found by the closing sweep, for Gate 2)

| Item | Where | Severity | Measured | Why not fixed here | Decided by |
|---|---|---|---|---|---|
| The Go back that the script reveals cannot be reached with the keyboard | `Views/Shared/ErrorPage.cshtml`, `ErrorPage.Mobile.cshtml` and `wwwroot/js/error-actions.js` | **high** (WCAG 2.1.1 Keyboard, and the bar's own A-2 item) | When the request carries no same-site Referer, the server renders the Go back anchor hidden and with no `href`. The script removes `hidden` when there is history, so the button shows, but an anchor without `href` is not in the Tab order and has no link role. This affects 20 of 24 probe records, on both layouts and every variant. A mouse or touch click works. Where the Referer fills the `href` (the 429 and 400 rows, and with scripts off), Go back is a normal Tab stop with the two-tone ring. | 103-17 may not change source. A regression found by the sweep goes to a gap-closure plan. Suggested fix: render `href="#"` when the server has no Referer (the script already prevents the default and calls `history.back()`), plus a render fact and a live keyboard check | executor (sweep finding), for the orchestrator to plan and the operator to confirm at Gate 2 |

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
| Phase 99's "a deep link to a Draft, or to an item whose sale has not started, on another of the member's boards switches the board before the 404" | Closed by the board-aware resolver (103-07: `3c7a1f9f`, `76964f29`) and record visibility inside the cross-board query (103-09: `99043240`, `c129aa26`). Guarded by `CrossBoardHiddenRecordTests`, which `NoReproductionFactIsLeftSkipped` keeps runnable, and by the 103-08 resolver pins. Re-proved live in 103-17 with 24 of 24 leak cases under both User-Agents. Moved to the resolved table of the phase 99 `deferred-items.md`. |

## Carried to Gate 2 (not deferrals, decisions)

- The 500 reference hint uses `--qb-fg` (4.68:1) instead of the drawn muted tone, which measured 4.25:1 at the lightest oak pixel (103-13, `d383dacc`). Recommended: accept.
- The footer reads `v0.0.0-dev` on a local build. The version comes only from the release tag, so a deployed build shows the release number.
- 103-16 removed the `LogWarning` that `ErrorController` wrote when the membership read failed (`3b36f6af`), to keep the no-new-logging decision. Recommended: keep it removed.
- `CrossBoardHiddenRecordTests` still has a section comment saying the reproduction facts "fail today". It is stale now that they all pass, and is a one-line wording fix for the next edit of that file.
