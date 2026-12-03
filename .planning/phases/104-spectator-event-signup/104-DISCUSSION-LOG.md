# Phase 104: Spectator event signup - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-03
**Phase:** 104-spectator-event-signup
**Areas discussed:** Quest signups too?, Counting spectators, Calendar feed label, Buttons and roster

---

## Quest signups too?

| Option | Description | Selected |
|--------|-------------|----------|
| Events only | Quests keep Yes/Maybe/No; seats, waitlist, reminders untouched | |
| Events and quests | Quest date votes get spectator too | |

**User's choice:** "a quest should already have this feature? please check"
**Notes:** Checked: quests already have `SignupRole.Spectator` (auto-approved, no seat, cannot vote, eye icon, own "Spectators (N)" list). Result: events only, reusing the quest's spectator look.

| Option | Description | Selected |
|--------|-------------|----------|
| You decide | Planner chooses; quest votes never hold Spectator, stored values keep meaning | ✓ |
| Append to VoteType | Spectator = 3 on the shared enum, guard quest paths | |
| Separate event enum | Own answer type for event signups | |

---

## Counting spectators

| Option | Description | Selected |
|--------|-------------|----------|
| Own count | Separate "· N Spectating" figure, never folded into Yes/Maybe | ✓ |
| Not shown in totals | Spectators only in the roster | |
| Count as Yes | Add to the Yes headline | |

| Option | Description | Selected |
|--------|-------------|----------|
| New Spectator cell / same as quest | Sixth cell state; blue bg-info, eye icon, "Spectator" | ✓ |
| Show as No | Spectator reads as not available | |

**Notes:** User first asked how quests show it; after being shown the quest badge (bg-info, fa-eye, "Spectator"; date vote "N/A"), chose the same look.

| Option | Description | Selected |
|--------|-------------|----------|
| No, stays Yes | Automatic rows keep the unconfirmed Yes default | ✓ |
| Let me explain | Spectator as a default in some case | |

---

## Calendar feed label

| Option | Description | Selected |
|--------|-------------|----------|
| ' (spectating)' | Same suffix style as maybe/declined | ✓ |
| ' (spectator)' | Noun form | |
| Plain title | Like Yes and like quest spectator seats today | |

| Option | Description | Selected |
|--------|-------------|----------|
| Only the title changes | Smallest touch on the guarded feed writer | ✓ |
| Mark it differently | e.g. free/transparent time | |

---

## Buttons and roster

| Option | Description | Selected |
|--------|-------------|----------|
| Yes · Maybe · Spectate · No | Spectate before No | |
| Yes · Maybe · No · Spectate | Appended | |

**User's choice:** Yes · Spectate · Maybe · No, "because spectate is a sort of Yes".
**Notes:** The user raised whether event creation should "allow" spectators, since a spectator adds little to a fixed D&D group but suits a 1v1 Warhammer game, and asked for advice. Advised: a per-event option, off by default, keeping existing answers when switched off.

| Option | Description | Selected |
|--------|-------------|----------|
| Yes, per event, off | Create/Edit checkbox, off by default | ✓ |
| Yes, per event, on | Ticked by default | |
| No toggle | Every event offers Spectate | |

| Option | Description | Selected |
|--------|-------------|----------|
| Keep their answer | Still listed; nobody new can pick it | ✓ |
| Block switching off | Edit refuses while anyone spectates | |
| Reset them to Maybe | Changes answers automatically | |

| Option | Description | Selected |
|--------|-------------|----------|
| Separate section | "Spectators (N)" list like Quest Details | |
| Same table, own badge | One table, blue badge, after players | |

**User's choice:** Let the research, planning and mockup step decide (the frontend-design skill is being installed).

| Option | Description | Selected |
|--------|-------------|----------|
| '· N Spectating' | Always shown, even at 0 | |
| Only when > 0 | Hidden at zero | |

**User's choice:** "depends on the first question". Resolved by the allow-spectators option: the figure shows always (even at 0) on events that allow spectators, and never on others.

## Claude's Discretion

- Storage of the spectator answer (append to `VoteType` vs a separate event answer type).
- The "Who's Coming" roster layout (research and the mockup step).
- How event series and board moves carry the allow-spectators option.

## Deferred Ideas

None.
