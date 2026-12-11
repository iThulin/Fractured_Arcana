# Fractured Arcana — Progression & Card Acquisition (v1, CANONICAL)

**Status:** Canonical as of 2026-08-04, user-ruled. **Companion** to
`claude/progression_persistence_model_v1.md` (which owns the two-layer law) and
`docs/narrative_frame_intro_finale_v1.md` (which owns the fiction). This doc owns
one question those two leave open: **how does a card get into your hands, and what
survives the reseed?**

It does not re-litigate the persistence model. It declares **one bounded exception**
to it (§6, Regalia), which the user ruled on 2026-08-04, and which amends exactly one
line of that doc's §5.

**User rulings recorded (2026-08-04):**

1. **Regalia.** Legendary rarity weight → 0 in the draft. All legendaries become
   named milestone grants and are the **one sanctioned exception to the deck reseed**.
2. **Faculty gate.** Declaring a non-Adept discipline is gated on *people and place*,
   not on shards.
3. Write this document before implementing.

---

## 1. Verification pass (2026-08-04) — read this before designing on top of anything

Run against the live working tree at `/Users/ianthulin/Development/Fractured_Arcana`,
**not** the project's GitHub snapshot — the snapshot is stale on `GuildSaveData.cs`
(it still shows plain fields; live is the shim envelope over `Ledger` + `Cycle`).

| System | Status | Evidence |
| --- | --- | --- |
| `UnlockedCardBlueprintIds` | **Declared, written, never read** | `EternalLedger.cs:181`; shim `GuildSaveData.cs:187-188`; sole write `PlayerDeckService.cs:118`. **Zero read sites codebase-wide.** |
| Draft-pool unlock filter | **Does not exist** | `CardRewardScreen.BuildWeightedPool:188` filters `Where(b => b.School == school)` and nothing else |
| `CardDatabase.GetDraftChoices` | **Dead code** | No call sites. Only surviving mention is a stale header comment, `CardRewardScreen.cs:18` |
| `EternalLedger.SchoolMastery` | **Field built, never incremented** | `SchoolMasteryTrack` at `EternalLedger.cs:31`; dictionary at `:137`; `GetMastery()` at `:225`. **Zero call sites outside its own body.** |
| Fluency (shard spec §4) | **Unbuilt** | Zero occurrences of "fluency" in any `.cs` |
| School-specific campus buildings | **Do not exist** | `Data/Buildings/` holds 13 files, none school-tagged. Charm Parlor / Seance Chamber / Temporal Observatory are `court_council_system_v1_1.docx` fiction only |
| Enemy bestiary / weakness reveal | **Does not exist** | `Scripts/Cards/Loader/Bestiary.cs` is *Druid wildlife definitions* for `GrowthManager`. Unrelated. Arcane Library unlocks `card_library` + `forbidden_archives`, not a bestiary |
| `forbidden_archives` feature flag | **Set, never consumed** | Granted by `arcane_library`; zero `HasFeature("forbidden_archives")` call sites |
| Black Market Dealer | **Does not exist** | Zero hits in `Data/` or `Scripts/` |
| `PoiSignal` (discovery Layer A) | **Built** | `Scripts/Systems/Overworld/Expedition/PoiSignal.cs` |
| `HonoredDeadService` | **Built and wired** | `RecordDeath` at `CombatManager.cs:3008`; `Claim()` at `Unit.cs:1211` |
| Companion arc stages | **Built** | `CompanionDefinition.cs:35` — `0` not started, `1-3` in progress, `4` complete. Precedent for stage-4 rewards already exists at `CouncilTick.cs:923` |
| `PlayerSession.SetFeature/HasFeature` | **Built** | `PlayerSession.cs:103,110`; driven by `BuildingEffectApplier.cs:73`. This is the gate spine |

### 1a. The consequence

**Every card in the game is offerable to every player on run one.** The "slow reveal"
meta-layer is not weak — it is absent. The Ledger's breadth field is a write-only
record that nothing consumes. Until §5 lands, nothing else in this document has any
effect on play.

