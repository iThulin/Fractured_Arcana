# Enemy Identity — U3 Spec v1

*Fractured Arcana · enemy ability catalog, intent-cycle system, chassis inheritance, roster collapse*
*Follows `archmage_unique_units_v1.2` §4–5 (behavior keys, ability framework) and `combat_ui_v2.1` §7a (the intent ruling). Written 2026-07-27 against the working tree at `D:\Development\Fractured Arcana`.*

---

## 1. The problem, measured

A census over `Data/Units/*.json` (62 files):

| measure | count |
|---|---|
| unit files | 62 (56 shippable, 6 `debug_*`) |
| distinct `(behaviorKey, behaviorTags, casterSpell)` combinations | **19** |
| …of which are `ranged_charge` differing only by `casterSpell` | **8** |
| distinct stat+behavior blocks | 31 |
| blocks shared by 2+ units | 11 |
| units with an empty `abilities[]` | **54 of 62** |

Worst collisions:

- `hold_until_near / bulwark / 26·1·4·1·4` — **8 units**: `astrologer_sealkeeper`, `basalt_sentinel`, `clockwork_bulwark`, `debug_bulwark_guardian`, `hess_root_warden`, `joren_earths_argument`, `manor_shieldsworn`, `wenna_proctor`.
- `melee_advance / charge / 14·3·0·1·5` — **5 units**.
- `melee_hunt_wounded / 16·3·0·1·5` — **5 units**.
- The three faction-signature Elites `wenna_curriculum` (50·1·2·1·9), `conductor_final_service` (55·1·2·1·9), `hess_old_growth` (52·1·3·1·8) are one unit — `melee_target_highest_hp` + `deathburst/onDeath ×2` — separated by ±5 HP.

### 1a. Root cause

Every one of the 62 units answers a single question: *how do I reach a player unit and subtract `AttackDamage` from its HP.* The six `behaviorKey`s vary only the **targeting heuristic** — nearest (`melee_advance`), highest HP (`melee_target_highest_hp`), lowest HP (`melee_hunt_wounded`), planted (`hold_until_near`), distance-holding (`ranged_kite`), two-turn (`ranged_charge`) — and the five `behaviorTags` vary only **which tile it prefers to stand on**.

Targeting heuristics are the weakest differentiation axis available, for two reasons:

1. **Invisible at decision time.** `mire_lurker` and `dire_wolf` both render `▲ 5`. The player learns the difference retroactively, after the wrong companion is dead.
2. **Identical counterplay.** Kill it, block it, or leave its range. Six keys, one answer.

Adding units built from this vocabulary makes the roster worse, not better: it dilutes. The 2026-07-27 pool pass took generic share from 80% → 52% and perceived variety did not move, because the vocabulary did not change.

### 1b. What differentiation actually requires (the Slay the Spire lesson, correctly stated)

StS enemies are not differentiated by how they approach you — there is no board. They differ on three axes:

| axis | StS example | this engine today |
|---|---|---|
| **A move set over time** — turn 3 differs from turn 1 | Lagavulin sleeps then wakes; The Guardian's Mode Shift; Cultist's Ritual | `Channel`→`Release` only. One unit type. |
| **A different player resource made scarce** | Gremlin Nob (Skills), Time Eater (card volume), Blue Slaver (Attacks), Sentries (draw pile) | **nothing.** 62 units, one verb: HP subtraction. |
| **A defensive shape demanding a specific kind of damage** | thorns / artifact / thin-and-many / one-fat-body | `MaxHealth` and flat `Armor`. Two knobs. |

**The uniqueness test for every unit specced below:** *name the card in the player's hand that is good against this unit and bad against the last one.* If the answer is "more damage," the unit is not unique.

---

## 2. What the engine already has (the seams this spec builds on)

None of this is speculative — every symbol below exists in the working tree.

