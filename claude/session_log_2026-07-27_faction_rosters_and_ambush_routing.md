# Session log — 2026-07-27 — Faction rosters, skirmish backfill, caster density, Ambush routing

Follows `claude/enemy_spawn_coverage_gap_report_2026-07-27.md`. Closes all four leaks that report
named. Work is **uncommitted in the working tree** — review and commit from a normal terminal
(the device bridge cannot unlink, so `git checkout`/`git add` may fail from an agent session;
`git show HEAD:path > path` is the working revert).

## User rulings that shaped this
- Bespoke faction units per archmage, like `conductor_*` — not reuse of the existing roster.
- Close all four gaps in one pass, including the Ambush routing code change.
- Replace generic slots **in place**; keep group counts.

## Hard constraint discovered before authoring
Enemy `abilities[]` are far narrower than the schema suggests. Only **`requiem`** and
**`deathburst`** have handlers on the enemy path (`CombatManager.Triggers.BuildTriggeredEffect`),
and only **`onDeath` / `onAllyDeath`** have wired enemy call sites (`QueueDeathTriggers`) — U3 scope,
documented in that file. `shield_self` / `apply_bleed` are *item* keys: they read `ItemValue` /
`ItemTarget`, which the enemy Def path never populates, so putting them on a unit JSON would be a
silent no-op. Every authored ability here therefore uses `requiem` or `deathburst` on a death
trigger. Unit identity otherwise comes from `behaviorKey` (6), `behaviorTags` (5), `casterSpell` (8),
stats, and role.

## 1. 22 new units in `Data/Units/` (40 → 62 files)
Three per archmage — a line body, a second line shape, and one Elite carrying the faction's signature
death trigger — plus `engineer_shop_frame` (the Workshop was the one faction with no anchor).
Stat chassis are the proven ones (bulwark 26/4, charge 14/3, pack 15/3, turret 16/0/2, wizard 12/5rng)
with line HP nudged to ~18 where a faction pool had no generics left to carry the weight.

| Archmage | Line | Line | Elite (ability) |
|---|---|---|---|
| Adept / wenna | `wenna_proctor` (bulwark) | `wenna_invigilator` (hunt_wounded) | `wenna_curriculum` — deathburst 2× Proctor |
| Arcanist / aurel | `aurel_annotator` (kite) | `aurel_marginalia` (scout) | `aurel_second_verse` (kite) — requiem +2 |
| Chronomancer / astrologer | `astrologer_sealkeeper` (bulwark) | `astrologer_read_ahead` (charge) | `astrologer_foregone` (caster, chrono) — deathburst 1× Keeper |
| Druid / hess | `hess_root_warden` (bulwark) | `hess_watching_pack` (pack) | `hess_old_growth` — deathburst 2× Pack |
| Elementalist / joren | `joren_fires_argument` (charge) | `joren_earths_argument` (bulwark) | `joren_storms_argument` (kite, spd 3) |
| Enchanter / namer | `namer_first_layer` | `namer_bound_servant` (pack) | `namer_seventh_layer` (bulwark) — requiem +2 |
| Tinker / engineer | `engineer_bench_turret` (immobile) + `engineer_shop_frame` (bulwark) | `engineer_half_finished` (charge) | `engineer_grand_turret` (immobile, rng 5) — deathburst 2× Bench Turret |

Notable shapes that did not exist before: an **Elite ranged kiter** (`aurel_second_verse`), an
**Elite caster** (`astrologer_foregone`), an **Elite immobile artillery piece** (`engineer_grand_turret`).

## 2. The 7 non-Necromancer `factionEncounters` rewritten
Group names and slot counts preserved (telemetry/save continuity); every generic displaced by faction
units plus the archmage's school-matched existing `caster_*`. Archmage pools now field **zero
generics**. Necromancer touched additively only (one extra ambush group, `last_call`), since it was
already fully authored. Each archmage gained a **second ambush group** now that the tier is live.

## 3. Region `skirmish` backfill — 15 regions
39 of 48 skirmish compositions rewritten. Every displaced generic replaced by a unit the region
**already fields in its other tiers** — no new thematic vocabulary, no new tuning surface.

## 4. Caster density
`Wizard` → the region's school-matched `caster_*` at a deterministic 1-in-2 cadence (1-in-3 in
`glacial_threshold` / `sunken_archive`, the two Arcanist regions: `caster_arclance_savant` at 11 dmg
is the only caster that out-damages `generic_wizard`'s 9, and both regions are already the hardest).
Every other caster is equal or softer than the generic wizard it replaces, so this pass is
net-neutral-to-easier on raw damage while adding eight distinct riders.

