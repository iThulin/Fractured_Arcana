# Session log 2026-11-10: the field, P2 (province open, site card)

Spec: `docs/province_field_v1.md`, rules F3 and F4. Applied to the Mac checkout by
`Claude outputs/field_p2/apply_p2.py` over `7a92659` plus P1 (uncommitted). Not compiled on
Claude's side. The Godot build is the gate.

## What changed

- `ExpeditionManager.cs`
  - `_fieldProvince`: the province the party deployed into, read once per outing.
  - `OpenProvinceGround()`: field runs only. Reveals every window tile of that province, then
    calls `WriteVisibleToWorld()` so tiles persist as Explored and sites are marked discovered.
    Called in `_Ready` after `ApplyScryingReveals`, and in `RecenterWindow` when tiles stream in.
    Skipped during the pre-founding interval and in worlds with no provinces.
  - `SiteCard(local, poi)`: one plain line appended to both tile tooltips. Fights and prisons
    show tier, enemy strength multiplier (`DifficultyMultAt`) and gold range. Other kinds say
    what they do.
- `EncounterRouter.cs`: `public static GoldRangeForTier(tier)`. `CalculateGoldRewardForTier`
  now rolls from it, so the card and the payout share one table. Ranges are unchanged.

## Known simplifications

- Every site in the province is Sighted on arrival. The Rumored and vantage distinction waits
  for P6, where the castle's reach decides it.
- Tiles of neighbouring provinces keep the old vision fog.
- The card shows the tier the fight will use, but the enemy roster is still rolled when the
  scout report opens. Roster on the card needs the roll pinned at reveal (P3).
- The card does not mention corruption as enemy power. TA5 is unbuilt.
- Waystone modifiers are not on the card yet.

## Next

P3: site density, and click a site to resolve it.