### 1b. The campus screen is currently lying to the player

`CampusExpeditionPanel.cs:340`, shown on every new cycle:

> *"Everything you have learned — your card knowledge, your campus, your mastery —
> endures. Your deck begins again from its foundations."*

Card knowledge gates nothing, so "endures" is vacuous. Mastery is never awarded, so
nothing endures. **One of three clauses is true.** This is the single screen where the
player is most primed to believe the meta layer exists. Fixing the copy is a one-line
change and should not wait for the systems — either make the claims true (§5, §6) or
cut the false clauses now.

### 1c. Two naming collisions that will bite implementers

- **"Mastery" means two unrelated things.** `CastMasteryTracker` /
  `CardMasteryThresholds` is *per-card cast-count* gating upgrade points, and it **is**
  wired (`CombatManager.cs:5484`). `EternalLedger.SchoolMastery` is the cross-cycle
  progression spine, and it is **not**. Anyone grepping `mastery` hits the wrong one
  first. **Always write `SchoolMastery` or `CastMastery` — never bare "mastery" — in
  code, comments, and future docs.**
- **"Bestiary" is taken.** `Bestiary.cs` is Druid flora/fauna. The enemy-knowledge
  system proposed in §8 is named **the Marginalia** for this reason, and its flag
  namespace is `marginalia_<family>`. Do not name it Bestiary.

### 1d. The Adept-neutral ruling is not in effect

The 2026-07-10 ruling — *"the LAST slot of every non-Adept school's draft always
offers a card from the Adept pool"* — is implemented only inside dead
`GetDraftChoices` (`CardDatabase.cs:234-243`). The live path
(`CardRewardScreen.GenerateOffers`) rolls an independent 30% per slot, so **~34% of
drafts (0.7³) offer zero Adept cards** and ~2.7% offer three. Either delete
`GetDraftChoices` and port the guarantee into `BuildWeightedPool`, or delete the
ruling. Right now the codebase holds both positions.

---

## 2. The structural trap this document exists to avoid

**You play one school per cycle, and the deck reseeds to the 10-card starter every
cycle** (`progression_persistence_model_v1` §5).

So most of what a "kill / befriend / explore / court" reward system would naturally
hand you is a card for a school you are not playing and will not play for another
3–10 hours. An unlock the player cannot use *this cycle* and cannot remember by the
time they can is not progression — it is a changelog.

### 2a. The organizing law (canonical)

> **In-school and neutral rewards pay in cards.
> Off-school rewards pay in SchoolMastery and access — never in cards.**

Kill the Necromancer archmage while running Elementalist and you do **not** get a
Necromancer card. You get Necromancer **SchoolMastery** — which feeds Fluency, feeds
Communion at the Hollow, and feeds the right to declare Necromancer next cycle. That
reward is legible now, usable in every future cycle, and plugs into a field that
already exists and already serializes.

---

## 3. Three currencies, not one

Collapse everything into three distinct permanent things. Keeping them separate is the
whole design.

| Currency | Layer | What it buys | Home | Status |
| --- | --- | --- | --- | --- |
| **Blueprint breadth** | Eternal | A card becomes *draftable* in future cycles | `EternalLedger.UnlockedCardBlueprintIds` | Exists, unread — §5 |
| **SchoolMastery** | Eternal | Fluency, Communion, discipline declaration, off-school access | `EternalLedger.SchoolMastery` | Exists, never awarded — §4 |
| **Regalia** | Eternal, hard-bounded | Specific named cards that survive the deck reseed | New | §6 |

Breadth is the slow drip. SchoolMastery is the cross-class spine. Regalia is how you
pay a three-hour milestone without touching the draft.

---

## 4. SchoolMastery — the award surface (highest leverage, lowest cost)

The structure is built and save-safe. What is missing is a single service that awards
points. This is the load-bearing dependency for Fluency, Communion, discipline
declaration, and every off-school reward in §8 — and it is cheaper than previously
estimated, because no schema change is required.

