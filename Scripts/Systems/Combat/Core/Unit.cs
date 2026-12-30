using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// Unit.cs
//
// Purpose:        The combat unit: Stats (HP, mana, AP, armor,
//                 shield, statuses), Unit Node3D (visual +
//                 tile occupancy + facing), and the public API
//                 every effect/AI/UI uses to interact with it.
//                 Each player wizard, companion, and enemy in
//                 combat is one of these.
// Layer:          System
// Collaborators:  TileData.cs (occupancy back-pointer),
//                 HexGridManager.cs (placement), HealthBarRoot.cs
//                 (visual binding), UnitDeckData.cs (wizard
//                 decks), ElementalAttunement.cs (Elementalist
//                 charges), StanceDefinition.cs (martials),
//                 every IEffect that targets units
// See:            README §3. Units are the second-most central
//                 abstraction after Card
// ============================================================

/// <summary>Combat-side stat block for one unit. Holds HP, mana, AP, armor, shield, speed/move points, and a status-effect dictionary. <see cref="IsAlive"/> is the canonical alive check. Mutated by every effect that does damage / heals / applies statuses.</summary>
public sealed class Stats
{
    public int MaxHealth;
    public int Health;

    public int MaxMana;
    public int Mana;

    public int BaseSpeed;
    public int BonusMoveRange;      // movespeed currency: per-turn move-range grant, reset in StartTurn
    // (2026-08-05) `HasMoved` was DELETED here. It was declared, read twice (it was the
    // Aimed stance's "requires no movement this turn" gate) and assigned true by nothing,
    // anywhere, ever. Aimed has therefore never blocked, in any playtest, and has been
    // strictly better than designed for its whole life. Both readers now test
    // `Unit.TilesMovedThisTurn`, which is genuinely maintained (reset in StartTurn,
    // accumulated in TryMoveTo). Do not reintroduce a second movement flag: one owner.

    /// <summary>True once this unit has taken a real action this turn: a move, a martial
    /// attack, a stance switch, or a successful card cast. Reset in <see cref="Unit.StartTurn"/>
    /// for BOTH teams. Also forced true, with AP zeroed, by turn-ending effects.
    ///
    /// (2026-08-05) This existed and was reset correctly, but only one effect in the whole
    /// codebase ever set it, so anything trusting the name got a flag that was almost
    /// always false. It is now written at every action seam and is safe to read. The End
    /// Turn confirm gate is its first real consumer.</summary>
    public bool HasActed;

    /// <summary>First-card-of-turn marker, read by the FirstCardCostReduction equipment
    /// passive in RulesManager. Reset in <see cref="Unit.StartTurn"/>.
    ///
    /// (2026-08-05) The reset is new. This was set on the first successful cast and never
    /// cleared, so the discount fired once per COMBAT rather than once per turn, the exact
    /// defect fixed for HasSwitchedStanceThisTurn on 07-29, in a different field.</summary>
    public bool HasPlayedCardThisTurn = false;

    public int Armor;
    public int Shield;

    /// <summary>Cover armour: a small pool, refilled at the start of the unit's turn
    /// and whenever it finishes a walk, sized by whether any neighbour tile gives
    /// cover. Only a <see cref="Delivery.Bolt"/> arriving from a covered direction
    /// spends it. It is not Armor: a burst, an arc, or a flanking shot never sees it,
    /// and it never survives a forced move (a push knocks the unit out of position).</summary>
    public int CoverArmor;

    // Total max HP eaten by poison this combat. The health bar keeps the
    // ORIGINAL max as its full width and paints this span in a sickly color
    // at the right end, so decay is visible as the effective max creeps left.
    public int WitheredMaxHp = 0;

    public bool IsAlive => Health > 0;

    // Active status effects: name -> turns remaining
    public Dictionary<string, int> StatusEffects = new();
}

public partial class Unit : Node3D
{
    // Basic unit properties
    [Export] public bool IsPlayerControlled = false;
    [Export] public int TeamId = 0;
    [Export] public string DisplayName = "";
    private Label3D _nameLabel;

    // Starting stats (can be overridden in the editor for different unit types)
    [Export] public int StartMaxHealth = 10;
    [Export] public int StartHealth = 10;
    [Export] public int StartArmor = 0;
    [Export] public int StartShield = 0;
    [Export] public int StartBaseSpeed = 2;
    /// <summary>Tiles one move action covers. (2026-07-27) Baseline dropped 3 -> 2
    /// for EVERY unit, player and enemy alike, so that `slowed` is a clean halving
    /// (2 -> 1) instead of the lopsided 3 -> 1 it used to be. The `charge` tag buys
    /// the difference back (see ChargeMoveRangeBonus).</summary>
    [Export] public int MoveRange = 2;
    [Export] public int StartMaxMana = 3;
    [Export] public int StartMana = 3;
    public bool IsDeathQueued { get; private set; }

    // School-specific class mechanic. Created in _Ready based on School.
    // Null for Generic or schools without a mechanic yet.
    public ISchoolAttunement Attunement { get; private set; }
    [Export] public CardSchool School = CardSchool.Adept;

    // ── Equipment passives (set by CombatManager after applying loadout) ────
    public List<(ItemPassiveTag tag, int value, string param)> EquipmentPassives = new();
    public int BonusSpellDamage = 0;   // from wizard weapon/trinket

    /// <summary>Added to this unit's NEXT card resolution only, then cleared (Sigil Slide's
    /// "+2 damage" gift). Consumed by the stack resolver.</summary>
    public int NextSpellBonusDamage = 0;
    /// <summary>Red Ink (Arcanist): how much the next enemy spell within 3 is cut by.</summary>
    public int RedInkAmount = 0;
    /// <summary>Strength of the mana_taxed status: how many turns later this enemy's spells land.</summary>
    public int ManaTax = 1;

    /// <summary>Spells this unit casts that cost at least this much mana are Reflex speed
    /// (0 means all of them). Null when no effect grants it.</summary>
    public int? ReflexFromCost;

    /// <summary>Blot (Arcanist): how much this enemy's next spell is cut by.</summary>
    public int NextSpellPenalty = 0;
    /// <summary>Extend (Arcanist): range added to this unit's next spell, and whether it
    /// ignores line of sight. Spent by the next successful cast.</summary>
    public int NextSpellRangeBonus = 0;
    public bool NextSpellIgnoresLos = false;
    /// <summary>The Revised Edition (Arcanist legendary): copy radius (0 = not in play)
    /// and the damage bonus its copies carry.</summary>
    public int RevisedEditionRadius = 0;
    public int RevisedEditionBonus = 0;

    /// <summary>Maze of Mirrors: the unit this copy mirrors (null for a real unit).</summary>
    public Unit IllusionOwner;
    /// <summary>Turns left before this copy fades; -1 lasts the fight. Ticked by CombatManager.</summary>
    public int IllusionTurnsLeft = -1;

    /// <summary>Dispel Walk: the round it was cast, how many buffs per enemy, whether
    /// they are stolen, and which enemies this cast has already touched.</summary>
    public int DispelWalkRound = -1;
    public int DispelWalkCount;
    public bool DispelWalkSteal;
    public readonly HashSet<Unit> DispelWalkTouched = new();

    /// <summary>Q2 (§7a): trigger-bus abilities granted by equipped items, fired
    /// through the shared dispatcher (onSpawn/onAttack/aura). Populated at spawn
    /// from the resolved loadout; separate from the legacy EquipmentPassives.</summary>
    public List<ItemAbility> ItemAbilities = new();

    // ── Combat definition (set by CombatManager at spawn time, U2) ──────────
    /// <summary>UnitRegistry id this enemy was spawned from ("" for player units).</summary>
    public string DefinitionId = "";
    /// <summary>True for units spawned MID-FIGHT through the summon seam
    /// (SpawnRegistryUnit: Deathburst risers, summon_cadence output). Read by
    /// the Marginalia kill tally: summoned copies never count toward
    /// marginalia_kill_&lt;family&gt; deeds, or a summoner fight could farm an
    /// entry by stalling (marginalia_spec_v1 §3).</summary>
    public bool IsMidFightSummon = false;
    /// <summary>AI routine key, dispatched by CombatManager.EnemyIntents.PlanIntent.</summary>
    public string BehaviorKey = "";
    /// <summary>Composable behavior modifiers (pack/bulwark/charge/scout/immobile); see units doc §4a.</summary>
    public List<string> BehaviorTags = new();
    /// <summary>U3a: ordered intent script copied from the UnitDefinition. Empty =
    /// plan from BehaviorKey every activation (all pre-U3a units).</summary>
    public List<string> IntentCycle = new();
    /// <summary>U3a: false = the cycle runs once, then BehaviorKey takes over.</summary>
    public bool CycleLoops = true;
    /// <summary>U3a: how many beats of the script this unit has COMPLETED. Advanced
    /// in RunEnemyTurn after a beat executes, never at plan time, so a stunned or
    /// postponed unit retries its beat instead of silently skipping one.</summary>
    public int IntentCycleIndex = 0;
    /// <summary>Triggered abilities from the UnitDefinition (units doc §5, U3).
    /// Shared defs are stateless; per-unit ability STATE (stacking bonuses etc.)
    /// lives on the unit's own stats, which handlers mutate.</summary>
    public List<UnitAbilityDef> Abilities = new();
    // ── U3c: self-aura cache + damage bookkeeping ───────────────────────────
    /// <summary>Chitin (aura): flat reduction applied to EVERY incoming damage
    /// instance. Cached at spawn by RecacheSelfAuras: auras are states, not stack
    /// events (units doc §5), so this is read inline at damage time and never
    /// queued. Fed into MitigateCore so the R22 drag preview shows the real number.</summary>
    public int ChitinAmount = 0;
    /// <summary>Veil (aura): damage from a source more than 1 tile away is negated.
    /// Sources with no board position (DoTs, terrain) are NOT blocked; veil answers
    /// shooting, not existing.</summary>
    public bool HasVeil = false;
    // Field actions are combat-local. Counting completed activations keeps a
    // repeated plan, stun or postponement from changing a unit's recovery.
    internal string FieldProfile = "";
    /// <summary>A garrison line's plan for the nameplate: icon, number, short tag, sentence.
    /// Lines have no EnemyIntent. Set by CombatManager.Troops.</summary>
    internal (IntentKind Kind, int Value, string Tag, string Detail)? TroopPlan;
    internal float FieldDamageScale = 1f;
    internal int FieldDamage(int amount) => Mathf.RoundToInt(amount * FieldDamageScale);
    internal int FieldActions, FieldCooldown;
    internal int OpenVeilPhases, RecoverySpent, StunProtection;
    internal bool OpenPlate, ResistStep, HoldNext, RetreatAfterScout, BraceSuppressed;
    internal int DenShield;
    internal Unit OathVictim, ForgeTarget;
    internal int ForgeArmor, RepairArmor, BleedRevision, OathRevision;
    internal Vector2I? Aisle, LastShot, VacatedTurret;
    internal string ArrivalNote = "";

    /// <summary>Per-hit reduction for both live damage and card previews.</summary>
    public int ActiveChitin => OpenPlate ? 0 : ChitinAmount;
    /// <summary>HP lost since the current round began. Reset in StartPlayerTurn.
    /// Read by regrowth.</summary>
    public int DamageTakenThisRound = 0;
    /// <summary>HP lost across the whole combat. Read by mode_shift's threshold.</summary>
    public int DamageTakenThisCombat = 0;
    /// <summary>Damage that landed across the whole combat: the shield, armor and health it
    /// took off (DamageTakenThisCombat counts health alone). Read by the prologue trial's
    /// damage counter, so a blow the armor eats still marks up (CombatManager.Tutorial.cs).</summary>
    public int DamageLandedThisCombat = 0;
    /// <summary>A checklist's wards (CombatManager.Tutorial.cs, ruled 2026-10-27): the health
    /// bar is split into WardSections even sections, and each of the WardsStanding wards keeps
    /// one of them, from the bottom up, from taking damage. Both are 0 on every unit a checklist
    /// does not ward.</summary>
    public int WardSections = 0;
    public int WardsStanding = 0;

    /// <summary>The least health the standing wards allow: the top of the highest warded
    /// section (MitigateCore's floor). 0 when no ward stands.</summary>
    public int WardFloor => WardSections <= 0 || WardsStanding <= 0 ? 0
        : (int)Math.Ceiling(Stats.MaxHealth * (double)Math.Min(WardsStanding, WardSections) / WardSections);

    /// <summary>The Sundering's hold (CombatManager.Sundering.cs, ruled 2026-10-27): the sentence
    /// naming the candidate is not finished, so lethal damage leaves this unit at 1 health, and so
    /// does a death that is not damage (KillFromEffect). A field and not a status, as the wards
    /// are, so nothing can strip it. False on every unit but the Sundering's candidate.</summary>
    public bool HeldBySentence = false;

