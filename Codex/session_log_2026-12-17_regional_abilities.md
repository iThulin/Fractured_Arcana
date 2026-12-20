# Regional enemy abilities, 17 December 2026

Added seven abilities using existing handlers. Kept base stats and encounter
lists fixed to isolate the effect of the abilities. Chitin follows section 7a
of claude/enemy_identity_spec_v1.md. The other values are playtest choices.

All 104 unit files parsed with distinct IDs. Checked the seven trigger and
parameter shapes against existing examples, confirmed regional references
and compared other fields with HEAD. Rewrote the Basalt Sentinel description.
Git diff whitespace checks passed. No C# changes. Neither compiled nor run.
No changes to the debug circuit or other enemies.

## In game checks

* Cogwork Reach. Compare repeated hits against Chitin 2 with one large hit.
  Strike the Sentinel adjacent and at range. Only an adjacent wound that
  leaves it alive should return 2 damage.
* Ashfeld Crossing. Separate a Shieldsworn from its ward and check redirection.
  Kill an ally of a Carrion Hound and check its permanent +1 attack separately
  from changes to Pack.
* Dustreach. Compare attacks against a Mirage Hunter from one and two tiles.
  Check whether ranged parties can still finish the fight.
* Jade Coast. Deal 4 then 5 damage in separate rounds to a Mire Lurker.
  Only the first should heal. Check the compact REGROW indicator, which uses
  a strict greater sign even though equality stops healing. Check that a
  Tidewrack Raider grants 2 armor every second round by missing HP percentage.

## Rulings needed

None before playtesting. Review Veil and Regrowth first for stalled fights.
