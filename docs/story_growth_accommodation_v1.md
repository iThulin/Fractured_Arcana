# Story growth: accommodating the external narrative review (v1)

*2026-12-01. Status: proposal, nothing built. Rulings SG1 to SG6 are open; the defaults below stand until ruled.*

**What this is:** the external review "Narrative Development and Story Growth" (16 sections, written against `main` without playing) checked against the project's own story docs and rulings, with a build order for the parts worth taking.

**Checked against:** `main_story_outline_v1`, `canon_sheet_v1`, `chronicle_part_one_v1`, `chronicle_part_two_v1`, `angles_and_warden_v1`, `story_wiring_v1` and its slice 1 and 2 addenda, `quest_system_narrative_spec_v1`, `quest_hooks_compendium_v1`, `convergence_finale_spec_v1`, `negotiation_promises_v1`, and the design rulings through 2026-12-01.

**Not checked:** live `ChronicleScheduler.cs` and the encounter JSON (`Scripts/` and `Data/` are outside the project sync). Every hook and field named below comes from the wiring docs. Paste the live files before any patch.

## 1. The case against doing this now

1. **The review tunes pacing that nobody has measured.** Its momentum chart and 30-hour act timeline are labelled conceptual by its own author. On our side, the strategic layer is unplaytested, the prologue is "not yet played", and the wiring doc rates the raise sites "read from code and not run". Density targets (a beat every 10 to 20 minutes) cannot be tuned before one full reading has been played with the chronicle firing.
2. **Most of it already exists.** About 27,000 words are authored: the prologue, Parts I to III, six angles, seven seat arcs, the finale, 21 companion arcs with remembrance, ripples and echoes. The gap is delivery and reachability, the same diagnosis as the 2026-09-15 battlefield ruling.
3. **It is a third open workstream.** Combat is on `combat/c3-posts` with procedural combat next, and the political audit's roadmap is being built. The review's own estimate is 7 to 12 weeks.

**Answer:** take the cheap, data-heavy parts now, because they also produce the measurement that point 1 says is missing. Hold the parts that depend on procedural combat and on promises until those land. Reject the parts that contradict canon.

## 2. Section by section

| Review section | Verdict | Why |
|---|---|---|
| 1. Mechanical vs narrative progression | Accept as a lens | No build. |
| 2. Fourth Angle choices have no consequence | **Accept. Confirmed.** | All three choices grant only `the_reading`. Fix in S1. |
| 3. Three arcs (mystery, world, personal) | Already built | Outline 1.1 has three threads (the Sundering, Kassian, the unfinished sentence). The "world" arc is the thin one; S5 covers it. |
| 4. Five acts with hour targets | **Reject as structure** | The six parts with OR-gates exist so story never blocks the win and fragments can arrive in any order. Hour-keyed acts break both. Keep the act list as a playtest checklist only. |
| 5. Kassian as an active, bargaining antagonist | **Half accept** | The diagnosis is right, and `chronicle_part_two_v1` says so itself: the Deal is mechanically empty. The cure contradicts canon. See section 3. |
| 6. Companions as emotional centre; reactive conversations | Accept | Arcs, remembrance and the Hall are built. Reactive lines are not. S3. |
| 7. First unmaking as a set piece | Mostly built | I-10, the new-reading minute and I-11 Strangers are authored. One real flaw: Strangers fires on Brannoc Helm. S1. |
| 8. Regional storylines by biome | **Re-point** | The game moved to provinces and rival archmages on 2026-11-03 and 2026-11-10. A regional story is a ruler's plan plus a front plus promises, not a biome. S5. |
| 9. Narrative director (priority, breathing room) | Accept, as a small extension | The scheduler has load order, groups, fallbacks and a one-panel queue. It has no priority and no spacing. The review's sample JSON is not our schema. S2. |
| 10. Anchorhold as living hub | Accept, later | Landmark beats and the campus vignette host exist. Per-building scenes are writing work. S6. |
| 11. Three endings developed all campaign | **Blocked on SG3** | Restoration was ruled the true ending on 2026-11-22. Canon 4.5 says no ending declares Kassian right or wrong. These pull against each other. |
| 12. Protagonist identity ladder | Accept, cheap | One derived token for how people address you. S6. |
| 13. One story out of combat, politics and loss | Accept as the integration test | Needs exactly one missing piece from each overhaul. S5. |
| 14. Vertical slice, 12 steps | Reorder | Steps 1, 9, 10 and 11 exist. The slice is S1 to S5. |
| 15. Reference games | No action | |
| 16. The player becomes what Kassian is | **Accept. The best idea in the review.** | Foreknowledge branches are already the mechanism. S4. |

