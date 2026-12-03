#!/usr/bin/env bash
# Builds a review commit from a stage directory without touching the repository's checkout, and asserts what is in it.
#
#   publish-review.sh [--dry-run] [--root <phase-dir>] --repo <repo-dir> --log <file> <stage-dir> <branch> <message-file>
#
# The phase working folder comes from --root or the QBR environment variable (required); temporary files go there.
# Publish only on the operator's request: the repository is public. Without --dry-run the script first runs
# gate-hygiene.py over the stage directory and refuses to publish unless it passes.
#
# Method: a temporary index file, `git add` with an explicit --git-dir and --work-tree (the stage directory), write-tree,
# commit-tree (an orphan root, or a child of the review ref when it already exists), then the tree assertion. The checkout's
# HEAD, branch and `status --porcelain` are recorded before and after and must be identical.
#
# --dry-run (no review ref is ever created or pushed) builds the same commit in a throwaway bare repository, so nothing at
# all is written to the repository's object store, refs or remote. It still records the assertion.
# Without --dry-run the script updates refs/heads/<branch> and pushes the one explicit refspec; run it only for a review the
# operator has asked to publish.
#
# The tree assertion also fails when index.html or README.md matches a term of the local sensitive-names list
# (tools/ui-review/local/sensitive-names.txt, or QBR_SENSITIVE_NAMES / QBR_SENSITIVE_TERMS, see qbr.py). With no list the
# script refuses to run at all.
set -u
DRY=0; REPO=""; LOG=""; ROOT="${QBR:-}"
HERE=$(cd "$(dirname "$0")" && pwd)
while [ $# -gt 0 ]; do
  case "$1" in
    --dry-run) DRY=1; shift ;;
    --root) ROOT="$2"; shift 2 ;;
    --repo) REPO="$2"; shift 2 ;;
    --log) LOG="$2"; shift 2 ;;
    --) shift; break ;;
    -*) echo "unknown option $1" >&2; exit 2 ;;
    *) break ;;
  esac