    /// <summary>Raised when the hold kept this unit standing (its health is already 1).</summary>
    public event Action<Unit> SentenceHeld;
    /// <summary>Unit id whose profile this unit adopts at the head of its NEXT
    /// activation. Set by mode_shift; applied and cleared in RunEnemyTurn, so the
    /// shift is telegraph-honest (§7a P2), never mid-turn.</summary>
    public string PendingProfileId = "";
    /// <summary>True once a mode_shift has fired. Shifts are once per combat.</summary>
    public bool HasModeShifted = false;
    /// <summary>U3d: the ally currently intercepting damage aimed at this unit
    /// (bodyguard aura). Recomputed every round by CombatManager.ApplyEnemyAuras,
    /// never authored, never persisted. A unit that ITSELF carries bodyguard is never
    /// assigned one, which is what bounds redirection to a single hop.</summary>
    public Unit BodyguardedBy = null;

    // ── U3e: resource-denial state ──────────────────────────────────────────
    /// <summary>U3e (overdraw_ward): this unit takes a SECOND activation the next
    /// time it acts. Armed by OverdrawWardEffect at onTurnEnd when the player
    /// overspent their hand; consumed (unconditionally, at the head of the
    /// activation) in RunEnemyTurn, so a unit that is stunned, negated or postponed
    /// spends the charge on the turn it was owed rather than banking it forever.</summary>
    public bool ExtraActivationPending = false;

    /// <summary>Activations this unit must still spend HOLDING a channel before the
    /// blast lands (Ritardando / GameState.EnemySpellCostIncrease). Enemies pay no
    /// mana, so "your spells cost more" is charged in the only currency a caster
    /// actually spends: time. Set AND decremented in ExecuteChannelStart, never in
    /// PlanWizard, which only reads it: planning runs once per enemy phase and is
    /// documented safe to repeat, so a decrement there would burn the delay without
    /// an activation ever being spent.
    /// Zero for every caster in every fight where the player never cast Ritardando,
    /// which is the entire pre-2026-07-28 history of this field's sibling.</summary>
    public int ChannelDelayRemaining = 0;

    /// <summary>U3e: fired after a SUCCESSFUL TryMoveTo. Once per committed move,
    /// which is once per AP spent, not once per tile crossed. Wired to
    /// CombatManager.HandleUnitMoved at spawn, exactly like OnStruck. Exists so
    /// binding_geas has ONE call site that a future movement refactor cannot orphan
    /// by bypassing its container (the trap that stranded Riposte through all of U2).
    /// Not fired for PlaceOnTile: teleports, pushes and pulls are not the unit
    /// walking, and geas answers walking.</summary>
    public event Action<Unit> OnMoved;

