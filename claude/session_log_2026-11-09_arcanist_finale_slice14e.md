# Session log: Arcanist slice 14e (finale), 2026-11-09

Last Arcanist slice of `docs/class_identity_arcanist_v1.md`. Pool now 38 Arcanist cards, as the doc plans.
Applied on the Windows checkout. Appliers are in `Claude outputs/slice14e/`, and the 15 changed files are listed in `files.txt` (md5 of the concatenated files: 40013aff…). Nothing was committed.

## Engine
- **New file `ArcanistFinaleEffects.cs`:**
  - `HumaneClause` static window (`ActiveCaster`, `Shields(u)`).
  - `DamagePerSpellsCastEffect`, `HumaneClauseEffect` with `HumaneClauseModifier`, `StripBuffsEffect`, `RevisedEditionEffect` with `RevisedEditionHook`.
- **Humane Clause guards:**
  - `Unit.ApplyDamage` returns early for the shielded side.
  - `Unit.ApplyStatus` skips `rooted` for the shielded side.
  - `ArcaneAttunement.Add` ignores the lock while the window is open.
  - `ChargeLockEffect` is a no-op while the window is open.
  - The window is cleared in three places: on resolve, at the modifier's Tick, and at the owner's end of turn. It is also cleared at combat start (InstallAnnotatorHooks). Together these mean a spell that fizzles can't leave the side immune.
- **Revised Edition:**
  - Fields `Unit.RevisedEditionRadius/Bonus`.
  - Ally copy: an ally's spell resolving within the radius, with ≥1 Charge, spends 1 Charge and re-resolves *the half that was cast* (`LastResolvedItem.Ability`) at the same targets, with the owner as caster and +bonus `BonusSpellDamage`. Two-step halves are skipped, and a static `_copying` guard prevents recursion.
  - Enemy copy: `ReviseEnemyBlast` (CombatManager.Annotator.cs) runs after the Release strike and rider. A blast landing within the radius costs 1 Charge and deals the same damage (+bonus) plus the caster's rider (StolenRider) to the non-structure enemy nearest the Arcanist. One copy per blast.
- **Omniscience rework:**
  - The leaf now draws the whole draw pile.
  - The effect skips its own cast (no refund, not counted) and records the first N cards cast.
  - `OmniscienceEffect.EndOfTurn` (called from EndPlayerTurn before DiscardOverflowCards) discards the hand and exiles the recorded cards from wherever they are.
  - It no longer deletes hand cards at Tick.
  - **Bug fixed:** the registry read `exile_on_expire`, but the card authors `exile_count`, so every tier exiled 3. It now reads `exile_count` (with the old key as a fallback).
- **Registry:** damage_per_spells_cast {per}, humane_clause {charge}, strip_buffs {charge_per}, revised_edition {radius, bonus}.
- **Schema:** 4 effect types and the `per` property, edited textually.

## Cards (full T1 to T4 ladders)
- **Rapid Notation (C):**
  - Top: 3 damage, or 6 damage + 1 Charge as the 3rd or later spell.
  - Bottom (Recital, 0 mana Reflex): recite the oldest page.
  - T2 top lowers the threshold to the 2nd spell.
- **Run-On Sentence (U):**
  - Top: 2 damage per spell cast this turn, then the same to the nearest other enemy within 3 (nearest_to_target). T2 adds a second chain; T3 and T4 raise it to 3 per spell.
  - Bottom (Aside): pen from hand, draw 1.
- **The Humane Clause (R):**
  - Top: 3 mana, falling to 1 mana at T4, with +Charge on upgrade.
  - Bottom (Strike the Privilege): strip buffs, 1 Charge per buff stripped.
- **The Revised Edition (L):**
  - Top: 4 mana, once per fight, radius 3. Ladder: T1 +1 damage, T2 radius 4, T3 3 mana with +2, T4 radius 5 with +3.
  - Bottom (Errata, 3 mana Reflex): pen up to 3. Cheaper and adds Charge/draw up the ladder.
- **Omniscience:** text rewritten on every tier to "exile the first N cards you cast this turn" (N: 3/2/1/1/0).

## Deviations from the doc
- **Humane Clause:**
  - It does not cover "Overdrawn". That is a Chronomancer mechanic the Arcanist can't incur on its own; the card text omits it.
  - "Damage to allies" is implemented broadly: nothing damages the caster's side while the protected spell resolves, including retaliation.
- **Revised Edition:**
  - It copies the half that was cast, not always the top half. A top-half copy at a bottom half's targets could hit the ally who cast a self spell.
  - Paying is automatic when Charge ≥ 1 (there is no "may" prompt).
  - Only enemy Release blasts are copied. Enemy Imbues are not.
  - The Arcanist's own spells are not copied (the doc says ally or enemy).
- **Run-On:** the second hit picks the nearest enemy to the target automatically.

## Checks
- Arcanist cards validate against the schema. The 14 schema failures are pre-existing, in Adept and Chronomancer cards.
- Both em-dash greps are empty.
- Brace and paren balance is unchanged.
- The 6 errors from verify_content are pre-existing and unrelated (encounter/ripple data).
- Not compiled here (no dotnet on the device VM). The user runs build-check.

## Next
Elementalist: the 14 new cards, the Threefold Argument rewording, the Quench starter swap, and the fall-on-lower rule.