**Build:** `SchoolMasteryService.Award(string school, int points, string reason)`
wrapping `SaveManager.ActiveSave.Ledger.GetMastery(school)`. Log every award with its
reason; SchoolMastery is invisible by nature and an unlogged award is an
undebuggable one.

**Award sources (deed-driven, outcome-blind — matching the field's own doc comment):**

| Deed | School credited | Points |
| --- | --- | --- |
| Complete a cycle as school X | X | large |
| Defeat an archmage of school X (any resolution) | X | medium |
| Ally an archmage of school X | X | medium |
| Companion of school X reaches arc stage 4 | X | medium |
| Claim a fragment of school X | X | large |
| Marginalia entry completed on an enemy family of school X (§8) | X | small |
| Learn a card of school X via negotiation tuition | X | small |

**Milestones.** `SchoolMasteryTrack.MilestoneIds` is a free string list — use it for
named thresholds rather than magic numbers scattered at call sites. Minimum set:
`fluent_<school>` (the shard spec's Fluency threshold) and `declarable_<school>`
(§7).

**Tuning anchor** (from `shard_acquisition_spec_v1` §11): pick `FluencyThreshold` so a
dedicated one-school game earns Fluency around the time that school's own fragment is
done — i.e. it pays off on the **second** school, not the first.

---

## 5. Blueprint breadth — making the gate real

Nothing else works until this lands.

1. **Filter both draft paths** by `save.UnlockedCardBlueprintIds`.
   `CardRewardScreen.BuildWeightedPool` is the live path; `GetDraftChoices` is dead
   and should be deleted or unified with it (§1d) — do not fix them twice.
2. **Seed the starting unlock set per school.** `StarterDeckLoader.SeedStarterDeck`
   already writes starters into the collection; ensure it also writes them into
   `UnlockedCardBlueprintIds` for **every** school, not just the played one, so a
   first-cycle player sees a coherent pool and a fresh school is never empty.
   Recommended day-one breadth: all Commons + all Uncommons unlocked; **Rares locked**
   (earned per §8); **Legendaries removed from the draft entirely** (§6).
3. **Fail loud, not empty.** If a filtered pool is empty, fall back to the unfiltered
   school pool and `GD.PrintErr`. A silently empty reward screen is the worst
   possible failure of this change.
4. **Round-trip assertion before ship.** This is save-adjacent. Write a test that
   saves, reloads, and asserts the unlock list survives — the `FactionId` incident is
   the precedent for skipping this.

---

## 6. Regalia (RULED) — the bounded reseed exception

### 6a. The ruling

Legendary rarity weight → **0** in `BuildWeightedPool` (and in `GetDraftChoices` if it
survives §1d). Legendaries are no longer pool cards. They are **named artifacts,
granted directly at milestones**, and they are the one thing that survives the deck
reseed.

**Why the draft was the wrong home for them.** Live offer rates, computed from the
actual pool (177 cards: 76 Common / 55 Uncommon / 29 Rare / 17 Legendary), including
the ×0.7 correction for generic slots — the Adept pool contains **zero** legendaries:

| School | C / U / R / L | Effective legendary per slot | ≥1 across a 3-card draft |
| --- | --- | --- | --- |
| Necromancer | 7 / 8 / 3 / **3** | 3.4% | **9.9%** |
| Tinker | 9 / 5 / 4 / **3** | 3.4% | 9.7% |
| Elementalist | 9 / 6 / 4 / **3** | 3.2% | 9.4% |
| Enchanter | 8 / 7 / 4 / 2 | 2.2% | 6.6% |
| Arcanist | 9 / 7 / 4 / 2 | 2.1% | 6.2% |
| Druid | 9 / 8 / 4 / 2 | 2.0% | 6.0% |
| Chronomancer | 12 / 6 / 4 / 2 | 1.8% | **5.4%** |
| Adept | 13 / 8 / 2 / **0** | — | — |

Paying a three-hour milestone with a ~1-in-30 chance of being *offered* a card, in a
cycle whose deck gets wiped anyway, is paying in lottery tickets. It also degrades the
draft — `starter_deck_redesign_v1` §10.1 already ruled that pool expansion lowers the
odds of being offered the piece an archetype needs.

### 6b. Why the fiction pays for the exception

The fragments are trans-temporal objects — that is already why shard collection
persists (`narrative_frame_intro_finale_v1` R5: *"It was never in the timeline. It's
inside the Long Second."*). A card cut from a shard, or taken off an archmage's body
inside a timeline you then released, is in the bubble with you. **It does not reseed
because it was never in the world that reseeds.** No new fiction is required; this is
the existing Anchorhold rule applied to an object.

### 6c. Bounds (the two-layer law survives)

- You own **N** Regalia permanently. You may carry **K** into a fresh cycle, K ≪ N.
- **K = 1 + floor(shardsCollected / 2)** → 1, 1, 2, 2, 3, 3, **4** at the full seal.
  This deliberately anchors the carry limit to the Sixfold Seal rather than to campus
  tiers: there is no global campus tier in code (tiers are per-building, max 3), and
  tying K to the seal makes the ladder self-consistent with the milestone that grants
  Regalia in the first place.
- Selection happens **at cycle start, in the Grand Hall** — the Hades keepsake
  pattern. This is a real loadout decision every run, which is the point: it gives the
  permanent layer an expression moment the player performs rather than reads.
- Regalia are **school-agnostic in use.** They are artifacts, not curriculum. Carrying
  a Necromancer Regalia into an Elementalist cycle is legal and intended — it is the
  tangible payoff for cross-school play, and it makes each declaration play
  differently depending on your collection.

### 6d. The grant map

| Milestone | Count | Grants |
| --- | --- | --- |
| Fragment claimed | 6 | A **Legendary of that fragment's school** |
| Archmage confronted (any resolution) | 8 | A **Legendary of that archmage's school** |
| Companion arc stage 4 | 8 | **That companion's own signature contributed card**, promoted to Regalia |

Supply check against the live pool. Legendary demand is 14; supply is 17.

| School | Legendaries | Demand (shard + archmage) | Slack |
| --- | --- | --- | --- |
| Elementalist | 3 | 2 | +1 |
| Necromancer | 3 | 2 | +1 |
| Tinker | 3 | 2 | +1 |
| Arcanist | 2 | 2 | 0 |
| Chronomancer | 2 | 2 | 0 |
| Enchanter | 2 | 2 | 0 |
| Druid | 2 | 1 (archmage only — no fragment) | +1 |
| **Adept** | **0** | **1 (archmage)** | **−1** |

Three schools sit at exactly zero slack — acceptable, but it means **authoring a new
legendary for those schools is now a content decision with a downstream consequence**,
not a free addition.

**The Adept shortfall is a feature.** The Adept archmage is the Provost figure. Their
grant is not a card — it is the **conferral** (§7). The undeclared school has no
artifacts because it has no discipline, and that is the correct reading.

Companion capstones deliberately pay in the companion's *own* card rather than a
legendary: each of the 8 arcane companions already has 2 `contributedCardIds`, so this
costs **zero authoring**, and the emotional beat lands harder with a personal card
than a generic artifact. **The card outlives the companion** — permanently, even after
they die, with `HonoredDeadService` (already wired) supplying the justification.

### 6e. Amendment recorded

`progression_persistence_model_v1` §5 lists "run deck (→ starter)" under WIPED without
qualification. That line is now amended to read: *run deck (→ starter, **plus up to K
Regalia**)*. This is the only exception, it is bounded by §6c, and it was
user-authorized on 2026-08-04. That document's non-re-litigation clause otherwise
stands intact.

### 6f. Open tuning risk

A Regalia whose effect depends on a school resource the current deck cannot generate
(carrying `necromancer_the_honored_dead` into an Elementalist cycle with no Grief
source) will underperform. Two candidate fixes, neither blocking: have Regalia
generate 1 point of their own school's resource on cast, or surface the dependency on
the Grand Hall selection screen. **Do not solve this before playtest** — knowing which
Regalia pair with which discipline is exactly the kind of collection knowledge this
system should reward.

---

## 7. Declare a Discipline (RULED) — the faculty gate

### 7a. Why not shard-gating

Rejected. Per the P5 step-budget check, shards run ~1–3 per cycle and the full seal is
a 2–5 cycle project. Gating the first non-Adept school behind a shard locks the player
to **Adept** — the school with no attunement engine, explicitly designed to be
textureless — for a minimum of one full cycle and plausibly two. The pitch is eight
distinct disciplines; spending the first several hours proving that is false is a
retention hole. It also leaves Druid unmapped (7 non-Adept schools, 6 fragments) —
the same hole `shard_acquisition_spec_v1` already flags.

### 7b. Why Adept-as-start is the story, not a restriction

You were interrupted **mid-conferral**. Beat 4: *"You were being named when it closed.
The writing never finished."* You are canonically and literally **undeclared** — a
student with fundamentals and no discipline. `starter_deck_redesign_v1_1` §14's Adept
(*can do anything, masters nothing, +1 max mana, no engine, never drafts*) is already
a perfect undergraduate. Adept having zero legendaries (§6d) is the same fact in
another register.

### 7c. The gate

A university teaches what it has teachers for. **Two legs, both of which exist today.**

**Leg 1 — a faculty source.** One of:

- a recruited companion of that school at **arc stage ≥ 2**, or
- an **Allied** archmage of that school.

The roster makes this exceptionally clean. There is **exactly one arcane companion per
school and exactly one archmage per school** — verified, all 8 schools covered, no
holes, no ambiguity:

| School | Companion | Archmage |
| --- | --- | --- |
| Adept | Wren Holloway | `Adept.json` |
| Arcanist | Ondrej Vael | `Arcanist.json` |
| Chronomancer | Isolde Marrec | `Chronomancer.json` |
| Druid | Bram Thistlewade | `Druid.json` |
| Elementalist | Elara Stormcaller | `Elementalist.json` |
| Enchanter | Seraphine Duskwell | `Enchanter.json` |
| Necromancer | Maren Gravesong | `Necromancer.json` |
| Tinker | Fenna Boltwright | `Tinker.json` |

(Plus 12 martial companions with no school, who teach nothing — correctly.)

This makes the gate a *find that person* quest rather than a stat check. "You cannot
declare Necromancer until Maren Gravesong trusts you, or the Necromancer archmage
stands with you." That is memorable in a way a threshold never is.

**Leg 2 — SchoolMastery ≥ `declarable_<school>`** (§4). Prevents a single lucky
companion recruit from unlocking a school the player has never touched, and gives the
off-school reward stream (§2a) somewhere to land.

### 7d. The building leg is cut — and here is the replacement

The originally proposed third leg — *"that school's signature building restored"* —
**cannot be built as specified.** `Data/Buildings/` holds 13 buildings and **none are
school-tagged.** Charm Parlor, Seance Chamber, and Temporal Observatory exist only in
`court_council_system_v1_1.docx`. Requiring them means authoring seven new buildings
before a single declaration can happen.

**Replacement: the Grand Hall is the declaration hall.** One building, all schools,
already in the data (`grand_hall.json`, currently maxTier=1 with zero feature flags —
a stub doing nothing). Declaration happens there, and only there.

This is better than the original. The Grand Hall is where Commencement happened;
declaring a discipline **is** the conferral finally finishing, so it must happen in
the room where the conferral stopped. It gives a dead building a load-bearing purpose,
costs zero new content, and preserves the intent — the campus rebuild stays
diegetically necessary, because you cannot be named in a hall you have not reopened.

Per-school buildings remain a **later** content tranche that can deepen the gate (a
tiered SchoolMastery bonus, a second declaration slot) without ever being required
for it.

### 7e. Pacing

- **First declaration:** available within cycle one, ~30–60 minutes in, almost
  certainly off the first arcane companion recruit.
- **Second and third:** progressively more expensive on the SchoolMastery leg.
- **Seventh and eighth:** this is where a shard, or a Convergence attempt, is a *fair*
  gate — by then the player has the machinery to reach one.

### 7f. The beat

Declaring a discipline is the Provost's sentence from Beat 2 finally finishing:

> **PROVOST:** *"By the Six Schools and the sphere that binds them, we confer upon you
> the name you have earned. Step forward and be written."*

Same line, completed, spoken by whoever your faculty source is. **You get to spend
that moment seven times**, and each time it is a different voice finishing it. The
finale's Conferral Completes beat (`narrative_frame_intro_finale_v1` §6) is not
diminished by this — it is *rehearsed* by it, which makes the real one land harder.

**Implementation:** replaces `ClassSelectUi` (no live scene or script currently
exists — only stale `.godot` editor cache entries, so this is a build, not a rewrite)
and the `ShowNewCycleSchoolPicker` path in `CampusExpeditionPanel`.

---

## 8. Acquisition verbs

Every one rides existing machinery. Ordered cheapest-first. Card-paying verbs are
marked **[card]**; SchoolMastery/access-paying verbs **[mastery]** (per §2a).

**Kill → the Marginalia.** **[card, in-school] / [mastery, off-school]** Defeat N of an
enemy family; unlock the blueprint that *is* that enemy's signature ability. U1–U6
already made enemy abilities data (`BehaviorKey`, registered effect keys), so the
effect exists — you are reskinning an enemy key as a card half. **Highest
content-per-hour source in this list.** Note: no bestiary system exists today (§1c);
this is new, and must not be named Bestiary. Flags: `marginalia_<family>`.

**Befriend → arc capstone.** **[card]** Arc stage 4 grants the companion's signature
card as **Regalia** (§6d). `run_structure_v2` already lists "unique companion card
unlock" as a Narrative: Companion reward and it is unwired. Stage-4 gating precedent
exists at `CouncilTick.cs:923`.

**Negotiate → tuition.** **[card]** Built — the receipt already renders "learned ✓" /
"lost — needed a Cordial close" (spell system S4). Worth extending: school-aligned
NPCs teach in-school cards. **Note:** the Black Market Dealer proposed earlier as the
off-school source **does not exist** in data or code (§1); it is new content, not an
extension, and per §2a an off-school *card* vendor partially breaks the organizing law
— price it in Obligation and Betrayal Clause if built, or drop it in favor of
espionage.

**Explore → named codices.** **[card]** `run_structure_v2`'s Hidden Vault gives
"legendary card (10%)" — a slot machine, and under §6a legendaries are no longer
draftable anyway, so that entry is now dead. Replace with **specific cards attached to
specific places**, surfaced through `PoiSignal` (built): *"a cold that shouldn't be
here"* three hexes north, and it is the Frostward Codex, and it is **always** the
Frostward Codex. A destination beats a jackpot, and it converts the intel layer into a
card-acquisition layer for free.

**Court → the splinter technique.** **[card if in-school, mastery if not]** The
political layer currently outputs standing, favor, and echoes — no cards. An Allied
archmage teaches one card, theirs, named for their splinter. Eight archmagi, eight
cards. Makes alliance mechanically desirable rather than narratively tidy, and ties
into the §8 splinter/shard terminology unification.

**Library research → the pity timer.** **[card]** Everything above is stochastic.
Without a deterministic conversion — spend lore + gold + lunations, receive **the
specific blueprint you named** — a player chasing an archetype is hostage to RNG
across multiple cycles. **Build this.** Omitting it will be the most-reported
complaint about the whole system; it is the difference between "slow reveal" and
"grind." Natural home: `forbidden_archives`, an Arcane Library T3 feature flag that is
currently **set and never consumed** — free real estate.

**Espionage → the stolen spellbook.** **[card, off-school — the sanctioned exception]**
The only verb that yields another school's *cards* without alliance, mastery, or
purchase. Theft as the shortcut around every other gate. This is a deliberate,
single, named exception to §2a — it should feel like cheating, because it is.
Correctly blocked behind C5 debt.

**Death → memorial variants.** **[card]** A permadead companion's card enters the pool
permanently in altered form. Uses `HonoredDeadService` (built and wired), costs
authoring only, and is the one reward that makes loss accrue.

---

## 9. Sequencing

C5 debt first — that ruling stands and nothing here changes it. Then:

1. **Fix the lie** — `CampusExpeditionPanel.cs:340` copy (§1b). One line. Do it now,
   independently of everything below.
2. **Make the gate real** — §5. Filter draft pools by `UnlockedCardBlueprintIds`, seed
   per-school starting unlocks, resolve the `GetDraftChoices` / `BuildWeightedPool`
   duplication (§1d). **Until this lands, nothing else in this document affects play.**
3. **`SchoolMasteryService`** — §4. The load-bearing dependency for declaration,
   Fluency, Communion, and every off-school reward. No schema change required.
4. **Regalia** — §6. Legendary weight → 0, Regalia list on the Ledger, Grand Hall
   selection screen, K ladder off shard count.
5. **Declare a Discipline** — §7. New screen; replaces `ClassSelectUi` and
   `ShowNewCycleSchoolPicker`.
6. **Acquisition verbs** — §8, cheapest first: Marginalia → companion capstones →
   Library research → codices → court.

**Save-safety warning.** Steps 2, 3, and 4 all touch save-adjacent structures
(`UnlockedCardBlueprintIds` consumption, SchoolMastery writes, a new Regalia list).
Round-trip assertions before ship, or the `FactionId` failure repeats.

---

## 10. Corrections to prior claims (honesty ledger)

Recorded so future sessions do not inherit the errors:

1. **"SchoolMastery is spec'd and unbuilt."** Wrong. The field, class, dictionary, and
   accessor all exist (`EternalLedger.cs:31,137,225`). Only the *awarding* is missing.
   Cheaper than estimated.
2. **"Legendaries roll at 5% per draft slot."** Wrong — that figure came from dead
   code (`GetDraftChoices`'s explicit rarity bands). The live weighted pool yields
   1.8–3.4% effective per slot (§6a). Direction was right; the number was borrowed
   from a function that never runs.
3. **"The school's signature building already auto-unlocks when a companion of that
   school joins."** False. **No school-specific buildings exist at all** (§1, §7d).
4. **"The Arcane Library already unlocks the enemy bestiary with revealed
   weaknesses."** False in code. `Bestiary.cs` is Druid wildlife (§1c).
5. **"The Black Market Dealer is your only pre-espionage off-school card source."**
   The Black Market Dealer does not exist (§1).
6. **"K grows with campus tier (2→3→4→5)."** There is no global campus tier — tiers
   are per-building, max 3. Replaced with a shard-count ladder starting at K=1 (§6c).

---

## 11. Open questions (downstream, not blocking)

- `declarable_<school>` and `FluencyThreshold` values — both need the SchoolMastery
  point scale in front of them. Set `FluencyThreshold` per
  `shard_acquisition_spec_v1` §11: it should pay off on the *second* school.
- Should Regalia be **disenchantable** at the Dissolution Chamber? Recommend **no** —
  a permanent grant the player can destroy is a trap, and `card_disenchant` already
  has a deck floor to respect.
- Does declaring a discipline you have declared before cost less? (Probably yes —
  it mirrors the archmage dossier's "you keep knowing exactly how to win it, faster.")
- Do the three slack legendaries (Elementalist, Necromancer, Tinker) get a milestone,
  or stay reserved for later content?
- Adept has 0 Rares and 0 Legendaries against 13 Commons. If §5 locks Rares by
  default, Adept's neutral pool becomes almost entirely Commons — check that the
  30%-generic slot still reads as a real choice rather than filler.