    /// <summary>U3c: recomputes cached SELF auras from Abilities. Called at spawn
    /// after Abilities are assigned, and again after a mode_shift swaps the profile.
    /// Radius auras that affect OTHER units (bodyguard, tithe_aura) are U3d and need
    /// a real recompute pass; this handles only auras a unit carries on itself.</summary>
    public void RecacheSelfAuras()
    {
        ChitinAmount = 0;
        HasVeil = false;
        if (Abilities == null)
            return;
        foreach (var ab in Abilities)
        {
            if (!string.Equals(ab.Trigger, "aura", StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.Equals(ab.Key, "chitin", StringComparison.OrdinalIgnoreCase))
                ChitinAmount += ab.GetIntParam("amount", 2);
            else if (string.Equals(ab.Key, "veil", StringComparison.OrdinalIgnoreCase))
                HasVeil = true;
        }
    }

    /// <summary>V3: per-ability use counters (Requiem stacks etc.): combat-
    /// transient state for log grammar + §8 state chips. Keyed by ability Key.</summary>
    public readonly Dictionary<string, int> AbilityUseCounts = new();
    /// <summary>V2: "line"/"elite"/"boss"/"summon". Roster markers + nameplate policy.</summary>
    public string Role = "line";
    /// <summary>V2: owning archmage id ("" = none), used for faction tinting.</summary>
    public string FactionId = "";
    /// <summary>Signature spell key for channel->release casters (Step 2 per-school
    /// wizards). "" = default blast + slowed rider. See ApplyCasterRider.</summary>
    public string CasterSpell = "";
    public int AttackRange = 1;   // 1 = melee; >1 = ranged
    public int AttackDamage = 5;   // base damage per attack

    /// <summary>Elemental strike rider (tile_interaction_spec): when non-None, this
    /// unit's landed attacks imbue the struck tile with this element, so enemy play
    /// writes board terrain the way a player Elementalist does. Set from
    /// UnitDefinition.ImbueOnHit at spawn. Applied in CombatManager.ResolveStrike.</summary>
    public TileElementType ImbueOnHit = TileElementType.None;

    /// <summary>Case-insensitive behavior tag test, traits borrowed from an Alpha included.</summary>
    public bool HasBehaviorTag(string tag)
        => HasOwnBehaviorTag(tag) || (BorrowedTag != null && BorrowedTag(this, tag));

    /// <summary>The same for the unit's own tags alone.</summary>
    public bool HasOwnBehaviorTag(string tag)
    {
        foreach (var t in BehaviorTags)
            if (string.Equals(t, tag, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>Hazard-avoidance weight for enemy pathfinding (tile_interaction §7 /
    /// battlefield §6.2). Multiplies the hazard step-cost a unit pays to path THROUGH
    /// or END on an open hazard (fire/lava/scorched; <see cref="TileData.IsHazardous"/>).
    /// 0 = ignores hazards entirely (walks straight through).
    ///
    /// - Player-controlled units: always 0. The player decides to eat a hazard; the
    ///   movement-range highlight must never lie by routing them around it.
    /// - Enemy `reckless` tag: 0. The generically aggressive / dumb bodies that
    ///   charge onto traps and fire. These are the Enchanter's and Elementalist's food.
    /// - Enemy `cautious` tag: 2. Smart casters/kiters that strongly avoid.
    /// - Default (untagged enemy): 1. Most enemies route around hazards when a
    ///   same-distance clean step exists, but never trade PROGRESS to do it: when a
    ///   hazard is the only way on, they wait one turn and then walk through.
    ///
    /// NOTE: this deliberately does NOT consider glyphs. Enchanter traps (often
    /// <see cref="GlyphData.Invisible"/>) are hidden magic no enemy can path around,
    /// so a trap deck always finds targets regardless of avoidance.</summary>
    public float HazardCaution
    {
        get
        {
            if (IsPlayerControlled || BravesHazards) return 0f;
            if (HasBehaviorTag("reckless")) return 0f;
            if (HasBehaviorTag("cautious")) return 2f;
            return 1f;
        }
    }

    /// <summary>Set while this enemy walks through a hazard that is its only way on
    /// (CombatManager.MoveTowardTile). It makes <see cref="HazardCaution"/> read 0.</summary>
    public bool BravesHazards = false;

    // ── Martial companion fields ─────────────────────────────────────────────
    public bool IsMartial = false;
    public MartialClass MartialClass = MartialClass.None;
    public string CompanionId = "";

    // ── Stance system ─────────────────────────────────────────────────────────
    public List<StanceDefinition> AvailableStances = new();
    public StanceDefinition ActiveStance = null;
    public bool HasSwitchedStanceThisTurn = false;
    public bool HasAttackedThisCombat = false; // Ambush tracking

    // ── Edge (Martial Maneuvers & Edge spec v1 §3; rules in EdgeRules.cs) ─────
    public int Edge = 0;
    public int MaxEdge = 0;

    // Decay/cap window: end of previous turn to end of this turn (see EdgeRules header).
    public int EdgeGainedThisWindow = 0;
    public int EdgeSpentThisWindow = 0;
    public bool EdgeTriggerFiredThisWindow = false;   // a clamped trigger is still activity

    // Per-turn trigger bookkeeping: set AND reset in EdgeRules.
    public bool EdgeFirstHitClaimedThisTurn = false;
    public int EdgeMomentumGainsThisTurn = 0;
    public EdgeActionKind EdgeLastActionKind = EdgeActionKind.None;

    // Once-per-enemy-activation claims, compared to CombatManager's activation counter.
    public int EdgeStruckClaimedActivation = -1;
    public int EdgeGuardClaimedActivation = -1;

    // ── Maneuvers (spec v1 §6; rules in CombatManager.Maneuvers.cs) ────────────
    /// <summary>The equipped weapon's class, copied from the loadout at spawn.
    /// Decides which technique cards the tray shows. None = basic attack only.</summary>
    public WeaponClass WeaponClass = WeaponClass.None;
    /// <summary>Ambush rider: the first maneuver each combat costs 1 less.</summary>
    public int ManeuversUsedThisCombat = 0;

    // ── Reactions (spec v1 §7; rules in CombatManager.Reactions.cs) ────────────
    /// <summary>The one armed reaction (spec §7a rule 1), or null. Consumed when it
    /// fires; refunded at this unit's next turn start if it did not.</summary>
    public ManeuverDefinition ArmedReaction = null;
    /// <summary>Edge paid when arming, returned by the refund (never a "gain").</summary>
    public int ArmedReactionEdge = 0;
    /// <summary>Set by Set Against Charge on the tile the enemy was struck on: every
    /// mover loop gates on it, so the enemy's movement ends there. Reset in StartTurn.</summary>
    public bool MovementInterrupted = false;

    // ── Stagger and Poise (spec v1 §2a; enemies only) ──────────────────────────
    /// <summary>Set when a stagger lands. Consumed at this unit's next non-Guard
    /// activation: the intent is cancelled and the cycle index holds. Kept as a
    /// bool rather than a status duration because enemy statuses tick down in
    /// StartEnemyTurn, BEFORE the activation that has to read this.</summary>
    public bool IsStaggered = false;
    public int Poise = 0;
    public int MaxPoise = 0;
    /// <summary>Opportunist's Opening tokens on this enemy (spec §4a, §5). Placed
    /// by hits, spent as Edge by maneuvers against this unit. Ownerless, like Marked.</summary>
    public int Openings = 0;
    public bool HasAttackedThisTurn = false;   // Bulwark brace reads this at turn end
    public int TilesMovedThisTurn = 0;         // Charge rider reads this on attack

    // ── Intent system ────────────────────────────────────────────────
    /// <summary>This unit's locked plan for the coming enemy phase. Null for player units and unplanned enemies.</summary>
    public EnemyIntent CurrentIntent;

    /// <summary>Whether <see cref="CurrentIntent"/>'s attack was moved in time this round
    /// (class_identity_chronomancer_v1 §2a: Defer, Advance). Reset when intents are planned.</summary>
    public IntentTiming AttackTiming = IntentTiming.Normal;

    /// <summary>Lookahead stays revealed every round (The Fixed Hour, Glimpse's top rung).</summary>
    public bool IntentLookaheadPermanent;

    /// <summary>Enchanter Names on this unit (EnchanterEngine.cs): conditions that punish.</summary>
    public List<NameCondition> Names = new();

    // ── Elementalist: what this unit has sworn or called (ElementalOaths.cs) ──
    public List<ElementalOath> Oaths = new();
    /// <summary>The weather this unit called over the fight, or null.</summary>
    public CalledWeather Weather;
    /// <summary>What Black Ice does to the slide it catches, while the status holds.</summary>
    public int BlackIceDamage;
    public bool BlackIceFreezes;

    /// <summary>The enemy whose intent is being planned right now (null otherwise).</summary>
    public static Unit PlanningFor;

    /// <summary>True when a living Name on this unit forbids it to target <paramref name="u"/>.</summary>
    public bool ShunsUnit(Unit u)
    {
        foreach (var n in Names)
            if (n.Shuns == u && n.TurnsRemaining > 0)
                return true;
        return false;
    }

    /// <summary>Ephemeris (chronomancer §3): the first spell this unit casts each turn is
    /// copied into the Almanac (ChronoHooks.OnSpellResolved). Reset per turn in StartPlayerTurn.</summary>
    public bool EphemerisActive;
    public bool EphemerisFiredThisTurn;

    /// <summary>What this wizard has from their school's seat in this fight, or null.</summary>
    public SeatState Seat;
    /// <summary>A construct that has the Precision Engine's bonus now.</summary>
    public bool PrecisionBonus;

    /// <summary>The Fixed Hour: this unit has a free Defer each round (action bar).</summary>
    public bool HasFixedHour;
    public int FixedHourDeferRound = -1;

    /// <summary>Round-start snapshot (class_identity_chronomancer_v1 §2e): the tile and
    /// HP this unit had when the current round began. Null tile: it arrived mid-round.</summary>
    public Vector2I? RoundStartTile;
    public int RoundStartHp;

    /// <summary>Tile locked when a wizard begins channelling; the release lands here regardless of repositioning. Cleared on release or interrupt.</summary>
    public Vector2I? ChannelTile = null;

    /// <summary>Adept/Namer "true name" hook. Once set, every future intent this unit plans starts fully revealed.</summary>
    public bool IntentPermanentlyRevealed = false;

    private Label3D _intentLabel;

    /// <summary>Shows or updates the floating intent glyph (e.g. "▲ 7", "✦ ?"). Follows the glyph-label pattern: CallDeferred add_child per README §8.</summary>
    public void SetIntentDisplay(string text, Color color, int fontSize = 40)
    {
        if (_intentLabel == null)
        {
            _intentLabel = new Label3D
            {
                Name = "IntentIndicator",
                Text = text,
                FontSize = fontSize,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Position = new Vector3(0f, 2.75f, 0f),
                Modulate = color
            };
            CallDeferred("add_child", _intentLabel);
        }
        else
        {
            _intentLabel.Visible = true;
            _intentLabel.Text = text;
            _intentLabel.FontSize = fontSize;
            _intentLabel.Modulate = color;
        }
    }

    public void ClearIntentDisplay()
    {
        if (_intentLabel != null)
            _intentLabel.Visible = false;
    }

    // ── Cover marker (cover_and_zoc_v1): COVER / FLANKED relative to the selected unit ──

    private Label3D _coverLabel;

    public void SetCoverMarker(string text, Color color)
    {
        if (_coverLabel == null)
        {
            _coverLabel = new Label3D
            {
                Name = "CoverMarker",
                Text = text,
                FontSize = 22,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Position = new Vector3(0f, 2.35f, 0f),   // just under the intent glyph
                Modulate = color,
                OutlineSize = 6,
            };
            CallDeferred("add_child", _coverLabel);
        }
        else
        {
            _coverLabel.Visible = true;
            _coverLabel.Text = text;
            _coverLabel.Modulate = color;
        }
    }

    public void ClearCoverMarker()
    {
        if (_coverLabel != null)
            _coverLabel.Visible = false;
    }

    // ── Chronomancer: action delay ───────────────────────────────

    /// <summary>
    /// Number of turns this unit's action is postponed.
    /// Decremented at the start of each enemy turn before ActEnemyUnit runs.
    /// </summary>
    public int PostponedTurns = 0;

    /// <summary>
    /// Adept Counterspell: when true, this unit's next action is cancelled outright
    /// (intent cleared, no reschedule). Consumed in RunEnemyTurn before postpone.
    /// </summary>
    public bool NegateNextAction = false;

    /// <summary>
    /// Adept Riposte: damage dealt back to any attacker that hits this unit until the
    /// start of the owner's next turn. Read by
    /// ResolveRetaliation; reset in StartPlayerTurn.
    /// </summary>
    public int RetaliateDamage = 0;

    /// <summary>
    /// Tile the Chronomancer has anchored for snap-back teleport.
    /// Set by SetAnchorEffect; cleared when AnchorTurnsRemaining reaches 0.
    /// </summary>
    public Vector2I? AnchorCoord = null;

    /// <summary>
    /// Turns remaining before the anchor expires.
    /// </summary>
    public int AnchorTurnsRemaining = 0;

    /// <summary>Snap Back bonuses set by SetAnchorEffect (Temporal Anchor's ladder),
    /// paid each time the unit snaps to its anchor (CombatManager.Anchors.cs).</summary>
    public int AnchorSnapHeal;
    public int AnchorSnapShield;
    public int AnchorSnapForesight;

    /// <summary>A Fixed anchor (Temporal Anchor tier 4): the first hit that would kill
    /// the unit leaves it at 1 HP and snaps it home. Spent on use.</summary>
    public bool AnchorLethalSave;

    /// <summary>A shield that rewinds HP when a hit breaks it (rewind_ward).</summary>
    public RewindWard RewindWard;

    /// <summary>Round in which Snap Back / Phase Step was last used (once per turn each).</summary>
    public int AnchorSnapUsedRound = -1;
    public int PhaseStepUsedRound = -1;

    /// <summary>Raised when a Fixed anchor caught a lethal hit (HP already set to 1).
    /// CombatManager teleports the unit home.</summary>
    public static event Action<Unit> AnchorLethalSaved;

    /// <summary>Every real (non-preview) hit after mitigation: victim, source (may be
    /// null), health lost, and shield plus armour spent. Read by the headless combat
    /// player (Scripts/Dev/Headless/CombatManager.HeadlessDamage.cs) for damage
    /// totals. Nothing in the rules listens.</summary>
    public static event Action<Unit, Unit, int, int> DamageResolved;

    /// <summary>
    /// True for temporal decoy units spawned by SummonDecoyLeafEffect.
    /// RedirectAuraPersistentEffect uses this flag to identify valid decoy targets.
    /// </summary>
    public bool IsDecoy = false;

    // ── Construct identity ──────────────────────────────────────────

    /// <summary>
    /// True for Tinker constructs. Drives auto-acting in the construct phase and "do I have a construct" queries.
    /// </summary>
    public bool IsConstruct = false;

    /// <summary>
    /// True for battlefield STRUCTURES (gate doors; later siege engines): units
    /// that occupy a tile and take damage but are nobody's soldier. On team 0 so
    /// enemy targeting/attacks work unchanged, but excluded from the all-players-
    /// dead defeat scan, unit-bar selection, and the player centroid. Never set
    /// IsPlayerControlled on a structure.
    /// </summary>
    public bool IsStructure = false;
    /// <summary>When this unit plans and acts in the enemy turn: highest first. Null uses
    /// BaseSpeed. Set from the unit's definition at spawn; a fight may change it.</summary>
    public int? Readiness;
    /// <summary>Its place in the coming enemy turn (1 is first), for the nameplate. 0 when it
    /// will not act. Written by CombatManager.StampActionOrder.</summary>
    public int ActionOrder;
    /// <summary>Artillery (CombatManager.Indirect.cs): the nearest its blast may land, and how
    /// far the blast spreads from its centre. Both 0 for every other unit.</summary>
    public int MinimumRange;
    public int AreaRadius;
    /// <summary>Phase 2 (CombatManager.Protection.cs). On a ward: the braced defender beside it.
    /// On a defender: whether its brace still has its one interception, and its ward's name.</summary>
    /// <summary>Phase 3: activations a lancer must still spend before it may charge again.</summary>
    public int ChargeRecoveryLeft;
    public Unit InterceptedBy;
    public bool InterceptReady;
    public string GuardingName = "";

    /// <summary>castle_defense_v1: fielded but off the board until the waystone
    /// arrival round. No tile, hidden, unselectable; still owns its deck.</summary>
    public bool IsAwaitingArrival = false;

    /// <summary>castle_defense_v1: manned-station bonuses to martial attacks,
    /// set at turn start by CombatManager.ApplyStationBonuses while standing on
    /// a Ballista Nest, cleared when re-evaluated.</summary>
    public int StationRangeBonus = 0;
    public int StationDamageBonus = 0;
    /// <summary>Readout for the unit panel while manning a station, else empty.</summary>
    public string StationLabel = "";
    /// <summary>The crew weapon under this unit's hands (a manned ballista), else null.
    /// Fired with Alt+click on a target; its own range, damage and AP cost.</summary>
    public CastleStationSpec StationWeapon;
    /// <summary>Shots left on the station weapon this round.</summary>
    public int StationShotsLeft;
    /// <summary>Armour added by Brace, removed (what is left of it) at the next turn start.</summary>
    public int BraceArmor;

    /// <summary>
    /// Turns of setup remaining before this construct can act. Decremented (and skipped) by the construct phase. 0 = ready.
    /// </summary>
    public int SetupTurnsRemaining = 0;

    /// <summary>
    /// True for emplacements (turrets, cannons, sentinels) that cannot reposition. They simply skip the activation if no target is in range.
    /// </summary>
    public bool IsImmobileConstruct = false;

    /// <summary>
    /// Set true by Overclock for a single construct phase; the construct fires/acts twice. Consumed and cleared by the phase.
    /// </summary>
    public bool ActsTwiceThisTurn = false;

    /// <summary>Grand Turret: fires a piercing line that hits every enemy along a chosen direction instead of a single target.</summary>
    public bool LineAttack = false;

    /// <summary>Disruptor: one attack strikes every enemy in range, and each is Slowed for 1 turn.</summary>
    public bool PulseAttack = false;

    /// <summary>The summon kind this construct was deployed as ("turret", "mortar").</summary>
    public string ConstructKind = "";

    /// <summary>It does not act in the coming construct phase (Chainflex's Redeploy). Cleared by the phase.</summary>
    public bool SitsOut = false;

    // ── Parts (ConstructParts.cs) ───────────────────────────────────
    public System.Collections.Generic.List<ConstructPart> Parts = new();
    public int PartSlots = 2;
    /// <summary>Prototype: every part counts twice.</summary>
    public bool DoublesParts = false;
    /// <summary>Enemies this close prefer to attack this unit (FindNearestPlayerUnit). 0 = no pull.</summary>
    public int DrawsWithin = 0;

    /// <summary>Capacitor: damage stored from Linked units, 0 to <see cref="MaxVolts"/>. MaxVolts 0 = not a capacitor.</summary>
    public int Volts = 0;
    public int MaxVolts = 0;

    /// <summary>It is being destroyed by its own Burnout.</summary>
    public bool BurnedOut = false;

    /// <summary>Colossus: deploys a free Drone on an adjacent empty tile at the end of each of its activations.</summary>
    public bool SpawnsDronesEachTurn = false;

    /// <summary>Colossus: detonates for AoE damage when destroyed.</summary>
    public bool DeathNova = false;

    // ── Aura: as a source ───────────────────────────────────────────
    /// <summary>Sentinel: armor granted to friendly units within AuraArmorRange each round. 0 = no armor aura.</summary>
    public int AuraArmor = 0;
    public int AuraArmorRange = 1;

    /// <summary>Lattice Node / Foundry: bonus attack damage granted to friendly constructs within AuraDamageRange each round. 0 = no damage aura.</summary>
    public int AuraDamage = 0;
    public int AuraDamageRange = 2;

    // ── Aura: as a recipient (so auras can be cleanly reapplied) ─────
    /// <summary>Armor this unit currently owes to aura sources. Subtracted before auras are recomputed so they never stack across rounds.</summary>
    public int AuraArmorReceived = 0;
    /// <summary>Attack damage this unit currently owes to aura sources. Subtracted before recompute.</summary>
    public int AuraDamageReceived = 0;

    // ── Heat / burnout (push-your-luck) ─────────────────────────────
    /// <summary>
    /// Current Heat. Each point adds +1 to this construct's attack. Raised only by opt-in actions (Overclock, Heat cards), or passively when <see cref="PassiveHeat"/> is set (corrupted Unshackled Forge).
    /// </summary>
    public int Heat = 0;

    /// <summary>
    /// Heat at which this construct burns out (is destroyed) at the end of its activation. 0 = never burns out.
    /// </summary>
    public int BurnoutThreshold = 0;

    /// <summary>
    /// Corrupted-variant flag. When true the construct gains 1 Heat each time it acts, with no opt-in required; the safety governor is gone.
    /// </summary>
    public bool PassiveHeat = false;

    public bool IsOverheated => BurnoutThreshold > 0 && Heat >= BurnoutThreshold;

    /// <summary>
    /// Raises Heat. Burnout itself is resolved by the construct phase, not here, so this never kills the unit directly.
    /// </summary>
    public void AddHeat(int amount)
    {
        if (amount <= 0 || !IsConstruct)
            return;
        Heat += amount;
        GD.Print($"{Name} Heat {Heat}/{BurnoutThreshold}.");
    }

    // ── Action Points ─────────────────────────────────────────────────────────
    public int MaxActionPoints = 0;  // set at spawn from TG tier
    public int CurrentActionPoints = 0;

    public bool CanSpendAP(int cost) => CurrentActionPoints >= cost;

    public bool TrySpendAP(int cost)
    {
        if (CurrentActionPoints < cost)
            return false;
        CurrentActionPoints -= cost;
        return true;
    }

    // Runtime stats
    public Stats Stats = new Stats();
    public UnitDeckData DeckData { get; set; }
    public TileData CurrentTile { get; private set; }
    private HealthBarRoot _healthBar;

    // Selection visual
    private MeshInstance3D _selectionRing;
    private StandardMaterial3D _selectionMat;
    private bool _isSelected = false;
    private MeshInstance3D _hoverRing;
    private StandardMaterial3D _hoverMat;

    // ── Map object fields (battlefield E3: neutral "field" objects, TeamId 2) ──
    /// <summary>True for neutral battlefield objects (pillars, braziers, boulders…).
    /// Kept out of playerUnits/enemyUnits so they're excluded from turn order, the
    /// unit bar, and both win/loss scans; they live only as tile occupants + in
    /// CombatManager.fieldObjects. Damage reaches them via tile.Occupant.</summary>
    public bool IsMapObject = false;
    /// <summary>Map object may be shoved (PushEffect skips non-pushable ones).</summary>
    public bool Pushable = false;
    /// <summary>Catalog key (cracked_pillar / resonant_crystal / ember_brazier /
    /// boulder / ward_stone / powder_cask); drives on-death + aura behaviour.</summary>
    public string MapObjectKind = "";

    // ── Spirit fields (Necromancer summoned units) ─────────────────────────────
    public bool IsSpirit = false;

    /// <summary>O3 (2026-08-13): a protect-objective ward. Player-side and
    /// targetable, benefits from shields/heals/auras, but not a combatant:
    /// excluded from the unit bar, from selection, and from the all-players-
    /// dead defeat scan (a board with only the ward standing is a Defeat).
    /// Its death latches objective defeat (CombatManager.Objectives).</summary>
    public bool IsObjectiveWard = false;

    /// <summary>Consumables (2026-08-13): one scroll/draught per unit per
    /// turn. Reset in StartTurn.</summary>
    public bool HasUsedConsumableThisTurn = false;
    public int SummonerTeamId = -1;
    /// <summary>What this spirit does beyond its stats, and the summon that made it. Null for others.</summary>
    public SpiritTraits Traits;
    /// <summary>Sent away by a card rather than struck down: it did not fall, so its going
    /// pays through the card and not as a death.</summary>
    public bool IsDismissed;
    /// <summary>A fallen enemy fighting for the player (the Tally, CombatManager.Tally.cs). It
    /// keeps its own attack and intent pattern and acts by itself after the player's units.</summary>
    public bool IsRisen;
    /// <summary>Player turns this risen enemy still has, 0 when it stays for the fight.</summary>
    public int RisenTurns;
    /// <summary>HP this unit rises with if it dies while "owed".</summary>
    public int OwedHp;
    /// <summary>One of the living: not a spirit, a risen enemy, a construct or a piece of the
    /// map. What a card means by "ally".</summary>
    public bool IsPerson => !IsSpirit && !IsRisen && !IsConstruct && !IsStructure && !IsMapObject;
    /// <summary>The memorial or spirit a "tethered" unit cannot walk away from.</summary>
    public Vector2I TetherAnchor;
    public SummonSpiritEffect Summoning;
    /// <summary>The unit whose attack or spell last hit this one.</summary>
    public Unit LastStruckBy;
    /// <summary>The tile this unit fell on, once it has.</summary>
    public TileData FellOn;
    public bool OnDeathMemorial = false;
    /// <summary>Came from a card or an ability mid-fight, not from the encounter or the party.</summary>
    public bool IsCardSummon = false;
    public bool CreateMemorialOnKill = false;

    /// <summary>When set, this unit leaves a memorial of the given strength on death
    /// (mark_on_death_memorial, Unfinished Business "Last Words"). Checked in
    /// CombatManager.HandleUnitDeath before the haunted/necromancer branches.</summary>
    public MemorialStrength? LeaveMemorialOnDeath = null;

    /// <summary>Ghost Road (imbue_path_memorial phase:true): this unit's movement
    /// zone ignores blocked/occupied tiles for traversal this turn. Destinations
    /// must still be enterable. Cleared by the effect's turn-end cleanup.</summary>
    public bool IsPhasing = false;

    /// <summary>
    /// Cards the owning Necromancer draws when this spirit kills an enemy this turn.
    /// Set by mark_spirits_draw_on_kill; paid by
    /// CombatManager.HandleUnitDeath; reset (with CreateMemorialOnKill) at end of player turn.
    /// </summary>
    public int DrawOnKillCount = 0;
    public int SpiritDamageBuff = 0;
    public int SpiritDamageBuffTurns = 0;
    public bool IsUndying = false;
    public bool UndyingFullRestore = false;
    public int UndyingReviveHP = 8;
    public int UndyingTurns = 0;
    public bool IsInvulnerable = false;
    public int InvulnerableTurns = 0;
    public bool IsVigil = false;
    public int VigilTurns = 0;
    /// <summary>Armor a spirit buff lent (BuffAllSpiritsEffect). Unspent, it leaves with the buff.</summary>
    public int SpiritArmorBuff = 0;

    /// <summary>Start of the unit's turn: spirit buffs and protections lose a turn.</summary>
    private void TickSpiritBuffs()
    {
        if (SpiritDamageBuffTurns > 0 && --SpiritDamageBuffTurns == 0)
        {
            AttackDamage -= SpiritDamageBuff;
            SpiritDamageBuff = 0;
        }
        if (SpiritArmorBuff > 0)
        {
            Stats.Armor = Math.Max(0, Stats.Armor - SpiritArmorBuff);
            SpiritArmorBuff = 0;
        }
        if (UndyingTurns > 0 && --UndyingTurns == 0)
            IsUndying = UndyingFullRestore = false;
        if (InvulnerableTurns > 0 && --InvulnerableTurns == 0)
            IsInvulnerable = false;
        if (VigilTurns > 0 && --VigilTurns == 0)
            IsVigil = false;
        if (Traits is { Regen: > 0 } t)
            Stats.Health = Math.Min(Stats.MaxHealth, Stats.Health + t.Regen);
    }

    /// <summary>A blow that would destroy this spirit, answered by Undying (once) or the
    /// Vigil (every time). False when neither holds.</summary>
    private bool TryRiseAgain()
    {
        if (IsVigil)
            Stats.Health = Stats.MaxHealth;
        else if (IsUndying)
        {
            Stats.Health = UndyingFullRestore ? Stats.MaxHealth : Math.Min(Stats.MaxHealth, UndyingReviveHP);
            IsUndying = UndyingFullRestore = false;
            UndyingTurns = 0;
        }
        else
            return false;
        GD.Print($"{Name} would fall, and rises again at {Stats.Health} HP.");
        return true;
    }

    // ── Martial stance armor ─────────────────────────────────────────────

    /// <summary>Unspent armor this unit holds from stances, its own or a Guardian beside
    /// it. Inside Stats.Armor, and spent first.</summary>
    public int StanceArmor = 0;
    /// <summary>Armor this unit's own stance is holding down (Reckless, Aggressive).</summary>
    public int StanceArmorPenalty = 0;
    /// <summary>What this unit's Guardian aura gave out this turn, so leaving the stance
    /// takes it back.</summary>
    public readonly List<(Unit ally, int amount)> StanceAuraGrants = new();

    public void GrantStanceArmor(int amount)
    {
        StanceArmor += amount;
        Stats.Armor += amount;
    }

    public void TakeStanceArmor(int amount)
    {
        int taken = Math.Min(amount, StanceArmor);
        StanceArmor -= taken;
        Stats.Armor = Math.Max(0, Stats.Armor - taken);
    }

    /// <summary>Stance armor lasts until its giver's next turn, or until the stance changes.</summary>
    public void ClearStanceArmor()
    {
        TakeStanceArmor(StanceArmor);
        Stats.Armor += StanceArmorPenalty;
        StanceArmorPenalty = 0;
        StanceAuraGrants.Clear();
    }

    /// <summary>Bonus damage the mark on this unit pays (Marked is 3, Killing Angle 4).</summary>
    public int MarkBonus = 3;
    /// <summary>Bonus damage the spell mark on this unit pays (arcane_mark).</summary>
    public int ArcaneMarkBonus = 3;
    /// <summary>Who taunted this unit. Read while it carries "taunted".</summary>
    public Unit TauntedBy;
    /// <summary>Extra damage each attributed enemy hit deals to a Vulnerable unit.</summary>
    public const int VulnerableBonus = 2;

    /// <summary>False when the unit has the 'bound' status, which prevents 
    /// cleanse/dispel effects from removing it.
    /// </summary>
    public bool CanBeFreed => !HasStatus("bound");

    /// <summary>
    /// Fires when this unit moves to a new tile.
    /// Parameters: the tile the unit just LEFT (may be null on first placement).
    /// </summary>
    public event Action<TileData> OnTileLeft;
    /// <summary>Ambient damage source (2026-07-28, playtest PT-U3-2). The unit
    /// currently resolving an ability, pinned by RulesManager.ResolveTop for the
    /// duration of that resolution and restored afterwards.
    ///
    /// WHY THIS EXISTS: ApplyDamage grew an optional `source` for U3c's veil/thorns,
    /// and only 9 of 84 call sites were threaded. The other 75 live in the per-school
    /// effect files, so veil saw a null source for most spells and let them through.
    /// Threading 75 sites by hand is the wrong shape of fix: it gets 73 right, misses
    /// two silently, and every spell written afterwards has to remember. Capturing it
    /// once where the caster is ALREADY known makes every present and future effect
    /// correct without touching them.
    ///
    /// Static because Unit holds no GameState reference; single-combat game, and
    /// CombatSim.Active is the existing precedent. An explicit `source` argument always
    /// wins over this; the enemy strike path passes its attacker directly.</summary>
    public static Unit AmbientDamageSource = null;

    /// <summary>Archmage set pieces (Aurel's second lens): how much less each hit from the player's cards deals.
    /// Set by CombatManager.ApplyNotes. A card's hit is one with an AmbientDamageSource.</summary>
    public static int CardDamageCut = 0;

    public event Action<Unit> OnDied;
    /// <summary>U3b: raised after damage lands on a unit that LOST HP and SURVIVED.
    /// Carries HP actually lost, not the raw amount: an ability that reacts to being
    /// wounded must not fire on a hit the armour ate whole. CombatManager subscribes
    /// at spawn (HandleUnitStruck).</summary>
    public event Action<Unit, int, Unit> OnStruck;
    /// <summary>Edge (spec v1 §5): raised when damage from an attributable source
    /// reaches this unit for real, BEFORE mitigation. Unlike OnStruck it fires
    /// even when armour or shield eat the whole blow, which is exactly the case
    /// the Defensive stance exists to produce. Arguments: target, source, raw
    /// amount after veil, bodyguard, plate and cover. CombatManager subscribes at
    /// spawn (HandleUnitAttacked).</summary>
    public event Action<Unit, Unit, int> OnAttacked;

    /// <summary>Tile-entry bus (tile_interaction_spec §2.1). Fires for EVERY tile a
    /// unit enters, including each intermediate tile of a push / pull / slide,
    /// carrying HOW the unit arrived (<see cref="MovementKind"/>). Static because
    /// Unit holds no GameState reference (same rationale as
    /// <see cref="AmbientDamageSource"/>); single-combat game.</summary>
    public static event Action<Unit, TileData, MovementKind> OnUnitEnteredTile;

    public override void _Ready()
    {
        // initialize runtime stats from exported values
        Stats.MaxHealth = StartMaxHealth;
        Stats.Health = Mathf.Clamp(StartHealth, 0, StartMaxHealth);

        Stats.Armor = StartArmor;
        Stats.Shield = StartShield;

        Stats.BaseSpeed = StartBaseSpeed;

        Stats.MaxMana = StartMaxMana;
        Stats.Mana = Mathf.Clamp(StartMana, 0, StartMaxMana);

        _healthBar = GetNodeOrNull<HealthBarRoot>("HealthBarRoot");
        _healthBar?.Initialize(IsPlayerControlled);
        _healthBar?.SetHealth(Stats.Health, Stats.MaxHealth, Stats.Armor, Stats.Shield, Stats.WitheredMaxHp);
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);

        InitializeAttunement();

        CreateSelectionRing();
        SetSelected(false);

        CreateHoverRing();

        AddToGroup("units");

        _nameLabel = GetNodeOrNull<Label3D>("NameLabel");
        if (_nameLabel != null)
            _nameLabel.Text = DisplayName.Length > 0 ? DisplayName : Name;
    }

    public void StartTurn(bool extraTurn = false)
    {
        if (!IsInstanceValid(this))
            return;

        CurrentActionPoints = MaxActionPoints;
        if (BraceArmor > 0)
        {
            Stats.Armor = Math.Max(0, Stats.Armor - BraceArmor);   // the brace comes down
            BraceArmor = 0;
        }
        Stats.HasActed = false;
        Stats.HasPlayedCardThisTurn = false;   // (2026-08-05) was never cleared; see the field
        HasAttackedThisTurn = false;
        HasUsedConsumableThisTurn = false;     // consumables: one per unit per turn
        TilesMovedThisTurn = 0;
        FreeStrikes = FreeMoveTiles = 0;
        MovementInterrupted = false;   // Edge M4: also cleared per activation in ExecuteIntent
        Stats.BonusMoveRange = 0;   // movespeed grants last one turn
        RefreshCoverArmor();        // cover is re-read each turn: walls fall, rubble forms

        Stats.Mana = Stats.MaxMana;
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);

        // Helpful statuses count down here, so one gained on your own turn covers the
        // enemy turn that follows. Harmful ones count down as the turn ends
        // (TickHarmfulStatuses). An extra turn is not a new round, so it spends nothing.
        if (!extraTurn)
        {
            TickStatuses();
            TickSpiritBuffs();
            if (HasStatus("hasted"))
                CurrentActionPoints += 1;   // still Hasted this turn
        }

        // Action lockouts: frozen/stunned/bound zero AP so the unit can neither
        // act nor move (movement needs AP). rooted/slowed are NOT handled here;
        // they only restrict movement, which is now enforced read-side via
        // Unit.EffectiveMovement so a rooted unit keeps its AP for casting.
        if (HasStatus("frozen") || HasStatus("stunned") || HasStatus("bound"))
        {
            CurrentActionPoints = 0;
        }

        RefreshHealthBar();
    }


    /// <summary>Take the unit off the board without killing it (castle_defense_v1:
    /// the wizard in the waystone). Frees its tile, clears the reference, hides the
    /// node. PlaceOnTile brings it back.</summary>
    public void LiftFromBoard()
    {
        CurrentTile?.ClearOccupant(this);
        CurrentTile = null;
        Visible = false;
    }

    public void PlaceOnTile(TileData tile, MovementKind kind = MovementKind.Teleport, MoveContext ctx = null)
    {
        if (tile == null)
            return;
        if (tile.IsOccupied && tile.Occupant != this)
            return;

        var previousTile = CurrentTile;
        CurrentTile?.ClearOccupant(this);
        CurrentTile = tile;
        tile.TrySetOccupant(this);

        // Presentation seam (spell_vfx_pipeline_v1): the rules position is final here;
        // the BODY moves in queue order behind whatever caused the move, so a push
        // lands after the spell that pushed. A first placement (no prior tile) snaps.
        if (tile.TileView != null)
        {
            if (previousTile == null
                || !CombatPresenter.TryDeferMoveVisual(this, tile.TileView.GlobalPosition, kind))
                GlobalPosition = tile.TileView.GlobalPosition;
        }

        // A push, pull, slide, or teleport leaves the unit out of position: cover
        // armour is gone until it settles again (its next walk or its next turn).
        if (kind != MovementKind.Walked && previousTile != null && previousTile != tile)
            Stats.CoverArmor = 0;

        // Fire the callback so effects can react to movement
        if (previousTile != null && previousTile != tile)
            OnTileLeft?.Invoke(previousTile);

        // ── Tile-entry reactions (tile_interaction_spec §2) ──────────────────
        // Order: element/terrain verb → glyph → statuses (§2.2). A MoveContext
        // gates each (unit,tile) reaction to once per resolution (kills the
        // glyph↔push↔glyph ping-pong); a bare entry (ctx == null) always reacts,
        // so every pre-keystone caller behaves exactly as before.
        bool firstReaction = ctx == null || ctx.MarkReacted(this, tile);
        if (!firstReaction)
        {
            OnUnitEnteredTile?.Invoke(this, tile, kind);
            return;
        }

        // 1. Element / terrain verbs run FIRST.
        TileEntryReactions.ApplyElementVerbs(this, tile, previousTile, kind, ctx);

        // A verb (Fire Sears, Storm Conducts, falling) may have killed the unit;
        // a corpse triggers no glyph, status, or trap.
        if (!Stats.IsAlive || IsDeathQueued)
        {
            OnUnitEnteredTile?.Invoke(this, tile, kind);
            return;
        }

        // Check for glyph
        if (tile?.Glyph != null && !tile.Glyph.Consumed)
        {
            var glyph = tile.Glyph;
            var state = glyph.GameState;
            bool enemyOfOwner = glyph.OwnerTeam != this.TeamId;

            bool shouldFire =
                (enemyOfOwner && glyph.Trigger == GlyphTrigger.Enter) ||
                (!enemyOfOwner && glyph.Trigger == GlyphTrigger.AllyEnter);

            if (shouldFire)
            {
                glyph.Fire(this, state);
                bool keep = state?.Glyphs?.OnGlyphFired(state, tile, this)
                            ?? glyph.Reusable;
                if (!keep && state?.Glyphs != null)
                {
                    state.Glyphs.Spend(tile);
                }
                else if (!keep)
                {
                    glyph.Consumed = true;
                    tile.Glyph = null;
                    tile.TileView?.ClearGlyph();
                }
            }
        }

        // Colossus tile absorption
        if (HasStatus("colossus_absorb") && CurrentTile?.ElementType != TileElementType.None)
        {
            var element = CurrentTile.ElementType;
            switch (element)
            {
                case TileElementType.Fire:
                    AttackDamage += 2;
                    GD.Print($"[Colossus] {Name} absorbs fire: +2 DMG (now {AttackDamage}).");
                    break;
                case TileElementType.Earth:
                    Stats.Armor += 2;
                    RefreshHealthBar();
                    GD.Print($"[Colossus] {Name} absorbs earth: +2 Armor (now {Stats.Armor}).");
                    break;
                case TileElementType.Lightning:
                    Stats.BaseSpeed = Math.Min(Stats.BaseSpeed + 1, 4);
                    GD.Print($"[Colossus] {Name} absorbs storm: +1 Speed (now {Stats.BaseSpeed}).");
                    break;
                case TileElementType.Frost:
                    Stats.Shield += 4;
                    RefreshHealthBar();
                    GD.Print($"[Colossus] {Name} absorbs frost: +4 Shield.");
                    break;
            }
            CurrentTile.ElementType = TileElementType.None;
            CurrentTile.ElementStrength = 0f;
            CurrentTile.TileView?.SetElement(TileElementType.None);
        }

        // Tinker: link-line zaps. (Wire traps retired 2026-10-02.)
        ConduitLinkSystem.OnUnitEntered(this);

        // Public entry bus: every entered tile, any kind (spec §2.1).
        OnUnitEnteredTile?.Invoke(this, tile, kind);

        // 4. Frost slide continuation, after this tile has fully resolved (spec §3).
        TileEntryReactions.TrySlide(this, tile, previousTile, kind, ctx);
    }

    /// <summary>Cover armour granted per refresh to a unit with cover on at least
    /// one side. Deliberately small: cover buys a turn of chip relief, not immunity.</summary>
    public const int CoverArmorPerTurn = 2;

    // ── Zone of control (cover_and_zoc_v1) ──────────────────────────────────

    /// <summary>Resolver for a free strike. Installed by CombatManager on combat
    /// start (striker, mover) and returns true when the mover is dead or otherwise
    /// cannot continue its walk. Null outside combat and in headless card tests,
    /// where nobody exerts control.
    /// RULED 2026-09-02: only a WALK draws a strike. Teleports, blinks, swaps, and
    /// forced moves all go through <see cref="PlaceOnTile"/> and never through this
    /// hook. Do not route a teleport through TryMoveTo to reuse the path walk.</summary>
    public static Func<Unit, Unit, bool> ZoneOfControlStrike;

    /// <summary>Edge M4 (spec §7): asked AFTER each walked step lands, with the tile
    /// entered. Returning true ends the walk on that tile (Set Against Charge:
    /// "its movement ends there"). Installed by CombatManager.Reactions.cs.</summary>
    public static Func<Unit, TileData, bool> WalkStepReaction;

    /// <summary>True when this unit's adjacency is a threat a mover must respect:
    /// alive, a real combatant (not a map object), able to act, and armed. A unit
    /// with no attack (a ward, a totem) holds no ground.</summary>
    public bool ExertsZoneOfControl()
        => Stats.IsAlive && !IsDeathQueued && !IsMapObject && CanAct() && AttackDamage > 0;

    /// <summary>Hostile units whose zone of control the step <paramref name="from"/>
    /// to <paramref name="to"/> LEAVES: adjacent to the tile being vacated and not
    /// adjacent to the destination. Circling an enemy while staying adjacent is not
    /// an escape and draws no strike; stepping out of reach is.</summary>
    public List<Unit> ZoneOfControlLeavers(HexGridManager grid, TileData from, TileData to)
    {
        var result = new List<Unit>();
        if (grid == null || from == null || to == null)
            return result;
        foreach (var n in grid.GetNeighbors(from.Axial))
        {
            var occ = grid.GetTile(n)?.Occupant;
            if (occ == null || occ == this || occ.TeamId == TeamId)
                continue;
            if (!occ.ExertsZoneOfControl())
                continue;
            if (HexGridManager.AxialDistance(n, to.Axial) <= 1)
                continue;   // still in reach after the step
            result.Add(occ);
        }
        return result;
    }

    /// <summary>Re-read the pool from the tile the unit stands on. Called at the
    /// start of the unit's turn and at the end of every walk. A forced move clears
    /// it instead (see <see cref="PlaceOnTile"/>), because being shoved out from
    /// behind a wall is the whole point of the shove.</summary>
    public void RefreshCoverArmor()
    {
        var grid = HexGridManager.Current;
        if (grid == null || CurrentTile == null || IsMapObject)
        {
            Stats.CoverArmor = 0;
            return;
        }
        Stats.CoverArmor = grid.HasAnyCover(CurrentTile.Axial) ? CoverArmorPerTurn : 0;
    }

    public bool TryMoveTo(HexGridManager grid, TileData dest)
    {
        if (grid == null || dest == null || CurrentTile == null)
            return false;
        if (!dest.CanEnter(this))
            return false;
        if (dest.Axial == CurrentTile.Axial)
            return false;
        if (!CanSpendAP(1) && FreeMoveTiles <= 0)
            return false;

        // Edge M4: Set Against Charge ended this activation's movement on the
        // tile it struck. Every mover, present and future, stops here.
        if (MovementInterrupted)
            return false;

        int pathCost = grid.GetMoveCostTo(this, dest);
        if (pathCost < 0 || pathCost > EffectiveMoveRange)
            return false;

        if (FreeMoveTiles > 0 && pathCost <= EffectiveMovement(FreeMoveTiles))
            FreeMoveTiles = 0;            // Pack Tactics pays for this one
        else if (!TrySpendAP(1))
            return false;
        TilesMovedThisTurn += pathCost;   // Charge rider: distance covered this turn
        Stats.HasActed = true;            // walking is acting; both teams, one seam

        // Walk the path tile-by-tile so tile-entry verbs fire for EVERY tile
        // crossed, not just the landing tile (rulings 10.2/10.3: walking sears,
        // walking onto ice slides). A shared MoveContext carries the §2.2 guards.
        // If path reconstruction fails, fall back to a single placement so
        // movement never silently breaks; worst case verbs fire only on the
        // destination tile.
        var walkCtx = new MoveContext(grid);
        var path = grid.GetPathTo(this, dest);
        var struckBy = new HashSet<Unit>();      // one free strike per enemy per walk
        if (path != null && path.Count > 0)
        {
            foreach (var stepCoord in path)
            {
                var step = grid.GetTile(stepCoord);
                if (step == null || !step.CanEnter(this))
                    break;

                // Zone of control: stepping out of an enemy's reach gives it a free
                // swing BEFORE the step lands. A lethal swing ends the walk here.
                if (ZoneOfControlStrike != null)
                {
                    bool halted = false;
                    foreach (var striker in ZoneOfControlLeavers(grid, CurrentTile, step))
                    {
                        if (!struckBy.Add(striker))
                            continue;
                        if (ZoneOfControlStrike(striker, this))
                        {
                            halted = true;
                            break;
                        }
                    }
                    if (halted || !Stats.IsAlive || IsDeathQueued)
                        break;
                }

                PlaceOnTile(step, MovementKind.Walked, walkCtx);
                // A slide (or other forced diversion) took the unit off-route, or
                // the walk was halted. Either way the walk ends here.
                if (CurrentTile != step || walkCtx.HaltForced)
                    break;
                // Edge M4: an armed reaction may end the walk on the tile just entered.
                if (WalkStepReaction != null && WalkStepReaction(this, step))
                    break;
                if (!Stats.IsAlive || IsDeathQueued)
                    break;
            }
        }
        else
        {
            PlaceOnTile(dest, MovementKind.Walked, walkCtx);
        }

        // U3e binding_geas. AFTER PlaceOnTile, so the handler measures the geas
        // radius against where the unit ARRIVED, not where it set off: "damage on
        // arrival" has to mean arrival or the aura reads as random. PlaceOnTile has
        // already run the ConduitLink entry hook, so this sits in the same
        // company as every other consequence of stepping onto a tile.
        RefreshCoverArmor();      // settled behind a wall (or left one): re-read
        OnMoved?.Invoke(this);
        return true;
    }

    /// <summary>R22 damage preview: flash the predicted HP loss on this unit's
    /// in-world health bar. warn = prediction could be invalidated (open stack,
    /// pending redirect). Cleared via ClearHpDamagePreview.</summary>
    public void ShowHpDamagePreview(int hpLoss, bool warn)
    {
        if (_healthBar == null)
            _healthBar = GetNodeOrNull<HealthBarRoot>("HealthBarRoot");
        _healthBar?.ShowDamagePreview(Stats.Health, Stats.MaxHealth, Stats.WitheredMaxHp, hpLoss, warn);
    }

    public void ClearHpDamagePreview() => _healthBar?.HideDamagePreview();

    /// <summary>R22 damage preview: victim-side mitigation math (shrouded cap,
    /// shield absorb, armor absorb, immortal floor) as a PURE STATIC function
    /// shared verbatim by ApplyDamage and the drag preview (never a parallel
    /// formula). Static so the preview can replay multi-hit sequences against
    /// VIRTUAL shield/armor/HP without touching live stats. Does NOT model
    /// link/redirect rerouting: ApplyDamage handles those before this runs;
    /// the preview surfaces them as a warning instead. <paramref name="floor"/> is the
    /// least health the blow may leave (a checklist's wards, <see cref="WardFloor"/>).</summary>
    public static (int shieldLoss, int armorLoss, int hpLoss, bool immortalSave) MitigateCore(
        int amount, int shield, int armor, int health, bool shrouded, bool immortal,
        int chitin = 0, int floor = 0)
    {
        if (amount <= 0)
            return (0, 0, 0, false);

        // Shrouded: incoming hits are capped at 5 ("max 5 damage per hit").
        if (shrouded && amount > 5)
            amount = 5;

        // U3c chitin: flat reduction PER INSTANCE, before shield/armor absorb it.
        // This is what makes chip damage fail and burst succeed, the whole point of
        // the key. Applied here rather than at the call site so the damage preview
        // and the real resolution structurally cannot disagree.
        if (chitin > 0)
        {
            amount = Math.Max(0, amount - chitin);
            if (amount == 0)
                return (0, 0, 0, false);
        }

        int remaining = amount;

        int shieldLoss = Math.Min(Math.Max(0, shield), remaining);
        remaining -= shieldLoss;

        int armorLoss = Math.Min(Math.Max(0, armor), remaining);
        remaining -= armorLoss;

        bool immortalSave = false;
        if (remaining > 0 && immortal && remaining >= health)
        {
            // Immortal (Eternal Flame): would-be-lethal damage leaves 1 HP.
            remaining = Math.Max(0, health - 1);
            immortalSave = true;
        }

        int hpLoss = Math.Min(remaining, health);

        // Wards (a checklist's apparatus): a warded section takes no damage, so the blow
        // stops at the floor. Shield and armor still spend first, as on any hit.
        if (floor > 0)
            hpLoss = Math.Min(hpLoss, Math.Max(0, health - floor));
        return (shieldLoss, armorLoss, hpLoss, immortalSave);
    }

    /// <summary>Instance convenience over MitigateCore against LIVE stats, wards included.</summary>
    public (int shieldLoss, int armorLoss, int hpLoss, bool immortalSave) ComputeMitigation(int amount, int armorIgnored = 0)
        => MitigateCore(amount, Stats.Shield, Stats.Armor - armorIgnored, Stats.Health,
            HasStatus("shrouded"), HasStatus("immortal") || HeldBySentence, ActiveChitin, WardFloor);

    /// <summary>U3c: <paramref name="source"/> is the unit that dealt this damage,
    /// when one is known. Optional, so all pre-U3c callers are unaffected; the enemy
    /// strike path and the card damage path both pass it. Null means "no attributable
    /// attacker" (DoT, terrain, self-damage); veil and retaliate both treat null as
    /// un-answerable and let the damage through.</summary>
    /// <param name="armorIgnored">Points of this unit's armor the blow does not meet. A
    /// defender who takes the blow instead still uses its own armor.</param>
    public void ApplyDamage(int amount, Unit source = null, Delivery delivery = Delivery.Untyped, int armorIgnored = 0)
    {
        if (amount <= 0 || IsDeathQueued)
            return;

        // Fall back to whoever is mid-resolution when the call site did not say.
        source ??= AmbientDamageSource;

        // The Humane Clause (Arcanist): the protected spell harms no one on its caster's side.
        if (HumaneClause.Shields(this))
        {
            GD.Print($"[HumaneClause] {Name} is spared {amount} damage.");
            return;
        }

        // U3c veil: negate damage from anything not standing next to us. Checked
        // BEFORE mitigation and before links, so a veiled unit reads as untouchable
        // rather than as heavily armoured.
        if (HasVeil && OpenVeilPhases == 0 && source != null && GodotObject.IsInstanceValid(source)
            && source.CurrentTile != null && CurrentTile != null
            && HexGridManager.AxialDistance(source.CurrentTile.Axial, CurrentTile.Axial) > 1
            && (FieldProfile != "mirage_hunter" || !CombatSim.Active || CombatSim.FirstVeilHit(this)))
        {
            if (CombatSim.Active)
                return;
            if (FieldProfile == "mirage_hunter")
                OpenVeilPhases = 2;
            GD.Print($"{Name} is Veiled: {amount} damage from {source.Name} at range is turned aside.");
            return;
        }

        // R22 sim gate: preview runs record damage into the ledger and mutate
        // NOTHING: no links, no mitigation, no death, no health bar.
        // U3d bodyguard: an ally is standing in front of this unit. Ordered BEFORE
        // the CombatSim gate: the R22 drag preview must attribute this damage to the
        // GUARD, not to the ward the player is pointing at. Placed after the gate it
        // compiled and ran correctly in a real fight while the preview quietly lied,
        // the same trap chitin fell into. Also before mitigation, so the damage is
        // absorbed by the GUARD's shield/armour: interposing a 4-armour bulwark has to
        // actually matter. One hop only: a unit carrying bodyguard is never assigned
        // one (ApplyEnemyAuras enforces it), so this cannot chain or recurse.
        if (BodyguardedBy != null)
        {
            var guard = BodyguardedBy;
            if (guard != this && GodotObject.IsInstanceValid(guard)
                && guard.Stats.IsAlive && !guard.IsDeathQueued)
            {
                if (!CombatSim.Active)
                {
                    GD.Print($"{guard.Name} steps in front of {Name} and takes {amount} instead.");
                    if (TeamId != 0)
                        RegisterManager.Fire("enemy.bodyguard");   // C4
                }
                guard.ApplyDamage(amount, source);
                return;
            }
            BodyguardedBy = null;      // guard died between recompute and this hit
        }

        // Phase 2: a braced defender beside this unit takes the first direct, single-target
        // blow aimed at it (CombatManager.Protection.cs). Before the sim gate, like the
        // bodyguard above, so the preview names the defender. The defender's hit is untyped,
        // so it is never passed on again.
        if (InterceptedBy != null
            && (delivery == Delivery.Bolt || delivery == Delivery.Arc || delivery == Delivery.Melee))
        {
            var guard = InterceptedBy;
            if (guard != this && GodotObject.IsInstanceValid(guard) && guard.Stats.IsAlive
                && !guard.IsDeathQueued && guard.InterceptReady && guard.CanAct()
                && guard.CurrentTile != null && CurrentTile != null
                && HexGridManager.AxialDistance(guard.CurrentTile.Axial, CurrentTile.Axial) <= 1
                && (!CombatSim.Active || CombatSim.FirstInterception(guard)))
            {
                if (!CombatSim.Active)
                {
                    guard.InterceptReady = false;   // one blow per brace
                    GD.Print($"{guard.Name} takes the blow meant for {Name}: {amount}.");
                }
                guard.ApplyDamage(amount, source);
                return;
            }
        }

        // Brittle ground (element reaction): +3 per hit, a Frozen unit shatters.
        // Ordered after bodyguard (the guard's own tile decides for the guard) and
        // before mitigation and the sim gate, so the preview prices it.
        // Oath of the Rime reads Frozen first, since the shatter thaws it.
        amount += ElementalOaths.FrozenBonus(this);
        amount = ElementReactions.ApplyBrittle(this, amount);

        // Vulnerable (Duelist, Killing Feint): every hit from the other side bites deeper.
        if (source != null && source.TeamId != TeamId && HasStatus("vulnerable"))
            amount += VulnerableBonus;

        // Aurel's note. Before the sim gate, so the preview prices it.
        if (CardDamageCut > 0 && TeamId != 0 && AmbientDamageSource is { TeamId: 0, IsMartial: false })
            amount = Math.Max(1, amount - CardDamageCut);

        // DamageReductionPerHit (implemented 2026-08-13; the tag existed
        // since Q1 with no consumer). Flat per-hit reduction from equipment,
        // FLOOR 1: relief is bought, immunity does not exist (the wards'
        // guardrail applied to combat chip). Ordered AFTER bodyguard (the
        // interposing guard takes the original hit, and their own recursive
        // ApplyDamage applies THEIR plate) and BEFORE the sim gate, so the
        // R22 preview prices the true target's reduction.
        if (EquipmentPassives.Count > 0 && amount > 1)
        {
            int flatReduction = 0;
            foreach (var (tag, value, _) in EquipmentPassives)
                if (tag == ItemPassiveTag.DamageReductionPerHit)
                    flatReduction += value;
            if (flatReduction > 0)
                amount = Mathf.Max(1, amount - flatReduction);
        }

        // Cover armour (cover_and_zoc_v1): a Bolt from a covered direction spends
        // the pool first. Ordered after bodyguard (the guard's own cover applies to
        // the guard) and before the sim gate, so the R22 preview prices it. The sim
        // reads the pool without spending it.
        if (delivery == Delivery.Bolt && Stats.CoverArmor > 0 && source != null
            && GodotObject.IsInstanceValid(source) && source.CurrentTile != null && CurrentTile != null)
        {
            var grid = HexGridManager.Current;
            var cover = grid != null
                ? grid.CoverBetween(CurrentTile.Axial, source.CurrentTile.Axial)
                : CoverKind.None;
            if (cover != CoverKind.None)
            {
                int soak = Math.Min(amount, Stats.CoverArmor);
                amount -= soak;
                if (!CombatSim.Active)
                {
                    Stats.CoverArmor -= soak;
                    GD.Print($"{Name} in cover: {soak} of the shot from {source.Name} stops at the wall ({Stats.CoverArmor} cover left).");
                }
                if (amount <= 0)
                {
                    if (CombatSim.Active)
                        CombatSim.RecordDamage(this, 0);
                    else
                        RefreshHealthBar();
                    return;
                }
            }
        }

        if (CombatSim.Active)
        {
            CombatSim.RecordDamage(this, amount);
            return;
        }

        if (source != null && source != this)
        {
            LastStruckBy = source;
            OnAttacked?.Invoke(this, source, amount);
        }

        if (IsInvulnerable)
        {
            GD.Print($"{Name} is Invulnerable: {amount} damage does nothing.");
            return;
        }

        if (!_skipLinkRedistribution)
        {
            // Redirector Field: shunt this hit to a designated construct.
            if (RedirectCharges > 0)
            {
                var redirect = RedirectPicker?.Invoke();
                if (redirect != null && redirect != this)
                {
                    RedirectCharges--;
                    redirect.ApplyDamageSkippingLinks(amount);
                    RefreshHealthBar();
                    return;
                }
            }

            // Conduit Link redistribution (one hop; guarded against recursion).
            amount = ConduitLinkSystem.RedistributeFor(this, amount);
            if (amount <= 0)
            {
                RefreshHealthBar();
                return;
            }
        }

        // R22: mitigation math lives in ComputeMitigation, shared with the
        // drag damage preview so the preview structurally cannot drift.
        if (HasStatus("shrouded") && amount > 5)
            GD.Print($"{Name} is Shrouded: {amount} damage capped to 5.");

        var (shieldLoss, armorLoss, hpLoss, immortalSave) = ComputeMitigation(amount, armorIgnored);
        if (ActiveChitin > 0 && TeamId != 0 && !CombatSim.Active)
            RegisterManager.Fire("enemy.chitin");   // C4: the blow arrived, less of it than was sent

        if (immortalSave)
        {
            GD.Print(HeldBySentence ? $"{Name} is held by the sentence and survives at 1 HP."
                                    : $"{Name} is Immortal and survives at 1 HP.");
            if (HeldBySentence)
                SentenceHeld?.Invoke(this);
        }
        if (WardsStanding > 0)
        {
            int unwarded = MitigateCore(amount, Stats.Shield, Stats.Armor - armorIgnored, Stats.Health,
                HasStatus("shrouded"), HasStatus("immortal"), ActiveChitin).hpLoss;
            if (unwarded > hpLoss)
                GD.Print($"{Name}'s wards hold: {unwarded - hpLoss} damage stopped ({WardsStanding} of {WardSections} standing).");
        }

        Stats.Shield -= shieldLoss;
        if (DenShield > 0)
            DenShield = Math.Max(0, DenShield - shieldLoss);
        // Only unspent armor can expire with a brace or cap the next repair.
        int remainingLoss = armorLoss;
        void SpendArmor(ref int pool)
        {
            int spent = Math.Min(pool, remainingLoss);
            pool -= spent;
            remainingLoss -= spent;
        }
        SpendArmor(ref StanceArmor);
        SpendArmor(ref SpiritArmorBuff);
        if (FieldProfile.Length > 0 && armorLoss > 0)
        {
            SpendArmor(ref BraceArmor);
            SpendArmor(ref RepairArmor);
            SpendArmor(ref ForgeArmor);
        }
        Stats.Armor -= armorLoss;
        bool oneHpHolds = Traits?.OneHpPerHit == true && Stats.Health > 1;
        Stats.Health = Math.Max(oneHpHolds ? 1 : 0, Stats.Health - hpLoss);
        if (RewindWard is { } ward)
        {
            if (Stats.Shield > 0)
            {
                if (ward.HoldHp)
                    Stats.Health = Math.Max(Stats.Health, Math.Min(ward.Hp, Stats.MaxHealth));
            }
            else if (shieldLoss > 0)
            {
                RewindWard = null;   // the first break only
                Stats.Health = Math.Max(Stats.Health, Math.Min(ward.Hp, Stats.MaxHealth));
                Stats.Shield += ward.Reshield;
                Stats.Mana = Math.Max(Stats.Mana, ward.Mana);
                if (ward.Foresight > 0 && Attunement is FateAttunement bank)
                    bank.GainCharges(ward.Foresight);
                GD.Print($"[RewindWard] {Name}'s shield breaks: HP returns to {Stats.Health}.");
            }
        }
        if (Stats.Health <= 0 && !IsDeathQueued)
            TryRiseAgain();
        if (Stats.Health <= 0 && AnchorLethalSave && AnchorCoord != null && !IsDeathQueued)
        {
            Stats.Health = 1;
            AnchorLethalSave = false;
            AnchorLethalSaved?.Invoke(this);
        }
        if (Stats.Health <= 0 && !IsDeathQueued && LethalStandIn?.Invoke(this) == true)
            Stats.Health = Math.Max(1, Stats.Health);   // a stand-in may leave it more than 1

        // Presentation seam (spell_vfx_pipeline_v1): the rules are final here; the
        // DISPLAY of them (bar refresh + damage number) is deferred to the presenter
        // so it lands when the projectile does. Falls back to the immediate refresh
        // when no presenter is live (headless, campus, sim).
        if (!CombatPresenter.TryDeferDamageVisual(this, hpLoss, shieldLoss, armorLoss))
            RefreshHealthBar();
        GD.Print($"{Name} HP:{Stats.Health}/{Stats.MaxHealth} Shield:{Stats.Shield} Armor:{Stats.Armor}");

        // U3c: bookkeeping for regrowth (per round) and mode_shift (per combat).
        // Counts HP actually lost, so a hit the armour ate whole moves neither.
        if (hpLoss > 0)
        {
            DamageTakenThisRound += hpLoss;
            DamageTakenThisCombat += hpLoss;
        }
        DamageLandedThisCombat += shieldLoss + armorLoss + hpLoss;
        DamageResolved?.Invoke(this, source, hpLoss, shieldLoss + armorLoss);

        // U3b: wounded-and-standing. Ordered before the death check so a lethal hit
        // raises onDeath ONLY; a corpse does not react to being hurt.
        if (hpLoss > 0 && Stats.IsAlive)
            OnStruck?.Invoke(this, hpLoss, source);

        if (!Stats.IsAlive && !IsDeathQueued)
        {
            OnDied?.Invoke(this);
            Die();
        }
    }

    public void Die()
    {
        if (IsDeathQueued)
            return;   // idempotent; calling twice does nothing
        IsDeathQueued = true;

        // Free the tile immediately so other units can move/spawn there
        FellOn = CurrentTile;
        CurrentTile?.ClearOccupant(this);
        CurrentTile = null;

        // Hide visually, but DON'T QueueFree yet; leave that to GameRunner.
        // Presentation seam (spell_vfx_pipeline_v1): the presenter hides the body
        // after the lethal number has been read; immediate when no presenter is live.
        if (!CombatPresenter.TryDeferDeathVisual(this))
            Visible = false;

        // Disable any input/physics so it can't be clicked or interacted with
        SetProcessInput(false);
        SetProcessUnhandledInput(false);
    }

    /// <summary>A fallen unit stands up again on this tile, with nothing left on it from before
    /// (a set piece's gate, docs/archmage_set_pieces_v1.md). It acts from its side's next turn.</summary>
    public void StandUp(TileData tile, int health)
    {
        CombatPresenter.ForgetDeath(this);
        IsDeathQueued = false;
        FellOn = null;
        Stats.StatusEffects?.Clear();
        _gainedThisTurn.Clear();
        Stats.Health = Math.Clamp(health, 1, Stats.MaxHealth);
        CurrentActionPoints = 0;
        SetProcessInput(true);
        SetProcessUnhandledInput(true);
        Visible = true;
        PlaceOnTile(tile);
        Redraw();
    }

    /// <summary>Takes HP away without a hit: shield, armor and on-hit rules do not apply.</summary>
    public void LoseHealth(int amount)
    {
        if (amount <= 0 || !Stats.IsAlive || IsDeathQueued)
            return;
        Stats.Health -= amount;
        if (Stats.Health <= 0)
            KillFromEffect();
        else
            RefreshHealthBar();
    }

    /// <summary>
    /// Forces this unit to die from a non-damage source (e.g. poison max HP drain).
    /// Fires OnDied and delegates to Die() for cleanup.
    /// </summary>
    public void KillFromEffect()
    {
        if (IsDeathQueued)
            return;
        // The Sundering's hold: not even a death that is not damage (an overdraft, a maximum
        // drained to nothing) comes before the sentence ends. Checked before the alive test,
        // because those callers lower health first and call here at 0.
        if (HeldBySentence)
        {
            Stats.MaxHealth = Math.Max(1, Stats.MaxHealth);
            Stats.Health = 1;
            RefreshHealthBar();
            GD.Print($"{Name} is held by the sentence and survives at 1 HP.");
            SentenceHeld?.Invoke(this);
            return;
        }
        // No alive test here: a drained maximum or an overdraft arrives with health already
        // at 0, and that death must still run the whole pipeline. IsDeathQueued guards repeats.
        Stats.Health = 0;
        OnDied?.Invoke(this);
        Die();
    }

    public void GainMana(int amount)
    {
        if (amount <= 0)
            return;
        Stats.Mana += amount; // no cap; overflow allowed this turn
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);
    }

    public bool TrySpendMana(int amount)
    {
        if (amount <= 0)
            return true;
        if (Stats.Mana < amount)
            return false;
        Stats.Mana -= amount;
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);
        return true;
    }

    public void SyncManaToBar()
    {
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);
    }

