# Class identity: Chronomancer v1

**Status:** Ruled 2026-10-02 (Magos): Defer is the core verb; the Overdrawn Time Bank replaces ManaDebt; Matured schedules start at +2 damage per turn waited; the full rewording list is accepted. Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0.

## 1. Identity

**In one line:** the Chronomancer decides *when* things happen: enemy attacks, its own spells, and how long effects last.

Design brief, from the Astrologer: *"I am not changing what happens. I am changing where you are standing when it does."*

**Owns:** reading enemy intents ahead (two or more steps); moving enemy actions in time (Defer, Advance, Postpone); scheduling its own spells; changing durations both ways; undo (position and HP); time debt; scry (shared with Fundamentals).

**Never does:** put effects on tiles that act on units entering them (marking positions for itself, such as anchors and Phase tiles, is allowed); copy a spell now; redirect an attack to a different target; push; count spells cast this turn; anything random.

**Why the shift:** the Time Bank's "react on the enemy turn" identity can't belong to one school (121 Reflex halves exist across all schools), and turn-skipping needed the audit #18 cap to stop permanent stuns. Moving actions in time cancels nothing, so it can stack safely.

## 2. Engine changes

### 2a. Defer (core verb)
- Applies to an enemy's current attack intent: any intent with a locked tile, spells included.
- The enemy still moves on its turn. Its attack is lifted out and resolves **at the end of the round** (after the enemy phase, before the player turn starts) **on the tile it was locked onto**, hitting whoever stands there: the player, nobody, or another enemy.
- Area intents resolve centred on the locked tile.
- If the attacker dies before the attack resolves, the attack is lost.
- Multiple deferred attacks resolve in enemy speed order (descending, matching `RunEnemyTurn`).
- Deferring the same attack twice does nothing more; the next round's intent is a new attack. No stun, so no #18 cap is needed.
- **Advance** is the mirror: the attack resolves **now** on its locked tile; the enemy then takes its turn without it.
- **Postpone** (the existing turn skip, `PostponeEffect.TryPostpone`) keeps the #18 cap and appears only on Delay Rune and Tempo Shift.
- **UI:** a deferred attack shows a ghosted intent marker on its locked tile with an hourglass and the attacker's portrait. The nameplate reads "Deferred". The cast preview shows who would be standing on the locked tile when it resolves.
- **Build:** `IntentCycle` already stores the locked tile; lift the attack step out of enemy activation into an end-of-round queue. About one slice.

