# Session log 2026-10-05: Enchanter new cards, slice 13a (Geas-Binder + Puppeteer)

Applied directly on device (scripts in `Claude outputs/slice13a/`: apply_engine.py, apply_wiring.py, apply_schema.py, apply_cipher.py, make_cards.py; new file EnchanterNameCardEffects.cs). Combined md5 over files.txt (21 files): 4c4c6a29294302eeef2a5e3d58c0fd27. Not compiled here. Register step (doc §5.5) was already done in slice 11 (ench.first_name / name_broken / compel barks exist).

## Engine
- **NameCondition** new fields: Backfire, Shuns (Unit), Misdirect, PerTrigger (+BrokenMask), Group (shared list). ChipText()/Describe() now build the nameplate chip and tooltip (StatusCatalog uses them).
- **Names.Break**: PerTrigger pays once per kind of action per round; records LastBreakRound; The Price Compounds growth (+1 turn, +growth damage, not for grouped Names); a grouped Name's break removes the whole group.
- **Names statics**: LastBreakRound, BrokeRecently (this round or last), CompoundGrowth (team -> growth), DrawOnBreak (drawer -> until round, draws left), ResetForCombat() (called in InstallEnchanterHooks).
- **name_condition** JSON flags: backfire, shun, per_trigger, grouped; "trigger": "none" = never breaks.
- **Not Me (shun)**: Unit.PlanningFor is set inside PlanIntent (wrapper around PlanIntentCore); Unit.HasStatus("untargetable") returns true for a unit the planning enemy is Named away from, so every planner skips it. NameConditionEffect calls GameState.OnReplanIntent -> CombatManager.ReplanEnemy when the enemy was aimed at the Namer.
- **Forbidden Word (backfire)**: ExecuteIntent calls ApplyBackfire before generic Release and Imbue: footprint shifted onto the caster, ChannelTile = own tile; ResolveStrike's self-tile branch damages the caster when it is in _backfiring.
- **compel_walk mode chosen_path**: CompelWalk.Reachable (BFS with the walk's step rule) and PlanChosen (shortest path; unreachable -> nearest reachable tile). unit_then_tile legal tiles = reachable set; outline + prompt in BeginTwoStep; toward-caster hover preview skips chosen mode.
- **unit_then_tile any_tile**: occupied tiles allowed (Borrowed Will).
- **Requirement non_elite_target** (Role elite/boss rejected).
- **New effects** (EnchanterNameCardEffects.cs): misdirect_attack (IntentTime.RedirectLockHook -> RedirectLockToAlly: TargetTile + ThreatTiles translated onto the nearest other enemy, ChannelTile moved), borrow_will (IntentTime.CommandAttackHook -> CommandAttack: Release keeps its charge and is re-aimed, else a plain Attack/RangedAttack at AttackDamage, revealed), draw_on_break (Fine Print), compound_names.
- **New predicates**: target_named, name_broken_recently.
- **GlyphCipherTags.VerbsOf**: a half whose only effect is Weave now yields Invoke (Echo of Breaking would otherwise fail the LIVE self-test).
- **Schema**: new props/enums plus catch-up for once_per_fight, halt_movement, name_on_trigger. All Enchanter cards validate; 15 non-Enchanter cards (mostly Chronomancer slice 8/9) still fail schema, untouched.

## Cards (full T1 to T4 ladders)
Oath-Breaker's Price / Collect the Debt (C); Forbidden Word / Echo of Breaking (U); Terms and Conditions / Fine Print (U); The Price Compounds / Usury (R); Puppet's Errand / Cut Strings (C); Speak It Wrongly / Misstep (U); Borrowed Will / Not Me (R). Bottom-half names invented (doc names only the card).

## Deviations from doc §3
- Puppet's Errand: you pick the destination, it walks the shortest path (not a hand-drawn path).
- Borrowed Will: you choose only the tile its next attack strikes; it moves on its own to reach it. No DominateAura.
- Echo of Breaking: "this round or last" (an enemy turn sits between player turns).
- Fine Print: "until your next turn", capped (3 at base).
- Terms and Conditions: "the others go free" made explicit.
- Not Me's 1-turn Name is still alive when next round's intents are planned at the end of the enemy turn, so it also shapes that plan.
- Speak It Wrongly does not touch an attack already Deferred by a Chronomancer card.

## Next
Slice 13b: Benefactor (Names on allies), Wardwright (Inscribe, Tripwire Sentence, Seven-Layer Ward), The Seventh Name.
