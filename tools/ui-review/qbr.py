"""Shared setup for the Python review tools.

ROOT is the phase working folder (outside the repository), from `--root <dir>` on the command line or the QBR environment
variable; neither set stops the tool. `--root <dir>` is removed from sys.argv on import so the tool's own argument parsing
never sees it.

sensitive_regex() loads the privacy deny-list: one regex term per line from tools/ui-review/local/sensitive-names.txt (or
the file named by QBR_SENSITIVE_NAMES), or `|`-separated terms in QBR_SENSITIVE_TERMS. Blank lines and lines starting with
# are ignored. No list, or an empty one, stops the tool: the check fails closed rather than passing without names.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES_FILE = os.environ.get('QBR_SENSITIVE_NAMES') or os.path.join(HERE, 'local', 'sensitive-names.txt')


def _resolve_root():
    d = None
    if '--root' in sys.argv:
        i = sys.argv.index('--root')
        if i + 1 >= len(sys.argv) or sys.argv[i + 1].startswith('--'):
            sys.exit('--root needs a directory')
        d = sys.argv[i + 1]
        del sys.argv[i:i + 2]
    else:
        d = os.environ.get('QBR')
    if not d:
        sys.exit('No phase working folder: set QBR=<dir> or pass --root <dir> (for example the folder ~/qb-ui-review/phase-<N>).')
    d = os.path.abspath(os.path.expanduser(d))
    if not os.path.isdir(d):
        sys.exit(f'phase working folder {d} does not exist')
    os.environ['QBR'] = d
    return d


def sensitive_terms():
    env = os.environ.get('QBR_SENSITIVE_TERMS', '').strip()
    if env:
        terms = [t.strip() for t in env.split('|') if t.strip()]
    elif os.path.isfile(NAMES_FILE):
        with open(NAMES_FILE, encoding='utf-8') as f:
            terms = [ln.strip() for ln in f if ln.strip() and not ln.lstrip().startswith('#')]
    else:
        sys.exit(f'REFUSED: no sensitive-names list. Create {NAMES_FILE} (one regex term per line; copy '
                 f'sensitive-names.example.txt) or set QBR_SENSITIVE_TERMS. Without it the privacy check cannot run.')
    if not terms:
        sys.exit(f'REFUSED: the sensitive-names list ({NAMES_FILE}) holds no terms. Without it the privacy check cannot run.')
    for t in terms:
        try:
            re.compile(t)
        except re.error as ex:
            sys.exit(f'REFUSED: bad regex in the sensitive-names list: {t!r} ({ex})')
    return terms


def sensitive_regex():
    return re.compile('(' + '|'.join(f'(?:{t})' for t in sensitive_terms()) + ')', re.I)


ROOT = _resolve_root()
