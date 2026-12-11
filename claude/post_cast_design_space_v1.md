# Post-Cast Choice — Design Space Survey v1

*Written 2026-07-29 against the full 164-card pool (`Data/Cards/`) and
`claude/post_cast_choice_v1.md`. What the new machinery unlocks: cards to re-point,
mechanics to introduce, cards to add, and guardrails.*

---

## 1. What exists, and the sorting rule

Two mechanisms shipped:

| mechanism | expresses | examples live today |
|---|---|---|
| **Two-step targeting** (bucket a) | any choice whose information exists **at cast time** — victim + direction, victim + tile | `push_aimed` (Charm Drift), `move_to_tile` (Chainflex/Redeploy) |
| **Choice continuation** (bucket b) | any choice over information that **comes into existence at resolution** — revealed cards, mid-resolution state | `scry` in keep / draw / reorder modes (Precognition, Marginalia, Prophecy, Oracle tiers) |

The spec's own test — *when does the information the player needs come into
existence?* — also sorts every new design below. This matters because the natural
instinct is to route everything through the shiny new continuation, and for about half
the ideas that's wrong:

- **"Choose one: A or B" modal cards** — both modes are known at cast time. This is
  input-layer (a mode pick before targeting), a sibling of two-step targeting, **not** a
  continuation. Building it as a continuation would forfeit Reaction interaction and the
  drag preview for no reason.
- **"Redirect the attack to an enemy you choose"** (Misdirection T3, Undertow top) —
  these are Reactions; the attack they answer already exists when the Reaction is cast.
  The new target is **targeting at cast time**. Bucket (a), zero rules changes.
- **Tutors, opening-hand sculpt, resolution-order picks, delayed zones** — hidden
  information revealed at resolution. This is the continuation's exclusive domain.

Current coverage gap, stated plainly: the continuation is exercised by Chronomancer,
Arcanist, and one Elementalist upgrade tier. **Adept, Tinker, Druid, Necromancer, and
Enchanter have zero card-selection effects** — draw only. The machinery is built;
five schools can't use it yet.

---

## 2. Cheap wins — existing cards whose text already promises a choice

These are the highest ROI items. The cards are authored, the text is on the face, and
the implementation silently does something less than the text says.

### 2.1 `return_from_discard` → discard-pile choice
**Cascade Bolt / "Arcane Recall"** (+ T3 Recall Tome, T4 Eternal Recall). "Return **a
card** from your discard to your hand" is a pick. The discard is public — no reveal step
needed; build the `CardChoiceRequest` with `Candidates = discard`, continuation moves the
pick to hand. This is the single easiest continuation extension: no zone bookkeeping the
scry path doesn't already do, and `DefaultPick` (first N) is an acceptable AI fallback.

### 2.2 Hand-choice family — three cards blocked on one small extension
The spec §6 already notes `PerfectCardEffect` needs a *hand* choice. It's actually three
Arcanist cards on the same extension:

- **Magnum Opus** — `{"type": "perfect_card"}`: "Choose a card in your hand."
- **Overcharge / "Tome Bind"** — `{"type": "bind_card"}`: "Exile a card from your hand."
- **Infinity Loop / "Living Spell"** — `summon_living_spell`: "Exile a spell from your
  hand" (and the choice matters *more* here — HP/DMG scale with the exiled card's mana).

One `Candidates = hand` mode services all three. Continuation semantics differ from scry
only in that nothing was removed from a pile pre-choice — the "cards cannot be lost or
duplicated" invariant is actually easier to hold.

### 2.3 `push` → `push_aimed` conversions — selective, not wholesale
Plain `push` (away-from-caster) is everywhere. Convert only where **aim is the point**,
i.e. where an upgrade tier or a school synergy pays off placement:

| card | why aimed |
|---|---|
| Adept "Force Push" | T2 is "Into the wall, with feeling" — collision identity; also the starter school's teaching card for aimed pushes |
| Elementalist "Gust" (Frost Shard bottom) | T2 Icebreaker freezes targets pushed **onto ice** — aiming at ice tiles is the whole decision |
| Druid "Gore" / "Thrash" | damage-per-tile-moved wants wall/hazard aim; pushing into Thicket is on-school |
| Necromancer "Shove" (Procession bottom) | bonus damage when pushed adjacent to a memorial — currently only pays off by luck |

Leave radial pushes (Repulse, Eye of the Storm, Gale Leap) as-is — they're correct, and
keeping most commons aim-free protects cast speed. Note the spec's point that aim is
public at cast: enemy Reactions responding to a bad aim is a *feature* for these.

### 2.4 Undertow "Riptide" (wip) — the authored modal
Its rules text is literally "**Choose:** advance one of your scheduled spells, or
postpone an enemy spell 1 turn" and its effect JSON is `{"type": "advance"}` — half the
card is missing. Both options are visible at cast time → build it as the first
**cast-time mode pick** (input layer, §3.1), then it also un-blocks the card from wip.