| asset | location | what it unlocks |
|---|---|---|
| `IntentKind` enum (`Attack`, `RangedAttack`, `Channel`, `Release`, `Guard`, `Unknown`) | `CombatManager.EnemyIntents.cs:104` | the multi-turn script axis; `Channel`→`Release` is the working precedent |
| `_behaviorPlanners` — `Dictionary<string, Func<Unit, EnemyIntent>>` | `CombatManager.EnemyIntents.cs:219` | a new key = one dict entry + one handler method |
| `BuildTriggeredEffect` key→`IEffect` switch | `CombatManager.Triggers.cs:228` | a new ability = one `case` + one effect class |
| Trigger stack + priority windows (`_pendingTriggers`, `_priorityWindowOpen`, `OnPriorityPassPressed`) | `CombatManager.Triggers.cs:138–167` | enemy abilities are already first-class respondable objects (ruling R3) |
| `ApplyItemAuras()` | `CombatManager.Triggers.cs:303` | the recompute pattern for continuous (off-stack) effects |
| `EventBus.Emit("AbilityCast", StackItem)` | `RulesManager.cs:36`, emitted at cast | the school-punish hook — `StackItem` carries `Ability` and `SourceCard` |
| `GameState.EnemySpellCostIncrease` | `GameStateManager.cs` | **the mirror already exists.** A player-side tax is a sibling field, not a new system. |
| `GameState.NextSpellCostReduction` | `GameStateManager.cs:70`, consumed `RulesManager.cs:284` | proven cost-modification seam |
| `GameState.RedirectAllTurnsRemaining`, `RedirectEffect` mutating `StackItem.Targets` | `GameStateManager.cs`, `GameStack.PeekTop()` | the bodyguard/redirect precedent |
| `DeckManager.Hand` / `.DiscardCard()` / `.DrawCards()`; per-unit `UnitDeckData` | `Scripts/Cards/DeckManager.cs:41,137,172` | hand and draw-pile denial |
| `Unit.CurrentActionPoints` / `MaxActionPoints` / `Stats.BonusMoveRange` / `EffectiveMoveRange` | `Unit.cs:304,36,913` | AP and mobility denial |
| status catalog: `bleed burn poisoned rooted slowed stunned frozen exiled delayed dominated` | `ApplyStatus` call sites | rider vocabulary, already symmetric |
| `GameState.OnSummonRequested` + `DeathburstEffect` | | spawn machinery; `summon_cadence` reuses it wholesale |
| `UnitRegistry` legacy-alias resolution | `UnitRegistry.cs` | the precedent for §6's chassis inheritance |

**The architecture is at 10 and the content vocabulary is at 2.** Two ability keys (`requiem`, `deathburst`) are wired to a stack that was built to carry twenty.

---

## 3. Trigger call sites — what must be wired first

`archmage_unique_units_v1.2` §5 defines seven triggers. Only **two** have enemy-side call sites today, both in `QueueDeathTriggers` (`CombatManager.Triggers.cs:175`, called from `HandleUnitDeath` at `CombatManager.cs:2552`).

| trigger | enemy call site | status | mirror to copy |
|---|---|---|---|
| `onDeath` | `QueueDeathTriggers` | **wired** | — |
| `onAllyDeath` | `QueueDeathTriggers` | **wired** | — |
| `onSpawn` | tail of enemy spawn, after def fields applied (`CombatManager.cs:~4216`) | missing | `FireItemSpawnTriggers` (`Triggers.cs:~256`) |
| `onAttack` | after enemy `StrikeTile` resolves | missing | `QueueItemAttackTriggers` (`Triggers.cs:~283`) |
| `onStruck` | damage-application path (`Unit.MitigateCore`) → CombatManager callback | missing | new |
| `onTurnEnd` | tail of the unit's activation in `RunEnemyTurn` | missing | new |
| `everyNRounds` | head of the unit's activation; needs a round counter + per-unit `EveryNCounter` | missing | new |
| `aura` (state, **off-stack**) | `ApplyEnemyAuras()`, recomputed at round start and on any spawn/death | missing | `ApplyItemAuras` (`Triggers.cs:303`) |

**Hard rule, inherited from the R3 anti-click-fatigue ruling:** auras are *states, not events*. They never enter the stack and never open a priority window. Everything in §5 marked *aura* is recompute-only.

**Exit criterion for this phase (U3b):** a no-op `debug_echo` ability key that logs its trigger name, authored once per trigger onto a debug unit, fires exactly once at the correct moment in a full fight. Nothing else ships until that passes.

---

## 4. The intent-cycle system (highest leverage, lowest risk)

### 4a. What it is

