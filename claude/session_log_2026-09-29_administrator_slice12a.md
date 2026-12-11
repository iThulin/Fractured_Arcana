# Session log 2026-09-29: the Administrator (building slice 12a)

Magos confirmed slice 11 works. Ruling in force: wizard absent from dives, built last together with remote casting. Slice 12 split: 12a the absence, summons and Sally Port; 12b remote casting and The Hand.

## Built (patch `administrator_slice12a_2026-09-29.patch`, applied on device, md5 match)

- `Administrator.cs` (new): `WizardFieldsThisFight` (Field run kind only; summoned, scripted guardian or resolution, or empty party brings the wizard), `CannotSummonReason`, `TrySummon` (5 splinters, 2 days, Sally Port 0 days), HP freshness helpers.
- `SortieState.WizardSummoned`, `SummonDays` (cleared by Clear); `FieldExpeditionSaveAssert` extended.
- `ExpeditionManager`: Summon the Wizard button (row eight on field runs), `RefreshSummonButton` in UpdateUI, summon days added in `ChargeSortieDays`, `WizardWithThisForce` guards on wizard HP reset and heals.
- `CombatManager`: spawn gate, presence note logged once combatUI exists, persistent deck and school/attunement keyed on CompanionId "wizard".
- `CorePredicates`: ActiveCasterUnit first.
- `teleport_sigil.json`: Sally Port unblocked.

## Audit and review

Explore audit listed every wizard assumption (see design §19c, §19d). Review fixes: presence note moved after combatUI is found (it was silently dropped); debug fights always field the wizard; a summoned or scripted wizard from the campus starts whole unless the castle is out; doc comment order.

Design doc §19 written. Next: slice 12b, remote casting (CastableRemotely, Essence, no damage) and The Hand.