    public void RefreshHealthBar()
    {
        _healthBar?.SetHealth(Stats.Health, Stats.MaxHealth, Stats.Armor, Stats.Shield, Stats.WitheredMaxHp);
        _healthBar?.SetMana(Stats.Mana, Stats.MaxMana);
        _healthBar?.SetAP(CurrentActionPoints, MaxActionPoints, Stats.Armor, Stats.Shield, Stats.CoverArmor);
        _healthBar?.SetEdge(Edge, MaxEdge);
        _healthBar?.RefreshStatuses(Stats.StatusEffects);
    }

    // Status handling

    public void ApplyStatus(string status, int duration)
    {
        // R22 sim gate: preview never applies real statuses.
        if (CombatSim.Active)
            return;

        // The Humane Clause (Arcanist): the protected spell does not root its own side.
        if (status == "rooted" && HumaneClause.Shields(this))
            return;

        // Name of Courage (Enchanter boon): cannot be Weakened.
        if (status == "weakened" && global::Names.ImmuneToWeakened(this))
            return;

        // Permitted to Close (Druid): Poison takes no hold.
        if (status == "poisoned" && HasStatus("poison_ward"))
            return;

        // A harmful status gained during the unit's own turn does not spend that turn:
        // "for 1 turn" covers the whole of its NEXT one (ruling 2026-12-27).
        int held = Stats.StatusEffects.TryGetValue(status, out int left) ? left : 0;
        if (StatusTiming.IsHarmful(status) && duration >= held)
        {
            if (TurnUnderway)
                _gainedThisTurn.Add(status);
            else
                _gainedThisTurn.Remove(status);
        }

        if (status == "bleed") BleedRevision++;
        // If already has this status, take the longer duration
        if (Stats.StatusEffects.ContainsKey(status))
            Stats.StatusEffects[status] = Math.Max(Stats.StatusEffects[status], duration);
        else
            Stats.StatusEffects[status] = duration;

        // Apply status immediately.
        // rooted and slowed are enforced READ-SIDE in EffectiveMovement (reach → 0 /
        // halved) and must NOT touch AP here: rooted has to leave AP for casting, and
        // slowed already halves reach; also halving AP would double-nerf it (this was
        // a regression once EffectiveMovement took over the slow math).
        if (status == "frozen" || status == "bound")
            // frozen: can't act or move this turn. bound: same, plus immune to cleanse
            // (see CanBeFreed). Movement is separately zeroed via EffectiveMovement.
            CurrentActionPoints = 0;
        else if (status == "chaining")
        {
            // no immediate effect, but checked at cast time by DealDamageEffect
        }
        else if (status == "hasted")
        {
            // AP currency: an extra action this turn. (Wizard → extra move, since
            // casting is mana-gated; martial → extra move or attack.) Movement reach
            // is a separate currency and is NOT touched here.
            CurrentActionPoints += 1;
        }
        else if (status == "temporal_drag")
        {
            // Half movement, enforced read-side in EffectiveMovement. The spells-cost+1 half still awaits enemy casting (R3 follow-on).
        }

        GD.Print($"{Name} gains {status} for {duration} turn(s).");
        if (status == "woad")
            RefreshWoadLook();
        _healthBar?.RefreshStatuses(Stats.StatusEffects);
    }

