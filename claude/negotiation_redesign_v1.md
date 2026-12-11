# Negotiation System v2 — Bug Map & Core Loop Redesign (v1.1)

**Date:** 2026-07-16
**SCOPE LOCKED (2026-07-16):** Approved package = **Core (§3) + Module A (stances) + Module B (closing squeeze) + Module D (spoken moves)**. Modules C and E rejected for v2 (E noted as a pattern for one-off encounter types, e.g. the auction). Prototype updated to cover the full approved package, including a dialogue-mode / chip-mode toggle for A/B comparison during playtest.
**Scope decision:** Rework the core loop (keep the tension meter + token vocabulary, rebuild the turn structure around physical token exchange). Art scope: mid — NPC portraits + table scene. A clickable HTML prototype accompanies this doc.
**Code reviewed:** `Scripts/Systems/Negotiation/NegotiationState.cs`, `NegotiationManager.cs`, `NpcArchetype.cs` (synced repo, main), plus `negotiation_system.docx` design reference.

---

## 1. The Patience bug — full diagnosis

What you're seeing ("extra patience actions that can never be used") is the visible symptom of **four separate defects** that stack. Confidence: high on all four — each is directly visible in the source.

### Bug 1 — Two parallel Patience ledgers that never reconcile

`NegotiationState` tracks Patience in two places:

- `TokenPool[LeverageToken.Patience]` — filled by `BuildTokenPool()`: +1 per Stoic companion, +N from buildings, then floored to 2 by `TokenPool[Patience] = Mathf.Max(TokenPool[Patience], 2)` ("everyone gets base Patience tokens").
- `PatienceUsed` / `const MaxPatience = 2` — a completely separate counter checked in `PlayToken()`.

`PlayToken(Patience)` increments `PatienceUsed` and **never decrements the pool**. The pool count is written once and read only by the UI. The two ledgers cannot agree after the first use.

### Bug 2 — The UI renders Patience twice

`NegotiationManager.RefreshTokenButtons()` loops over the *entire* `TokenPool` and builds a button for every entry with count > 0 — which always includes `Patience ×2+` because of the floor. Then, after the loop, it builds a **second, dedicated** Patience button showing `MaxPatience - PatienceUsed`.

Net effect on screen: two Patience buttons. The dedicated one counts down correctly (×2 → ×1 → gone). The pool-loop one **never counts down** (Bug 1), stays clickable forever, and once `PatienceUsed == 2` every click just logs "You've already used your Patience twice this negotiation." Those are your phantom patience actions.

### Bug 3 — Every extra Patience source is dead weight

Because `MaxPatience = 2` is a hard constant and the pool is floored to 2 for everyone anyway:

- A Stoic companion's +1 Patience does nothing (pool goes to 3, cap stays 2).
- Hall of Records' bonus does nothing.
- The design intent that Patience is *earned* (Chronomancer innate, calm companions, buildings) is nullified — every wizard gets exactly 2 uses, no more, no less, regardless of build. A whole build axis is silently disconnected.

### Bug 4 — Patience literally does nothing (the deep one)

Per the design doc, Patience's entire function is: *"Skip your turn without losing ground. The NPC's patience timer does not advance."*

In `PlayToken()`, after the token branch resolves, the code runs unconditionally:

```csharp
TurnNumber++;
NpcPatience--;
```

There is no exemption for the Patience token. Playing Patience produces zero tension change (`GetTensionDelta` returns 0) **and still burns a point of NPC patience**. It is strictly worse than doing nothing — it's a button that spends a limited resource to advance the lose-clock. So the fixed 2 uses everyone gets aren't just capped; they're a trap.

### Adjacent defects found in the same pass

These aren't the bug you reported, but they're in the blast radius and should be fixed in the same commit:

