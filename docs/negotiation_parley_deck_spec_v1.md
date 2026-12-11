# Negotiation v3.1 — The Parley Deck (spec v1)

**Date:** 2026-09-18
**Status:** RULED 2026-09-19 ("lets try to build this" — the six defaults in §10 accepted) and **BUILT on the working tree the same day** (uncommitted, unbuilt; Godot is the gate). See `claude/session_log_2026-09-19_parley_deck_build.md` for the file list and as-built deltas.
**As-built deltas:** Opportunist keeps two NPC cards (the twist *is* its mid card; no third "My Price"); Read/ReadTop/Argue/courier/War Room/Warm-reveal all give **bands**, Commune and Omniscient Read still give exact numbers (ruling 3); Adept Improvise = draw 2 (no pick); Elementalist and Tinker have no Hold/Draw of their own — the universal Let It Sit covers the no-brick guarantee (§3c corrected); Courier III and the dossier seam put a Read Them / Consider It straight into the hand; Embassy II = 5-card opening hand; `LeverageToken` survives as the legacy key for building rows, patrons, telemetry and the debug launcher, mapped to cards through `tokenCards` in `parley_cards.json`. Original status line: DRAFT for ruling. Prompted by Magos after the 09-18 legibility pass: *"This is starting to feel a lot like every other trade or diplomacy system in a 4X game."* Ruling taken: **both — deck first**: verbs become drawn cards, and the numbers-on-screen presentation is folded into the same change so the calculator never comes back.
**Builds on:** `docs/negotiation_ledger_spec_v1.md` (v3, "The Ledger"). The ledger — face-up clauses changing hands against hidden NPC valuations, credit, counters, the two beats, the grievance-gated squeeze, par-relative stars — **stays as the board and the arithmetic.** This spec replaces how the player *acts* on it and how the game *shows* it.
**Supersedes within v3:** §3 verbs-as-tokens and `BuildTokenPool`; the 09-18 credit number, forecast line and tally; the token rack and targeting modes in `NegotiationManager`.

---

## 0. Why it reads as a 4X trade screen, in one paragraph

Two columns of goods, a value on each, a budget, click to ask, a counter-offer dialog. Strip the parchment and that is Civilization's trade table with a patience bar. The 09-18 pass made it *worse* in exactly this respect by putting the budget and a forecast on screen: once the arithmetic is visible the player is doing arithmetic, and arithmetic against a spreadsheet is what every 4X diplomacy screen is. The ledger's *rules* are good (integrative bargaining, honest tells, commitment). Two things make it feel like everyone else's: **the verbs are a static menu the player always has** (tokens you own, stocked at table open — a resource bar, not a hand), and **the information is served as numbers** (credit N, worth N, forecast). This game's identity is *card draw as the primary engine*. Combat is a hand you drew. The parley should be a hand you drew.

## 1. Principles (added to v3's four)

5. **You play the hand you drew.** Leverage is not a stock; it is a deck built from who you are (school, companions, buildings, court), drawn 4 at a time. Some turns you hold Insight, some you don't. Planning around what you might draw is the texture the token rack lacked.
6. **Read the person, not the sheet.** No number that is not on a slip is ever shown. Their credit is a *posture*; their valuation, once learned, is a *band*; the forecast is the look on their face. The player learns tells the way they'd learn a poker table.
7. **They have cards too.** The two beats and the archetype's twist are *their* cards, face-down on their side of the table from the first frame. The player can see how many moves they're holding and, with the right card, flip one early.
8. **Ask is still free.** The slip is still the verb. Cards are what you do *before* you ask, and they are optional every turn — but the deck is built so that a turn with no card played is a turn wasted.

Kept unchanged from v3: clauses, `value` (your seal), hidden `npcValue`, riders, `requiresWarm`, Goodwill/Mood, Credit arithmetic, Ask → agree / counter / refuse with `CounterWindow = 2`, counter styles, generous-concede +1, the mid and final beats' *mechanics*, Grievance and the squeeze, collapse at goodwill 0, par and stars, every reward verb, every integration in v3 §11.

---

## 2. The deck

### 2a. Card anatomy

| Field | Meaning |
|---|---|
| `id` | stable |
| `name` | face text, 1–3 words ("Read Them", "Quiet Word", "Show of Force") |
| `line` | the sentence your wizard says or does when it's played — the card *is* dialogue |
| `tone` | `warm` / `level` / `hard` — drives the portrait's reaction and grievance (§2c) |
| `target` | `none` / `theirs` / `yours` / `any` — whether playing it enters slip targeting |
| `effect` | one of the effect kinds in §2b, with parameters |
| `once` | bool — exhausts on play (default true); false = returns to the bottom of the deck |
| `source` | for the collection screen: `universal` / `school:Enchanter` / `companion:Charming` / `building:Library` / `court` / `dossier` |