## 3. Kassian: the Forecast, not the Price of a Kingdom

The review's encounter has Kassian trade a kingdom's lives for a fragment and withdraw his forces. Canon rules against each piece:

- He never bargains. His letter says "I do not make anyone do anything", and ruled PII-5 says there was never a deal.
- He cannot see or find the player. He reads around a blank. He cannot "investigate the guild".
- He does not appear in person before the finale (R11, recommended).

**Proposed instead: the Forecast.** After the Deal is answered, a card arrives in his hand naming a province and a moon: what his Keepers will do there, "as read". It is a statement, not an offer, and it is true. The player holds one shard dig in a reading (SH2) and a rival garrison claims an untended vault after a few moons (SH4), so defending the named province costs the dig, and digging costs the province. The choice is real, it uses systems that exist (the Keeper hunter force, fronts, Shardfall), and it is in character: "I am not changing what happens. I am changing where you are standing when it does." A player with a remembrance of that province can break the forecast, which is the first time he is wrong on the page.

His escalation across a save then reads: borrowed language, "As read.", the margin note, the Deal, the Forecast, the study, the Reckoning. Eight touchpoints, the new one is the only one that costs the player something.

## 4. Build slices

| Slice | What | Kind | Size | Depends on |
|---|---|---|---|---|
| **S1** | **Answers that are heard.** The Fourth Angle's three choices write `reading_said_right`, `reading_said_wrong`, `reading_said_nothing` (Eternal). The study (III-2) and the Reckoning read them and the Deal flags through `flagArgs`. Strangers prefers the remembered companion with the furthest arc, and waits up to three moons for them before falling back to Brannoc. | Data, plus one scheduler rule | 1 session | Live paste of the scheduler |
| **S2** | **Priority and spacing.** A `priority` number on beats, used to order the queue on drain. A `heavy` mark: after a heavy panel, nothing else drains in that scene. Every firing is written to the run event log with its moon, so density is measured in real play. | Scheduler; `ChronicleQueued` gains one field, so one round-trip assertion | 1 to 2 sessions | S1 |
| **S3** | **Reactive companion lines.** One story file per companion, Timeline layer, about ten short beats each on existing hooks (return from the field, a death, a broken promise, a seat coerced, the last moons of a reading, first meeting in a new reading with `remembered`). Three companions first. | Data; a few new context arguments | 2 sessions engine, writing in parallel | S2 |
| **S4** | **The Forecast, and the foreknowledge tally.** Section 3, plus an Eternal count of foreknowledge choices taken, read by the study, the Examiner and Hess. Reflective only; it never costs power. | Data, one trigger, one counter | 1 to 2 sessions | Shardfall plumbing; S2 |
| **S5** | **One province dispute, end to end.** Amber Downs levy against the Cogwork charter, where the content already sits. Needs a `defense` promise kind (listed as not built in `negotiation_promises_v1`), a defend objective from procedural combat, then HonoredDead, Maren's ledger and a ripple into the next reading. This is the review's section 13 as an acceptance test. | Engine and data | 3 to 4 sessions | Procedural combat stages; promises played |
| **S6** | **Hub scenes, address ladder, ending debates.** One scene per restored building, the `{address}` token, and the seats arguing the paths. | Mostly writing | 3 to 5 sessions | SG3 for the debates |

**Total:** 11 to 16 sessions against the review's 7 to 12 weeks. Confidence: moderate on S1 to S3, low on S5, which depends on two systems still moving.

## 5. Rulings needed

- **SG1.** Keep the six parts and do not restructure into five acts. Default: yes. Confidence: high.
- **SG2.** Kassian's midgame beat is the Forecast (he tells, he does not trade). The alternative is the review's bargain, which reopens PII-5 and R11. Default: the Forecast. Confidence: moderate.
- **SG3.** What "Restoration is the true ending" means beside "Liberation stays arguable". Default: true means complete (all six shards, the full conferral), never morally confirmed; Harness and Synthesis stay defensible answers with their own costs named. Also settle one name: the canon sheet and outline say Dominion, the finale spec and the 2026-11-22 ruling say Harness. Confidence: moderate.
- **SG4.** The foreknowledge tally is commentary only. Default: yes. Confidence: high.
- **SG5.** The first three reactive companions. Default: Maren Gravesong, Brannoc Helm (present in every reading), and one of your choice.
- **SG6.** Queue position. Default: S1 and S2 now, between combat stages; S3 as a writing track; S4 after Shardfall settles; S5 after procedural combat; S6 last.
