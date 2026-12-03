---
phase: 103-themed-error-pages
reviewed: 2026-12-03T00:00:00Z
depth: standard
files_reviewed: 96
files_reviewed_list:
  - CLAUDE.md
  - .claude/release-workflow.md
  - .claude/skills/senior-frontend/references/critique-checklist.md
  - .claude/skills/senior-frontend/references/materials-and-depth.md
  - .claude/skills/senior-frontend/scripts/shoot.mjs
  - .claude/skills/senior-frontend/SKILL.md
  - .claude/ui-phase-standard.md
  - docs/server-setup.md
  - QuestBoard.Domain/Enums/CrossBoardAccess.cs
  - QuestBoard.Domain/Interfaces/ICrossBoardLinkRepository.cs
  - QuestBoard.Domain/Interfaces/ICrossBoardLinkResolver.cs
  - QuestBoard.Domain/Models/CrossBoardViewerBoard.cs
  - QuestBoard.Domain/Models/CrossBoardVisibilityScope.cs
  - QuestBoard.Domain/Models/Shop/ShopItemAvailability.cs
  - QuestBoard.Domain/QuestBoard.Domain.csproj
  - QuestBoard.Domain/Services/CrossBoardLinkResolverService.cs
  - QuestBoard.IntegrationTests/Controllers/AccountControllerIntegrationTests.cs
  - QuestBoard.IntegrationTests/Controllers/CrossBoardPickerSkipTests.cs
  - QuestBoard.IntegrationTests/Controllers/GroupSessionMiddlewareIntegrationTests.cs
  - QuestBoard.IntegrationTests/Helpers/CapturingLoggerProvider.cs
  - QuestBoard.IntegrationTests/Helpers/CrossBoardMatrixSeeder.cs
  - QuestBoard.IntegrationTests/Helpers/ErrorPageComparison.cs
  - QuestBoard.IntegrationTests/Helpers/ThrowingServicesWebApplicationFactory.cs
  - QuestBoard.IntegrationTests/Security/BoardPageCoverageTests.cs
  - QuestBoard.IntegrationTests/Security/CrossBoardAuthorizationBoundaryTests.cs
  - QuestBoard.IntegrationTests/Security/CrossBoardHiddenRecordTests.cs
  - QuestBoard.IntegrationTests/Security/CrossBoardOracleParityTests.cs
  - QuestBoard.IntegrationTests/Security/CrossBoardVisibilityMatrixTests.cs
  - QuestBoard.IntegrationTests/Tests/AccountConversionGuardTests.cs
  - QuestBoard.IntegrationTests/Tests/AccountPagesRenderTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPageFallbackLayoutTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPageNavigationRuleTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPageRateLimitTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPageServerErrorTests.cs
  - QuestBoard.IntegrationTests/Tests/ErrorPagesGuardTests.cs
  - QuestBoard.IntegrationTests/Tests/QuestBoardEmptyStateTests.cs
  - QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs
  - QuestBoard.Repository/CrossBoardLinkRepository.cs
  - QuestBoard.Service/Controllers/Admin/AccountController.cs
  - QuestBoard.Service/Controllers/ErrorController.cs
  - QuestBoard.Service/Controllers/GroupPickerController.cs
  - QuestBoard.Service/Controllers/Shop/ShopController.cs
  - QuestBoard.Service/Helpers/BrowserNavigation.cs
  - QuestBoard.Service/Helpers/CrossBoardLinkRegistry.cs
  - QuestBoard.Service/Helpers/CrossBoardRouteTarget.cs
  - QuestBoard.Service/Middleware/CrossBoardDeepLinkMiddleware.cs
  - QuestBoard.Service/Middleware/ErrorPageGateMiddleware.cs
  - QuestBoard.Service/Program.cs
  - QuestBoard.Service/ViewModels/ErrorViewModels/ErrorPageViewModel.cs
  - QuestBoard.Service/Views/Shared/ErrorPage.cshtml
  - QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml
  - QuestBoard.Service/Views/Shared/_Layout.Error.cshtml
  - QuestBoard.Service/Views/Shared/_Layout.Error.Mobile.cshtml
  - QuestBoard.Service/wwwroot/css/error.css
  - QuestBoard.Service/wwwroot/css/error.mobile.css
  - QuestBoard.Service/wwwroot/js/error-actions.js
  - QuestBoard.UnitTests/Architecture/AmbientClockSeamTests.cs
  - QuestBoard.UnitTests/Helpers/BrowserNavigationTests.cs
  - QuestBoard.UnitTests/Helpers/CrossBoardLinkRegistryTests.cs
  - QuestBoard.UnitTests/Helpers/CrossBoardRouteTargetTests.cs
  - QuestBoard.UnitTests/Models/ShopItemAvailabilityTests.cs
  - QuestBoard.UnitTests/Repository/CrossBoardLinkVisibilityTests.cs
  - QuestBoard.UnitTests/Services/CrossBoardLinkResolverServiceTests.cs
  - tools/ui-review/audit-shoot.mjs
  - tools/ui-review/board-lib.mjs
  - tools/ui-review/build-gate1.py
  - tools/ui-review/build-gate2.py
  - tools/ui-review/contrast.mjs
  - tools/ui-review/error-rows.mjs
  - tools/ui-review/examples/fixtures-spec.example.json
  - tools/ui-review/examples/frame-defs.example.json
  - tools/ui-review/examples/gate1-spec.example.json
  - tools/ui-review/examples/gate2-spec.example.json
  - tools/ui-review/examples/manifest-spec.example.json
  - tools/ui-review/fixlib.mjs
  - tools/ui-review/fixtures.mjs
  - tools/ui-review/gate-hygiene.py
  - tools/ui-review/gate-open.mjs
  - tools/ui-review/.gitignore
  - tools/ui-review/login.mjs
  - tools/ui-review/manifest.mjs
  - tools/ui-review/mask-real-rows.py
  - tools/ui-review/mockup-shoot.mjs
  - tools/ui-review/package.json
  - tools/ui-review/page-facts.mjs
  - tools/ui-review/probes.mjs
  - tools/ui-review/publish-review.sh
  - tools/ui-review/qbr.mjs
  - tools/ui-review/qbr.py
  - tools/ui-review/readability-compare.py
  - tools/ui-review/README.md
  - tools/ui-review/run-app.mjs
  - tools/ui-review/sensitive-names.example.txt
  - tools/ui-review/stop-app.mjs
  - tools/ui-review/sweep.mjs