1. **Chronomancer is missing from the school switch** in `BuildTokenPool()`. The switch covers Enchanter, Arcanist, Necromancer, Elementalist, Tinker — Chronomancer falls to `default:` and gets **1 Persuade**. The Patience school has no Patience (and no Insight). Combined with Bug 3/4, no build in the game meaningfully interacts with Patience.
2. **Necromancer gets only 1 token** (Intimidate). Design says Intimidate + Persuade. Every other school gets 2 (counting the universal Demonstration top-up).
3. **Faction reputation is hardcoded off:** `NegotiationManager.InitializeNegotiation()` declares `int factionRep = 0;` and passes it in. The whole §3b starting-tension table (and the carefully ordered reputation switch in `Initialize()`) never executes with a nonzero input.
4. **Insight has negative expected value.** `GetGoldOutcome()` sums `GoldDelta` over `Terms.Where(t => !t.IsHidden || t.IsAccepted)`. Revealing a hidden *penalty* term via Insight moves it from excluded to included — revealing bad news makes your payout **worse**, and there is no mechanism to remove or decline a revealed term (`DealTerm.IsAccepted` is never set by anything). Information currently costs you money. This inverts the entire Insight/hidden-term design.

### Fix specification (Phase 0 — shippable independently of the redesign)

**`NegotiationState.cs`:**

1. Delete `PatienceUsed` and `MaxPatience`. One ledger: `TokenPool[Patience]`, decremented on play like every other token.
2. Delete the `Max(pool, 2)` floor. Patience becomes an earned resource (Chronomancer, Stoic companions, Hall of Records). If you want everyone to be able to stall, add a separate free **Pass** action that skips your turn but *does* tick NPC patience — that's the unpaid version of the same move, and it makes the token's value legible by contrast.
3. In `PlayToken()`, skip `NpcPatience--` when `token == Patience`. (Keep `TurnNumber++`.) That single line restores the token's entire reason to exist.
4. Add Chronomancer to the school switch: `Patience++`, `Insight++`. Add Necromancer's missing `Persuade++`.
5. Track `RevealedPenaltyTerms` separately, and either (a) let Persuade remove one revealed unfavorable term (this is exactly what the design doc says Persuade does), or (b) exclude revealed-but-not-accepted terms from `GetGoldOutcome()` until an explicit accept. Option (a) is better — it gives Persuade a concrete job beyond −1 tension.

**`NegotiationManager.cs`:**

6. Remove the dedicated Patience button block. The pool loop now renders the single, correctly-counting Patience button. Render the free Pass action next to Accept/Walk Away instead.

**Wiring:**

7. Replace `int factionRep = 0` with a real read from the save (`GuildSaveData` faction standing for `_data.FactionId`).

---

## 2. Why the current loop is "press the best button" — structural analysis

Fixing the bugs does not fix the boredom. The current loop has five structural properties that guarantee autopilot, and any redesign has to attack these directly:

1. **Token effects are static and fully knowable.** `GetTensionDelta(archetype, token)` is a constant table. Against a Merchant, Offering is always −2, Charm always −1, Intimidate always +2. Once you've seen the archetype, the optimal sequence is computable at turn 1 — play all your negative-delta tokens, then Accept in Cordial. Nothing that happens mid-negotiation changes a token's value.
2. **There is no opportunity cost.** Tokens don't compete for anything. You will always play essentially all of your good tokens; the only "decision" is order, and order barely matters because deltas are additive and the meter is clamped.
3. **The NPC is not an opponent.** Their entire behavior is a static dialogue line per zone (`GetNpcResponse` is a 3-way switch over encounter data strings). They never act on the terms, never counter, never spend anything, never change state. You are playing solitaire against a progress bar.
4. **The deal itself is not the game.** Terms are a display list. You can't fight for a specific term, trade one against another, or decline one. Accept takes the whole package; the only lever on outcome quality is the tension zone multiplier (×1.2 / ×0.8). So the *deal* — the thing the fantasy is about — is inert, and the *bar* is the game.
5. **One token per turn, one effect per token.** No combos, no setups, no reads, no timing. Every turn is an independent one-step optimization, which is exactly the condition under which "hit the best button" is the correct and only strategy.

