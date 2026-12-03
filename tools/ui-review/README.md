# UI review tooling

The tools behind the UI phase workflow in [`.claude/ui-phase-standard.md`](../../.claude/ui-phase-standard.md): run the app
with email forced off, create fixtures, capture BEFORE and AFTER, probe the rendered pages, and build the Gate 1 and Gate 2
review sheets.

The tools live in the repository; **everything they produce lives outside it**, in the phase's working folder (for example
`~/qb-ui-review/phase-<N>`). Screenshots, sign-in state, credentials, fixtures, gate sheets and answers stay there.

## Setup

- **Node 20 or later** and Playwright's Chromium:

  ```bash
  cd tools/ui-review
  npm install
  npx playwright install chromium
  ```

- **Python 3.10 or later** with Pillow (`pip install pillow`), and `tesseract` on the path for the gate builders and
  `gate-hygiene.py --ocr`.
- **The sensitive-names list.** Copy `sensitive-names.example.txt` to `local/sensitive-names.txt` and replace the
  placeholders with the real terms: member, account and character names, the footer credit name, local account-name
  patterns. One case-insensitive regex per line. `local/` is git-ignored. You can instead point `QBR_SENSITIVE_NAMES` at
  another file, or put `|`-separated terms in `QBR_SENSITIVE_TERMS`. Without a list, `gate-hygiene.py`, `build-gate1.py`,
  `build-gate2.py` and `publish-review.sh` refuse to run. They fail closed and never skip the check.
- **`QBR`**, the phase's working folder: `export QBR=~/qb-ui-review/phase-<N>`. Every tool also takes `--root <dir>`
  instead. Neither set: the tool stops. `QBR_PORT` sets the default app port (8350 otherwise).
- In the phase folder, `credentials.json` holds the review accounts. It is never put in a package:
  `{ "board": "<default board name>", "accounts": [{ "role", "email", "password", "board"? }] }`. Use fixture accounts
  only, with `example.invalid` addresses.

## Tools

| Tool | What it does |
|------|--------------|
| `run-app.mjs <src> <port>` | Starts `QuestBoard.Service` from a source tree, waits for `/health`, and forces email suppression plus SMTP `127.0.0.1:1025`. It refuses any override and checks the listener's environment. |
| `stop-app.mjs <port>` | Stops only an instance that `run-app.mjs` started. |
| `login.mjs <role>` | Signs in a review account, picks its board, and saves Playwright storage state under `$QBR/state/<port>/`. |
| `board-lib.mjs` | Helpers to pick a board through the picker and read the active board and the switch banner. |
| `manifest.mjs` | Writes `$QBR/manifest.json` from the phase's `manifest-spec.json`, one row per page or state. |
| `fixtures.mjs --records / --check` | Creates the phase's shop items, contacts and quests through the app's own forms (from `fixtures-spec.json`), then re-reads them under both User-Agents. |
| `fixlib.mjs` | Fixture helpers: a browser context per role, scoped submits, finding ids by title. |
| `audit-shoot.mjs` | Captures a list of routes for one User-Agent and role, with optional probes. |
| `mockup-shoot.mjs` | Shoots the Gate 1 mock frames from `file://` (from `frame-defs.json`) and writes `frames.json`. |
| `sweep.mjs` | Captures every manifest row under desktop and phone at each listed width, with row actions, asserts and probes. Writes `report.json`. |
| `probes.mjs` | Rendered-page probes: contrast, focus ring, targets, overflow, text spacing, editor Tab, controls. `contrast.mjs` does the WCAG maths. |
| `page-facts.mjs` | Read-only DOM facts the sweep records per capture: headings, landmarks, action rows. |
| `error-rows.mjs` | The sweep's handler for `kind: "error"` rows: 404, 403, 429, 400 and 500 responses, captured without following anything else. |
| `readability-compare.py` | Compares the BEFORE and AFTER sweeps for the readability bar: new contrast failures, lost controls, overflow, small targets, focus rings and errors. |
| `mask-real-rows.py` | Covers every non-fixture row of a real-data capture with a flat block, then verifies the blocks. |
| `build-gate1.py` | Builds the Gate 1 package (sheet, README, items, JPEGs, answer builder) from `gate1-spec.json` and `frames.json`. |
| `build-gate2.py` | Builds the Gate 2 before-and-after package from the two sweeps and `gate2-spec.json`. |
| `gate-hygiene.py <pkg>` | Checks a gate package for privacy and self-containment before anyone sees it. `gate-open.mjs` does the `file://` open check. |
| `publish-review.sh` | Builds a review commit from a stage folder without touching the checkout. `--dry-run` writes nothing to the repository. |

Example phase data files, using fictional `P104`/`p104` fixtures, are in `examples/`. Copy them into the phase folder
without the `.example` part and edit them there.

## Order across a UI phase

1. **Environment.** Check SQL Server at `localhost:1433` (report it if it is down; never provision it), and check that
   the phase's two ports are free. Set `QBR`. Freeze the baseline tree. Start the AFTER tree with `run-app.mjs <repo> <port>`
   and the BEFORE tree with `run-app.mjs <baseline> <port2>`.
2. **Fixtures.** Register the phase's `P<N>` boards and `p<N>` accounts through the app's forms. This step is
   phase-specific. It writes `credentials.json` and the `boards` array of `fixtures.json`. Then run
   `fixtures.mjs --records` and `fixtures.mjs --check`, and then `manifest.mjs`.
3. **BEFORE.** `sweep.mjs --pages all --before --port <port2> --out $QBR/before`. Mask any real-data frame with
   `mask-real-rows.py`.
4. **Gate 1.** The phase builds its mockups under `$QBR/mockups/v1` and writes `frame-defs.json`. Then run
   `mockup-shoot.mjs`, `build-gate1.py` and `gate-hygiene.py $QBR/gate1`. The operator answers before any visual work
   starts.
5. **Slices.** Build one area per plan. Re-run `sweep.mjs --pages <ids>` and `readability-compare.py` on the rows the
   slice touched.
6. **Sweep.** `sweep.mjs --pages all --out $QBR/after/final`, then
   `readability-compare.py --before before --after after/final --zero-contrast phase`.
7. **Gate 2.** `build-gate2.py`, then `gate-hygiene.py $QBR/gate2 --ocr`, then the operator's decisions. Stop both apps
   with `stop-app.mjs`.

## Publishing

Gate packages stay local. A package is published to a review branch **only when the operator asks**, and only after
`gate-hygiene.py` passes on it, because the repository is public. `publish-review.sh` without `--dry-run` runs
`gate-hygiene.py` on the stage folder first and refuses to publish if it fails. It also refuses if the README or sheet
contains a sensitive name.
