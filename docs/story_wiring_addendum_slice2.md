# Story wiring, slice 2 as built (C4, the prologue director)

**What this is:** the as-built record for the second engine slice: C4, the intro director of `docs/prologue_script_v1.md` §7. It runs Commencement for a new save, replaces slice 1's stopgap (the B-1 recap) for new saves, and adds the engine hooks the prologue's fights need. It records where the code departs from the spec and the rulings made while building. Slice 1 is `docs/story_wiring_addendum_slice1.md`. C6 (the Convergence director) is slice 3.

**Status:** written to the PC's working tree on 2026-10-23, on top of slice 1. Both slices are uncommitted, on `05114b0`. The asserts (C4 item 9) went in a few minutes after the rest, before any build had started. Builds clean (0 errors; the 5 warnings predate this slice), and the built DLL carries the new code. Not yet played.

## Files

- **New (4):**
  - `Scripts/Systems/Prologue/PrologueDirector.cs`: the director. Steps, panels, tokens, skips, the profile file, fight launch and return, and the asserts. About 1,060 lines.
  - `Scripts/Systems/Prologue/PrologueScreen.cs`: the examination hall, the scene a new save opens in. It hosts P1 to P4 and decides nothing itself.
  - `Scripts/Systems/Combat/Core/CombatManager.Scripted.cs`: engine hooks a, b and d, the wizard's end-of-fight health, and the switch that keeps a scripted fight from paying out.
  - `Scenes/Prologue/PrologueScene.tscn`: a full-rect Control carrying `PrologueScreen`.
- **Changed (29):**
  - Raise sites (§4.3 keys): `ArcanistEffects`, `ChronomancerEffects`, `Effect`, `NecromancerEffects`, `ArcaneAttunement`, `CombatManager.Constructs`, `CombatManager.Triggers`, `ConduitLinkSystem`, `Unit`, `GlyphManager`, `GrowthManager`, `MemorialManager`.
  - Combat: `CombatManager`, `CombatManager.EnemyIntents`, `CombatManager.Objectives`, `CombatManager.TimeSight`, `UnitRegistry`.
  - Flow: `SaveManager`, `NewGameScreen`, `StrategicView`, `CampusScreen`, `ExpeditionManager`, `EncounterRouter`, `NarrativeEncounterPanel`, `ChronicleScheduler`.
  - Session and UI: `PlayerSession`, `RegisterManager`, `HudManager`, `CampusGuildPanel` (the Assert Prologue button).

## Save state

- **No new save fields or structs.** The director keeps its place in Eternal meta flags, beside the panels' own:
  - `prologue_begun`: written by `SaveManager.NewGame`. A save without it predates the prologue.
  - `prologue_part_one_done`: set by any of part one's three verdicts.
  - `prologue_result_part_one_<clean|win|floor>`, `prologue_result_practical_<pass|time|floor>`, `prologue_result_sundering`: each fight's result, written when the fight returns.
  - `prologue_anchorhold_seen`; `prologue_profile_noted`.
- **Session state (not saved):**
  - `PlayerSession`: `ScriptedDeck`, `ScriptedInnate`, `ScriptedSchool`, `ScriptedWizardOnly`.
  - `EncounterRouter`: `FallenEnemyUnitIds`, `EndOnUnitFall`, `SuppressRewards`, `ScriptedFightId`, `ScriptedReturnTitle`, `LastWizardHealth`, `LastWizardMaxHealth`.
  - `RegisterManager.PrologueMode`: added in slice 1, set from now on.
- **Profile file:** `user://prologue_completed.txt`, one practical fight id per line, never in the save. It is written once per save, when its prologue completes.

## How a new save runs

1. **New game:** `SaveManager.NewGame` writes `prologue_begun`, and `NewGameScreen` opens the hall instead of the strategic map.
2. **The hall boots like the strategic view:**
   - It seeds the save and calls `EnsureCycleWorld`, which pins the co-conspirator the Commencement panels name (C3).
   - It syncs the session's school to the save.
   - Then it asks the director for the next step. A fight that just came back gives its verdict; otherwise the flags say where the save stands.
3. **P1 to P4 in the hall:**
   - the intention;
   - the skip dialogs;
   - the rules (or part one waived), the duel and part one's verdict;
   - the apparatus, the brief, the practical and its verdict;
   - Commencement, the Wards, the Sundering and the Last Clause;
   - the Long Second and the Margin.
