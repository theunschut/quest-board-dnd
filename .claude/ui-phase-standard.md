# UI phase standard

Any GSD phase that adds or changes a Razor view, a stylesheet or front-end script is a **UI phase**. A UI phase is
planned and executed to the shape below, on every machine. A plan set that is missing any part of it is incomplete,
and the plan checker should block it rather than let it pass with warnings.

## Before planning

- **Design contract.** Run `/gsd-ui-phase <N>` before `/gsd-plan-phase <N>` so the phase has a `<N>-UI-SPEC.md`,
  approved by the UI checker. Layout, copy, colour roles, states, phone behaviour and every open visual choice are
  settled there or listed as Gate 1 items. Plans never "pick the layout as research recommends".
- **The `senior-frontend` skill** (`.claude/skills/senior-frontend/`) applies to the UI-SPEC, to the mockups, to every
  plan that touches a view or stylesheet, and to screenshot reviews. Load it; don't paraphrase it from memory.
- Read `.claude/ui-guidelines.md` first.

## Plan shape

The plans run one after another, in this order. Checkpoints stop for the operator: the plan is not `autonomous`.

1. **Environment checkpoint (operator).** Phase dependencies finished, SQL Server reachable at `localhost:1433`
   (report it if it is not; never start or provision it unasked), the phase's two ports free, and the phase's open
   operator questions asked in one message, each with a recommendation.
2. **Fixtures.** Clearly named test data for the phase only (`P<N> …` boards, `p<N>…` accounts and records), created
   through the app's own forms or a fixture script with a `--check` mode. The local database holds real member data:
   never edit, delete or screenshot real rows unmasked.
3. **BEFORE captures.** Freeze the pre-change tree, serve it on the phase's second port, and capture every page the
   phase touches at desktop 1440 and phone 390 with the mobile User-Agent.
4. **Server work** that needs no visual decision, if any, with failing tests written first for each gap.
5. **Gate 1 (operator).** An HTML review sheet: a drawing of each changed page, desktop and phone, beside its BEFORE
   capture, every open choice with a recommendation, and an answer builder. Nothing visual is built before the
   operator answers.
6. **Slices.** One area per plan, desktop view and its `.Mobile.cshtml` twin together, following the approved drawings.
7. **Closing guards and sweep.** No inline styles or scripts, no GSD IDs in source, guard tests for the new rules, and
   an AFTER capture of every BEFORE row compared against it: contrast at the lightest board pixel, overflow at 320 and
   390, phone targets of at least 44px, a visible focus ring, reduced motion, and no console errors.
8. **Gate 2 (operator) and hand-off.** A before-and-after review sheet with every residual listed for a decision.
   The hand-off names the release version and stops: **no plan opens a PR, creates a tag or merges.**

Every plan ends with a docs commit containing its SUMMARY, the ROADMAP plan tick
(`gsd-tools query roadmap.update-plan-progress`) and the STATE update. After execution, the phase runs
`/gsd-code-review <N> --fix`, `/gsd-validate-phase <N>` and `/gsd-secure-phase <N>`; the operator's UAT
(`/gsd-verify-work <N>`) follows the deploy.

## Running the app locally

- Start it only through the phase review runner (`tools/ui-review/run-app.mjs <src> <port>`), which forces email
  suppression. Stop it with `stop-app.mjs <port>`.
- If an email must actually be read, use a throwaway Mailpit container and never the real relay. Run
  `docker run -d --rm --name qb-mailpit -p 127.0.0.1:1025:1025 -p 127.0.0.1:8025:8025 axllent/mailpit`, point that
  one process at SMTP `127.0.0.1:1025`, and read mail at `http://localhost:8025`. Starting this container is
  pre-approved; it is the one exception to "don't provision the environment".
- Review sheets and gate packages stay local. They are published to a GitHub branch only when the operator asks, and
  only after `tools/ui-review/gate-hygiene.py` passes, because the repository is public.