## 5. Ambush tier routed (the only code change)
`ExpeditionManager` patrol interception — the tier now says **who caught you**:

```
var patrolTier = _isWarfront ? EncounterTier.Siege
               : (arch != null ? EncounterTier.Ambush : EncounterTier.Skirmish);
```

An archmage's patrol was hunting you (Ambush — 3 enemies, Standard map, 15–25g / 3–5 splinters);
an unclaimed-wilds band merely blundered into you (Skirmish — 2 enemies, Sparse, 8–15g / 2–3).
This keeps **both** tiers alive rather than moving the corpse from Ambush to Skirmish. Explicit
`EncounterTier.Ambush` arms added to the four tier switches (`SplinterDropTable.Combat`,
`EncounterRouter.CalculateGoldRewardForTier`, both `DensityForTier`) — values identical to the
fallthrough they replace, so **no behavioural change** beyond the routing itself.

**Revert if this proves too hard:** change `EncounterTier.Ambush` back to `EncounterTier.Skirmish`
in that one ternary. Everything else stays valid.

## Verification (static — no in-engine run; no .NET SDK on the device)
Validator mirrors `UnitRegistry.AssertParityAndRoundTrip` plus pool rules. **0 failures:**
- every `behaviorKey` / `behaviorTag` / `role` / `casterSpell` legal; abilities ≤2, line units ≤1
- every ability key has an enemy handler; every trigger has a **wired enemy call site**
- every `deathburst` `unit` param resolves to a real unit id
- every pool token in every region + archmage file resolves (unit id or legacy alias)
- ≤1 Elite per group, no Elites in skirmish/ambush, no all-immobile group (would be unreachable)
- no duplicate group names; no pre-existing unit JSON modified (generic parity oracle intact)
- region diffs are **95 changed lines, all `archetype` values** — tabs preserved, no float reformat
- C# edits: brace/bracket balance unchanged, discard arm still last in every switch expression

### Difficulty drift (total group HP vs the generic group replaced)
Tolerance: skirmish ±12 HP absolute (2-slot groups swing wildly in %), Elite-bearing groups ±60%,
everything else ±25%. **One accepted outlier:** `Chronomancer/battle/keeper_warband` HP +27%
(44→56) but damage −30% (23→16) — net a wash, kept for composition variety.

### Coverage
| | skirmish | battle | siege | ambush |
|---|---|---|---|---|
| Region pools, before | 6% | 33% | 25% | 29% |
| Region pools, after | **90%** | **57%** | **57%** | **45%** |
| Archmage pools, before | 12% | 12% | 13% | 12% |
| Archmage pools, after | **100%** | **100%** | **100%** | **100%** |

(P that a drawn composition fields ≥1 non-generic unit.) Total pool slots 741 → 953; generic share
80% → 52%. **Every authored unit is now drawn by at least one pool** (previously the three
`conductor_*` were the only faction units in play and all 18 mechanic variants sat at 20% of slots).

Effective in-play estimate, Druid kingdom (`archmageFactionChance` 0.40):
- POI combat: 20% → **74%**
- patrol in claimed territory: 0% → **100%**
- patrol in the wilds: 6% → **90%**

## Still open (deliberately)
- **Bosses remain hardcoded generics.** `ExpeditionManager.BuildGuardianEncounter`, its `CampusScreen`
  twin, and `ResolutionEncounterBuilder.BuildOverthrowCombat` still use `"Brute"`/`"Wizard"` string
  arrays. That is Step 3 (phase transitions + authored boss units), not a data pass.
- **`EncounterPoolLoader.BuildFallback`** still emits pure generics — correct for a fallback.
- **No in-engine run.** Smoke test: open the Combat Debug Launcher (now lists 62 units) and field one
  of each Elite to confirm the deathburst/requiem lines fire; then one expedition per tier —
  specifically a patrol interception inside a claimed kingdom (should now read "Ambush (Surprise)"
  on the scout report with 3 enemies) and one in the wilds (Skirmish, 2).
- **Watch in playtest:** `namer_seventh_layer` and `aurel_second_verse` both carry stacking requiem;
  in a 4-slot siege that is up to +6 damage. `engineer_grand_turret` at range 5, immobile, 46 HP,
  3 armor is the most novel shape shipped and the most likely to need a nudge.
- The project's GitHub-synced copy of `EncounterPoolLoader.cs` in the RAG index is **stale**
  (pre-`UnitRegistry`). Worth re-syncing before anyone trusts the project index for combat code.