### 2b. Overdrawn Time Bank (replaces `ManaDebt`)
- Bank range becomes **−3 to 4**. Banking stays as it is: +1 at end of turn plus unspent mana.
- "Spend N Foresight" requires having it. "Lose N Foresight (you may go Overdrawn)" may take the bank below 0, down to −3; a card that would go below −3 can't be played.
- **Overdrawn** (below 0): at the start of your turn, **lose 2 HP per point below zero** (HP loss, not damage, so shield and armor don't absorb it), and no free Reflex.
- The full-bank free Reflex is unchanged.
- `ManaDebtLeafEffect` and `ManaDebtPersistentEffect` are retired; Borrowed Mana migrates (§4).
- **UI:** the Time Bank bar extends left of zero in a debt colour from `UITheme`.

### 2c. Matured schedules
- A scheduled spell gains **+2 damage for each turn it waits beyond its first**. Only damage components grow.
- Advancing a scheduled spell (Sands of Time, Undertow) resolves it with whatever it has matured to so far.
- The Almanac UI shows each entry's current maturity.

### 2d. Intent lookahead
Read the next `IntentCycle` entry (`CycleIndex + 1`). Shown as a second, dimmer intent chip on the nameplate.

### 2e. Round-start snapshot
Record each unit's tile and HP at the start of the round. Used by Rewind, Recoil and Return to the Moment.

## 3. Archetypes and new cards (14; pool 26 → 40)

### A. The Fatekeeper (enemy intents)
Read ahead, move attacks in time, and line enemies up under each other's attacks. Strongest with Enchanter's Compel or the Elementalist's Storm push, which move a second enemy into a deferred attack's locked tile.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Read Ahead | C | 1 mana, Studied: Reveal target enemy's next two intents. Gain 1 Foresight. | 1 mana, Reflex: Defer target enemy's attack. |
| Written in the Stars | U | 2 mana, Studied: Advance target enemy's attack: it resolves now, on its locked tile. | 1 mana, Reflex: Gain 2 Foresight. |
| The Gathering Hour | U | 2 mana, Studied: Defer the attacks of every enemy within 2 of the target tile. | 1 mana, Reflex: Reveal the locked tile of every deferred attack on the board. |
| The Hour Comes Due | R | 3 mana, Studied: Every deferred attack resolves now, on its locked tile, in speed order. | 2 mana, Reflex: Cancel one deferred attack; it never happens. Spend 2 Foresight. |

### B. The Long Game (scheduling your own spells)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Slow Fuse | C | 1 mana, Studied: Schedule: at the end of your next turn, deal 6 damage to the target tile. | 1 mana, Reflex: Gain 4 shield. Gain 1 Foresight. |
| Patient Hand | U | 1 mana, Studied: Delay one of your scheduled spells by 1 turn (it matures). Draw 1 card. | 1 mana, Reflex: Move one of your scheduled spells to an adjacent tile. |
| Ephemeris | R | 3 mana, Studied: For the rest of the fight, the first spell you cast each turn is also scheduled to resolve again at the end of your next turn. | 1 mana, Reflex: All your scheduled spells resolve at the end of this turn. |

### C. The Debtor (borrowing time)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Borrowed Strength | C | 1 mana, Studied: Deal 9 damage. Lose 2 Foresight (you may go Overdrawn). | 0 mana, Reflex: Gain 4 shield. Lose 1 Foresight (you may go Overdrawn). |
| Compound Interest | U | 1 mana, Studied: Deal 3 damage per point you are Overdrawn (minimum 3). | 1 mana, Reflex: Repay 1 point of Overdraft. Gain 4 shield. |
| Mortgage the Hour | R | 2 mana, Studied: Draw 3 cards and gain 3 mana. Go Overdrawn by 3. | 1 mana, Reflex: While you are Overdrawn this round, your Reflex halves cost 1 less. |

### D. The Clockwright (durations and undo; party support)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Hasten Decay | C | 1 mana, Studied: Every damage-over-time effect on target enemy resolves all its remaining ticks now. | 1 mana, Reflex: Each buff on target ally lasts 1 more turn. |
| Wither the Hour | U | 2 mana, Studied: Shields, and buffs gained this round, expire on target enemy now. | 1 mana, Reflex: Gain 1 Foresight per status on the target (max 3). |
| Return to the Moment | R | 3 mana, Studied: Every unit returns to the tile it held at the start of this round. A unit whose tile is now taken stays put. | 1 mana, Reflex: Gain 1 Foresight for each unit that moved this round (max 3). |

### Legendary (Regalia candidate)

| Card | Top | Bottom |
|---|---|---|
| The Fixed Hour | 4 mana, Studied: For the rest of the fight, you see every enemy's next two intents, and once per round you may Defer one attack for free. | 3 mana, Reflex: Every enemy's attack resolves now, on its locked tile, in reverse speed order. |

## 4. Final text for the existing 26 cards (RULED: reword all)

Unchanged halves are marked "keep". Costs and speeds are unchanged unless stated.

| Card | Top | Bottom |
|---|---|---|
| Accelerando (R) | keep: Until end of turn: each spell you cast costs 1 less and grants 1 Foresight. | keep: All enemies are Slowed and their spells cost +1 this round. |
| Afterimage (U) | **Schedule a copy of your last-cast spell to resolve at the end of your next turn.** | **Gain 1 Foresight for each spell you have scheduled (max 3).** |
| Borrowed Mana (C) | **Gain 2 mana. Lose 2 Foresight (you may go Overdrawn).** | keep: Gain 2 shield. Gain 1 Foresight. |
| Borrowed Time (C) | **Move 3 tiles. You may lose 1 Foresight (you may go Overdrawn) to draw 1 card.** | keep: Target enemy is Slowed for 1 turn. Gain 1 Foresight. |
| Decoy of Hours (U) | **Leave an echo of yourself on your tile (HP 10) for 3 turns. Enemy attacks aimed at you lock onto the echo's tile instead.** | **Defer the attack of every enemy adjacent to your echo.** |
| Delay Rune (C) | keep: Target enemy's next action is postponed 1 turn. *(Postpone, capped)* | keep: Enemies within 1 suffer Temporal Drag. |
| Foregone Conclusion (U) | keep: Choose a tile within 4. At the end of each of the next 2 turns, deal 3 damage to whatever stands there. | keep: Look at the top 3 cards of your deck. Keep 1. The rest go to the bottom. |
| Glimpse (C) | **Reveal the next two intents of every enemy within 6.** | keep: When you would be hit: gain 6 shield until your next turn. |
| Grand Design (R) | keep: Schedule the next two spells you cast this turn to also re-resolve at the end of each of your next 2 turns. | **Next enemy turn, every enemy attack is Deferred: they all move first, then every attack lands on its locked tile.** |
| Hasten & Hinder (U) | keep: A spell you cast this turn resolves immediately, skipping the stack. | **Defer target enemy's attack.** |
| Misdirection (C) | **When an enemy attacks you: Defer it. It lands on your current tile at the end of the round.** | keep: When an enemy attacks: teleport to an adjacent empty tile and gain 2 shield. |
| Pivotal Moment (C) | keep | keep |
| Precognition (C) | keep | keep |
| Prophecy (R) | keep (Matured applies) | keep |
| Recoil (C) | **Return target enemy to the tile it started this round on. If that tile is occupied, both units take 4 damage.** | keep: Move 2 tiles ignoring difficult terrain. |
| Rewind (C) | **Return target ally or yourself to the tile and HP it had at the start of this round. Spend 1 Foresight.** | keep: Gain 7 shield. When it breaks, restore your HP to its value at cast. |
| Sands of Time (C) | keep: Advance one of your scheduled spells. It resolves at the end of this turn. | **Defer target enemy's attack. Gain 1 Foresight.** |
| Split Second (C) | **Deal 4 damage. If you have 2+ Foresight, draw 1 card.** | keep: Move 2 tiles. Gain 1 Foresight. |
| Stolen Moment (C) | keep | keep |
| Tempo Shift (U) | keep | keep: Target enemy loses its next action. *(Postpone, capped)* |
| Temporal Anchor (C) | keep | **Deal 4 damage. If you have 2+ Foresight, deal 8 instead. If you have 4, also draw 1 card.** |
| Temporal Inversion (R) | keep | keep (Phase tiles mark positions for yourself, so they're allowed) |
| Temporal Sovereign (L) | keep | keep |
| Time Lord (L) | keep | keep |
| Time Walk (U) | keep (Matured does not apply to repeating strikes) | **Enemies within 2 of you are Slowed for 1 turn, and their next spell resolves at the end of the round.** |
| Undertow (U) | **Defer target enemy's attack. Your scheduled spells mature by 1 turn (+2 damage).** (2026-12-28, not ruled: the text in the game repeated Sands of Time) | **Your soonest scheduled spell resolves 1 turn sooner. If you have one, Defer target enemy's attack.** (2026-12-28, not ruled: the choice repeated Sands of Time or Hasten) |

**Starter deck:** swap one Stolen Moment for Slow Fuse.

## 5. Results
- Pool: 40 cards, roughly 17 C / 12 U / 8 R / 3 L.
- Halves that use Chronomancer's own engine (same keyword set before and after): **22 of 52 (42%) → 60 of 80 (75%).**
- Removed: every random redirect, every copy-now effect, the push, the tile-entry trap (Time Walk's bottom half) and the spells-this-turn conditions.

## 6. Seat building (future, not designed)
Natural doctrine pair: an Overdraft floor of −5, versus two free Reflex casts when the bank is full.

## 7. Build order
1. Defer and Advance, the end-of-round queue, and the deferred-intent UI.
2. The Overdrawn bank; retire ManaDebt; migrate Borrowed Mana.
3. Matured schedules, intent lookahead, the round-start snapshot.
4. Reword the 26 existing cards (§4); add the 14 new ones (§3).
