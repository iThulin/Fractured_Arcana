# Timeline loss: Anchors (v1, proposed) and the 2026-11-10 close-out rulings

Status: the four rulings in section 1 are Magos's (2026-11-10, 00:16). Sections 2 to 5 are a proposal built on ruling 1; its open questions are in section 6. No code is written for it yet. Follows docs/archive/systems_audit_2026-11-09.md.

---

## 1. Ruled, 2026-11-10

| # | Question | Ruling |
|---|---|---|
| C1 | What ends a timeline early | **Anchors.** The wizard falling spends an Anchor instead of ending the timeline; the timeline is lost when the wizard falls with none left. Corruption multiplies enemy power and never causes a loss by itself. Permanent campus upgrades raise the count. Companion-only fights never cost one. Reasons given: not enough castle fights to carry the stakes; the wizard falling is the best fit for the roguelite idea, but unbuffered there are too many ways to lose outright. |
| C2 | The wizard's place (A1, 2026-10-12) | **Build it** as the addendum says: the wizard fights in every Wizard's Party fight, the summon is retired, signatures become a taught subset, the lens points at other parties. |
| C3 | The wide-map stride | **Retire it now, without the A/B.** Wide-map places resolve from the strategic map with a brisk animated traverse; the 3D window stays for cities, dungeons, strongholds and fronts (X2). |
| C4 | Where code is applied | The Windows checkout, `D:\Development\Fractured Arcana`. |

C3 closes PR84 (the stride kept until the A/B) and makes the two debug switches, `DebugResolveFromCamp` and `DebugClassicExploration`, removable once the carve lands.

---

## 2. The case against, first

**Lives turn a tense loss into a slow one.** With two or three Anchors a player who is losing knows it several fights before the timeline ends, and plays out a dead run. Hades avoids this because a run is thirty minutes. A timeline here is twelve lunations. The rule below answers it two ways: an Anchor spent is also a setback you can recover from (the party is thrown back, the fight is not retried for free), and Continue does not refill, so the count is a resource you decide how far to push, not a countdown. Confidence that this is enough: moderate. It needs play.

**It only bites if the wizard is in the fights.** Under today's code the wizard sits out field dives, so Anchors would be spent almost nowhere. C2 has to land first, or at least A1's step 2.

---

## 3. The rule

1. **A timeline opens with its Anchors full.** Base 2. The permanent layer raises the maximum (section 4).
2. **An Anchor is spent when a fight is lost with the player's wizard on the board.** Lost, not downed: a wizard who falls in a fight the party still wins takes the usual injury and no Anchor is spent. This is the narrowest trigger, chosen because the worry was too many ways to lose.
3. **When it is spent,** the A1.4 fiction applies: the anchor pulls the wizard back, the Wizard's Party is thrown back to the castle's tile, the wizard is injured for the usual recovery. The place the fight was at stays as it was.
4. **A fight lost with the wizard on the board and no Anchor left unmakes the timeline.** It archives as outcome `WizardFallen` and goes to the campus and `BeginNewCycle`, the same road a Convergence defeat takes. `CorruptionLoss` is struck from the outcome list: nothing has ever produced it.
5. **Never costs an Anchor:** a fight the wizard is not in (other parties, postings, a castle defence while the wizard is away); scripted fights marked no-defeat (the prologue, exams); debug and simulated fights.
6. **No refill inside a timeline.** Perfect the Timeline (Continue) keeps the Anchors as they stand. Only a new timeline fills them. This is what makes Continue a gamble.
7. **The Convergence** is unchanged: losing it ends the timeline whatever Anchors remain.

## 4. What the permanent layer adds

Maximum Anchors = 2, plus 1 at Sanctum tier... the Sanctum has one tier today, so the proposal is: **+1 at Grand Hall II, +1 at Grand Hall III, +1 for three shards held**, to a cap of 5. All three already live on the ledger, so the maximum is derived and nothing new is saved for it.

This gives the campus a survivability payoff that is not a stat increase, which the 2026-09-29 building ruling asked of every upgrade.

## 5. Corruption as enemy power

Today enemy difficulty is the region's multiplier, the tier, waystone affixes and the year's threat (`CampaignEscalation.CombatDifficultyMult`). Local corruption is not in it.

Proposed: **+1% enemy difficulty per 4 points of corruption on the fight's tile**, so +25% at full corruption, multiplied with the rest. The year's tide (+8 corruption on every land tile per continued year) then feeds enemy power directly, and the separate +10% per year threat step can be cut to +5% so the two do not double up.

Shown to the player before the fight, as the foe's strength already is on the dispatch confirm.

## 6. Data and build

- `CycleState.AnchorsLeft` (int), additive, set at `BeginNewCycle`; old saves read it as full. One field, one round-trip assert. Within the two-struct budget.
- Code name `TimelineAnchors`, because `ExpeditionAnchors`, renown anchors and the Anchorhold already use the word.
- The hook is `EncounterRouter.OnCombatFinished`, in the loss branch that today only prints "The castle withdraws."
- Top bar: the count, beside the clock. The Register speaks the first time one is spent.
- Standing Orders chapter V (the five orders that explain what persists) gains this rule as one of its orders when PV8b is built.

Order: A1 steps 1 and 2 (the wizard in the field), then this, then the corruption multiplier. Each is one slice with its own gate.

## 7. Rulings needed

| # | Question | Default |
|---|---|---|
| TA1 | Player-facing name | "Anchor" |
| TA2 | Base count | 2 |
| TA3 | What raises the maximum | Grand Hall II, Grand Hall III, three shards; cap 5 |
| TA4 | Trigger | A lost fight with the wizard on the board (not the wizard merely downed) |
| TA5 | Corruption's weight | +1% per 4 points on the fight's tile; the year's threat step cut from 10% to 5% |
| TA6 | Does a new year refill | No |

---

## 8. Applied to the checkout on 2026-11-10 (uncommitted, over `f055aa5`)

- Deleted, all unreferenced in code and scenes: `TilesetManifest.cs`, `TilesetRegistry.cs`, `HexGridManager.Props.cs` (three self-described tombstones), `DualCardData.cs`, `NegotiationDragDrop.cs`, their `.uid` files, and `Data/Tilesets/default_tileset.json`.
- `tools/verify_content.py`: knows `excludedFlag`. It now reports 3 errors, all one item: `ripple_borrowed_overheard` gates on `qe_corruption_advanced_lv2` and none of its choices sets a seal, so it can recur for as long as that flag stands.
- `README.md`: the phase, the school count and the entry scene corrected.
- Not compiled: there is no .NET SDK on Claude's side. Godot's build is the gate.

Not applied: `tools/verify_flags_and_quests.py`. Its crash is two lines, but once it runs it reports about 100 errors, most of them false, because it predates the October story engine (story tokens, objective fields, flags the chronicle sets). Repairing it is a task of its own.

## 9. Next, in order

1. Godot build, to confirm the five deletes.
2. A1 steps 1 and 2: `CarriesWizard`, the wizard in party 1, the assert. Needs live pastes of `FieldExpeditionState.cs`, `Administrator.cs` and the spawn gate in `CombatManager.cs` first, per the paste-first rule.
3. Anchors (this doc), once TA1 to TA6 are ruled.
4. The stride carve spec (C3): what of the 21,500 lines the small-place window still needs, and what goes.
5. The remaining dead methods and ghost fields from the audit's section 5, with a compiler in the loop.