The design doc's own principle §10.2 ("No obviously correct play") is currently violated by construction, not by tuning. No numeric rebalance fixes points 1–5.

---

## 3. The v2 core loop — "The Table"

The organizing idea, building on the token-exchange concept you've already been circling: **negotiation is a physical table between you and the NPC, and everything is an object on it.** Your tokens sit on your felt. The NPC has *their own visible token pool* on theirs. The deal terms sit in the middle as parchment slips, each with a brass marker showing whose side it currently favors. The tension meter becomes a physical object at the table's edge. Tokens don't vanish when spent — they **cross the table**, and tokens the NPC holds are ammunition they will spend back at you.

### 3a. Terms are the board

Each `DealTerm` gets a **position**: a 5-step track from `−2` (strongly favors NPC) through `0` (balanced) to `+2` (strongly favors you). Visible terms start where the encounter data puts them (usually −1 or 0 — their opening offer favors them). The deal's final payout is computed from term positions, not from a flat sum: a Resource Exchange term at +2 pays much better than at −1; an Obligation term at −2 is a heavy future debt, at 0 it's been negotiated down to a token favor, and pulled to +2 it's been struck from the deal entirely.

This one change relocates the game from the tension bar to the deal. "Which term do I fight for with my limited pulls?" is a real decision; "do I press −1 tension again?" is not.

### 3b. The exchange economy (your token idea, made literal)

Every player move is now an **exchange with a direction**, and the token chips physically move to show it:

- **Press** (Charm / Persuade / Intimidate / Connections): spend a token *into the center* to pull a chosen term one step toward you. The token is consumed — it slides to the middle and fades into the term's slip. Tension shifts per archetype table.
- **Offer** (Offering, concessions): push a token *across to the NPC's felt*. It becomes theirs. In exchange you pull a term (or two, if the offering matches their values) toward you, and tension drops. The visual is the fantasy: you are literally handing something over.
- **Probe** (Insight): spend into the center to flip a hidden term face-up, or — new — to reveal the NPC's current *stance* (§3c) or their next intent.
- **Wait** (Patience): spend to skip your turn **without the NPC patience clock ticking** and without the NPC taking their turn-response toward you; the NPC's stance re-rolls. Patience is now a timing tool: you're fishing for the right moment (§3c) instead of wasting a turn. This finally makes it worth building for.
- **Pass** (free): skip your turn; clock ticks; NPC still acts. The unpaid Wait.
- **Shake Hands / Walk Away**: close at current term positions, or leave.

Crucially, **the NPC spends too.** Each NPC turn, driven by archetype: a Merchant spends Greed tokens to pull Resource terms back toward themselves; a Commander spends Pressure to add a demand term or push tension; an Opportunist quietly re-hides an unrevealed term's marker or slips a new hidden term onto the pile; in Cordial, they may push a *gift* token across to you (usable this negotiation — Connections or Offering material). Tokens you gave them via Offer go into their pool and can come back at you: over-feeding a Merchant with gold literally arms their Greed. That's the exchange economy closing its loop, and it's why "dump all your good tokens" stops being correct.

### 3c. Stance — the per-turn read that kills static best-buttons

Each round the NPC has a **stance**, shown primarily through the portrait (pose/expression) plus a one-line tell in the log: e.g. **Greedy** (leaning in, eyeing your purse), **Guarded** (arms crossed), **Wavering** (glancing at the contract), **Irritated** (jaw tight), **Expansive** (Cordial-only: open hands, pouring you a drink). Stance modifies token resolution:

- Offering into **Greedy**: pulls two steps instead of one. Offering into **Guarded**: one step, and they pocket it smugly (no tension drop).
- Charm into **Irritated**: backfires, +1 tension. Charm into **Wavering**: works and drops tension 2.
- Persuade into **Wavering**: may flip a term two steps. Persuade into **Greedy**: shrugged off.
- Intimidate into **Guarded**: they harden (+1 to all their pulls next turn). Intimidate into **Wavering**: forces a concession but big tension spike.