---

## 3. New mechanics

Ordered by (value ÷ engineering cost), highest first.

### 3.1 Choose One — cast-time modal keyword
Input-layer sibling of two-step targeting: the player picks a mode, then targets; the
TargetSet (or the compiled effect chain selection) records the mode. JSON sketch:

```json
"effect": { "type": "choose_one", "options": [
  { "label": "Advance", "effect": { "type": "advance" } },
  { "label": "Postpone", "effect": { "type": "postpone", "turns": 1 } } ] }
```

Because the choice happens before the cast is paid, cancel is free, the preview can
model the chosen mode, and Reactions see the mode. The existing modal picker UI
(name / cost / rules text) renders synthetic option entries with zero new widgets.
First customers: Riptide (§2.4), then one modal per school at Uncommon. Modal cards are
the single largest proven design space in card games for making narrow effects playable
— a situational effect stapled to a fallback mode is draftable where neither half alone
would be.

### 3.2 Seek — filtered tutor keyword (continuation)
"Look at the top N; you may keep one card matching *filter*; bottom the rest." Same
flow as scry-keep with a candidate filter. This is the mechanic that lets the five
selection-less schools use the new machinery **in their own identity** rather than
importing Chronomancer's:

- **Tinker** is the strongest case in the pool: construct decks live or die on finding
  Deploy cards, and Tinker's only card flow is Recalibrate/Master Schematic draw. A
  1-mana "Seek a Deploy card from the top 5" is an archetype-defining common.
- **Druid**: seek a summon ("the wood provides") — gated on standing on living ground
  to keep it on-identity.
- **Necromancer**: seek from the **discard** instead — recursion is the school's flavor
  and §2.1 builds the zone support anyway.

Filter falls under the same degenerate-request rule: zero matches → auto-resolve, show
the revealed cards in the log, continue. No fight ever wedges on an empty tutor.

### 3.3 Per-card cost modifier field — prerequisite tech, not a mechanic
`NextSpellCostReduction` is single-use and global; the spec §5 already flags that
Precognition's "keep 1, costs 1 less" can't be expressed. A per-`Card`-instance modifier
(int, additive, cleared on zone change or fight end) unlocks the whole "selection is
also tempo" family: Precognition and Prophecy discounts as written, "kept cards cost 1
less" on future Seek tiers, Eternal Recall's "next cast free". Small field, large
authoring surface. Do this before authoring more discount text, not after.

### 3.4 Foretell / delayed hand — Chronomancer school keyword
Prophecy's "Borrowed Future" (set 2 aside; **next turn** they're in hand, cost 1 less)
is mis-implemented as immediate-to-hand and the spec calls it "closer to the Almanac
than to scry." Generalize instead of special-casing: a **set-aside zone** with a
turn-stamp; at start of turn N the cards enter the hand with a per-card discount
(§3.3). Chronomancer already schedules *effects* (Written in the Stars, Grand Design,
Hasten the Hour interacts with scheduled spells) — this is the same idea for *cards*,
and it composes: "Hasten the Hour"-style tiers can advance a Foretold card. This is the
school's missing third leg: schedule spells / manipulate the stack / **now bank cards
against a planned turn**.

### 3.5 Resolution-order choice (continuation)
Spell Storm casts the top 3 halves of the deck — currently in deck order. Reveal, then
let the player pick resolution order (reorder mode already exists as the `count` scry).
High skill expression for zero new zone logic; also the right implementation for the T4
"both halves of the top 5" tier, where sequencing is most of the decision.

### 3.6 Opening-hand sculpt (one-shot continuation)
At combat start: look at your opening hand, bottom up to N, redraw that many. Pure QoL,
roguelike-standard (StS `Bag of Preparation`-adjacent, every draft roguelike since),
uses the identical request/continuation path, fires once per fight, and gives
`DefaultPick` a trivially safe fallback (keep all). Could be a campus-building unlock
rather than a card — which turns existing progression systems into a consumer of the
new machinery for free.