4. **Each fight goes out through the campus round trip and back to the hall,** whatever the outcome. There is no reward screen; the return comes 2 seconds after the fight ends.
5. **Out to the city.** After the Margin (or the recap), the hall saves and notes the profile. It then opens the strategic view in the home city ("The Anchorhold"; "The Gate" after the recap).
6. **P5:** at the first quiet moment in the home city, the Anchorhold, then the Door. The Door's choice sets `prologue_complete`. `ChronicleScheduler.DrainIfQuiet` asks the director first, so the drain order is now: P5, the B-1 bridge, the queue, and then the rest as in slice 1.
7. **P6:** on the first castle sortie with `prologue_complete` set, Legible. Its choice sets `chronicle_first_sortie` and fires `strategic.first_sortie`.
8. **Resume:**
   - StrategicView sends a save still in the hall (begun, Register not taken, prologue not complete) back to the hall.
   - Every step resumes from the flags. A fight resumes at the panel that launches it, and a fight that returned resumes at its verdict.
9. **Saves from before the prologue** have no `prologue_begun`. They keep slice 1's bridge, the full skip's recap, as ruled. Legible follows on their first castle sortie.

**The skips** are system dialogs, outside the fiction:
- The full skip is offered when this save's practical is listed in the profile file. Confirming shows the recap.
- The part-one skip is offered when any practical is listed. Confirming shows the waived rules and goes on to the apparatus.
- Dismissing a dialog plays the prologue.

