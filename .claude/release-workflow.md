# Release and branch workflow

## During a phase

- Work happens on the milestone branch (for example `milestone/v9-rolling-improvements`), never on `main`.
- Push the milestone branch after each wave whose build and tests pass, without being asked. Never push a red wave.
- Commit with explicit paths, never `git add -A`. Untracked `.planning/phases/*` folders that predate the run belong
  to someone else.

## Releasing

- Every release goes through a pull request from the milestone branch into `main`. Never tag or merge without it.
  The operator merges it, unless they explicitly ask for it to be merged once CI is green.
- Tag the PR's merge commit on `main` with an annotated tag: `git tag -a vX.Y.Z <merge-commit> -m "vX.Y.Z"`, then
  push the tag. The version comes only from the tag; the projects say `0.0.0-dev`. Pushing a `v*.*.*` tag publishes
  the Docker image straight away.
- Versioning in milestone v9: the UI sweep started at v6.0.0, and each later area phase ships as its own minor
  (v6.1.0, v6.2.0, …). A fix release between phases is a patch.
- The repository deletes a head branch when its PR merges. Afterwards, bring the milestone branch back:
  `git merge --ff-only origin/main`, then `git push -u origin <milestone branch>`.
- Production deploys wait for the operator's `deploy` environment approval.

## Local environment

- The machine's environment belongs to the operator. If SQL Server, a container or a secret is missing, say what is
  missing and stop; start or create things only when asked (`docker start` an existing container, never a new one).
- Never "tidy up" environment state the operator set up, such as user-secrets, containers or test data, unless asked.