### 2b. Effect kinds (the old `LeverageToken` enum, generalised)

| Effect | What it does | v3 token it replaces |
|---|---|---|
| `Read` | Reveal one slip's valuation **as a band** (cheap / fair / dear) | Insight (was exact) |
| `ReadTop` | Reveal *their* top open want (yours side) as a band | Connections (partial) |
| `Argue` | Lower a theirs slip's npcValue by 1 (2 vs Scholar/Idealist), or strike a rider | Persuade |
| `Warm` | Goodwill +N | Charm |
| `Force` | Next Ask this turn ignores credit; goodwill −2; Grievance | Intimidate |
| `Purse` | Put a gold slip on your side (40 g, value 2) | Offering |
| `Display` | Put a "display of {school} magic" slip on your side (value 0, npc from §5c) | Demonstration |
| `Hold` | This turn's table action costs no patience and fires no beat | Patience |
| `Flip` | Turn one of *their* face-down cards face-up (§4) | — new |
| `Bundle` | Your next Ask names **two** theirs slips; judged on the sum, one reaction, one counter at most | — new |
| `Sweeten` | Attach +1 npcValue to one of your open slips for this table (they want it a little more) | — new |
| `Bluff` | Threaten to walk. If the agreed package is worth ≥ 4 to them, they concede the *cheapest* open theirs slip; else goodwill −1 | — new |
| `Draw` | Draw 2 | — new |
| `Recall` | Return the last card you played to your hand (Chronomancer flavour; replaces Rewind as the school move's cheap sibling) | — new |

Effect kinds are the engine's vocabulary; **cards** are named combinations with a line and a tone. Two cards can share an effect and differ in tone — that is deliberate: a hard `Warm` doesn't exist, but a `hard` `Argue` ("That's not what it's worth and you know it") and a `level` `Argue` ("Consider what it costs you to keep it") both exist and land differently on Cold vs Warm tables.

### 2c. Tone

- `warm` cards: portrait pleased; on a **Cold** table, +0 extra (Cold people don't melt for a smile), on Warm +1 goodwill bonus once per table.
- `level`: nothing.
- `hard` cards: portrait displeased; each hard card after the first sets **Grievance** if not already set ("you've been leaning on me"); on an Idealist the *first* hard card is the walkaway (v3's Intimidate rule generalised); on a Commander hard cards cost no goodwill (unchanged).

Tone is the design lever that replaces "which tokens do I own": every school gets some of each, and reading the table decides which to spend.

### 2d. Deck construction

Built at table open from the same sources v3's `BuildTokenPool` reads, expressed as card lists. Target **14–18 cards**; hand size **4**; draw 1 at end of each patience tick; no reshuffle (the deck *is* the table's length — running dry near patience 0 is correct).

| Source | Contribution |
|---|---|
| **Universal** (everyone) | Argue ×2 (one level, one hard), Warm ×1, Read ×1, Purse ×1, Display ×1, Hold ×1 = **7** |
| **School** (8 schools × **4** signature cards, §3) | 4 |
| **Companions** (each, by trait, §3d) | 1 each, up to 3 |
| **Buildings** (existing `BonusNegotiationTokens` / `BonusTokenType` rows re-read as cards) | 0–3 |
| **Court** (C5 patron token) | +1 card of the patron's kind |
| **Dossier / Courier / War Room** | 1 one-off `Flip` or `ReadTop` each, replacing the table-open reveals |

The **school move** (v3 §5d) survives unchanged as a once-per-table button — it is the one thing not in the deck, so the school always has one guaranteed play. Adept Improvise becomes "draw 2, then pick one card from the deck".

### 2e. Card JSON (new file `Data/Negotiations/parley_cards.json`)

```json
{ "id": "ench_silver_tongue", "name": "Silver Tongue", "source": "school:Enchanter",
  "tone": "warm", "target": "theirs", "effect": "Argue", "amount": 1,
  "line": "“You'd hardly miss it, and you'd have a friend who remembers.”" }
```

---

## 3. Card catalogue (v1 — 7 universal + 32 school + 5 companion = 44)

### 3a. Universal

| Card | Tone | Effect | Line |
|---|---|---|---|
| Consider It | level | Argue (theirs) | "Consider what it costs you to keep it." |
| Not What It's Worth | hard | Argue (theirs) | "That's not what it's worth, and you know it." |
| Common Ground | warm | Warm +1 | "We want the same thing out of this, you and I." |
| Read Them | level | Read (any) | "You watch their hands when the slip is named." |
| A Purse | level | Purse | "You set a purse on the table." |
| A Display | level | Display | "You let them see what a {school} can do." |
| Let It Sit | level | Hold | "You say nothing, and let the silence work." |

### 3b. School cards (4 each)

| School | Card | Tone | Effect |
|---|---|---|---|
| **Adept** | Second Look | level | Read |
| | Plain Speaking | level | Argue |
| | Steady Hand | warm | Warm +1 |
| | Improvise (card) | level | Draw 2 |
| **Elementalist** | Show of Force | hard | Force |
| | Storm Warning | hard | Bluff |
| | Warmth of the Hearth | warm | Warm +1 |
| | Flash of Fire | level | Display (npc +1 over table) |
| **Druid** | Quiet Word | warm | Warm +2 |
| | Old Roots | warm | Sweeten |
| | Patient Growth | level | Hold |
| | Scent the Wind | level | ReadTop |
| **Necromancer** | Commune (card) | level | Read ×2 (two slips) |
| | The Dead Remember | hard | Flip |
| | Cold Certainty | hard | Argue |
| | Grave Patience | level | Hold |
| **Tinker** | Fabricate (card) | level | Display as a *device* slip (value 1, npc 3 all archetypes) |
| | Itemised | level | Read |
| | Two for One | level | Bundle |
| | Spare Parts | level | Purse (30 g, value 1) |
| **Enchanter** | Silver Tongue | warm | Argue |
| | Beguile | warm | Sweeten ×2 (one slip) |
| | A Friend at Court | level | ReadTop |
| | Weave | level | Draw 2 |
| **Arcanist** | Omniscience (card) | level | Read ×3 |
| | I Know What You Hold | level | Flip |
| | Logic | level | Argue ×2 on one slip (the v3 Scholar/Idealist bonus for everyone) |
| | Foreknowledge | level | Hold |
| **Chronomancer** | Recall | level | Recall |
| | Already Happened | level | Flip |
| | Borrowed Time | level | Hold + Draw 1 |
| | The Long View | warm | Warm +1 |

### 3c. Tone budget check
Warm-heavy: Druid (3), Enchanter (2). Hard-heavy: Elementalist (2), Necromancer (2). Arcanist and Tinker have no warm card and no hard card — they negotiate with information and objects, which is their stated identity. Six schools carry their own `Hold` or `Draw`; Elementalist and Tinker rely on the universal Let It Sit, so no deck can brick (as built).

### 3d. Companion cards (by `PersonalityTrait`)
Reckless → Show of Force (hard, Force). Stoic → Let It Sit. Cunning → Read Them. Charming → Common Ground. Scholarly → Consider It. (Same mapping as v3's trait tokens; one card each.)

---

## 4. Their cards

From the first frame the NPC has **2 or 3 face-down cards** on their side: the mid-table beat, the final warning, and (Opportunist only) the twist. They are played by the clock, exactly as v3's beats fire. Face-down they show only a back; **`Flip` turns one face-up early**, which tells the player *which yours-slip they'll demand* before the beat, and is the new home of the War Room / dossier reveals.

| Archetype | Mid card | Final card | Twist |
|---|---|---|---|
| Merchant | "My Price" — names top want | "Last Offer" | — |
| Commander | "Terms" | "Ultimatum" | — |
| Scholar | "A Condition" | "I've Indulged You" | — |
| Opportunist | "Finder's Cut" (rider) | "Time's Money" | yes (the mid card *is* the twist; a third card "My Price" sits behind it) |
| Idealist | "A Test" — names the vow/honor slip | "I Won't Ask Again" | — |
| Survivor | "Please" | "We'll Manage Without" | — |

Face-up or not, the mechanics are v3's. What changes is that the player can *see them coming*, count them, and spend a card to read one. The squeeze, when Grievance is set, is a fourth card that appears face-down on the NPC's side *the moment Grievance sets* — the player watches it arrive. That is the "you earned this" legibility v3 wanted from the portrait mark, done as an object.

---

## 5. Tells, not numbers (the presentation rules)

Removed: the credit number and its tooltip, the forecast line under a selected slip, the "Taken − Given =" tally, the exact `◉ N` valuation pip, the "in your debt / square" band, Embassy II's exact credit.

Kept: the **seal** on every slip (your value — it's the score, and it's yours to know). The **surplus** appears only on the receipt.

Replaced by:

| Hidden quantity | Shown as |
|---|---|
| Credit (their budget) | **Posture**, three states on the portrait and ring: *guarded* (credit ≤ 1: arms folded, ring dim), *level* (2–4), *eager* (≥ 5: leaning in, ring bright). Changes animate when credit crosses a band, so giving something visibly changes how they sit. |
| npcValue once read | **Band** on the slip: a small pip reading *cheap* (0–1) / *fair* (2–3) / *dear* (4–5), never a digit. `Argue` shows the pip drop a band when it does. |
| Ask forecast | **The look.** Hovering "Ask for it" with the slip read and their posture known produces a one-word tell on the portrait: *nods* / *hesitates* / *bristles* — computed by `PredictAsk`, so it is honest, but it is the person's face, not a sentence about arithmetic. Unread slip → no tell ("you can't read them on this one"). |
| Their top want | Their face-down mid card (§4). |
| Goodwill | Unchanged: the meter stays, it's the relationship, everyone understands a warmth bar. |
| Patience | Unchanged: pips. Plus the visible count of their remaining face-down cards, which is the same clock read another way. |

The **receipt** (result panel) is the one place numbers appear: surplus, par, stars, what each side got. Learning "I signed at +6 against a par of 9" *after* the table is the post-mortem a card game gives you; getting it mid-table is a calculator.

**What this costs (stated, not hidden):** an expert player who could solve the v3 table from the credit number loses that. That is the point. The information is all still *obtainable* (Read, Flip, posture, barks) — it is obtained by playing, not by reading a HUD.

---

## 6. Turn structure

```
[table open]  draw 4 · their 2–3 cards face-down · posture set from starting credit
each turn:
  ① play 0–1 card from hand   (free; targeting if the card needs a slip; tone reacts)
  ② one table action          (Ask a slip / Give a slip / Shake / Walk)  ← spends patience unless Hold
  ③ they react                (agree / counter / refuse / their card if the clock says so)
  ④ draw 1                    (if the deck has any)
```
The old v3 verbs Probe/Argue/Charm/Press/Offer/Demonstrate/CallIn/Wait cost a turn each. **Cards do not** — a card plus an action is one turn. This roughly halves the table length in actions while keeping 6–9 patience, which was the target; the compensating cost is that you only ever get one card per turn and only from the four you hold.

---

## 7. Worked decode — Corvo Saldini, Enchanter, Neutral (v3 §9 replayed as cards)

Deck (15): universal 7 + Enchanter 4 + Cunning companion (Read Them) + Library building (Read) + Charming companion (Common Ground) ×2 … hand drawn: **Read Them, Silver Tongue, A Display, Let It Sit.** Their side: two face-down cards. Posture: *level* (credit 3).

| # | Card | Action | They | Tell |
|---|---|---|---|---|
| 1 | Read Them → **escort** | Ask **charts** | agree ("a season old") | escort pip: *dear*. charts: *cheap* from the bark. Posture stays level (credit 2). Draw: Weave. |
| 2 | Weave (draw 2: Beguile, Consider It) | Ask **contract** | counter: "the contract — if you ride escort." — Decline | counter named escort = his top want; consistent with *dear*. Draw: Common Ground. |
| 3 | — | Give **escort** | eyes light; posture → *eager* | his mid card flips itself: "My Price — 60 gold". Draw: Not What It's Worth. |
| 4 | Silver Tongue → **contract** (Argue, warm) | Ask **contract** | agree, band "very well" | posture drops to level. |
| 5 | Consider It → **passage** | Ask **passage** | agree, band "fair" | posture → guarded (credit 0). |
| 6 | Let It Sit (Hold) | Shake | signs; no grievance; Even | receipt: Taken 11 − Given 2 = **+9 = par → 5★** |

Same outcome as v3 §9, one fewer turn, and at no point did the player see "credit 6". What they saw: a dear pip, a face-down card flip to *60 gold*, a portrait leaning in and then folding its arms.

---

## 8. Migration from v3.0 (code)

- `NpcArchetype.cs`: `LeverageToken` → `ParleyEffect` (the §2b list). New `ParleyCard` record + `ParleyDeckBuilder` (reads school, party, buildings, court, dossier → `List<ParleyCard>`), replacing `BuildTokenPool`. `NegotiationTuning`: `HandSize = 4`, `DeckMin/Max`, `PostureEagerCredit = 5`, `PostureGuardedCredit = 1`, `BluffThreshold = 4`, `HardCardGrievanceCount = 2`.
- `NegotiationState.cs`: `TokenPool` → `Deck`, `Hand`, `Discard`; `PlayCard(card, targetClauseId?)` dispatching on effect; `Probe/Argue/Charm/Press/Offer/Demonstrate/CallIn/Wait` collapse into it (keep the private bodies, they're right). `NpcCards` list with `FaceUp` flags; beats mark their card played. `Posture` derived property. `PredictAsk` stays (it feeds the tell). `ReadBand(c)` replaces exact reveal: `Revealed` becomes `RevealLevel { None, Band, Exact }` — Exact only for Insight-style *school moves* (Commune, Omniscient Read keep exact numbers; they're the once-per-table power).
- `NegotiationManager.cs`: token rack → **hand fan** at the foot of the ledger (4 cards, art-ready `ParleyCardView`: name, tone colour edge, line on hover, click → targeting if needed); NPC card row above their column (face-down backs, flip animation); remove credit label, forecast, tally; posture drives `NegotiationPortrait.SetPosture` (new: lean/level/fold — a fourth rig input, body or head tilt + ring brightness); `◉ N` pip → band pip. Counter modal unchanged from 09-18. Hint line unchanged from 09-18 minus any number.
- `NegotiationPortrait.cs`: `SetPosture(Posture)`; the rig gets a `lean` offset (head/shoulders +/− a few px) and the ring brightness. No new art layers.
- `NegotiationBarks.cs`: add card `line`s (they're data, in the JSON), tell words, and NPC card names/lines per archetype.
- Debug launcher: deck override (pick any cards into the opening hand), "flip all", posture display.
- Tables JSON: **unchanged.**
- `tools/verify_negotiations.py`: validate `parley_cards.json` (unique ids, tone/effect enums, every school has 4, every trait has 1).

Estimated size: State ~+300/−150 lines, Manager ~+400/−250, new ~250 (cards + builder + view). Two sessions, build gate between.

---

## 9. Acceptance tests (extend v3 §12)

17. Deck build: every school produces 11–18 cards with ≥ 1 Hold-or-Draw; universal 7 always present; companion/building/court cards appear iff their source does.
18. Hand: 4 at open; ≤ 4 after every draw; no draw when the deck is empty; `Hold` skips the draw? — **no**: draw happens every turn regardless (ruling below).
19. Turn cost: a card + an Ask spends exactly 1 patience; a card alone spends 0 and does not end the turn (the player must still act or shake/walk).
20. Tone: second hard card sets Grievance; first hard card vs Idealist → walkaway; hard cards vs Commander cost 0 goodwill.
21. Flip reveals the correct NPC card (the one the beat would play next), and flipping the mid card shows the same clause `TopWant()` returns at that moment.
22. Bluff: package npc-worth ≥ 4 → cheapest open theirs slip agreed; else goodwill −1, no clause change.
23. Bundle: two slips judged on summed deficit; one reaction; on counter, both stay open on decline.
24. Presentation: no digit other than a seal value or the patience count is rendered on the table view while unresolved (a UI test that walks the tree for Labels matching `\d` outside the seal/patience nodes).
25. §7 replay reproduces +9 / 5★ with the stated hand.

---

## 10. Rulings needed

1. **Hand size 4, draw 1 per turn, no reshuffle** — or hand 3 / draw 1 with a reshuffle at empty? (Recommend 4 / no reshuffle: the deck as clock.)
2. **Cards are free to play** (one per turn) — or a Poise cost (start 3, +1/turn, cards cost 0–2)? (Recommend free. Poise is a second economy on a table that was already accused of complexity; tone + draw luck give the decisions.)
3. **Exact numbers for school-move reveals only** (Commune, Omniscient Read) — or bands everywhere, no exceptions? (Recommend the exception: the once-per-table move should feel like *knowing*.)
4. **Draw even on a Hold turn** (recommend yes — Hold is about patience, not cards).
5. **Deck visible before the table** (a "your parley deck" panel in the guild, like the combat deck) — recommend yes, but as a later pass; v1 shows the deck count and the hand only.
6. Retire `Embassy II` exact-credit perk → re-point to **"start with 5 cards"**. Courier Station → one `Flip` card. War Room → one `ReadTop`. (Recommend as stated.)

*Confidence: that a drawn hand plus tells-not-numbers moves the feel away from "4X trade screen" toward the game's own card identity — high; it's the same move that already distinguishes this game's combat. That the specific card list is balanced — low; it is seeded so the harness and the first in-engine pass can start, and par-relative stars make mis-tuning degrade gracefully. That the presentation rules cost nothing in fairness — moderate: everything is still learnable at the table, but a player who liked the number will notice its absence; the receipt is where they get it back.*