Today `PlanIntent` dispatches `BehaviorKey` → one `Plan*()` → one intent, identically, forever. The intent cycle gives a unit an ordered list of intents it walks, with a visible position.

Schema addition to `UnitDefinition`:

```csharp
/// <summary>Ordered intent script (U3). Each entry names a PLANNER, overriding
/// BehaviorKey for that activation. Empty = the unit always plans from
/// BehaviorKey (every pre-U3 JSON). Additive: absent field deserializes empty.</summary>
public List<string> IntentCycle = new();

/// <summary>False = the cycle runs once and then falls through to BehaviorKey
/// forever (openings). True = it loops (rotations). Default true.</summary>
public bool CycleLoops = true;
```

`Unit` gains `public int IntentCycleIndex = 0;`.

`PlanIntent` (`EnemyIntents.cs:222`) gains one branch ahead of the existing map lookup:

```csharp
string key = enemy.IntentCycle.Count > 0
           ? enemy.IntentCycle[enemy.IntentCycleIndex % enemy.IntentCycle.Count]
           : enemy.BehaviorKey;
```

The index advances at the tail of the unit's execution — the same place `wizard_charging` is cleared — so a stunned or postponed unit does not skip a beat of its script. `CycleLoops == false` clamps the index at `Count` and falls through to `BehaviorKey`.

### 4b. Why this does not violate the §7a intent ruling

`combat_ui_v2.1` §7a rules out exact-move intent preview (the Into the Breach model), on the grounds that behavior keys and tags *are* the intent system and the UI states rules, never the solved turn. The cycle is not a violation — **it is the strongest possible version of that position.** A cycle is a rule, publicly stated, and the player reads it as `2/3 · RITUAL next`. No AI simulation, no drift surface, no lockstep maintenance burden. It is the mechanism §7a said it already had, actually built.

The `mimic` key specced in `archmage_unique_units_v1.2` §4 ("rotates through a fixed key sequence; the rotation is data, not code") is this system, scoped to one unit. Generalize it rather than special-casing Aldric's elite.

Per that doc's own mimic note, the display telegraphs **one step ahead**: current intent plus the next cycle entry's glyph. Anything less and the cycle is invisible, which by §1a makes it worthless.

### 4c. New `IntentKind` members

| kind | glyph | meaning |
|---|---|---|
| `Summon` | `●` | spawns units at the end of this activation, count and id telegraphed |
| `Ritual` | `✧` | buffs allies; deals no damage; the "kill me first" telegraph |
| `Shift` | `◆`* | changes its own profile (mode shift), no attack this turn |

\* `Guard` already uses `◆`. The `IntentGlyph` comment in `EnemyIntents.cs` warns the `Label3D` font is only known to cover `✦ ✧ ● ◆ ▲ ►` — pick `Shift`'s glyph from that set or extend the font first. Do not ship a tofu box.

`Displace` (push/pull without damage) is specced but **not scheduled** — see §9 open decisions.

---

## 5. Ability key catalog — U3

Eighteen keys total: the 2 wired today plus 16 new. This is the "about twenty keys" the v1.2 doc anticipated. Nothing here is speculative content — every key belongs to a unit in the §7 roster, per the standing rule that no ability ships without a unit that uses it.

Params are `Dictionary<string,string>` per `UnitAbilityDef`; ints read via `GetIntParam`.

### 5a. Axis A — resource denial (attacks the player's systems)

These are the highest-value and highest-risk keys. **Elite-gate all of them.** In a game whose round-to-round variance already lives in the card draw, taxing the draw as well can read as unfair rather than difficult.

