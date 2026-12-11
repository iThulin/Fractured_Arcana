# Field Party addendum A1: the wizard leads the field

**Status:** Ruled 2026-10-12 (Magos): option C. Amends `docs/expedition_bastion_and_field_party_handoff_v1.md` (§3, §4.4, §4.5, §4.6 and §6 ruling 1) and `docs/field_party_task_force_spec_v1.md` (§2.1, §4.3; one new rule in §3). Where they conflict, this addendum wins. The task-force spec's §12 rulings (overseer retirement, Hostile-only overrun, half-gold field envoys, the echo every third moon, the second party at Grand Hall III) **all stand unchanged**. The flips are in the handoff, not in §12. Recorded separately, the same pattern as `narrative_frame_addendum_r7_register.md`.

Numbers are starting values. Code names marked *(verify)* were not checked against `main` when this was written; confirm them before building.

---

## 0. The counterargument this has to survive

**A hero party makes every other party a chore.** If the wizard's party is where the story, the declared school and the best fights live, the secondary parties become errand-runners. Holding a depot or a line with them reads as upkeep, and the simultaneity the bastion redesign was built for shrinks to "the real game plus a to-do list."

Second, **the body pool gets worse, not better.** The task-force spec (§0) already priced the pool as tight. The wizard's party will always get the best companions, which starves the second party further.

The answer:

1. **Secondary parties do the work that prepares the wizard's beats, not separate errands.** They survey the zone the wizard will open, find the companion the wizard will walk home, and hold the front the wizard will break. A2 makes the hand-off structural: certain verbs need the wizard, and the groundwork for them can be laid by anyone.
2. **Postings are already the delegation system** (set-and-forget, desk reports). A1 adds no new delegated machinery. A secondary party is exactly what the task-force spec built; it simply isn't the protagonist.
3. **The pool is priced, not solved, as before.** The wizard doesn't take a companion seat (A1.3), so the baseline party is not weaker than it is today.

Confidence: high on the shape; moderate on whether the second party feels like play rather than upkeep before Grand Hall III content density lands.

---

## A1. The wizard's party

**A1.1 The player's wizard is a member of the field, not the campus.** Exactly one field party carries the wizard: **the Wizard's Party**. At baseline (`MaxFieldParties == 1`) it is the only party. The opening cycles therefore play as a classic protagonist game, and simultaneity arrives with the second party at Grand Hall III (§12 ruling 5, unchanged). This is a feature: the onboarding cycles teach one hero, one deck, one party.

**A1.2 The Wizard's Party is never dissolved and the wizard is never detached.**
- A detachment may not contain the wizard. The posting sheet's member picker omits the wizard row.
- The Wizard's Party *may* post itself whole (`State = Working`) on any posting. Standing still at a shard zone or a front is a legitimate choice for the hero; being left behind as a detachment is not.
- Collect, recall and split work as specced for every other member.

**A1.3 Party size: the wizard does not take a seat.** The Wizard's Party holds the wizard plus up to `MaxPartySize` companions. Secondary parties hold `MaxPartySize` companions. Moderate confidence. If the hero party proves too dominant in play, the tuning lever is to make the wizard take a seat, not to change A1.1.

**A1.4 Defeat.** The wizard is never killed off-screen, and is subject to the same rule as every other member ("nothing dies off-screen"). A lost fight with the wizard present uses the existing player-defeat path *(verify what that path does today)*. Proposed fiction if it needs one: the anchor pulls the wizard back to the Anchorhold. The Wizard's Party is driven off to the castle tile and the wizard is injured for the usual recovery period. It does not end the cycle. Unmaking stays the Convergence's and the cycle's job.

## A2. Verbs that need the wizard

This is the spine of the narrative hookup. Canon (quest hooks compendium, house rule): *only the player can bring someone through the bubble's edge; you are the door.* Under A1 that rule becomes mechanical:

| Verb | Secondary party can | Needs the wizard |
|---|---|---|
| Shard zone | Survey (§3.2) to completion; the zone becomes `Surveyed` | **Enter the sanctum and claim the fragment.** The guardian fight is the wizard's. |
| Companion POI | Find it; post a detachment there to hold the companion safe | **Recruit.** The companion is walked home through the edge by the wizard's party. |
| Archmage resolution beats | Hold the line, envoy, siege; all groundwork | **The resolution scene** (befriend, coerce, overthrow beats) |
| Kassian's Deal | n/a | The envoy finds the Wizard's Party wherever it stands |
| Facet recovery (school seats) | Survey, siege, escort | **Claim the facet** |

Rule of thumb for future content: **secondary parties make a beat available; the wizard takes it.** Groundwork is systemic and repeatable; the beat is authored. This is where story keys into the sandbox.

*Retired:* "scripted sorties" as a separate mechanism (handoff §3, §4.4). The wizard is already in the field, so a story beat is a place on the map the Wizard's Party walks to, typically marked by a waypoint the castle drops when the beat's conditions are met.

## A3. The deck

**A3.1 The player's deck is personal again.** It is the wizard's deck, under the progression rules already ruled: Adept start, a declared school, mastery, Regalia carry-in. Handoff §4.6 "the player's combat deck *is* the pool" is reversed. The eight class-identity docs apply to the wizard directly.