Stance sequencing is archetype-flavored but partially random; Insight can reveal the *next* stance, and Patience lets you wait for the one you need. The same Offering token is now worth one step, two steps, or nothing depending on *when* you play it. Timing and reading replace button quality. This is the single highest-leverage anti-autopilot mechanism in the redesign — if you adopt only one module, adopt this.

### 3d. Tension's new job: risk governor, not score

Tension stops being the thing you optimize and becomes the thing you *manage while* optimizing terms. Zone effects:

- **Cordial:** NPC turns are soft (they sweeten, gift, volunteer reveals). Closing here adds the bonus terms and +1 reputation, as now.
- **Strained:** NPC contests terms normally.
- **Hostile:** NPC pulls harder (two steps), locks their favorite term (cannot be pulled while Hostile), and at 9–10 the existing warning/collapse rules apply.

Pulling terms aggressively (Press, especially Intimidate) raises tension; Offers and stance-matched plays lower it. So the core tradeoff every turn is: *pull value and heat the room, or spend value to cool it.* That's a real negotiation rhythm, and it's the tension meter finally earning its "game board" billing from design principle §10.7.

### 3e. Turn structure (revised)

1. **Read** — stance shows on the portrait; tells in the log; NPC patience and tension visible.
2. **Act** — one exchange (Press / Offer / Probe / Wait / Pass / Close / Leave).
3. **NPC turn** — archetype AI spends from *their* pool against the terms, reacts to your move, delivers a bark. Skipped if you played Patience.
4. **Clock** — NPC patience ticks (unless Patience was played); resolution checks (patience 0 → walkaway; tension 10 → collapse/escalation; handshake → scoring).

Deal Quality (the §7b star rating, currently unimplemented) falls out naturally: stars = weighted sum of final term positions, zone bonus, hidden terms handled. Wire it to the Hall of Records as designed.

### 3f. What survives unchanged

Token vocabulary and sources (schools/companions/buildings/reputation — all existing `BuildTokenPool` inputs), the eight-token taxonomy, archetype roster and personalities, tension zones and thresholds, patience-per-archetype values, term types, encounter JSON shape (extended, not replaced), school unique moves (rewind, spirit-intel, enchant — they get *more* interesting against stances). This is a rebuild of the turn engine, not of the design language.

---

## 4. Design options menu

**Decision 2026-07-16: Core + A + B + D approved for v2.** C rejected (depth-to-legibility ratio too risky); E rejected as a primary core, kept in the pattern library for special encounters. Original recommendations preserved below for the record.

### Module A — Stance & Tells (recommended, part of core) — APPROVED
Described in §3c. Cost: a stance state machine per archetype (data-driven table), 4–5 portrait states per archetype, stance-modifier column in the token resolution table. Risk: low. This is the anti-autopilot workhorse.

### Module B — The Closing Handshake (push-your-luck finisher) — APPROVED
When you Shake Hands, the NPC doesn't just sign — they make one last **squeeze**: a final demand on one term (archetype-picked). You either accept it (term slides one step their way, deal closes) or **hold firm**: a visible risk roll weighted by tension zone and their stance — they blink (term stays, close at full value) or they bristle (+2 tension; in Hostile range this can collapse the whole deal at the finish line). Cost: tiny — one prompt, one weighted roll, two barks. Payoff: every negotiation ends on a spike of drama instead of a menu click, and greed near the finish line finally has teeth. Risk: RNG at the very end can feel cheap if the odds aren't shown; show the odds.

### Module C — Sealed Exchange (simultaneous commitment)
Player and NPC each commit a move face-down, then reveal together; an interaction matrix resolves (your Offer meets their Demand = trade completes favorably; your Intimidate meets their Bluff = they fold; your Charm meets their Squeeze = you got played). Tells and Insight give partial information about their committed move. This is the deepest-read option — closest to an actual mind game. Cost: highest — needs a legible interaction matrix (~8×6), careful UI, and more barks; failure mode is feeling like blind rock-paper-scissors when tells are too weak. Recommend prototyping only if A+B still feels too solvable after tuning.