    public bool HasStatus(string status)
    {
        // R22 sim gate: a status "consumed" during the preview (arcane_mark)
        // reads as gone WITHIN the sim, though the real state is untouched;
        // otherwise a multi-hit card would pay the mark bonus once per hit.
        if (CombatSim.Active && CombatSim.WasStatusRemoved(this, status))
            return false;
        // Not Me (Enchanter, slice 13a): to the enemy being planned, a unit it was Named
        // never to target reads as untargetable, so every planner skips it.
        if (status == "untargetable" && PlanningFor != null && PlanningFor != this && PlanningFor.ShunsUnit(this))
            return true;
        return Stats.StatusEffects.ContainsKey(status) && Stats.StatusEffects[status] > 0;
    }

    /// <summary>
    /// Attacker-side status modifiers on outgoing ATTACK damage (not spells).
    /// Blinded: the attack misses entirely (deterministic, per house preference).
    /// Weakened: −2 damage, floor 0. Named: half damage (Enchanter; the status
    /// existed with appliers but ZERO consumers until 2026-08-04, so every
    /// "Name an enemy" card was a silent no-op; see binding_chains' own text).
    /// Called by ResolveStrike, ConstructFire
    /// and the spirit attack in AdvanceAllSpiritsEffect.
    /// </summary>
    /// <summary>Attack damage the board adds to or takes from a unit: spirit auras, spirit
    /// walls, hallowed ground. Set by CombatManager while a fight runs.</summary>
    public static Func<Unit, int> AttackShift;

