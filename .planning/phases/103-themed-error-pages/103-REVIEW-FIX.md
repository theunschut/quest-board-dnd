---
phase: 103-themed-error-pages
fixed_at: 2026-12-03T00:00:00Z
review_path: .planning/phases/103-themed-error-pages/103-REVIEW.md
iteration: 1
findings_in_scope: 6
fixed: 6
skipped: 0
status: all_fixed
---

# Phase 103: Code Review Fix Report

**Fixed at:** 2026-12-03
**Source review:** .planning/phases/103-themed-error-pages/103-REVIEW.md
**Iteration:** 1

**Summary:**
- Findings in scope: 6 (0 Critical, 6 Warning; Info findings are out of scope for `critical_warning`)
- Fixed: 6
- Skipped: 0

**Verification:** syntax checks (`bash -n`, `node --check`, `python3 -m py_compile`) plus throwaway-input exercises of the
changed logic in the session scratchpad, run in the isolated review-fix worktree (not the main checkout). Nothing was run
against live services: no app was started or stopped, port 8351 was not touched, and `publish-review.sh` was only run
against a scratch repository with a scratch bare "origin". The .NET build and tests were not run (no product code
changed); the orchestrator runs them.

## Fixed Issues

### WR-01: `publish-review.sh` accepts any branch name, including the checked-out branch or a code branch

**Files modified:** `tools/ui-review/publish-review.sh`
**Commit:** 3381d422 (shared with WR-02 and WR-03, one file)
**Applied fix:** Before anything is built the script now refuses an invalid ref name, `main`/`master`, any branch checked
out in any worktree of the repository (covers the live checkout), and, in publish mode, any existing branch whose tip tree
holds anything other than `README.md`, `index.html` and `img/`. The checkout snapshot assertion is re-taken after the
ref-mutating step as well.
**Design choice for the operator:** the guard is content-based rather than a name allow-list (no `milestone/*` or
`feature/*` prefix patterns), so any branch name that does not already carry repository content stays accepted and the
normal path is unchanged. Prefix patterns can be added if wanted.

### WR-02: `publish-review.sh` exits 0 when the push failed, and leaves the local ref ahead of the remote

**Files modified:** `tools/ui-review/publish-review.sh`
**Commit:** 3381d422
**Applied fix:** The push now goes by object id (`git push origin "$COMMIT:refs/heads/$BR"`) and the local ref is moved only
after the push succeeds. A publish whose push or ref update failed records the reason and exits non-zero. Exercised against
a scratch repository: success pushes and exits 0, a second run stacks as a child, a failed push exits 1 and leaves no local
review ref.

### WR-03: `publish-review.sh` privacy checks are weaker at publish time than the documented bar

**Files modified:** `tools/ui-review/publish-review.sh`
**Commit:** 3381d422
**Applied fix:** The sensitive-name grep result is read from the pipeline status: exit 0 fails the assertion as before, and
exit above 1 (the pattern could not run) now fails the assertion instead of passing silently. The publish-time
`gate-hygiene.py` call now passes `--ocr`. The dry-run path still does not run hygiene (unchanged). Exercised: a sensitive
term in `index.html` fails the assertion and nothing is pushed.

### WR-04: `stop-app.mjs` kills the recorded pid without checking it is still the dotnet-run process

**Files modified:** `tools/ui-review/stop-app.mjs`
**Commit:** 5dc895f8
**Applied fix:** Before any signal, the recorded pid must be a positive integer, its `/proc/<pid>/cmdline` must be a
`dotnet run`, and its working directory must be the source tree recorded on line 2 of the pid file. Otherwise the stale pid
file is removed and nothing is stopped. Exercised with an empty pid and with an unrelated live process: neither was
signalled. The positive path (a real `dotnet run`) was not exercised because no app may be started.

### WR-05: `run-app.mjs` email guard can be bypassed with a differently cased variable name

**Files modified:** `tools/ui-review/run-app.mjs`
**Commit:** dfc54666
**Applied fix:** Refusal tests compare override names case-insensitively (and accept the `:` spelling). Any differently
cased twin of the three forced settings is dropped from both the `--env` pairs and the inherited shell environment before the
forced values are applied, and the post-start `/proc` check now also fails when the listener carries any entry for a forced
setting other than the forced value. Normal-path behaviour is unchanged (an `--env` pair setting the forced value is still
accepted). Exercised for the three refusals with lower and upper case names.
**Design choice for the operator:** the shared-database Hangfire server in review instances is documented in the script header
rather than removed or gated behind a new `--no-jobs` switch; dropping Hangfire from review instances is a product decision.

### WR-06: `mask-real-rows.py` does not check the capture record against itself

**Files modified:** `tools/ui-review/mask-real-rows.py`
**Commit:** 80aefa54
**Applied fix:** New `check_record` refuses a record without integer `rowsTotal`, `rowsFixture` and `rowsMasked`, one whose
counts do not add up, one whose box count differs from `rowsMasked`, or one with a zero or negative width or height. A box
that falls outside the image is now counted as a failed verification instead of being skipped. Exercised with five throwaway
records: empty boxes, an empty box, mismatched counts, a good record and a no-real-rows record. The only caller's record
format (`before-capture-100.mjs`) always carries all three fields, so the normal path is unchanged.

## Skipped Issues

None. Info findings IN-01 to IN-06 were outside the `critical_warning` scope and were not attempted; IN-01 and IN-02 touch
accepted gate answers and are marked in the review as operator decisions.

---

_Fixed: 2026-12-03_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