| key | trigger | params | effect | notes / hook |
|---|---|---|---|---|
| `tithe_aura` | aura | `amount` | player spells cost +N mana while this unit lives | needs `GameState.PlayerSpellCostIncrease`, the exact sibling of the existing `EnemySpellCostIncrease`. Applied in `RulesManager` alongside `NextSpellCostReduction`. |
| `redact` | onAttack | `count` | the struck unit discards N random cards from its hand | `DeckManager.DiscardCard`. Per-unit decks (`UnitDeckData`) make this naturally targeted. |
| `school_grudge` | aura (subscribes `AbilityCast`) | `school`, `amount` | permanently +N `AttackDamage` each time the player casts a card of that school | the Gremlin Nob. `StackItem.SourceCard` carries the school. **Read `CardHalf.School`, not `Card.School`** — `CardRuntime.cs:135` notes a half may belong to a different school than its parent, and the half is what was actually cast. Composes with attunement: it makes one school actively bad for one fight. |
| `action_tax` | aura | `radius`, `amount` | player units within R start their turn with `MaxActionPoints − N` | applied at `Unit.StartTurn` (`Unit.cs:415`). Spatial — the player can answer it by standing elsewhere, which is the point. |
| `binding_geas` | aura | `amount` | a player unit that moves ≥1 tile takes N damage on arrival | hook: successful `Unit.TryMoveTo` (`Unit.cs:521`) → CombatManager notification. Inverts the player's own `geas` card. Answers repositioning-heavy decks. |
| `overdraw_ward` | onTurnEnd | `n` | if the player played ≥N cards this round, this unit activates twice next round | Time Eater. Needs a cards-played-this-round counter; `GameState` already carries siblings (`EnemiesKilledThisTurn`, `ActionsNegatedThisTurn`) reset in `StartPlayerTurn`. |

### 5b. Axis B — defensive shape (demands a different kind of damage)

Lowest risk in the catalog: entirely self-contained, no player-resource access, no new state outside `Unit`. **Ship these first.**

| key | trigger | params | effect | notes / hook |
|---|---|---|---|---|
| `chitin` | aura | `amount` | every incoming damage *instance* is reduced by N (floor 0) | `Unit.MitigateCore`. Kills chip damage; rewards burst. This is what makes a bulwark a *wall* instead of 4 more HP. |
| `retaliate` | onStruck | `amount` | if the damage source was adjacent, deal N back to it | the unit ranged decks exist to answer. |
| `regrowth` | onTurnEnd | `threshold` | heals to full unless it took ≥N damage this round | forces focus fire; punishes spreading damage across the board. |
| `veil` | aura | — | immune to damage from sources more than 1 tile away | the inverse of `retaliate`: forces martials forward into the melee threat. Use sparingly — one unit, maybe two. |
| `mode_shift` | onStruck | `threshold`, `profile` | once cumulative combat damage ≥ N, adopt the stat block / `behaviorKey` / tags of the unit id in `profile` | The Guardian. **Takes effect on the NEXT activation, not mid-turn** — telegraph honesty (§7a P2). The `Shift` intent is what the player sees coming. |
| `unstable` | aura | `hazard` | cannot be reduced below 1 HP by damage; dies only to displacement into the named hazard | **specced, not scheduled.** See §9. |

### 5c. Axis C — composition (units that make other units matter)

`pack` (+1 damage while adjacent to a pack ally) is currently the only inter-unit synergy in the game. These make groups multiplicative rather than additive.

| key | trigger | params | effect | notes / hook |
|---|---|---|---|---|
| `bodyguard` | aura | `radius` | damage aimed at an ally within R is redirected to this unit while it lives | `RedirectEffect` already mutates `StackItem.Targets` on `GameStack.PeekTop()`; `RedirectAllTurnsRemaining` is the state precedent. Creates a genuine target-ordering puzzle. |
| `ritual` | onTurnEnd | `amount` | all living allies gain +N `AttackDamage`, cumulative | Cultist. The `Ritual` intent makes kill priority a real decision instead of "hit the nearest thing." **Needs a cap** — see §9. |
| `summon_cadence` | everyNRounds | `n`, `count`, `unit` | spawns `count` × `unit` every N rounds | `deathburst` with a clock. Reuses `OnSummonRequested` and the `DeathburstEffect` spawn path verbatim. The build-up is visible, which `deathburst` never is. |
| `field_repair` | everyNRounds | `n`, `amount` | grants `amount` armor to the most-wounded living ally | generalizes `ApplyCasterRider`'s `forge` branch (`EnemyIntents.cs:~1302`) and its `MostWoundedAlly` helper out of the caster path and into the key catalog. |
| `requiem` | onAllyDeath | `amount` | **exists.** carrier gains +N damage per ally death | keep unchanged |
| `deathburst` | onDeath | `count`, `unit` | **exists.** spawns on death | keep unchanged — this is the correct Necromancer verb and should stay theirs |

