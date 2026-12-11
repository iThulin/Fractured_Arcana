# Session Log — 2026-07-10 · Starter deck audit + implementation + reaction identity build

*Audited the LIVE working copy (device folder connection; June-22 GitHub clone confirmed badly stale). Full audit + redesign rationale: `claude/starter_deck_redesign_v1.md` (docx delivered in-session).*

## Findings (engine-verified)
- **Reactions:** only `onDeath`/`onAllyDeath` ever fired. No trigger-matching field on cards. No enemy cast spells. Chronomancer held 9/14 Reaction halves; 4 schools at 0.
- **Interaction floor:** Arcanist 10/10, Elementalist 10/9, Tinker 6/5, Necromancer 6/4, Enchanter 7/1, Druid 2/2, **Chronomancer 2/0**.
- **Consistency = prerequisite chains + plumbing**, not draw variance: companion random decks; contributed-card dilution; Adept unreachable.
- Pre-existing flagged: `nearest_memorial` targeter unregistered; card.schema.json drifted.
- ~~RulesManager.cs truncated~~ RETRACTED — mount READ truncation artifact.

## Phase 1 — data-only starter fixes (14 files)
NEW `chronomancer_split_second`; re-speeds (borrowed_time, glimpse [later reverted], Hinder, Drag, bramble_guard); misdirection/undertow parked (misdirection later reworked). Starters rewritten for Druid/Enchanter/Necromancer/Tinker/Elementalist; Arcanist unchanged.

## Phase 2 — Rewind crash (FIXED, verified)
LastResolvedItem assigned pre-loop → self-recursion → stack overflow. Moved post-loop + rewind-of-rewind guard. Hazard class noted in Replicate/Afterimage/TimeLord/Familiar (shared guard owed).

## Phase 3 — reactions/interrupts = core Chronomancer identity (RULED + IMPLEMENTED)
Respondable enemy strikes (StrikeTile→stack objects; dodge = vacate tile; RedirectEffect vs any strike; LastStrikeVictim rider). Time Bank (banking, mana-then-bank, full-bank free response) + one-Pass latch + auto-close + economy tightening + "time passes" tick. Ward of Hours, NEW stolen_moment, misdirection rework, starter v2. PT3–4 verified.