### Deliberately not now
- **Bucket (c)** (Puppeteer's persistent enemy-turn control) — one Legendary bottom
  half does not justify a third input mechanism; the spec was right to fence it off.
- **Unit-candidate continuations** — every "choose the new target" upgrade tier I found
  (Misdirection T3, Undertow top, Grand Design T2) is a Reaction whose trigger already
  exists at cast → bucket (a) targeting handles them. No card in the pool currently
  needs a resolution-time *unit* pick. Don't build speculative machinery.

---

## 4. New card sketches

One per school, each using only mechanics from §2–3, statted against pool norms.

**Adept — "Appraise" (Common)** · TOP *Appraise* 1m Studied: Look at the top 3 cards.
Keep 1, bottom the rest. · BOTTOM *Second Look* 0m Reflex: Gain 1 mana.
*Rationale: the starter school teaches every core verb (push, draw, ward, glyph) but
has no scry. The pool's first selection card should be the low-stakes one.*

**Tinker — "Blueprint Requisition" (Common)** · TOP *Requisition* 1m Studied: Seek a
Deploy card from the top 5. · BOTTOM *Spare Parts* 1m Reflex: Repair a construct 3 HP.
*The archetype's consistency valve; see §3.2.*

**Chronomancer — "Pivotal Moment" (Common)** · TOP *Pivotal Moment* 1m Reflex: Look at
the top 3; return them in any order. Gain 1 Foresight. · BOTTOM *Later* 1m Studied:
Foretell the top card of your deck (arrives next turn, costs 1 less).
*Top half ships today on the existing reorder mode; bottom is Foretell's on-ramp.*

**Arcanist — "Grimoire Dive" (Uncommon)** · TOP *Grimoire Dive* 2m Studied: Reveal the
top 4. Keep 1; gain 1 charge per card bottomed. · BOTTOM *Deep Reference* 1m Studied:
Return a card from your discard to your hand.
*Selection converted into the school's resource; bottom half rides §2.1.*

**Druid — "The Wood Provides" (Uncommon)** · TOP *The Wood Provides* 2m Studied:
Harvest living tiles within 2: reveal 1 card per tile consumed, keep 1 per 2 tiles
harvested, bottom the rest. · BOTTOM *Fallow* 1m Reflex: Gain 1 Wilding.
*Harvest already trades board for value (heal/draw); trading board for* selection *is
the same identity with the new machinery.*

**Necromancer — "Remembrance" (Uncommon)** · TOP *Remembrance* 1m Studied: Choose a
card in your discard; exile it to leave a memorial on your tile. · BOTTOM *What They
Left* 1m Reflex: Draw 1; if you control a memorial, draw 2.
*Bridges the discard zone into the school's board identity; discard-choice tech from
§2.1.*

**Enchanter — "Contingency Glyph" (Uncommon)** · TOP *Contingency* 2m Studied: Choose
one — prepare a Snare glyph within 3, **or** trigger all your prepared glyphs within 3.
· BOTTOM *Read the Weave* 1m Reflex: Look at the top 2; bottom any. Gain 1 Weave.
*The school's build-vs-detonate tension as a cast-time modal (§3.1).*

**Elementalist — "Elemental Convergence" (Uncommon)** · TOP *Convergence* 2m Studied:
Choose one — imbue target tile and ring with Fire, **or** with Ice, **or** with Storm.
· BOTTOM *Attune* 1m Reflex: Gain 1 attunement of an element on a tile within 2.
*Elementalist modality is currently locked to "highest attunement"; a chosen element is
the school's most-requested lever and pure §3.1.*

---

## 5. Guardrails

1. **Preview degradation is a real cost.** `CombatSim.Active` short-circuits choice
   effects, so every continuation card has a weaker drag preview than every non-choice
   card. Keep the deterministic part of the payload (damage, Wilding, charge) on the
   face and previewable; let only the selection be invisible. This is an argument for
   cast-time modals (§3.1) over continuations wherever the bucket test allows it.
2. **`DefaultPick` must grow before enemy casters get choice cards.** First-N is fine
   for scry; it is *bad* for Seek (an AI Tinker that never finds its turret) and worse
   for hand-exile (an AI that Living-Spells its cheapest card every time). One shared
   heuristic — prefer filter-matching, then highest-mana for exile-to-summon, lowest
   for discard — before any of §3 ships on a per-school enemy caster roster (the U3
   enemy work makes this imminent, not hypothetical).
3. **Decision fatigue budget.** Scry-likes read as "pause the game." Keep look values
   at 3–5, keep Commons mostly choice-free outside the two teaching cards, and never
   put a continuation on a Reflex-speed card that fires during the enemy turn — a modal
   popping mid-enemy-phase is the one place the machinery would feel bad.
4. **The three-vocabulary scry bug is a warning, not just a fix.** Every new keyword in
   §3 should land with a schema entry in `card.schema.json` *in the same commit* —
   `scry` silently ate two schools' parameters for weeks because the loader and the
   authors had no shared contract.

---

## 6. Suggested order

1. §2.1 discard choice + §2.2 hand choice — un-stubs four ready/wip cards, no new rules.
2. §3.3 per-card cost modifier — un-blocks Precognition/Prophecy text as written.
3. §2.3 aimed-push conversions + §2.4 Riptide via §3.1 choose-one.
4. §3.2 Seek + the Tinker/Adept teaching cards (§4).
5. §3.4 Foretell (Prophecy rework rides it).
6. §3.5 order choice, §3.6 hand sculpt — polish tier.