### 5d. Authoring rule

Per `combat_ui_v2.1` §7b, plain-language strings live in a `UIContent` static keyed by `BehaviorKey`/`AbilityKey`. **A key without its string is not done.** Authoring a key means authoring: the handler, the `IntelDescription` template, the roster-row state widget, and the log line. Legibility is not a later phase — by §1a, a mechanic the player cannot read at decision time contributes zero identity. It is an exit criterion on every phase below, not a phase of its own.

---

## 6. Chassis inheritance — collapse the tuning surface without touching the pools

The roster should be ~20 mechanically distinct units. It currently claims 56. But deleting units breaks 953 pool slots across 15 region files and 8 archmage files, and throws away the free identity that names and tints already provide.

**The fix is not deletion. Separate flavor from mechanics.**

Add one field to `UnitDefinition`:

```csharp
/// <summary>Optional id of another UnitDefinition to inherit from. UnitRegistry
/// resolves at load: start from the chassis, overlay only the fields present in
/// this JSON. One level deep — a chassis may not itself have a chassis.</summary>
public string Chassis = "";
```

Then `manor_shieldsworn` becomes:

```json
{
  "id": "manor_shieldsworn",
  "chassis": "clockwork_bulwark",
  "threatLabel": "Shieldsworn",
  "factionId": "namer",
  "intelDescription": "The manor's own, and they will not be moved.",
  "colorR": 0.35, "colorG": 0.30, "colorB": 0.55
}
```

Consequences:

- Every pool reference keeps working. Zero data migration. Zero diff in the 15 region files.
- The player keeps 56 names, tints, and intel lines — flavor is cheap and should be lavish.
- The designer tunes **20 stat blocks**, not 56. Buffing bulwarks is one file.
- The census metric that matters (`distinct chassis`) becomes visible and enforceable. Add it to `UnitRegistry.AssertParityAndRoundTrip`: **warn when a non-chassis unit duplicates another's full stat+behavior block.** That check would have caught all eight bulwarks the day they were authored.

The 8 `caster_*` units collapse to one chassis + a `casterSpell` override each — which is what they already are.

---

## 7. Target roster — 20 chassis

Each entry names the verb that makes it different and the counterplay it demands. Existing ids retained wherever the shape is already right; everything else becomes a `chassis` reference to one of these.

### 7a. Line (12)

| chassis | key / tags | stats (HP·SPD·ARM·RNG·DMG) | ability | the verb |
|---|---|---|---|---|
| `generic_soldier` | `melee_advance` | 20·2·0·1·5 | — | the control. Never change it. |
| `generic_ranger` | `ranged_kite` | 15·2·0·3·4 | — | pressure from distance |
| `generic_wizard` | `ranged_charge` | 12·1·0·5·9 | — | teaches Channel→Release |
| `dire_wolf` | `melee_advance`+`pack` | 15·3·0·1·4 | — | punishes letting them cluster |
| `crag_ambusher` | `melee_advance`+`scout` | 12·3·0·1·4 | — | punishes exposed flanks |
| `mire_lurker` | `melee_hunt_wounded` | 16·3·0·1·5 | — | punishes leaving a companion wounded |
| `bolt_sentry` | `ranged_kite`+`immobile` | 16·0·2·4·5 | — | area denial |
| `clockwork_bulwark` | `hold_until_near`+`bulwark` | 26·1·4·1·4 | `chitin 2` | **chip damage fails.** Burst or go around. |
| `thornback` | `hold_until_near` | 22·1·2·1·4 | `retaliate 3` | **melee costs you.** The ranged-deck fight. |
| `censor` | `ranged_kite` | 16·2·0·3·4 | `redact 1` | **your hand shrinks.** Play it or lose it. |
| `tithe_warden` | `ranged_kite`+`immobile` | 20·0·2·3·3 | `tithe_aura 1` | **your curve breaks.** Kill-first, and it's the hardest to reach. |
| `harrier` | `melee_advance`+`charge` | 14·3·0·1·4 | `binding_geas 3` | **repositioning costs HP.** Stand and fight. |

### 7b. Elite (8) — one per archmage, each a *fight* rather than a stat block