## Phase 4 — TWO-SPEED SYSTEM + "STUDIED / REFLEX" cutover + channel badge retired
Two speeds; reservation = opt-in; bank = persistent edge. Full vocabulary cutover (enum, loader legacy map, all JSONs, schema, C#, UI). Channel ⟳ badge off.

## Phase 5 — ADEPT REWORK (RULED + IMPLEMENTED; PT5–6 verified)
Commons pool ruling · +1 max mana · 2 school + 1 neutral drafts · Adept: no drafts, double splinters ("Academy stipend"). NEW adept_starter.
- **5b rate pass** (neutral = rate-fair, rider-less; Sidestep → true teleport dodge).
- **5c authoring push:** all 22 neutral cards, 110 tier entries, drilled-fundamentals philosophy, signature t4 forms; survey/arcane_sight duplicate resolved; zero unregistered keys.
- **5d PT6 (victory in 8 rounds, dodges + stipend verified) + move-Reflex sweep:** 15 caster-move halves → Studied across all 7 schools (`move_reflex_sweep.zip`); direct displacement (push/pull/teleport/spirit-advance) stays Reflex. Chainflex.Redeploy miswire flagged (generic move grant vs "move a construct" text). split_second reconstructed to 3c device state before shipping.
- **⚠ PT6: 173 cards loaded (expected 165)** — zip extraction likely created ~9 duplicate files in Data/Cards; duplicates double-register blueprints (doubled draft odds). USER CLEANUP OWED (user reports latest boot: 164). Also noted: AoE (Spread) centers on caster with no bad-drop feedback; enemy-turn dead air.

## Phase 6 — STONE GATE REWORK (elementalist; `stone_rework.zip`, 4 cards)
**Problem (user):** "Requires Stone tile" cards uncastable — Stone terrain removed from mapgen (stone becomes decorator props later).
**Grounding:** `CasterOnTerrain` + the requirements checker both match Stone terrain OR Earth IMBUEMENT — player-made stone (imbue_tile/imbue_path element "earth") satisfies every stone condition. The original tier design already ungated at t2 ("No stone required" + self-imbues) — the fix pulls that down to base.
**Ruling applied: stone is player-BUILT, never found.** Attack halves → base-castable with on-Stone bonus (the school's existing Frost-Lance conditional pattern); defense/utility halves → self-fueling (imbue as part of the cast):
- **boulder_hurl top:** gate dropped → "Deal 6, push 2 (coll 4); on Stone deal 9" (t1 7/10, t2 9/12 + push 3).
- **frost_lance bottom (Stone Wall):** gate dropped — the pillar IS the stone source; armor 4→3 (t1 5).
- **lava_flow bottom (Earth Anchor):** gate dropped → root + 6 armor + **imbue own tile with Stone** (t1 8; t2+ already imbued).
- **tectonic_shatter top:** gate dropped → "raise stone beneath the target, then shatter it" (imbue_tile then 7 dmg + rubble + push; t1 9).
- Unchanged by design: ember_bolt Stone Skin (conditional now reachable via player stone), boulder_hurl bottom Stone Barrier (pillar summon, ungated), tremor_step (the path-imbue generator), magma_surge Forge Strike (fire requirement fine — fire is self-made everywhere).
- Verification: zero "Requires Stone" gates or texts remain in elementalist pool (base or tiers).
- Stone economy loop now: Tremor Step / Earth Anchor / pillars CREATE stone → Stone Skin armor mode, Boulder Hurl +3, Frost Lance pillar synergies PAY OFF. Watch: rubble + decorator-prop stone interactions when props land.

## Phase 7 — DRUID PT7 fixes: ring self-poison + wildlife attack input (2026-07-12) — ✅ PT8 VERIFIED
**PT7 (Druid vs 3 debug Boars, win r8):** deck functional — Thornlash scaled 9/9/11, Mire roots landed, Wilding Riot summoned an allied Boar. Three reports: (a) summoned Boar had no attack input (click on enemy just switched/inspected); (b) growth stages hard to read (user owns — asset work); (c) "not sure poison did damage."
**Poison verdict: it worked.** Poison is MAX-HP decay ("poisoned (2 max HP/turn)"), not direct damage — invisible unless max drops below current. AND a real bug amplified the confusion: Spores' secondary application poisoned the CASTER and the allied Boar (user's max HP 20→10 in-fight).
**Root cause (a) — ring selector has no team filter:** `SelectRingTarget` collected every occupant at ring distance; the loader's ring registration parsed only radius/include_tiles.
**Fixes (device-applied, brace/tail verified):**
- `TargetSelectors.cs` SelectRingTarget: `EnemiesOnly` field + `PassesTeamFilter` (enemies_only rings collect enemy occupants only, never tiles). `JsonCardLoader.cs` ring registration parses `enemies_only`.
- Data: `enemies_only: true` on hostile rings — spores base + Enfeeble t2, hexweed Contagion t3, boulder_hurl splash t3/t5 (ring kept: donut excludes primary → no double-damage), tectonic_shatter push. **Shape correction:** all "within N" texts were mis-authored as rings (a r3 ring MISSES distance 1–2) → converted to `aoe` + enemies_only: spores Sporecloud/Rotbloom/Sap-the-Strong/Miasma/Atrophy, hexweed Plague. Status re-application on the primary is safe (`ApplyStatus` takes Math.Max). Tile rings (imbue_tile/summon) untouched by design.
**Root cause (b) — wildlife summons aren't martial:** click-to-attack fires only for `IsMartial`; summon seam never set it, nor AttackDamage (bestiary `Damage` ignored). Fix: wildlife block sets `IsMartial = true`, `AttackRange = 1`, `AttackDamage = beast.Damage`.
**PT8 (Druid, win r5):** Wolf hit 5 / Boar hit 6 (bestiary damage ✓); Spores retarget found exactly 1 legal target, zero self/ally poison ✓; poison chip decided the Ranger kill ✓. New observations: silent failed card drops; Wolf `pack` tag inert; enemy Wizard wasted channel 2×.
**Bridge note:** mount READ cache serves stale views of files the user changed host-side (adept_*, stone files show old sizes/truncated content — REAL files fine, game boots 164). Workaround: `device_commit_files` full-overwrite pushes (boulder_hurl, tectonic_shatter); in-place mount edits only where the mount view parses clean.

## Phase 8 — cast-failure feedback + withered-max-HP bar (2026-07-12, per PT8) — ✅ PT9 VERIFIED
**Cast failure feedback (CombatManager.cs):** new `CastFail(msg)` helper → action log ("✕ …") AND console (`[CastFail]`). All OnCardDroppedOnTile failure paths routed through it with card name + reason, including the previously-silent no-unit-on-tile and TryCast-false (mana) paths.
**Withered HP bar (user design):** `UnitStats.WitheredMaxHp` accumulates poison decay; `HealthBarRoot.SetHealth(..., withered)` keeps ORIGINAL max as full bar width, paints the withered span bruised-violet right-anchored (`ResizeBarRight`, lazily-duplicated `WitherFill` mesh, +0.005 z); detail text `12/14 (−6)`. Visible in compact mode. Cleanse keeps withered (permanent by design).
**PT9 (Druid, win r7):** `[CastFail]` lines all landed with reasons ("no line of sight to Soldier") — every ghost drop now explained; all four were LOS blocks. Withered bar in play (Wizard died at 0/10 from 12).

## Phase 8b — martial AP ruling + LOS blocker naming (2026-07-12, per PT9)
**User ruling: "move or fight, each is one AP; ranged pays 2."** Bear (1 AP) could NEVER attack under AttackMelee=2. → `MartialAPCosts.AttackMelee` 2→1; `AttackRanged` 3→2 (user: "move and shoot once, or move several times to flank"). Ranged double-shoot at 4+ AP RULED FAIR as a Training Grounds upgrade payoff — "ranged characters still do less damage than a wizard on average."
**LOS diagnosis (user: "felt I should have had line of sight"):** growth Thicket (stage ≥ 2) sets `BlocksLineOfSight = true` (`GrowthManager.RefreshGrowthFlags`) — the Druid's own spread walls off his own sightlines. Old Growth (stage 3) additionally blocks movement. Map rocks/crystals + tileset LOS props also block. PT9's four LOS failures were almost certainly own-thicket after Take Root's 12-tile spread.
**Fix shipped:** `HexGridManager.FirstLosBlocker(from,to)` (HasLineOfSight refactored on top); LOS cast-fail NAMES the blocker: "blocked by thicket growth at (6,1)" / rock / crystal.
**Pipeline:** LOS targeting-drag preview (dim blocked targets); design question: growth transparent to its OWNER vs sightline cost.

## Phase 8c — WILDLIFE IDENTITY PASS (2026-07-12, user rulings)
**User rulings:** Boar → 2 AP, higher movement, charge bonus for a running start; Wolf → pack buff wired; Bear → "hit hard OR be tough — choose"; Crows untouched.
**Engine (Unit.cs / CombatManager.cs / Bestiary.cs):**
- `Unit.HasAttackedThisTurn` + `Unit.TilesMovedThisTurn` (reset in StartTurn; TryMoveTo accumulates pathCost; ResolveMartialAttack sets the flag).
- `WildlifeDef.Ap` / `WildlifeDef.MoveRange` (0 = defaults: AP = speed, reach = 3) — decouples action count from reach.
- Summon seam copies bestiary tags into `Unit.BehaviorTags` and applies ap/moveRange overrides.
- **Pack (ResolveMartialAttack):** +1 damage per OTHER living pack-tagged ally on the same team. Log: "[Pack] … the pack hunts together."
- **Charge (ResolveMartialAttack):** attacker with `charge` tag that covered ≥2 tiles this turn hits for +3. Log: "[Charge] … slams in with momentum."
- **Bulwark (EndPlayerTurn, after shield zeroing):** bulwark-tagged unit that did NOT attack this turn gains +4 shield through the enemy turn. Moving doesn't break brace — attacking does.
**Data (bestiary.json):** Boar ap 2, moveRange 5 (spd 3 kept for SPD display/initiative); notes rewritten to "(WIRED)" for all three.
**Resulting profiles:** Wolf 2 AP — step+bite or double-bite, +1/packmate · Bear 1 AP — 7-dmg hit OR reposition-and-brace (+4 shield) · Boar 2 AP — 5-tile lunge + 9-dmg charge gore, or 6×2 stationary.
**Notes:** brace applies to PLAYER wildlife only (EndPlayerTurn loop) — enemy growth-spawned bears don't brace (enemy-turn hook if ever wanted). Crows `flock`/`flying`/`scout` tags still inert; Crows at 4 AP = up to 4 pecks (8) — watch. Wolf pack counts pack-TAGGED allies (generalizes beyond wolves by design).

## Infrastructure warning — device bridge
(1) Mount READ truncation ×2 (brace/tail scan protocol) — generalized: host-side file changes (user zip extractions) leave stale mount read views; verify via parse before any read-modify-write, else push via device_commit_files. (2) Bridge tools deregister on desktop self-updates — zip fallback. (3) Zip extraction can create duplicate card files (PT6 ⚠).

## Open / next
- **Playtest owed:** wildlife identity re-test (Bear brace line at turn end; Boar 5-tile charge for 9; Wolf pack bonus with 2+ pack animals); LOS blocker messages; Enchanter vs academy_patrol; Elementalist (stone loop + reserve-mana Reflex feel).
- **Design question (open):** growth transparency to owner vs sightline cost.
- **Design watch:** Crows flock/flying/scout tags inert (4 AP peck-storm); enemy channel AI wastes charges; poison decay permanence through cleanse; enemy wildlife don't brace.
- ENGINE: LOS targeting preview (dim blocked targets during drag); campus splinter card-acquisition screen; construct-displacement effect (Chainflex); companion random-deck one-liner; undertow plumbing; echo/replicate recursion guard; counterspell negate_action verification; enemy-turn dead-air polish; schema reconciliation.
- Design watch: neutral tier splinter pricing vs stipend; bank pacing; Adept 4-mana tempo; stone-economy pacing.
- Doc v1.1 delivered (Phases 3–6 folded in, §11–16 + playtest ledger).