    /// <summary>Set by CombatManager.Spirits: true when something else is spent in this unit's
    /// place, which leaves it at 1 HP (Chip In), or at the health the stand-in set.</summary>
    public static Func<Unit, bool> LethalStandIn;

    /// <summary>False while something holds this unit in place or keeps it from acting.</summary>
    public bool CanMoveByCard => !HasStatus("rooted") && !HasStatus("frozen") && !HasStatus("stunned")
        && !HasStatus("bound") && !HasStatus("anchored");

    public int ModifyOutgoingAttackDamage(int damage)
    {
        if (HasStatus("blinded"))
        {
            GD.Print($"{Name} is Blinded. The attack goes wide.");
            return 0;
        }
        if (HasStatus("weakened"))
            damage = Math.Max(0, damage - 2);
        if (damage > 0)
            damage += WoadBonus;
        if (damage > 0 && AttackShift != null)
            damage = Math.Max(0, damage + AttackShift(this));
        if (HasStatus("named"))
            damage /= 2;   // "it deals half damage"; stacks after Weakened's flat cut
        return damage;
    }

    /// <summary>Iron/Fortress Colossus: enemies prefer attacking this unit when it is nearly as close as their natural target. Read by FindNearestPlayerUnit.</summary>
    public bool IsTaunting = false;