done
[ $# -eq 3 ] && [ -n "$REPO" ] && [ -n "$LOG" ] || { echo "usage: publish-review.sh [--dry-run] --repo DIR --log FILE STAGE BRANCH MESSAGE" >&2; exit 2; }
[ -n "$ROOT" ] && [ -d "$ROOT" ] || { echo "no phase working folder: set QBR=<dir> or pass --root <dir>" >&2; exit 2; }
QBR=$(cd "$ROOT" && pwd); export QBR
STAGE=$(cd "$1" && pwd); BR="$2"; MSG=$(cd "$(dirname "$3")" && pwd)/$(basename "$3")

# The sensitive-names deny-list as one Perl-compatible regex (grep -P); no list, or an empty one, refuses (fails closed).
NAMES_RX=$(cd "$HERE" && python3 -c 'import sys; sys.argv=[sys.argv[0], "--root", sys.argv[1]]; import qbr; print("|".join("(" + t + ")" for t in qbr.sensitive_terms()))' "$QBR") || { echo "refusing: no sensitive-names list" >&2; exit 2; }
[ -n "$NAMES_RX" ] || { echo "refusing: empty sensitive-names list" >&2; exit 2; }

if [ "$DRY" = 0 ]; then
  python3 "$HERE/gate-hygiene.py" "$STAGE" --ocr || { echo "refusing to publish: gate-hygiene.py did not pass on $STAGE" >&2; exit 1; }
fi

snap() { # head branch status-md5 of the checkout
  H=$(git -C "$REPO" rev-parse HEAD); B=$(git -C "$REPO" branch --show-current); S=$(git -C "$REPO" status --porcelain | md5sum | cut -d' ' -f1)
}
snap; head_before=$H; branch_before=$B; status_before_md5=$S

TMPS=$(mktemp -d "$QBR/.review-tmp.XXXXXX")
IDX="$TMPS/index"
if [ "$DRY" = 1 ]; then
  GITDIR="$TMPS/dry.git"; git init -q --bare "$GITDIR"; IDENT=(-c user.name=review -c user.email=review@invalid)
else
  GITDIR=$(cd "$REPO" && git rev-parse --absolute-git-dir 2>/dev/null); GITDIR=$(git -C "$REPO" rev-parse --git-common-dir); case "$GITDIR" in /*) ;; *) GITDIR="$REPO/$GITDIR" ;; esac; IDENT=()
fi

# Refuse any branch that is not a review branch: an invalid name, main or master, a branch checked out in any worktree of
# the repository, or an existing branch whose tip already carries repository content (the commit built below holds only the
# review files, so it would delete everything else on that branch).
git check-ref-format --branch "$BR" >/dev/null 2>&1 || { rm -rf "$TMPS"; echo "refusing: $BR is not a valid branch name" >&2; exit 2; }
case "$BR" in main|master) rm -rf "$TMPS"; echo "refusing: $BR is not a review branch" >&2; exit 2 ;; esac
if git -C "$REPO" worktree list --porcelain | grep -qx "branch refs/heads/$BR"; then
  rm -rf "$TMPS"; echo "refusing: $BR is checked out in the repository" >&2; exit 2
fi
if [ "$DRY" = 0 ] && PREV=$(git --git-dir="$GITDIR" rev-parse --verify -q "refs/heads/$BR"); then
  if [ -n "$(git --git-dir="$GITDIR" ls-tree -r --name-only "$PREV" | grep -Ev '^(README\.md|index\.html|img/)')" ]; then
    rm -rf "$TMPS"; echo "refusing: $BR already carries repository content" >&2; exit 2
  fi
fi

PARENT=()
if [ "$DRY" = 0 ] && PREV=$(git --git-dir="$GITDIR" rev-parse --verify -q "refs/heads/$BR"); then PARENT=(-p "$PREV"); fi

( cd "$STAGE" && GIT_INDEX_FILE="$IDX" git --git-dir="$GITDIR" --work-tree="$STAGE" add -A -f . ) || { echo "add failed" >&2; rm -rf "$TMPS"; exit 1; }
TREE=$(GIT_INDEX_FILE="$IDX" git --git-dir="$GITDIR" write-tree)
COMMIT=$(git --git-dir="$GITDIR" "${IDENT[@]}" -c commit.gpgsign=false commit-tree "$TREE" "${PARENT[@]}" -F "$MSG")
rm -f "$IDX"

# the tree assertion
ASSERT=pass; WHY=""
fail() { ASSERT=fail; WHY="$WHY$1; "; }
LS=$(git --git-dir="$GITDIR" ls-tree -r "$COMMIT")
BAD=$(printf '%s\n' "$LS" | awk '{ p=$0; sub(/^[^\t]*\t/, "", p); if (!(p=="README.md" || p=="index.html" || p ~ /^img\//)) print p }')
[ -z "$BAD" ] || fail "unexpected paths: $(echo $BAD | head -c 200)"
printf '%s\n' "$LS" | awk '$1=="120000"{f=1} END{exit !f}' && fail "symlink present"
printf '%s\n' "$LS" | awk '{ p=$0; sub(/^[^\t]*\t/, "", p); print p }' | grep -Eqi '\.(cs|cshtml|css|js|json)$|credentials' && fail "code, json or credentials path"
for f in index.html README.md; do
  if git --git-dir="$GITDIR" cat-file -e "$COMMIT:$f" 2>/dev/null; then
    git --git-dir="$GITDIR" show "$COMMIT:$f" | grep -Eq 'localhost|127\.0\.0\.1|example\.invalid|Password|ConnectionStrings' && fail "$f holds a forbidden string"
    # grep exits 1 for no match and 2 when it cannot run the pattern; only 1 is a pass, so a broken check fails closed.
    git --git-dir="$GITDIR" show "$COMMIT:$f" | grep -Piq "$NAMES_RX"; rc=${PIPESTATUS[1]}
    [ "$rc" -eq 0 ] && fail "$f holds a sensitive name"
    [ "$rc" -gt 1 ] && fail "$f: the sensitive-name check could not run"
  else fail "$f missing"; fi
done
checkout_unchanged() {
  snap; head_after=$H; branch_after=$B; status_after_md5=$S
  [ "$head_before" = "$head_after" ] || fail "checkout HEAD moved"
  [ "$branch_before" = "$branch_after" ] || fail "checkout branch changed"
  [ "$status_before_md5" = "$status_after_md5" ] || fail "checkout status changed"
}
checkout_unchanged

# Push by object id first and move the local ref only once the push has succeeded, so a failed push leaves no local
# commit for the next run to stack on. A publish whose push did not happen exits non-zero.
PUSHED=no; RESULT=none; RC=0
if [ "$DRY" = 1 ]; then
  RESULT=none
elif [ "$ASSERT" = pass ]; then
  if git --git-dir="$GITDIR" push origin "$COMMIT:refs/heads/$BR" && git --git-dir="$GITDIR" update-ref "refs/heads/$BR" "$COMMIT"; then
    PUSHED=yes; RESULT="$COMMIT"
  else
    RC=1; fail "push or ref update failed"
  fi
  # the step that mutates refs is covered by the same checkout assertion
  checkout_unchanged
fi
{
  echo "mode=$([ "$DRY" = 1 ] && echo dry-run || echo publish)"
  echo "head_before=$head_before"; echo "head_after=$head_after"
  echo "branch_before=$branch_before"; echo "branch_after=$branch_after"
  echo "status_before_md5=$status_before_md5"; echo "status_after_md5=$status_after_md5"
  echo "tree=$TREE"; echo "entries=$(printf '%s\n' "$LS" | wc -l)"
  echo "assert=$ASSERT"; [ -z "$WHY" ] || echo "reason=${WHY// /_}"
  echo "commit=$RESULT"; echo "pushed=$PUSHED"
} > "$LOG"
rm -rf "$TMPS"
cat "$LOG"
[ "$ASSERT" = pass ] && [ "$RC" = 0 ]