### Module D — Spoken Moves (dialogue-first presentation skin) — APPROVED
Every mechanical action is presented as an actual line your wizard says, generated from (token, archetype, stance, school): playing Offering as an Enchanter against a Greedy Merchant reads "You slide the lacquered case across the table. 'Consider it a sample of what a partnership yields.'" Three candidate lines per turn appear as the action UI (each backed by a different token), so choosing a *thing to say* IS choosing a token to spend. Costs: pure content (bark tables — roughly 8 tokens × 6 archetypes × 4 stances of short lines, plus school flavor variants; very LLM-farmable). No rules changes at all. This is the cheapest path to "fun narrative that drives the feeling of a negotiation" and it layers on top of any core.

### Module E — Full push-your-luck core (alternative, not recommended as primary)
Replace turn-by-turn exchange entirely: each round you "press the conversation" drawing from a bag of momentum/setback chits shaped by archetype and your pool; bank the deal or press again for a better tier, bust = walkaway. Maximum tension-curve-per-minute, radically simple to learn. Rejected as primary because it discards the term-level bargaining and most of the token identity — but it's a strong pattern to steal for a *specific* encounter type (the Merchant Prince's Auction wants exactly this shape).

---

## 5. Narrative & art plan (mid scope: portraits + table scene)

The scene is a fixed painterly composition — **you never see your own wizard, only your hands' worth of UI**: your felt (bottom), the table (middle), the NPC behind it (top). Consistent with UITheme: slate chrome, parchment objects, violet/gold accents.

1. **Table backdrop, one per encounter *category*, not per encounter** — merchant stall awning, war-camp map table, refugee campfire, scholar's cluttered desk, spirit ley-node clearing, rival guild hall. Six paintings at roughly the fidelity of the combat environment backdrops; reuse palette and brush language from the painterly style guide (muted field + one warm accent pop per scene). These slot behind the portrait and set 80% of the mood for a fraction of a full art pass.
2. **NPC portraits: one per archetype at first, skinnable later.** Waist-up, painterly, 4–5 expression states matching stances (Greedy/Guarded/Wavering/Irritated/Expansive) plus a walkaway pose. Expression changes are the stance tell, so these aren't decoration — they're the primary game-state display. Start with shared archetype portraits (any Merchant is "a merchant" visually) and add named-NPC variants only for story encounters.
3. **Token chips as physical objects.** Round chips with engraved icons per token type, sitting in a rack on your felt. Play animations: Press = chip slides to center and sinks into the term slip; Offer = chip arcs across to the NPC's rack (and stays visible there — their arsenal is public); NPC spend = their chip slides out and shoves a term marker. All doable with Godot tweens, no new tech.
4. **Terms as parchment slips with a brass slider** — five notches, wax-sealed when locked (Hostile lock, accepted terms). Hidden terms are face-down slips; Insight flips them with a paper-turn animation.
5. **Tension as an object, not a bar.** Options in the prototype: a rope over a candle motif or a two-pan **balance scale** at the table's edge that tips as tension moves; zone = which pan region the needle sits in. Pick whichever reads at a glance; the scale doubles as the exchange metaphor.
6. **Barks everywhere.** Extend `GetTokenEffect` into a (token × archetype × stance) bark table, plus NPC-turn barks and stance-change lines. This is where the negotiation *feeling* actually lives; budget it as real content, not filler. Module D consumes the same table if adopted later.

---

## 6. Implementation change map

Ordered so each phase is playable and shippable on its own.

**Phase 0 — Bug fixes (small; do first, independent of everything).**
The seven-item fix spec in §1. Files: `NegotiationState.cs`, `NegotiationManager.cs`. No data changes. Also worth a regression check: with the floor removed, a no-Patience-source build should show no Patience button and should have the free Pass instead.

