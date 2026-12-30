# The Eternal Academy: campus projects (spec v1, 2026-12-29)

Source: Magos's design document "The Eternal Academy" (v1.0, 29 December 2026),
written against `main` at bccce5e. This spec records what is built from it on
`combat/c3-posts`, where the live game made a different shape the right one, and
what is left. Its numbers are first test settings.

Built so far: work packages 1 and 2, the document's first playable version. Three
projects run on the new rules. Every other tier keeps its old price and its old
one-press purchase.

## 1. What the player gets

A project raises a building to its next tier. You pay for it in parts, in any
timeline, and you prove it once, in one of a few ways. What you pay in stays when
the timeline ends.

| Project | Price | Proof, and what it covers |
|---|---|---|
| Expanded Stacks (Arcane Library, tier 2) | 140 gold, 100 materials | Bring home the original catalogue after a fight (40 materials). Copy it, two more days away (25 materials). Agree copying rights with a scholar (40 gold), or pay them 60 gold (covers nothing). |
| Drilling Yard (Training Grounds, tier 2) | 110 gold, 90 materials | Pass the relief drill (25 materials). Bring home the drill manual after a fight (40 materials). |
| Relight the Refectory (landmark) | Free | Find the kitchen ledger. |

## 2. The founding purse

- The first timeline's grant can build. Whatever part of it you spend is used up.
- In a later timeline the fresh grant is restricted: it pays for anything except
  construction. Only the unused part of the first grant still builds.
- Ordinary spending takes the restricted part first. Construction takes only what
  is not restricted. An older save counts everything it holds as earned.
- Construction means a building tier, a deposit and a district. Repairs, cleansing
  and rebuilding a ruin are ordinary spending.
- Every place that sells construction shows both numbers when they differ.

Code: `CampusFunds.cs`. State: `CycleState.RestrictedGold`, `RestrictedMaterials`,
`FoundingGoldLeft`, `FoundingMaterialsLeft`. `Gold` and `BuildMaterials` are
properties, so no spending path can miss the rule.

## 3. What is saved

- `EternalLedger.Campus` (`CampusDevelopment`): the pin, and a `ProjectProgress` for
  each project that has been touched.
- `BuildingSaveData.RuinedAtTier`: the tier a destroyed building had.
- `CycleState`: `ProjectLeads` (each party's marked site), `ProjectClaims` (what a
  party has staked or carries), `MealPlan`, `PartyMeals`.

Two new structs, the cap for one session. The save version stays 102: every new
field has a safe default. A deposit debits the timeline and credits the guild, and
`SaveFiles` already writes those two files as a matched pair.

## 4. Project rules

- One project per tier, in `Data/CampusProjects/<id>.json`. The tier points at it
  with `projectId`. The price stays on the tier.
- A project opens when the tier below it works. The first payment fixes the price.
- A payment is any whole amount up to what is owed. It is never shrunk to fit and
  never given back. The card starts with what a proof could still cover left out.
- One proof counts, once. What it covers is capped at what is still owed.
- Finishing needs full payment, a proof, a whole building and ground that is not
  blighted. It costs nothing more, and it is never automatic.
- One project can be pinned. Pinning is free.

## 5. In the field

- An expedition with a pinned, unproved project always marks one site. It is the
  nearest quiet place (an unspent encounter, stash, shrine or refuge) at least three
  steps out that the party can walk to, or bare ground when there is none.
- The place under the site is left as it was and opens after the page.
- The site can be left and visited again on the same expedition.
- What the party takes is carried. It is settled with the spoils when the party
  comes home, and lost with them when the expedition fails. A signed agreement holds
  at once.
- Withdrawing from the fight for the original leaves the site there.
- The scholar is met in any settlement that is not the guild's own.
- A patrol can catch the party on the site's own tile. The page opens when that
  fight's card is closed.

## 6. Ruins

A destroyed building keeps its tier. It is rebuilt where it stood, whole, for 30% of
the materials its tiers list, at least 60 and at most 120, plus 8 for each hex past
the first. A tier 3 Library costs 114. Blight in the ground stays. A foundational
building is still never destroyed.

## 7. The relief drill and the meals

**The drill.** Two martials, two soldiers, two marked tiles, two rounds. End round 1
with a martial on a mark. End round 2 with the other one on the same mark and the
first still standing. Killing both soldiers does not pass it. The martials are
copies, two of the guild's own where there are two and lent ones otherwise. It takes
no time, hurts nobody, pays nothing, and can be run again at once.

**The meals.** With the Refectory restored, every party sets out with the meal
chosen there. A Packed Lunch heals 10% of full health after the first fight won. A
Hot Supper heals 5% after each of the first two. Each serving rounds up and raises
nobody who has fallen.

## 8. On screen

The project card is one block (`CampusProjectCard`), drawn on the building's card and
at the end of a timeline. The Grand Hall lists every open project with its pin. The
last page of a timeline lists what each unfinished project still needs. On the map a
building shows stakes and rope once anything is paid, one deck of scaffolding from
half the price, and a second when it is paid in full.

## 9. Checks

- `--verify-saves`, group "campus projects" (`CampusProjectAssert`): round trips, an
  older save, and the rules in sections 2, 4, 5, 6 and 7 on a guild made for it.
- `--verify-campus-projects` (`CampusProjectDrill`): the same rules through the real
  scenes. Needs an empty user folder: set `XDG_DATA_HOME` to one. `FA_SHOTS=<folder>`
  saves pictures when there is a display.

## 10. Where this differs from the document, and why

1. **No transaction file for saves.** The save layer written on 2026-12-27 already
   writes both halves together and recovers a matched pair.
2. **No switch for the new economy in each save.** The branch is the gate. Two sets of
   prices in one build would need every rule tested twice.
3. **The site is found as the party sets out**, not when the project is pinned. A
   party's reach is only known then. It also makes the document's "after two failed
   tries" fallback unnecessary, because no expedition goes out without a site.
4. **The meal is a standing order**, not a question before every expedition. It can be
   changed at the Refectory at any time.
5. **A third place sells construction**, the end of a timeline. It follows the same
   rules as the other two.
6. **The Armory and Dormitory panels are gone** (ruled 2026-12-27). Their parts in the
   document belong to the Forces screen.
7. **The Druid is playable now**, and the Necromancer, Druid, Tinker and Adept were
   redesigned after the document's branch. Its section 7 has to be checked against
   those redesigns before any school seat is built.
8. **The drill is not kept mid-fight.** It lasts two rounds and costs nothing to run
   again, so closing the game in it starts it over.
9. **A bug from the document's own audit is fixed** (its test A12): slot prices and
   the disenchant bonus no longer grow each time buildings are recounted.

## 11. Rulings needed

1. **What the meals heal.** Built: each party member's own health, the health that
   carries between fights. The other reading is the expedition's health pool.
2. **Rebuilding a ruin out of the restricted grant.** Built: allowed, so an early
   disaster never locks a guild out. The other choice is earned materials only.
3. **Districts from the restricted grant.** Built: not allowed, as the document says.
   The district's price has not changed yet.

## 12. Not built yet

- From the first version: the short campus introduction after the first return, and one
  finished art prop per project. The scaffolding is there. The buildings share one
  stand-in model, so a prop would be the first piece of real campus art.
- Work package 3: the other shared projects, their prices, the protection pattern,
  district prices.
- Work package 4: the other five restored landmarks, the celebration, ruin recovery
  missions, emergency cleansing.
- Work package 5: school seats. Work package 6: appointments, grounds, links,
  keepsakes. Work package 7: art and tuning.
