# Story growth: rulings of 2026-12-08 (final)

*Addendum to `docs/story_growth_accommodation_v1.md`. Where the two differ, this wins. This version replaces the same day's earlier rulings SG1C, SG2B and SG4B, which Magos withdrew after reading the narrative bible against them.*

**External references, kept outside the project on purpose:** the narrative bible "The World Is Not a Sentence" (draft 1.0, 2026-12-08) and "What We Carry" (draft v1, 2026-12-01, 29 beats W01 to W29). Bring in only the sections a slice needs. No session logs are to be pruned.

## 1. Final rulings (Magos)

| Decision | Ruling |
|---|---|
| Acts | Five acts are narrative pacing labels only. No new gates. The Chronicle and existing progression stay authoritative. |
| Kassian's midgame | His first offer stays empty ("there was never a deal"). A later, real, limited reprieve is signed by his **field captain** under the captain's own delegated military authority. His subordinates have some political agency of their own. |
| The field captain | A generated role with a fixed identity within the current timeline and an authored personality profile. Not a new permanent named character. |
| Council votes | Fixed. No vote-changing mechanic. Foreknowledge and argument affect willingness to cooperate, trust, reading of the chosen ending, relationships, dialogue and epilogues. |
| Shards and endings | November ruling stands: Restoration needs all six shards, one shard a timeline at most. Dominion (internal key `harness`) and Synthesis can be won in a first timeline. Restoration is distinct, not the only legitimate ending. |
| First-timeline wins | A design requirement, not a verified outcome. The end-to-end playtest must establish whether all seven seats can be answered in one timeline. If not, investigate the seats' progression dependencies before reconsidering the shard ruling or the ending requirements. |
| Path name | Dominion is player-facing; `harness` is the internal key. |
| Scope | Two portfolios only: Millford (What We Carry), then The Unfinished Working. Common Road, Borrowed Oath and Name of the Missing are deferred. |
| Backlog status | The bible's 80 scenes and the 29 W beats are an authored backlog, not a production commitment. |

## 2. Implementation rulings

| Area | Ruling |
|---|---|
| Scheduler | Adopt the bible's priority order (Chronicle and finale, then deadlines, result reports, personal arcs, crisis scenes, banter) and one major scene per transition. |
| Reactive companions | Torrin, Maren, Dagny, Wren, Seraphine, Elara. One per role first. |
| Relationships | Existing loyalty and specific outcomes. No pair-relationship state yet. |
| Projects | Existing quests, assignments and deadlines. No general project system yet. |
| Evidence | Only the historical and current facts Millford needs. |
| Scene receipts | Existing completion flags and transaction safeguards. No new persistence layer yet. |
| Recruits | No additions. |
| Presentation | Narrative panels, existing environments, reusable staging. |

## 3. Capabilities accepted into other workstreams (no change of priority)

| Capability | Workstream | Recorded in |
|---|---|---|
| Guard and escort promises | Politics | `docs/negotiation_promises_addendum_n1_narrative_requirements.md` |
| Temporary safe conduct | Politics | the same |
| A promise held by a commander, not a court | Politics | the same |
| Civilian escort | Procedural combat | `docs/procedural_combat_addendum_n1_civilian_escort.md` |

Reusable capabilities, not Millford exceptions. Narrative production can wait; awareness of what it will need should not.

## 4. Scene integration (ruled)

| Beat | Ruling |
|---|---|
| W12 The Last Evening | The retrospective version is the default. The scene before the reading closes is an optional variant, only when an unmaking is actually known to be coming. Never interrupt a lethal fight to deliver it. |
| W13 The New Reading | The Millford entry becomes an optional choice inside "The Sky Re-reads Itself". |
| W14 Reunion | Torrin's reunion serves as the eligible variant of "Strangers", with its canonical progression effects. Otherwise the existing scene plays. |
| W20 Reprieve | Rewritten: `docs/wwc_w20_the_captains_reprieve_v1.md`. |

### W20 rulings (ruled 2026-12-08, all at the draft's defaults)

- **W20-1.** The captain appears in person. The rule that keeps Kassian off stage before the finale applies to him alone.
- **W20-2.** A kept term pays nothing but the time bought.
- **W20-3.** Destroying the captain's column inside the agreed roads during the term counts as a breach by the guild.
- Also accepted with the draft: no "accept with intent to breach" choice (a breach is the act of digging); a third choice opens the negotiation table; the "no cutting by this column" clause is offered only if Keeper seizure of fragments exists in the build.

## 5. Persistence (ruled)

The permanent Millford record holds only: source timeline, site identity, signed terms, verified outcome, confirmed status of Nessa and Ivo, and what was disclosed or withheld. It is a **collection**, one record per Millford encounter; a later timeline never overwrites an earlier one. Everything else derives from existing quests, agreements, companion states, flags and combat outcomes. Add a field only when an authored scene cannot work without it.

## 6. The Common Road, when it is taken up

Free field movement is authoritative; story adapts to the simulation.

| Obsolete assumption | Replacement |
|---|---|
| Tolls on route edges | Faction tariffs and settlement access |
| Blocked route edges | Local hazards, hostile forces, restricted settlements |
| Authored detours | Alternative movement across provincial terrain |
| Route ownership | Territorial authority and control of infrastructure |
| Route survey | Provincial reconnaissance |
| Trade corridor management | Protecting expeditions, caravans and settlements |

## 7. Production order (revised)

1. Record the capabilities in the combat and political specs. **Done 2026-12-08.**
2. Complete the existing gameplay workstreams in their established order.
3. Playtest the campaign end to end, including first-timeline finale eligibility and unmaking.
4. Minimal narrative scheduling changes.
5. Build and validate Millford across successive timelines.
6. Evaluate before expanding companion reactivity and building The Unfinished Working.

## 8. Other things Millford needs that do not exist yet (Claude, from the docs; verify against live code)

- **W02, W17:** a story-site tag bound to one compatible settlement per reading. `on_settlement_enter` exists to raise on.
- **W08:** breach distinguished from honest failure (covered by the guard and escort promise states).
- **Wording:** `{days_left}` displays in moons, per the voice ruling.

## 9. To check in the end-to-end playtest

- Whether all seven seats can be answered in a first timeline.
- Whether a rival garrisons an untended shard vault within two moons. If it takes longer, the W20 wait costs nothing and the term should be lengthened to match.

## 10. Open

Nothing. Story work is parked at step 2 of the production order.