findings:
  critical: 0
  warning: 6
  info: 6
  total: 12
status: issues_found
---

# Phase 103: Code Review Report

**Reviewed:** 2026-12-03
**Depth:** standard
**Files Reviewed:** 96
**Status:** issues_found

## Summary

The product code for the themed error pages (`ErrorController`, `ErrorPageViewModel`, `BrowserNavigation`,
`ErrorPageGateMiddleware`, the two views and layouts, `error.css`, `error.mobile.css`, `error-actions.js`, the
`Program.cs` pipeline order, the `AccountController.AccessDenied` change) was traced end to end and holds up. I found no
open redirect (the Referer is reduced to a same-host path and re-checked for `//` and `\`, the login return address passes
`Url.IsLocalUrl`), no XSS (every model value goes through Razor encoding, the script sets properties only), no oracle
(the copy is fixed per status and no path, id or exception text reaches the model), and no pipeline-ordering defect
(the exception handler, status-code pages, gate and routing order is correct; `/Error` is exempt from the board-session
gate so the page cannot loop through the picker). The cross-board resolver, repository, registry and deep-link middleware
(pulled in by the diff cross-check, unchanged in this phase's commit range) keep the membership pin inside every query
and return the same null for a hidden record and a missing id. The HtmlSanitizer bump to 9.0.967 resolves from the local
package cache and is a patch-level change. The test suites are unusually thorough (scanner self-tests, seeded-break facts,
phone/desktop equivalence matrix); no skipped facts, no sleeps, and no planning identifiers in any scoped source file.

No Critical findings. The weaknesses are in the review tooling under `tools/ui-review`, which is where the
public-repository privacy guard, the "email can never leave the machine" guard and the process-control scripts live.
Those guards are written to fail closed and a few of their paths do not. None of the warnings below changes visible UI or
user-facing behaviour, and none reopens a gate decision. Info items 1 and 2 touch accepted gate answers and are marked so.

## Warnings

### WR-01: `publish-review.sh` accepts any branch name, including the checked-out branch or a code branch

**File:** `tools/ui-review/publish-review.sh:39`, `:62-63`, `:84-93`
**Issue:** `BR="$2"` is used unvalidated. When the ref already exists the new commit is built as a child of it
(`PARENT=(-p "$PREV")`) with a tree that holds only `README.md`, `index.html` and `img/`. The script then runs
`update-ref refs/heads/$BR` and a plain (non-force) `push`, which is a fast-forward and succeeds. Passing
`milestone/v9-rolling-improvements`, any feature branch, or `main` (where only branch protection stops it) publishes a
commit that deletes the whole tree on that branch of a public repository. If `BR` is the branch checked out in `$REPO`,
`update-ref` also moves the live checkout's branch tip. The "HEAD, branch and status are identical" assertion cannot catch
that because `snap` for the after-state runs at line 84, before `update-ref` at line 93. The header promises the script
"builds a review commit ... without touching the repository's checkout".
**Fix:** Refuse before building anything, for example:
```bash
cur=$(git -C "$REPO" branch --show-current)
case "$BR" in
  "$cur"|main|master|milestone/*|feature/*) echo "refusing: $BR is not a review branch" >&2; exit 2 ;;
esac
# and, when the ref exists, require that its tip tree holds only README.md, index.html and img/
if PREV=$(git --git-dir="$GITDIR" rev-parse --verify -q "refs/heads/$BR") &&
   [ -n "$(git --git-dir="$GITDIR" ls-tree -r --name-only "$PREV" | grep -Ev '^(README\.md|index\.html|img/)')" ]; then
  echo "refusing: $BR already carries repository content" >&2; exit 2
fi
```
Re-take the checkout snapshot after `update-ref`/`push` as well, so the assertion covers the step that mutates refs.

### WR-02: `publish-review.sh` exits 0 when the push failed, and leaves the local ref ahead of the remote

**File:** `tools/ui-review/publish-review.sh:93-105`
**Issue:** The exit status is `[ "$ASSERT" = pass ]` only. In publish mode the chain
`update-ref && push && PUSHED=yes && RESULT=...` can fail at the push (no network, rejected, wrong remote) while `ASSERT`
is still `pass`, so the script reports success to its caller and only the log file says `pushed=no`. `update-ref` has
already moved the local branch, so the next run builds its commit as a child of the unpushed one and the two attempts
stack up.
**Fix:**
```bash
RC=0
if [ "$DRY" = 0 ] && [ "$ASSERT" = pass ] && [ "$PUSHED" != yes ]; then RC=1; fi
# ...
[ "$ASSERT" = pass ] && [ "$RC" = 0 ]
```
Better, push first by object id (`git push origin "$COMMIT:refs/heads/$BR"`) and only `update-ref` after the push succeeds.

### WR-03: `publish-review.sh` privacy checks are weaker at publish time than the documented bar

**File:** `tools/ui-review/publish-review.sh:46`, `:81`
**Issue:** Two gaps in the last gate before a public push.
1. The sensitive-name test is `git show ... | grep -Piq "$NAMES_RX" && fail ...`. `grep` exits 2 when it cannot run the
   pattern (a build without PCRE support, BSD/macOS `grep` with no `-P`, or a term that Python accepts and PCRE rejects).
   Exit 2 is falsy for `&&`, so the check silently passes. The header and README both say this check "fails closed".
2. Line 46 runs `gate-hygiene.py "$STAGE"` without `--ocr`, so the screenshots are never read for names, addresses or
   hosts at the moment of publication. The README order of work runs `--ocr` for Gate 2, but the publish step does not
   re-assert it.
**Fix:**
```bash
git --git-dir="$GITDIR" show "$COMMIT:$f" | grep -Piq "$NAMES_RX"
rc=$?
[ "$rc" -eq 0 ] && fail "$f holds a sensitive name"
[ "$rc" -gt 1 ] && fail "$f: the sensitive-name check could not run"
```
and call `python3 "$HERE/gate-hygiene.py" "$STAGE" --ocr` (keeping a documented `--skip-ocr` only for `--dry-run`).

### WR-04: `stop-app.mjs` kills the recorded pid without checking it is still the dotnet-run process

**File:** `tools/ui-review/stop-app.mjs:13`, `:24-26`
**Issue:** The listener is only killed when it descends from the recorded pid, but `kill(rootPid)` then runs
unconditionally. After a crash, reboot or a long-lived pid file the recorded number can belong to an unrelated process,
and it is killed. A pid file whose first line is empty makes `Number('')` equal 0, and `process.kill(0)` signals the
whole process group of the caller. The tool's stated contract is "Never touches another listener".
**Fix:** Verify before every kill that the pid is a positive integer and still the tool's own process, for example
that `/proc/<pid>/cmdline` contains `dotnet` and `run`, and that its cwd is the source tree recorded on line 2 of the pid
file; skip the kill and remove the stale pid file otherwise:
```js
const isOwn = pid => /^\d+$/.test(pid) && (() => { try { return readFileSync(`/proc/${pid}/cmdline`, 'utf8').includes('dotnet'); } catch { return false; } })();
if (isOwn(rootPid)) kill(rootPid);
```

### WR-05: `run-app.mjs` email guard can be bypassed with a differently cased variable name

**File:** `tools/ui-review/run-app.mjs:30-41`, `:96`, `:112`
**Issue:** The refusal tests compare `pairKey(p) === 'EmailSettings__SuppressSending'` (and the SMTP keys) case-sensitively,
and the forced values are spread over the `--env` pairs by exact key. ASP.NET Core configuration treats environment
variable names case-insensitively, so `--env emailsettings__suppresssending=false` passes the check, is exported next to
`EmailSettings__SuppressSending=true`, and which one the configuration provider keeps depends on enumeration order. The
post-start verification only confirms that the forced pair is present in `/proc/<pid>/environ`, not that no differently
cased twin exists, so the guard reports "email overrides verified" while suppression may be off. The README says the tool
"refuses any override". Separately, the app is started in Development with Hangfire enabled (`Program.cs:296-326`), so the
review instance runs a Hangfire server against the shared local database; with suppression on, a real queued email job
that instance picks up is marked succeeded without being sent.
**Fix:** Compare keys with `toLowerCase()` (and refuse any `--env` key that starts with `emailsettings__` at all, since all
three are forced anyway), and extend the `/proc` verification to fail when any environment entry matching
`/^emailsettings__(suppresssending|smtpserver|smtpport)=/i` differs from the forced value. Consider documenting, or adding
a `--no-jobs` switch for, the shared-database Hangfire server.

### WR-06: `mask-real-rows.py` does not check the capture record against itself

**File:** `tools/ui-review/mask-real-rows.py:25-39`
**Issue:** The record carries `rowsTotal`, `rowsFixture` and `rowsMasked` (docstring lines 6-7), but `mask()` only draws
and verifies whatever is in `boxes`. An empty `boxes` array, a record written for a different capture, or a box with a
zero width or height (skipped by `continue` at line 35, so neither drawn nor verified) all end in
`masked N rows, 0 not flat` with exit 0, and the unmasked image proceeds into a gate package. This is the privacy step for
real member data, and its docstring says a frame with real data and no record is refused.
**Fix:**
```python
n = len(rec['boxes'])
expected = rec.get('rowsMasked', rec['rowsTotal'] - rec['rowsFixture'])
if n != expected:
    sys.exit(f'record lists {n} boxes but says {expected} rows need masking')
if any(b['w'] <= 0 or b['h'] <= 0 for b in rec['boxes']):
    sys.exit('record holds an empty box')
```

## Info

### IN-01: `ErrorController` swallows every exception from the membership read, including cancellation, with no log

**File:** `QuestBoard.Service/Controllers/ErrorController.cs:62-67`
**Issue:** `catch (Exception)` hides a persistent fault in `GetGroupsForUserAsync` (a broken database, a bad mapping) with no
trace anywhere, so the Switch board button just disappears for everyone on a 404. Also catches
`OperationCanceledException`. The log line was removed deliberately (gate answer `dv5:accept`, "stays removed"), so this
is recorded for awareness only. Fix would change logging behaviour and reopens an accepted gate decision: leave to the operator.
**Fix:** If ever revisited, `catch (Exception ex) when (ex is not OperationCanceledException)` with a Debug-level log keeps
the page quiet in normal operation but leaves a trail.

### IN-02: A SuperAdmin with fewer than two memberships never sees Switch board

**File:** `QuestBoard.Service/Controllers/ErrorController.cs:39`, `:55-60`
**Issue:** The button rule counts the viewer's own memberships (`>= 2`), while the picker lists every board for a SuperAdmin
(`GroupPickerController.Index`). A SuperAdmin who belongs to zero or one board, asking for a record on another board,
gets a 404 whose copy says it "may belong to a board you're not viewing" with no way to the picker except Home. This
matches the approved wording of the rule ("belongs to two or more boards") and the cross-board decision that a SuperAdmin is
resolved only through memberships, so changing it would alter user-facing behaviour and reopens a gate decision: leave to the operator.
**Fix:** If wanted, treat `User.IsInRole("SuperAdmin")` as qualifying in `ViewerBelongsToSeveralBoardsAsync`.

### IN-03: `error.css` comment describes a rule the sheet does not contain

**File:** `QuestBoard.Service/wwwroot/css/error.css:97`
**Issue:** "Go back sits at the left, the other actions at the right; the right group stays right when Go back is hidden"
sits above `.error-actions form { margin: 0; }`. The placement is done by the `justify-content-between` and `ms-auto`
utilities in `ErrorPage.cshtml`, not by this sheet, so the comment is misleading to the next editor.
**Fix:** Move the sentence to the view as a Razor comment, or reword it to describe only the `form` margin reset.

### IN-04: Unused and duplicated imports in the review tooling

**File:** `tools/ui-review/run-app.mjs:14`, `tools/ui-review/fixlib.mjs:6-8`
**Issue:** `existsSync` is imported in `run-app.mjs` and never used. `fixlib.mjs` imports from `./audit-shoot.mjs` on two
separate lines (`stateFor` and `BOARD_TZ`).
**Fix:** Drop `existsSync`; merge into `import { stateFor, BOARD_TZ } from './audit-shoot.mjs';`.

### IN-05: Brittle main-module check and no lockfile in `tools/ui-review`

**File:** `tools/ui-review/contrast.mjs:46`, `tools/ui-review/package.json`
**Issue:** `import.meta.url === new URL('file://' + process.argv[1]).href` does not percent-encode the path, so the
self-test never runs from a directory containing a space or other URL-reserved character; the sibling tools use
`pathToFileURL`. `package.json` pins Playwright to 1.64.1 but no `package-lock.json` is committed, so its transitive
dependencies float between machines.
**Fix:** Use `pathToFileURL(process.argv[1]).href`; commit the lockfile (or document `npm ci` as unavailable and why).

### IN-06: Test helper masks any substring that looks like the requested id

**File:** `QuestBoard.IntegrationTests/Helpers/ErrorPageComparison.cs:99-101`
**Issue:** `MaskRequestedId` replaces every `/{id}` occurrence by plain substring, so a short id such as `5` also rewrites
`/50` or `/5xyz` in the Location header and two genuinely different redirects can compare equal. The current callers pass
`int.MaxValue`-sized ids, so no fact is weakened today.
**Fix:** Match on a boundary, for example `Regex.Replace(location, $"(%2F|/){Regex.Escape(id)}(?![0-9A-Za-z])", "$1[requested-id]")`.

---

_Reviewed: 2026-12-03_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