| chassis | archmage | key / tags | stats | ability | the fight |
|---|---|---|---|---|---|
| `wenna_curriculum` | Adept | `melee_target_highest_hp`; cycle `[attack, attack, ritual]` | 50·1·2·1·9 | `school_grudge{school:adept, amount:2}` + `ritual 1` | casting Adept feeds it. Your own school turns on you. |
| `hess_old_growth` | Druid | `hold_until_near`+`immobile`; → awake profile | 52·1·5·1·8 | `mode_shift{threshold:26, profile:hess_old_growth_awake}` | rooted fortress until you break it, then the fastest thing on the board. Lagavulin/Guardian. |
| `engineer_grand_turret` | Tinker | `ranged_kite`+`immobile` | 46·0·3·5·7 | `summon_cadence{n:3, count:1, unit:engineer_bench_turret}` | a visible clock. Race it or eat a gun line. (Replaces its `deathburst` — a posthumous surprise the player never sees coming.) |
| `namer_seventh_layer` | Enchanter | `hold_until_near`+`bulwark` | 48·1·4·1·8 | `bodyguard{radius:1}` + `requiem 2` | you cannot shoot past it. Target-ordering puzzle. |
| `conductor_final_service` | Necromancer | `melee_target_highest_hp` | 55·1·2·1·9 | `deathburst{count:2}` + `ritual 1` | escalates while alive, worsens when killed. The correct Necromancer shape — keep it. |
| `astrologer_foregone` | Chronomancer | `ranged_charge`, `casterSpell: chrono` | 34·1·1·5·8 | `overdraw_ward{n:4}` | play four cards and it acts twice. Punishes the burst turn. Time Eater. |
| `joren_storms_argument` | Elementalist | `ranged_kite` | 30·3·0·4·6 | `chitin 4` | small hits do nothing. Its own school's lesson, aimed at you. |
| `aurel_second_verse` | Arcanist | `ranged_kite` | 34·2·1·4·7 | `regrowth{threshold:20}` | 20 damage in one round or it undoes your work. Forces focus fire. |

`hess_old_growth_awake` is a `Role: "summon"`-style profile definition (never pooled directly): `melee_advance` + `charge`, 3 SPD, 0 ARM, 10 DMG. It exists only as a `mode_shift` target.

### 7c. What this buys

Twelve line units with **eight distinct counterplays** instead of six targeting heuristics. Eight Elites where no two are answered the same way — versus today's three-brutes-with-deathburst. The player's deck is wrong for a different reason in each Elite fight, which is the thing you were pointing at with "different path to victory."

---

## 8. Build phases

| phase | contents | exit criteria |
|---|---|---|
| **U3a** | Intent cycle: `IntentCycle`/`CycleLoops` on `UnitDefinition`, `IntentCycleIndex` on `Unit`, the `PlanIntent` branch, `Summon`/`Ritual`/`Shift` intent kinds + glyphs, one-step-ahead marker display. | A debug unit with cycle `[guard, attack, attack]` visibly does something different on rounds 1/2/3, and the marker shows the next entry. No regression: every unit with an empty cycle plans identically to today (round-trip parity assertion). |
| **U3b** | Trigger call sites: `onSpawn`, `onAttack`, `onStruck`, `onTurnEnd`, `everyNRounds` (+ per-unit counter), `ApplyEnemyAuras()`. | A `debug_echo` key authored once per trigger fires exactly once at the correct moment across a full fight. Auras confirmed off-stack (zero priority windows opened). |
| **U3c** | Axis B keys: `chitin`, `retaliate`, `regrowth`, `veil`, `mode_shift`. | Each has a debug unit in the Combat Debug Launcher. `mode_shift` provably takes effect on the *next* activation. `UIContent` strings + roster widgets shipped with each key. |
| **U3d** | Axis C keys: `bodyguard`, `ritual`, `summon_cadence`, `field_repair`. `ApplyCasterRider`'s `forge` branch refactored onto `field_repair`. | `bodyguard` redirect verified against the existing `RedirectEffect` path. `ritual` cap ruled and enforced. |
| **U3e** | Axis A keys: `tithe_aura`, `redact`, `school_grudge`, `action_tax`, `binding_geas`, `overdraw_ward`. `GameState.PlayerSpellCostIncrease` added. | Elite-gated in all pool authoring. Validator rejects an Axis A key on a `line` unit. |
| **U3f** | `Chassis` field + `UnitRegistry` resolution; the 56 units re-authored as chassis references; duplicate-stat-block warning added to `AssertParityAndRoundTrip`. | Every pool token still resolves. Zero diff in the 15 region JSONs. Distinct-chassis count == 20. |

