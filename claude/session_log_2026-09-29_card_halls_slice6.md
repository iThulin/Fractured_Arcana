# Session log 2026-09-29: Dissolution Chamber and Arcane Library (slice 6)

**Status:** Magos confirmed slice 5 (Training Grounds) builds and runs.

**Spec:** `docs/campus_building_upgrades_design_v1.md` §13.

**Rulings:**
- One deck floor: 10, or 7 under Thin Deck.
- No Arcanist gate.
- Dissolution and Library ship as one slice.

**Delivery:** `card_halls_slice6_2026-09-29.patch`, applied on the device. The combined md5 of all 11 files matched. **Not compiled.** A subagent compile review found no errors. Its logic fixes were applied before commit:
- **Chancery fallback:** Elementalist and Chronomancer have no sweeping school card, so they now fall back to their first school card.
- **Drag respects the floor:** dragging a card out of the deck now checks the floor.
- **Library UI text:** it no longer says research needs the Forbidden Archives.
- **`ArchivesAvailable(save)`:** now reads the save it is given.
- **Transmute cost check:** counts the upgrade refund.
- **Transmute pool:** deduplicated and case-insensitive.
- **Cast count:** reset on transmute.

## Built

- **`CardHalls.cs` (new):**
  - Doctrine gates.
  - `DeckFloor`, `ThinDeckDraws`.
  - Transmute: target, cost, `TryTransmute`.
  - Library: tier, `CommissionsOpen`.
- **Deck floor readers** now all use `CardHalls.DeckFloor`:
  - `PlayerDeckService.IsActiveDeckValid`.
  - DeckEditorUi: count warning, disenchant, slot arrow and drag.
  - The `deck_floor_reduced` effect in BuildingEffectApplier is removed.
- **Combat:** the Thin Deck extra draw on round 1 for the wizard, once per fight.
- **DeckEditorUi:** a Transmute button next to Disenchant while the doctrine is in force.
- **CardCommissionService:** research opens at Library T2. Lunations are 2 under the Forbidden Archives. The feature flag is retired.
- **NegotiationState (Chancery):** a school card on top of the parley deck, and Lore clauses start revealed.
- **JSON:** Dissolution T3 doctrines (`thin_deck`, `transmutation`); Library tier text rewritten and T3 doctrines (`forbidden_archives`, `chancery`).

No new save fields, so no new round-trip assert.

## Test list

1. **Deck floor:** unslot or drag cards down to 10; the 11th removal is refused. Charter Thin Deck and wait the refit moon: the floor drops to 7. A 7-card deck draws 6 cards on turn 1, and the log says "Thin Deck".
2. **Transmutation:** the ⇄ button shows a tooltip naming the target card and costs 3/5/8 splinters by rarity. Pressing it swaps the card in place in the deck, and upgrades return as splinters.
3. **Library research:** at T2 the Card Library offers research, with 2 in flight. At T3 it allows 3. Under the Forbidden Archives, research delivers in 2 lunations.
4. **Chancery:** a parley opens with a school card in hand, and Lore terms show their valuation from the start.

## Open

- Courier Station and Undercroft doctrines are next in §6.
- No run-start deck gate.