**Phase 1 — Terms become the board.**
`DealTerm` gains `Position (int, −2..+2)`, `Weight`, `Locked`. `GetGoldOutcome`/`GetReputationOutcome` rewritten to score from positions. Player actions become targeted (Press/Offer/Probe take a term argument). Deal Quality stars implemented per §7b thresholds. UI: term slips with slider markers replace the ✓/✗ list. Encounter JSONs gain per-term starting positions (default −1 keeps old data loading).

**Phase 2 — The NPC gets hands.**
NPC token pool in `NegotiationEncounterData` (defaults per archetype), NPC turn step in the state machine with archetype AI (data-driven: priority list of moves per archetype per zone), tokens-cross-the-table transfer rules (Offer adds to their pool; their gifts add to yours). This is the largest state-machine change; keep `NegotiationState` UI-agnostic as it is now.

**Phase 3 — Stance & tells (Module A).**
Stance enum + per-archetype transition table, stance modifier hook in token resolution, portrait state switching, stance bark lines. Insight gains "reveal next stance" as an alternate use; Patience gains its stance-reroll rider.

**Phase 3b — Spoken moves (Module D).**
Action UI becomes dialogue: each turn, one spoken line per available token type (line chosen from a token × archetype × stance template table, with the target term's name woven in), plus a target-cycle affordance per line so the player still chooses which clause to fight for. The chip rack stays visible as inventory. Data: `BarkTable` resource keyed (token, archetype, stance) with `{term}` placeholders — the same table Phase 4's NPC-turn barks draw from, so this content is written once. Ship with a debug toggle between dialogue mode and raw chip mode for playtesting.

**Phase 3c — The closing squeeze (Module B).**
Shake Hands triggers the NPC's final demand on the player's best term: concede (term slides one step, sign), hold firm (visible odds from zone + stance; blink = sign as written, bristle = +2 tension and play continues), or withdraw. One prompt, one weighted roll, bark lines per outcome. Odds must be displayed — hidden RNG at the finish line is the module's one failure mode.

**Phase 4 — Presentation pass (mid art scope).**
Table scene compositions, archetype portraits with expression states, chip objects + tween animations, term slip art, tension object, bark table content fill (shared with Phase 3b). `UITheme` additions for the new surfaces.

**Phase 5 — Fast follows.**
School unique moves rewired against stances (Chronomancer rewind = replay a turn; Necromancer spirit-intel = free archetype + stance reveal; Enchanter receptivity charm = force a stance), building hooks (War Room previews NPC intent; Courier Station pre-reveals archetype — already designed), Hall of Records star tracking.

**Explicit non-goals for v2:** Module C/E cores, per-named-NPC portraits, the auction multi-bidder encounter, escalation-to-combat handoff polish (keep the current stub).

---

## 7. The prototype

`negotiation_prototype.html` (delivered alongside this doc) implements the full approved package: Phase 1 term board + Phase 2 NPC economy + Phase 3 stances (Module A) + Phase 3b spoken moves (Module D, with a dialogue/chips mode toggle for comparison) + Phase 3c closing squeeze (Module B), one archetype (Merchant — Corvo Saldini, spice factor), an Enchanter-ish starting pool, working Patience (skips the clock, rerolls stance — which visibly rewrites what you're able to say next, the A+D synergy), the free Pass for contrast, tension-as-governor, star scoring, and stance-flavored dialogue lines. Placeholder art: CSS table scene, expression via a stylized portrait that changes with stance/zone.

**What to evaluate while clicking:** Does choosing *which term to pull* feel like the game? Does stance-timing make you hold tokens you'd otherwise dump? Is Patience finally worth a slot? Does the handshake squeeze end things on a beat? Whatever fails in the mock will fail in Godot — cheaper to find out here.

---

*Confidence notes: bug diagnoses — high (read from source). Structural analysis §2 — high. That the specific v2 numbers (step counts, stance weights, patience values) are correctly tuned — low; they're starting points for exactly the kind of playtesting the original doc's closing note called for.*