    public void RemoveStatus(string statusName)
    {
        // R22 sim gate: record the consumption for HasStatus, mutate nothing.
        if (CombatSim.Active)
        {
            CombatSim.RecordStatusRemoved(this, statusName);
            return;
        }

        Stats.StatusEffects?.Remove(statusName);
        RefreshWoadLook();
        RefreshHealthBar();
    }

    /// <summary>The statuses it carries that help it (StatusCatalog.IsHelpful).</summary>
    public List<string> HelpfulStatuses()
        => Stats.StatusEffects.Keys.Where(k => StatusCatalog.IsHelpful(k) && HasStatus(k)).ToList();

    /// <summary>Removes every harmful status (StatusCatalog.IsHarmful) and returns what it
    /// removed. Does nothing to a bound unit: callers check <see cref="CanBeFreed"/> to say so.</summary>
    public List<string> Cleanse()
    {
        var lifted = CanBeFreed
            ? Stats.StatusEffects.Keys.Where(StatusCatalog.IsHarmful).ToList()
            : new List<string>();
        foreach (var status in lifted)
            RemoveStatus(status);
        return lifted;
    }

    /// <summary>Harmful statuses gained during this unit's own current turn. They skip
    /// that turn's countdown.</summary>
    private readonly HashSet<string> _gainedThisTurn = new();

    /// <summary>This unit's own turn has begun and its side's turn has not ended. An enemy
    /// that has yet to act this round is not underway, so a Reflex stun costs it the
    /// action it was about to take, and only that one.</summary>
    public bool TurnUnderway;

    /// <summary>Start of the unit's turn: helpful statuses, marks of passage and timers
    /// lose a turn.</summary>
    public void TickStatuses() => CountDown(k => !StatusTiming.IsHarmful(k));

    /// <summary>End of the unit's turn: harmful statuses lose a turn, so "for 1 turn"
    /// lasts through the target's next turn.</summary>
    public void TickHarmfulStatuses()
    {
        CountDown(k => StatusTiming.IsHarmful(k) && !_gainedThisTurn.Contains(k));
        _gainedThisTurn.Clear();
        TurnUnderway = false;
    }