**The Register (§4.1):**
- `PrologueMode` is "trial" for every panel and fight up to the Sundering.
- It is "sundering" for the Sundering fight and for the Last Clause, which is the conferral the Register is writing.
- It is empty from the Long Second on.
- In the trial, a key fires its `trial.` minute or drops without a warning. In the Sundering, every key drops. Showing a trial minute also marks its generic bark seen (P-4).
- The chronicle stays silent while the mode is set (slice 1's gate), which also keeps beat I-2 (Borrowed Words) out of the Sundering, as §7's C1 note asks.

## Engine hooks (C4 item 6)

- **(a) Scripted deck.**
  - In `InitializeUnitDecks`, the wizard with a scripted deck gets one card per id, with each innate id flagged on one matching instance.
  - There are no companion cards and no staff card.
  - `UnitDeckData.Initialize` surfaces the innate cards, so the opening hand is exactly the five.
- **(b) `MatchDeckAttunement`** replaces `MatchDebugAttunement`.
  - The school is the scripted one, or the debug deck's majority.
  - The Adept's +1 mana moves with the switch: off when leaving Adept, on when joining it.
  - This also fixes the same bug for debug decks.
- **(c) `inert`:**
  - its planner returns null, so the unit never acts;
  - Time Sight reads "does nothing";
  - `UnitRegistry` accepts the key.
- **(d) The fight that ends when one unit falls.**
  - Every enemy that dies (map objects excluded) is listed on the router by `DefinitionId`.
  - When the fallen unit is `EndOnUnitFall`, the objective latch is set, and `CheckCombatEnd` declares it after the trigger stack settles.
  - The list is cleared at launch and in `InitObjectiveState`.
- **(e) `PrologueMode`** in `FireInternal`, with `MarkGenericSeen` at both show sites.
- **(f) `ward`:** `UnitRegistry`'s role check accepts it, which fixes `anchor_moment` and `provost_wenna` in Assert Units.
- **(g) The 16 raise sites, all outside `CombatSim`:**

| Key | Site |
|---|---|
| `ench.first_glyph` | `GlyphManager`, player-owned glyphs |
| `necro.first_memorial` | `MemorialManager`, both overloads |
| `necro.first_spirit` | `NecromancerEffects`, the three spirit summons, player side |
| `druid.first_wildlife`, `druid.first_root` | `GrowthManager.RequestWildlife` and `ApplyRoot`, which the growth tick and the cards' summon and root both reach |
| `tinker.first_construct`, `tinker.construct_fires` | `CombatManager.Constructs`: player constructs; the attack branch of the construct phase |
| `tinker.first_link` | `ConduitLinkSystem.CreatePair`, player team |
| `arc.first_charge` | `ArcaneAttunement.Add`, when the amount banked is positive |
| `arc.next_spell` | `ArcanistEffects`, the queue-next-spell modifier |
| `chrono.first_schedule` | `ChronomancerEffects`, the schedule effect |
| `enemy.regrowth`, `enemy.regrowth_denied` | `RegrowthEffect`, its heal and too-deep branches |
| `enemy.chitin`, `enemy.bodyguard` | `Unit.ApplyDamage`: after mitigation, on an enemy with chitin; the bodyguard branch, for enemies |
| `adept.first_negate` | `NegateActionEffect` |

**Also in the fight path:**
- The router zeroes a scripted fight's rewards, skips the reward screen and returns to the host.
- `CombatManager` keeps no honored dead and counts no cast mastery in a scripted fight.
- `GetActiveParty` is empty when the fight is wizard-only.
- The Marginalia kill tally is dropped on return (P-1).
- The wizard's health at the end of the fight is recorded at both tails, for the duel's clean verdict.

## Where the code departs from the spec

1. **The fight file is read through its own shape** (`PrologueEncounterData`), with `Enum.TryParse` for the tier, rather than straight into `EncounterDefinition` with `JsonStringEnumConverter`. The result is the same. An unknown tier reads as Skirmish.
2. **A declined full skip is followed by the part-one skip.** The spec offers part one only when this practical is not listed.
3. **An empty `resultText` with no outcomes closes the panel everywhere,** in `NarrativeEncounterPanel` itself, not only in the director. Only story panels author one, so no existing panel changes.
4. **on_combat_end moved to `EncounterRouter.OnCombatFinished`.** It now covers every routed fight: the expedition's, campus Overthrow, the strategic map's, portals and the Convergence. This is ruling 1, made broader. The slice 1 raise in `RestoreFromCombat` is gone, so nothing fires twice. Debug fights never reach the router.
5. **The clean verdict is "won at full health",** as §3.1 says, read from the wizard's health when the fight ends (see Rulings needed).
6. **The director keeps result flags.** A verdict panel sets its flags only when answered, so without them a quit between a fight and its verdict would replay the fight.
7. **P5 shows at the first quiet moment in the home city,** not on arrival. It waits behind the first-steps help card and anything else on screen.
8. **P6 plays only on castle runs.**
9. **The asserts check without side effects** (below).
   - The Register's modes are checked through the pure function `FireInternal` now calls, rather than by firing `combat.basics.hand`. Firing it for real would show a slip and mark the player's own onboarding seen, for good.
   - The profile file is checked on a scratch file. Writing `user://prologue_completed.txt` itself would list a practical nobody played, and offer its skip.

## Rulings made under delegation

- **on_combat_end in the router** (deviation 4). One site cannot double-fire or miss a host. It also covers hosts slice 1 missed.
- **The part-one skip after a declined full skip** (deviation 2). Otherwise a player who wants to replay the practical, but not the duel, cannot skip the duel. It costs one click.
- **P5 after the first-steps card** (deviation 7). The scheduler's quiet-moment rule is the one place that guarantees nothing overlaps.
- **P6 on castle runs only** (deviation 8). The crossing in Legible is the bastion leaving the Anchorhold. A field party's march is a different crossing, and A1 has not settled who carries the wizard.
- **Legible after the recap, on old saves too.** The recap sets `prologue_complete`, and §2 says P6 still plays after the full skip.
- **Result flags for resume** (deviation 6).
- **Empty result text closes globally** (deviation 3).
- **The HUD bar is hidden in the hall and while `PrologueMode` is set.** Gold has no meaning there. The bar's Return to Campus button would also let the player leave mid-prologue, before the Register is taken.
- **P-1 extends to honored dead, cast mastery and Marginalia.** They are rewards by another name, and without this the Sundering's dead would join the honored dead roll.
- **The recap writes `prologue_practical_<school>`** (wiring doc, found item 4), for a new save only, so `{practical_name}` resolves later.
- **Found items 7 and 8:** the copy suggested in the wiring doc is applied in `StrategicView`.
- **`.uid` files:** Godot writes them for the three new scripts on the next editor scan. Commit them with the slice.

## Found while building

- **The session's school never followed the save on a cold boot.** `PlayerSession.SelectedSchool` defaults to Elementalist and was only set by the new-game screen. After Continue, the wizard spawned as an Elementalist on an Adept save, with the wrong attunement and without the Adept's mana. It is now synced from the save in `StrategicView._Ready` and in the hall.

## The asserts (C4 item 9)

`PrologueDirector.AssertRoundTrip` runs once per process when the hall opens. It is also the "Assert Prologue" button, beside "Assert Units" in the campus debug panel. It prints `[Prologue Assert] PASS` or one `FAIL` line per problem, and checks:
  - **The data:** every panel and fight the director names is present, every school the intention can state has its practical, and every unit, ward and tier in the fights resolves.
  - **The folios:** every practical's folio, dealt by the fight's own deck builder, is 10 cards, with an opening hand equal to its innate list.
  - **The profile file:** it writes, reads and matches. The check uses a scratch file beside the real one and deletes it, so it can never offer a skip nobody earned.
  - **The Register:** in the trial, `combat.basics.hand` resolves to its trial minute, and showing that minute would mark both seen. In the Sundering nothing resolves. Every trial minute stands in for a generic bark, and none trails off.
  - **Side effects:** nothing is shown or marked. The mode check is a pure function the Register now fires through.

A Python mirror of the data checks passes on the shipped data (8 practicals, 38 trial minutes), so the first run should print PASS.

## Rulings (settled 2026-10-23)

1. **A clean duel is one won at full health,** as built and as §3.1 says. A hit fully absorbed by a ward, or healed back before the end, still reads clean. Counting hits on the wizard was considered and not wanted.
