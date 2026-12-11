# Procedural combat: addendum N1, civilian escort

*2026-12-08. Addendum to `docs/procedural_combat_integration_v1.md` and the combat overhaul stages. A requirement only, accepted by Magos the same day. It does not move up the queue; it is recorded so procedural combat is not finished without it. A reusable capability, not a Millford exception.*

## Requirement

**Acceptance (Magos):** non-combatants and carts can move toward extraction points. Partial evacuation, casualties and failed extraction produce distinguishable outcomes.

## What that asks of the system

- **Non-combatant pieces** (people and carts) that the player does not play cards for. They move on their own toward an exit each round, slower than a unit, and can be blocked, harmed or cut off.
- **More than one way out where the map allows**, so "the bridge or the meadow" is a real choice. The template checks before the fight that at least one exit can be reached in the rounds available.
- **An instruction the player can change mid-fight:** which exit, or hold where you are.
- **An outcome that counts, not a win or a loss.** The outcome record carries how many set out, how many reached an exit, how many were lost, and how many carts. From those it reports one of: saved (the place held), evacuated (everyone out), partial, overrun, withdrawn.
- **The guild surviving is not the people being saved.** The two are reported separately.

## What it can reuse

- The staged exit and extraction rules (`combat_c5_edge_withdraw_v1`, `combat_c6_extraction_v1`).
- The protect objective used in the prologue.
- The outcome record from `combat_c1_break_withdraw_outcome_v1`.
- Enemy work and interaction intents (`combat_c9`, `combat_c10`) for enemies that go for the carts.

## Who reads the result

- Guard and escort promises (`docs/negotiation_promises_addendum_n1_narrative_requirements.md`).
- The Millford beats W07 and W08, later.

## Open (rule when this is specced)

- Whether civilians act on the enemy's turn, the player's, or a step of their own.
- Whether carts block movement and line of sight.