    private void CountDown(Func<string, bool> counts)
    {
        var expired = new List<string>();
        foreach (var kvp in Stats.StatusEffects)
        {
            if (!counts(kvp.Key))
                continue;

            Stats.StatusEffects[kvp.Key] = kvp.Value - 1;
            if (Stats.StatusEffects[kvp.Key] <= 0)
                expired.Add(kvp.Key);
        }

        foreach (var key in expired)
        {
            Stats.StatusEffects.Remove(key);
            GD.Print($"{Name}: {key} expired.");
        }
        RefreshWoadLook();

        _healthBar?.RefreshStatuses(Stats.StatusEffects);
    }

    public bool CanAct()
    {
        // Frozen = can't do anything (move or cast)
        if (HasStatus("frozen"))
            return false;
        if (HasStatus("bound"))
            return false; // can't act or be freed until next player turn
        if (HasStatus("stunned"))
            return false; // can't act but can still move
        return true;
    }

    public bool CanMove() => (CurrentActionPoints >= 1 || FreeMoveTiles > 0) && Stats.IsAlive;

    /// <summary>
    /// Single source of truth for how far this unit may move right now, given a
    /// caller-supplied base budget. Every movement path (reachable-tile highlight,
    /// cost map, and the TryMoveTo commit) must route its base budget through here
    /// so movement-affecting statuses are honored consistently.
    /// </summary>
    public int EffectiveMovement(int baseBudget)
    {
        // Hard stops: no movement at all this turn. Named ("it deals half damage
        // and cannot move") joined 2026-08-04; it had appliers but no consumers,
        // so the movement half of every Naming card was a silent no-op.
        if (HasStatus("frozen") || HasStatus("stunned") || HasStatus("bound")
            || HasStatus("rooted") || HasStatus("named"))
            return 0;

        // Movespeed currency: per-turn move-range grants from Dash-style self-move
        // spells (Stats.BonusMoveRange, reset each turn). This is the mobility-only
        // lever: it raises reach-per-move but grants no extra actions, so it never
        // hands a martial a free attack. AP (the action-count lever, e.g. `hasted`)
        // is deliberately NOT folded in here; the two currencies stay separate.
        int budget = baseBudget + Stats.BonusMoveRange;

        if (HasStatus("slowed") || HasStatus("temporal_drag"))
            budget = Math.Max(1, budget / 2);   // "half movement" halves grants too

        if (HasStatus("suppressed"))
            budget -= 1;

        return Math.Max(0, budget);
    }

    /// <summary>The unit's status-adjusted per-move reach (base `MoveRange` + movespeed
    /// grants). This is the single per-move-reach value ALL movement paths read: the
    /// highlight (`GetReachableTiles`), the cost map (`GetReachableTilesWithCost`), the
    /// commit (`TryMoveTo`), and the SPD stat. `BaseSpeed` drives the AP count, not reach.
    /// With no AP left, a free move (Pack Tactics) is the only move there is.</summary>
    public int EffectiveMoveRange
        => CurrentActionPoints < 1 && FreeMoveTiles > 0 ? EffectiveMovement(FreeMoveTiles)
            : EffectiveMovement(MoveRange + (HasBehaviorTag("charge") ? ChargeMoveRangeBonus : 0));

    /// <summary>Extra per-move reach the `charge` behaviour tag grants (2026-07-27).
    /// Tier-2 movement erased charge's identity: once every mover spent its whole AP
    /// budget, "the one that actually covers ground" described everything. This is
    /// where charge earns it back: a longer stride, not more actions, so it closes
    /// distance without gaining attacks. Added INSIDE EffectiveMovement's budget so
    /// `slowed` halves the bonus too and `rooted` still zeroes it outright.</summary>
    public const int ChargeMoveRangeBonus = 1;

    // Selection visual methods
    private void CreateSelectionRing()
    {
        var ring = new MeshInstance3D();
        var mesh = new CylinderMesh
        {
            TopRadius = 0.7f,
            BottomRadius = 0.7f,
            Height = 0.05f,
            RadialSegments = 24
        };

        ring.Mesh = mesh;
        ring.Position = new Vector3(0f, 0.05f, 0f);

        _selectionMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.2f, 1.0f, 0.2f, 0.85f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            NoDepthTest = true
        };

        ring.SetSurfaceOverrideMaterial(0, _selectionMat);
        AddChild(ring);

        _selectionRing = ring;
    }

    public void SetSelected(bool selected)
    {
        _isSelected = selected;

        if (_selectionRing == null)
            CreateSelectionRing();
        if (_selectionRing != null)
            _selectionRing.Visible = selected;

        // Hide hover ring while selected to avoid visual overlap
        if (_hoverRing != null && selected)
            _hoverRing.Visible = false;
    }

    private void CreateHoverRing()
    {
        var ring = new MeshInstance3D();
        var mesh = new CylinderMesh
        {
            TopRadius = 0.75f,
            BottomRadius = 0.75f,
            Height = 0.05f,
            RadialSegments = 24
        };
        ring.Mesh = mesh;
        ring.Position = new Vector3(0f, 0.03f, 0f);

        _hoverMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.8f, 0.1f, 0.7f), // gold
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            NoDepthTest = true
        };
        ring.SetSurfaceOverrideMaterial(0, _hoverMat);
        ring.Visible = false;
        AddChild(ring);
        _hoverRing = ring;
    }

    public void SetHovered(bool hovered)
    {
        if (_hoverRing != null)
            _hoverRing.Visible = hovered && !_isSelected;
    }

    // ── Cast preview markers (cast_preview_v1) ───────────────────────────
    // A dragged card marks the units it can reach with a ring, and the ones it
    // cannot with the reason. Both are separate nodes from the hover ring so a
    // real hover, a selection, and a target marker never fight over one mesh.

    private MeshInstance3D _targetRing;
    private StandardMaterial3D _targetRingMat;
    private Label3D _blockedLabel;

    /// <summary>Show (or hide) the "this card can reach me" ring in <paramref name="color"/>.</summary>
    public void SetTargetable(bool on, Color color = default)
    {
        if (_targetRing == null)
        {
            if (!on)
                return;
            var mesh = new TorusMesh { InnerRadius = 0.62f, OuterRadius = 0.80f, Rings = 24, RingSegments = 6 };
            _targetRingMat = new StandardMaterial3D
            {
                AlbedoColor = color,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                NoDepthTest = true,
            };
            _targetRing = new MeshInstance3D { Mesh = mesh, Position = new Vector3(0f, 0.05f, 0f) };
            _targetRing.SetSurfaceOverrideMaterial(0, _targetRingMat);
            AddChild(_targetRing);
        }
        if (on && _targetRingMat != null)
            _targetRingMat.AlbedoColor = color;
        _targetRing.Visible = on;
    }

    /// <summary>Show why a dragged card cannot reach this unit ("full cover", "no
    /// sight", "out of range"), or clear it with an empty string.</summary>
    public void SetBlockedReason(string reason)
    {
        if (string.IsNullOrEmpty(reason))
        {
            if (_blockedLabel != null)
                _blockedLabel.Visible = false;
            return;
        }
        if (_blockedLabel == null)
        {
            _blockedLabel = new Label3D
            {
                Name = "BlockedReason",
                FontSize = 20,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Position = new Vector3(0f, 1.95f, 0f),
                Modulate = new Color(0.85f, 0.55f, 0.45f),
                OutlineSize = 6,
            };
            AddChild(_blockedLabel);
        }
        _blockedLabel.Text = reason;
        _blockedLabel.Visible = true;
    }

    public void RefreshNameLabel()
    {
        if (_nameLabel != null)
            _nameLabel.Text = DisplayName.Length > 0 ? DisplayName : Name;
    }

    public void SetDetailedBar(bool detailed)
    {
        _healthBar?.SetDetailed(detailed);
        // Also push AP into the bar whenever detail opens
        if (detailed)
            _healthBar?.SetAP(CurrentActionPoints, MaxActionPoints,
                            Stats.Armor, Stats.Shield, Stats.CoverArmor);
    }

    public void SetBodyColor(Color color)
    {
        var mesh = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (mesh == null)
            return;
        var mat = new StandardMaterial3D { AlbedoColor = color };
        mesh.SetSurfaceOverrideMaterial(0, mat);
        _bodyColor = color;
    }

    // The look a unit was given, so a fight put back from a save can dress its new body.
    private Color? _bodyColor;
    private bool _looksLikeSpirit, _spiritWasAlly;
    private string _spiritMeshPath = "";

    /// <summary>Everything drawn on this unit, from its state (CombatManager.Moment.cs).</summary>
    internal void Redraw()
    {
        if (_bodyColor is Color color)
            SetBodyColor(color);
        if (_looksLikeSpirit)
            ShowSpiritLook();
        if (IsRisen)
            ApplyRisenAppearance();
        RefreshWoadLook();
        if (CurrentTile?.TileView != null)
            GlobalPosition = CurrentTile.TileView.GlobalPosition;
        _healthBar?.Initialize(IsPlayerControlled);
        RefreshNameLabel();
        RefreshHealthBar();
    }

    public void ApplySpiritAppearance()
    {
        // ── Inherit mesh from guild death records ────────────────────────
        var record = HonoredDeadService.Claim();

        _looksLikeSpirit = true;
        _spiritWasAlly = record?.WasAlly == true;
        _spiritMeshPath = record?.MeshResourcePath ?? "";

        if (_spiritMeshPath.Length > 0)
        {
            GD.Print($"[Spirit] Inherits the mesh of {record.Name}.");

            // Show the source name for 2 seconds then revert to spirit name
            if (_nameLabel != null)
            {
                _nameLabel.Text = record.Name;
                var timer = GetTree().CreateTimer(2.0);
                timer.Timeout += () =>
                {
                    if (IsInstanceValid(this) && _nameLabel != null)
                        _nameLabel.Text = DisplayName?.Length > 0 ? DisplayName : Name;
                };
            }
        }

        ShowSpiritLook();
    }

    private void ShowSpiritLook()
    {
        var meshNode = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (meshNode == null)
            return;
        if (_spiritMeshPath.Length > 0 && GD.Load<Mesh>(_spiritMeshPath) is Mesh inherited)
            meshNode.Mesh = inherited;

        // ── Tint: warm gold for allies, cool blue for enemies ────────────
        Color baseAlbedo = _spiritWasAlly
            ? new Color(1.0f, 0.92f, 0.72f, 0.45f)   // ally: warm gold-white
            : new Color(0.72f, 0.88f, 1.0f, 0.45f);  // enemy: cool blue-white

        Color emission = _spiritWasAlly
            ? new Color(1.0f, 0.85f, 0.55f)
            : new Color(0.55f, 0.78f, 1.0f);

        ApplyGhostMaterial(meshNode, baseAlbedo, emission, _spiritWasAlly
            ? new Color(1.0f, 0.92f, 0.72f, 0.9f)    // warm gold
            : new Color(0.75f, 0.90f, 1.0f, 0.85f)); // cool blue

        // ── Slightly larger scale; spirits feel weightless ────────────────
        meshNode.Scale = new Vector3(1.05f, 1.12f, 1.05f);
    }

    /// <summary>A fallen enemy risen for the player keeps its own model, seen through in the
    /// Necromancer's colour.</summary>
    public void ApplyRisenAppearance()
    {
        var meshNode = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (meshNode == null)
            return;
        Color school = SchoolColors.GetBorderColor(CardSchool.Necromancer);
        ApplyGhostMaterial(meshNode, school with { A = 0.6f }, school, school.Lightened(0.4f));
    }

    private void ApplyGhostMaterial(MeshInstance3D meshNode, Color baseAlbedo, Color emission, Color label)
    {
        var etherealMat = new StandardMaterial3D
        {
            AlbedoColor = baseAlbedo,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = emission,
            EmissionEnergyMultiplier = 0.8f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            RimEnabled = true,
            Rim = 0.6f,
            RimTint = 0.3f,
        };

        meshNode.SetSurfaceOverrideMaterial(0, etherealMat);

        meshNode.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        if (_nameLabel != null)
            _nameLabel.Modulate = label;
    }

    public void InitializeAttunement()
    {
        Attunement = School switch
        {
            CardSchool.Elementalist => new ElementalAttunement(),
            CardSchool.Necromancer => new GriefAttunement(),
            CardSchool.Arcanist => new ArcaneAttunement(),
            CardSchool.Enchanter => new WeaveAttunement(),
            CardSchool.Chronomancer => new FateAttunement(),
            CardSchool.Tinker => new TinkerAttunement(),
            CardSchool.Druid => new WildingAttunement(),
            _ => null
        };
    }

    public ElementTag HighestAttunementElement
    {
        get
        {
            // One rule for "your highest element" (tie order Fire, Ice, Storm,
            // Earth): ElementalAttunement.HighestElement, also read by ElementPick.
            if (Attunement is not ElementalAttunement att)
                return ElementTag.Fire;
            return att.HighestElement();
        }
    }

}