U3a and U3b are prerequisites for everything. U3c is the cheapest real payoff and should not wait behind U3e.

---

## 9. Open decisions

1. **`tithe_aura` targeting.** `GameState.Mana` is a `Dictionary<Entity,int>` where `PlayerA` covers the whole party, while `Unit.Stats.Mana` is per-unit (`Unit.cs:31–32`, `StartMaxMana = 3`). Does the tax hit the entity pool or every unit's pool? Per-unit is thematically right and numerically brutal at 3 max mana. **Recommendation: entity-level, +1, Elite-only.** Needs a ruling before U3e.
2. **`ritual` cap.** Uncapped, a 6-round fight against `conductor_final_service` ends at +6 damage on every enemy. Combined with `requiem` stacking (already flagged in the 2026-07-27 log: `namer_seventh_layer` + `aurel_second_verse` in one siege is up to +6) this compounds badly. **Recommendation: cap at +3, and make the cap visible on the roster row.**
3. **`unstable`.** Displacement-only kills are the strongest possible expression of the Enchanter's identity (push/pull is built: `compel`, `charm_drift`, glyphs), but a map generated without a hazard makes the unit unkillable. Requires either a guaranteed-hazard contract from `HexGridManager.Generation` or a fallback ("dies normally if no hazard exists on the map"). **Specced, deliberately unscheduled.**
4. **`mode_shift` timing.** Recommendation above is next-activation for telegraph honesty. The alternative — immediate — is more dramatic and violates §7a P2. **Recommendation: next activation.**
5. **Difficulty scaling.** `DifficultyMult` multiplies `MaxHealth` only (v1.2 §6 step 5). Abilities do not scale, so an Elite's identity gets relatively *weaker* in high-mult regions. Probably correct — identity should not scale — but it should be an explicit decision rather than an accident.
6. **`Displace` intent kind.** Push/pull as an enemy verb would be excellent (it interacts with glyphs, hazards, and the Enchanter's whole kit) but every displacement effect currently lives on the player side. Not scoped here.

---

## 10. Risks

- **Click fatigue.** Ruling R3 puts every triggered ability on the stack with a priority window. Eighteen keys × frequent triggers is a lot of windows. The anti-click-fatigue auto-pass rule (`archmage_unique_units_v1.2` §5) is load-bearing, and the aura/state separation in §3 is what keeps it survivable. If a fight ever costs a click the player cannot act on, the rule has been broken somewhere.
- **Compounding.** `ritual` + `requiem` + `summon_cadence` in one siege group is an exponential. The encounter validator should reject more than one escalating ability per group, alongside its existing ≤1-Elite rule.
- **Resource denial reading as unfair.** Axis A attacks the same resource the card draw already randomizes. Elite-gating is the mitigation; if it still feels bad in playtest, cut `redact` first — hand denial is the least counterable of the six.
- **No in-engine verification.** No .NET SDK on the device; the last three sessions were static-only. `mode_shift` (mutating a live `Unit`'s behavior key mid-combat) and `bodyguard` (mutating `StackItem.Targets` from an aura rather than an effect) are the two most likely to break in ways static checks cannot see. Both need a real playthrough before anything downstream builds on them.

---

## 11. Confidence

- **High** — the census numbers in §1, the seam inventory in §2, and the trigger-wiring gap in §3. All read directly from the working tree.
- **High** — that the six-keys-one-verb collapse is the root cause, and that the intent cycle is the cheapest correct lever given the working `Channel`→`Release` precedent.
- **High** — that §6 chassis inheritance is strictly better than deleting units.
- **Moderate** — the specific ability keys in §5. They are shaped to real hooks, but none are tuned, and every number in §7 is a starting point rather than a value.
- **Low** — how any of this *feels*. Nobody has played the game since the U-phase changes landed. Treat §7's stat blocks as hypotheses.