**A3.2 Signatures are teaching, not identity.** A signature spell is a card **in the wizard's deck** that the wizard has taught to the guild. Allied wizards' `SignatureSlots` reference wizard-deck cards by id, so upgrades still propagate (handoff ruling 3, the rarity point budget, stands). The wizard plays their whole deck; allies get the taught subset within their budget, plus their own flair cards.
- Implementation intent: the `SignaturePool` stops aliasing the player deck and becomes the *taught* subset of it, a list of ids *(verify the current `SignaturePool` shape)*.
- Open: whether teaching has a cost (a campus action, or a Scribe's Tower tier). Recommended: free at the start of a cycle, a campus action mid-cycle, mirroring doctrine charters.

**A3.3 What allies' decks mean for class identity.** An ally carrying three taught Elementalist cards is not an Elementalist. Their flair cards and their own school carry their identity. The faculty gate and the eight-schools-distinct ruling are unaffected.

## A4. Remote casting

**A4.1 Remote casting points at the other parties.** It was the wizard's *only* way to act; now it is the wizard's way to act in fights the wizard isn't in: secondary-party dives and castle defence. `CastableRemotely` stays a card flag (handoff ruling 2); the no-damage rule stays.
- Castable from wherever the wizard stands. Fiction: the Scrying Chambers link, as before.
- Not castable into the wizard's own fight. You're there; play the card.
- Budget per lunation unchanged (Scrying Chambers tier).

**A4.2 Castle defence.** The crew defends. If the Wizard's Party stands on the castle tile, the wizard joins the fight directly at no cost. Otherwise, remote casting applies. The handoff's "cheap join" cost and the field-summon cost (phase + reagent) are retired; nothing summons the wizard anymore.

## A5. Campus work

The Administrator's per-lunation campus actions (handoff §4.4: study fragments, craft, research) move:
- **Between cycles** (the campus phase), in full.
- **Mid-cycle**, one action at a new moon when the Wizard's Party ends the lunation on the castle tile or a waystone. Fiction: the bastion carries a study, and waystones reach the Anchorhold.

Moderate confidence on the mid-cycle rule; it exists so that research isn't locked away for a whole cycle. If handoff step 6 (Administrator actions) was never built, this section *is* its spec *(verify)*.

## A6. Narrative frame consequences

- **Intro (frame §3):** unchanged in content. Beat 5's campus wake-up now ends with the wizard leaving with the bastion, not settling in as Administrator. One line in F6.
- **The Register:** docked on the Wizard's Party's screens by default. R2 "new readings" and R3 declarations are unaffected.
- **Quest hooks compendium:** hooks written for a walking protagonist (Bram's field trial, the Deal, companion recruitment) are valid again as written. No rewrite owed.
- **The Erratum line "you are the variable he could not account for"** gets a visible counterpart: the wizard is the only piece on the map the corrupted factions' patrol intents never target by prediction. *Optional, lore pass; flagged here because it is cheap if the intent system can read a flag.*

---

## 7. What flips (complete list)

| Source | Was | Now |
|---|---|---|
| Handoff §3, §4.4 | Wizard is the Administrator; stays at campus | Wizard leads the Wizard's Party in the field (A1) |
| Handoff §6 ruling 1 | Wizard fights rarely; summon = phase + reagent | Wizard fights every time the Wizard's Party fights; summon retired (A4.2) |
| Handoff §3, §4.4 | Scripted sorties for shard hunts | Retired; beats are places the Wizard's Party walks to (A2) |
| Handoff §4.6 | Player deck *is* the signature pool | Player deck is personal; signatures are a taught subset (A3) |
| Handoff §4.5 | Remote casting is the wizard's main verb | Remote casting is the wizard's verb toward other parties (A4) |
| Handoff §4.4 | Campus actions every lunation | Between cycles + one mid-cycle at castle or waystone (A5) |
| Task-force §2.1 | Any member may be detached | The wizard may not (A1.2) |
| Task-force §4.3 | Roster lists parties | The Wizard's Party is listed first and marked |
| Unchanged | §12 rulings 1 to 5, postings, Supplies, threats, overrun, tick order | No change |

## 8. Data (additive)

- `FieldParty`: `CarriesWizard = false`. Exactly one party has it `true`. *(verify how the wizard is represented today; if the player is not a party member at all, this flag is how they become one.)*
- `ShardZone`, companion POI, archmage beat records: no new field. A2 is a check in the verbs (`CanBegin`-style), not data.
- `SignaturePool`: becomes a list of wizard-deck card ids *(verify)*.
- Save assert: round-trip a save with the wizard in party 1 and a detachment of party 1; assert the wizard is never in a `ParentId != ""` party. A detachment that deserialises carrying the wizard is the phantom-hero bug this addendum creates the risk of.

## 9. Build order

1. **Data + assert** (§8). Half a session.
2. **The wizard joins party 1.** Player-deck combat path on the field run; picker omits the wizard from detachments; the roster marks the Wizard's Party. **Gate:** a full lunation played with the wizard fighting in the field, the deck being the personal deck.
3. **A2 gates:** sanctum entry and companion recruitment require `CarriesWizard`. Companion POIs need to spawn first (build order G4), so pair this step with G4.
4. **A3 signatures as taught subset.** The deck editor's target-wizard selector stays; the source list changes.
5. **A4 remote casting retarget + castle-defence join.**
6. **A5 campus action timing.**

Steps 2 and 3 are the playtest gate: if the wizard in the field does not restore the "this is my wizard" feeling at baseline, stop before 4.

## 10. Open (decide when reached)

- Teaching cost for signatures (A3.2): free at cycle start + campus action mid-cycle recommended.
- Whether the wizard takes a party seat (A1.3): no, until play says otherwise.
- Defeat fiction (A1.4): depends on what the player-defeat path does today.
