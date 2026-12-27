using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.EnemyIntents.cs  (partial of CombatManager)
//
// Purpose:        The enemy intent system: Into-the-Breach-style
//                 telegraphed AI. Splits the old ActEnemyUnit flow
//                 into PLAN (end of enemy phase: every enemy decides
//                 and locks its action, visible to the player all
//                 turn) and EXECUTE (enemy phase: each unit carries
//                 out its locked plan, re-validated against the
//                 board the player just rearranged).
//
//                 LOCKING RULES:
//                 - Attacks / shots / channels are TILE-locked: the
//                   strike resolves against the planned tile and
//                   whatever stands on it at execution, including
//                   the enemy's own allies, or nothing. Repositioning
//                   and pushing things into/out of threat tiles is
//                   the core counterplay verb.
//                 - Guard/buff intents are UNIT-locked (self/ally).
//                 - Chase rule: melee units path toward the locked
//                   TILE, not the unit that used to be there.
//
//                 INFORMATION TIERS:
//                 - Intent KIND is always visible (glyph + "?").
//                 - Full details (value + threat tiles) require a
//                   reveal: RevealIntent / RevealAllIntents, the
//                   API the per-school Mage Sight cards will call.
//                 - Reveals last until the unit re-plans (one round)
//                   unless unit.IntentPermanentlyRevealed (the
//                   Adept/Namer "true name" hook).
//                 - To run FULLY hidden instead, set
//                   ShowIntentKindByDefault = false.
//
//                 CHRONOMANCER COMPATIBILITY (no effect changes):
//                 - PostponedTurns: the intent persists un-executed,
//                   so the telegraphed strike visibly hangs for another
//                   round. Existing postpone effects work unchanged.
//                 - RedirectedChargeTile: consumed at execution as a
//                   retarget of the locked tile. Works on ANY
//                   tile-locked intent now, not just charges.
//                 - Decoys: planning uses the same targeting as
//                   before, so decoys now bait LOCKED attacks that
//                   keep swinging at the decoy's tile.
//
//                 U2: BEHAVIOR DISPATCH + TAGS (units doc §4/4a):
//                 - PlanIntent dispatches on Unit.BehaviorKey via a
//                   string → handler map (the EnemyArchetype enum is
//                   deleted). Unknown keys warn once, fall back to
//                   melee_advance. New key: melee_hunt_wounded (the
//                   doc's 'stalker'), which targets the lowest-current-HP
//                   player unit instead of the nearest.
//                 - BehaviorTags compose around the base routine:
//                     pack:     +1 dmg while adjacent to a living
//                               pack ally, checked at STRIKE time
//                               (splitting the pack before execution
//                               denies the bonus, the same counterplay
//                               grammar as tile-locking); movement
//                               steps prefer pack-adjacent tiles on
//                               distance ties.
//                     bulwark:  will not move while an adjacent ally
//                               is below half HP (plants; still
//                               strikes if its mark is in reach).
//                     charge:   melee sprint. Takes steps until
//                               adjacent or AP runs out (legacy
//                               routines step once per turn); +1 dmg
//                               when it moved and arrived.
//                     scout:    re-aims at plan time to a target
//                               outside radius 2 when 2+ player units
//                               crowd within 2 ("breaks off");
//                               movement steps prefer flanking tiles
//                               (adjacent to the mark, not adjacent
//                               to other player units) on ties.
//                     immobile: never moves (turrets, rooted growths).
//                     unerring: its ranged shot always finds its mark
//                               (2026-10-27, the trial's Examiner).
//                               No marked tile: when it fires it
//                               re-aims at the unit it planned
//                               against, wherever that unit stands,
//                               and range, sight and cover never
//                               refuse it. It still enters the stack,
//                               so a Reflex can answer it, and a
//                               Reflex teleport in that window still
//                               leaves it empty ground. A redirect
//                               (Chronomancer) makes it an ordinary
//                               tile-locked shot again.
//                 - Telegraph honesty: EnemyIntent.Value is the
//                   plan-time ESTIMATE (base + tag bonuses as the
//                   board stood at planning); EnemyIntent.BaseValue
//                   is the untagged base, and execution recomputes
//                   tag bonuses against the board the player left.
//                   Untagged units: BaseValue == Value, identical to
//                   pre-U2 behaviour by construction.
//
// Layer:          System (combat AI)
// Collaborators:  CombatManager.cs (main partial: enemy/player unit
//                 lists, movement helpers, UI refresh, FindNearest-
//                 PlayerUnit), Unit.cs (CurrentIntent, ChannelTile,
//                 intent display), HexTile.cs (SetThreatHighlight),
//                 UITheme.cs (TileThreat), CameraController (FocusOn)
//
// REMOVE from the main CombatManager file when adding this partial:
//   RunEnemyTurn, ActEnemyUnit, ActSoldier, ActBrute, ActDefender,
//   ActRanger, ActWizard.
// KEEP in the main file (this partial calls them):
//   MoveToDistance, MoveAwayFrom, CountAdjacentAllies, IsValidActor,
//   FindNearestPlayerUnit, ProcessStatusEffects, ApplyHazardDamage,
//   PerformAttack, PerformRangedAttack (legacy callers may remain).
// ============================================================

/// <summary>What an enemy has committed to (CombatManager.Commitment.cs). Tile is first so it
/// is the default for every intent that does not say otherwise.</summary>
public enum IntentCommitment
{
    Tile,
    Unit,
    Direction,
    Area,
    Reactive,
    Self
}

public enum IntentKind
{
    Attack,        // melee strike at a locked tile
    RangedAttack,  // ranged shot at a locked tile (LOS at execution)
    Channel,       // turn 1 of the wizard's two-turn blast (locked tile)
    Release,       // turn 2: the blast lands on the locked tile
    Guard,         // defender reposition + self armor
    Imbue,         // caster writes its element onto telegraphed ground next turn
    Shove,         // gust elite force-moves the player along a telegraphed path
    Unknown,
    Work           // C10: walks to an object and works or breaks it (CombatManager.WorkIntent.cs). Last, so no older value moves.
}

/// <summary>One enemy's locked plan for the coming enemy phase.</summary>
public class EnemyIntent
{
    // An ally is locked by identity. A field attack locks its ground and direction.
    internal Unit SupportTarget;
    internal int WakeStacks;
    internal int ArrivalCount = -1;
    internal bool HasTwoPredictions(Unit owner) => owner.FieldProfile == "astrologer_foregone" &&
        Kind == IntentKind.Channel && ThreatTiles.Count == 2;
    internal FieldAction? FieldMove;
    internal bool HasFieldStrike => FieldMove is FieldAction.StalledStrike or FieldAction.AisleShot or FieldAction.Intercept
        or FieldAction.CloseShot or FieldAction.Stonefall or FieldAction.SplitFire or FieldAction.Reprise
        or FieldAction.Hook or FieldAction.Withdraw or FieldAction.IceRun or FieldAction.FireRun or FieldAction.Shoulder;
    internal string FieldLabel => FieldMove switch
    {
        FieldAction.StalledStrike => "Stalled strike",
        FieldAction.LiveBeam => "Live beam",
        FieldAction.BlindSpot => "Blind spot",
        FieldAction.AisleShot => "Aisle shot",
        FieldAction.CloseShot => "Close shot",
        FieldAction.ArmBeam => "Arm beam",
        FieldAction.SplitFire => "Split fire",
        FieldAction.IceRun => "Ice run",
        FieldAction.FireRun => "Fire run",
        _ => FieldMove?.ToString()
    };
    internal bool KeepFieldPlan;
    internal Vector2I FieldOrigin, FieldStep;
    public IntentKind Kind = IntentKind.Unknown;
    /// <summary>Unit reference for orientation only (ranged kiting, chase fallback). Attacks resolve against TargetTile, never this.</summary>
    public Unit TargetUnit;
    /// <summary>The locked tile for Attack / RangedAttack / Channel / Release.</summary>
    public Vector2I? TargetTile;
    /// <summary>Tile (default): the blow lands on TargetTile. Unit: it follows TargetUnit, and
    /// TargetTile is kept on the mark's tile (CombatManager.Commitment.cs).</summary>
    public IntentCommitment Commitment = IntentCommitment.Tile;
    /// <summary>For a direction-locked intent: the hex direction it faced when it planned
    /// (CombatManager.Facing.cs). Null for every other intent.</summary>
    public Vector2I? LockedDirection;
    /// <summary>A brute's swing or body-check: the blow covers the three tiles to its front and
    /// follows its own mark between them (CombatManager.Facing.cs).</summary>
    public bool FrontArc;
    /// <summary>Tiles painted as threatened when revealed.</summary>
    public List<Vector2I> ThreatTiles = new();
    /// <summary>Damage / armor value shown when revealed. This is the plan-time telegraph,
    /// including behavior-tag bonuses as estimated at planning.</summary>
    public int Value;
    /// <summary>Untagged base value. Execution recomputes tag bonuses from this
    /// against the board as the player left it (U2). Equals Value for untagged units.</summary>
    public int BaseValue;
    /// <summary>Full details visible (value + threat tiles). Kind glyph shows regardless when ShowIntentKindByDefault.</summary>
    public bool Revealed;

    /// <summary>An unerring shot (the unerring behavior tag): no threat tiles, and it re-aims at
    /// <see cref="TargetUnit"/> when it fires. A redirect clears it, which locks the shot to the
    /// tile it was drawn to like any other.</summary>
    public bool Unerring;

    /// <summary>For <see cref="IntentKind.Imbue"/>: the element written onto every
    /// <see cref="ThreatTiles"/> tile at execution. None for every other kind.</summary>
    public TileElementType ImbueElement = TileElementType.None;

    /// <summary>The element reaction this intent would form if it resolved on the board
    /// as it stands (imbue intents only). Kept current by UpdateIntentDisplay; the
    /// nameplate draws it as a coloured tag.</summary>
    public ElementReaction PredictedReaction = ElementReaction.None;

    /// <summary>Lookahead (class_identity_chronomancer_v1 §2d): the kind and a short
    /// description of the enemy's NEXT beat, forecast at planning. Shown only once
    /// <see cref="NextRevealed"/> is set (Glimpse) or the unit is under permanent lookahead.</summary>
    public IntentKind NextKind = IntentKind.Unknown;
    public string NextNote = "";
    public bool NextRevealed;

    /// <summary>For <see cref="IntentKind.Shove"/>: tiles of shove (0 = the gust
    /// default) and the authored collision floor (0 = momentum only). A brute's
    /// body-check is 1 tile with a real collision; the gust is 3 tiles of momentum.</summary>
    public int ShoveTiles = 0;
    public int ShoveCollision = 0;

    /// <summary>For <see cref="IntentKind.Work"/>: one or two plain sentences saying
    /// what the unit will do to the board. Shown as the nameplate tooltip.</summary>
    public string WorkNote = "";

    /// <summary>A Work intent's title on the nameplate. Empty uses "Works an object".</summary>
    public string WorkTitle = "";

    /// <summary>Phase 3 (CombatManager.Lance.cs): which beat of a lancer's cycle this is, and the
    /// tile a charge committed from. A lancer moved off that tile loses its charge.</summary>
    public LanceBeat Lance = LanceBeat.None;
    /// <summary>Phase 4 (CombatManager.Brute.cs): a brute's Body Check or Groundbreaker.</summary>
    public BruteAct Brute = BruteAct.None;
    public Vector2I? LaneOrigin;
}

public partial class CombatManager
{
    // ── Tuning / configuration ───────────────────────────────────────────────

    /// <summary>True (default): intent KIND glyph always visible, details need a reveal. False: everything hidden until revealed.</summary>
    public bool ShowIntentKindByDefault = true;

    /// <summary>Stage 0A (enemy_combat_integration_v1). False (default): an unrevealed intent
    /// shows its kind glyph only. Its threat tiles and aim line need a reveal. True: the
    /// behaviour before 2026-12-14, every locked tile painted dim. A Work intent is revealed
    /// when planned and a deferred attack was pinned by the player, so both always show.</summary>
    [Export] public bool ShowIntentAimByDefault = false;

    /// <summary>PLACEHOLDER TELEMETRY (2026-07-27, testing phase). Adds a second
    /// line of ASCII markers under each enemy's intent glyph spelling out what the
    /// new systems are about to do: movement budget, behaviour tags, triggered
    /// abilities, caster rider. Deliberately ugly and deliberately not art: the
    /// tokens are plain ASCII because the Label3D font is only known to cover the
    /// handful of glyphs IntentGlyph already uses, and a box-drawing tofu is worse
    /// than no marker. Flip this off in the inspector for the clean one-line
    /// display. Replace with real iconography before ship.</summary>
    [Export] public bool ShowDebugIntentMarkers = true;

    private bool _markerLegendLogged = false;

    /// <summary>Camera beat before each enemy acts, so the glide arrives before the action lands.</summary>
    private const float EnemyFocusBeat = 0.4f;

    /// <summary>Bonus damage on the wizard's released channel blast.</summary>
    private const int ChannelReleaseBonus = 3;

    // The field casters' authored attacks already include the charged hit.
    // Other scripts retain the existing bonus, including the exam casters.
    private static bool IsFieldCaster(Unit enemy) =>
        enemy.FieldProfile is "astrologer_foregone" or "caster_arclance_savant"
            or "caster_ember_adept" or "caster_forge_warden" or "caster_grave_caller"
            or "caster_hourglass_magus" or "caster_mind_render" or "caster_thornspeaker"
            or "caster_veil_witch";

    private static int ChannelDamage(Unit enemy)
    {
        int damage = enemy.AttackDamage > 0 ? enemy.AttackDamage : 4;
        return IsFieldCaster(enemy) ? damage : damage + ChannelReleaseBonus;
    }

    private static bool AlwaysShowPlan(Unit enemy) =>
        enemy.CurrentIntent.Kind == IntentKind.Work ||
        (enemy.FieldProfile is "astrologer_foregone" or "caster_mind_render" or "veil_warper" &&
         enemy.CurrentIntent.Kind is IntentKind.Channel or IntentKind.Release) ||
        (enemy.FieldProfile is "caster_pyre_tender" or "caster_rimecaller" &&
         enemy.CurrentIntent.Kind == IntentKind.Imbue);

    /// <summary>Armor a Guard intent grants its owner.</summary>
    private const int GuardArmorValue = 2;

    // Glyphs chosen from ranges Label3D fonts reliably cover (the project
    // already renders ✦ ✧ ● ◆). Swap here if any draw as boxes.
    private static string IntentGlyph(IntentKind kind) => kind switch
    {
        IntentKind.Attack => "▲",
        IntentKind.RangedAttack => "►",
        IntentKind.Channel => "✦",
        IntentKind.Release => "✸",
        IntentKind.Guard => "◆",
        IntentKind.Imbue => "◈",
        IntentKind.Shove => "»",
        IntentKind.Work => "●",
        _ => "?"
    };

    private readonly HashSet<Vector2I> _paintedThreatTiles = new();

    /// <summary>Floating reticle glyphs over threatened tiles, keyed by coord.
    /// Markers, not tints: the threat TINT layers under the move-zone overlay
    /// and disappears whenever the locked tile is inside the player's movement
    /// range (which, for shots aimed at player units, is nearly always).</summary>
    private readonly Dictionary<Vector2I, Label3D> _threatMarkers = new();

    /// <summary>Victim of the most recent ResolveStrike, read by the channel-release
    /// slow rider so dodges/redirects carry the rider to the right unit (or nobody).</summary>
    internal Unit LastStrikeVictim;

    // ════════════════════════════════════════════════════════════════════════
    // PLANNING: runs at the end of each enemy phase (and once after
    // deployment), so intents are visible for the entire player turn.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Locks a fresh intent for every living enemy and refreshes displays.
    /// Call from: (1) deployment confirmation / first player turn start,
    /// (2) the tail of RunEnemyTurn (already wired below). Safe to call
    /// redundantly.
    /// </summary>
    public void PlanAllEnemyIntents()
    {
        // The Third Eye (Scrying Chambers doctrine, design §15): on expedition,
        // every enemy's intent is read in full, as the Namer's true name does.
        bool thirdEye = PlayerSession.IsOnExpedition && LoreHalls.ThirdEyeActive(SaveManager.ActiveSave);
        _fieldLandings.Clear();
        _benchTargets.Clear();
        _markedGround.Clear();
        BeginTargetSpread();   // 0F: who is already being attacked (CombatManager.TargetSpread.cs)
        foreach (var enemy in EnemiesInActionOrder())   // they plan in the order they will act
        {
            if (!IsValidActor(enemy))
                continue;
            if (thirdEye || State.FixedHourActive)
                enemy.IntentPermanentlyRevealed = true;

            if (enemy.CurrentIntent?.KeepFieldPlan != true)
            {
                enemy.AttackTiming = IntentTiming.Normal;
                enemy.CurrentIntent = PlanIntent(enemy);
            }
            EnemyIntent action = enemy.CurrentIntent;
            if (action?.FieldMove is FieldAction.Shoulder or FieldAction.FireRun or FieldAction.IceRun)
                _fieldLandings.Add(action.TargetTile.Value - action.FieldStep);
            if (action?.FieldMove is FieldAction.Hook or FieldAction.Withdraw or FieldAction.Intercept)
                _fieldLandings.Add(action.FieldStep);
            if (action?.FieldMove is FieldAction.Screen or FieldAction.Regroup or FieldAction.Orbit or FieldAction.Occupy)
                _fieldLandings.Add(action.TargetTile.Value);
            if (enemy.FieldProfile == "engineer_bench_turret" && action?.TargetUnit != null)
                _benchTargets.Add(action.TargetUnit);
            if (action?.Kind == IntentKind.Imbue && enemy.FieldProfile is "caster_pyre_tender" or "caster_rimecaller")
                _markedGround.UnionWith(action.ThreatTiles);
            ApplyTargetSpread(enemy);   // 0F: it may leave a crowded target to the others

            if (enemy.CurrentIntent != null)
                enemy.CurrentIntent.Revealed = enemy.IntentPermanentlyRevealed
                    || AlwaysShowPlan(enemy);
            ForecastNextBeat(enemy);   // lookahead (chronomancer §2d), hidden until revealed

            UpdateIntentDisplay(enemy);
        }

        LogMarkerLegend();
        RefreshThreatTiles();

        foreach (var enemy in enemyUnits)
        {
            // An unerring shot has no marked tile to step off, so it never raises the
            // marked-ground explanation.
            // The Mage Sight explanation: offered once there is a plan the player cannot read.
            if (IsValidActor(enemy) && enemy.CurrentIntent != null && !enemy.CurrentIntent.Revealed
                && !enemy.CurrentIntent.Unerring && !AimShownByDefault)
            {
                RegisterManager.Fire("combat.tile_intent");
                break;
            }
        }
    }

    // ── U2: BehaviorKey → planner map. The catalog here must stay in sync with
    // UnitRegistry.AssertParityAndRoundTrip's knownKeys oracle. Adding a roster
    // key (units doc §13, U3+) = one entry here + one handler method.
    private Dictionary<string, Func<Unit, EnemyIntent>> _behaviorPlanners;
    private readonly HashSet<string> _warnedBehaviorKeys = new();

    private EnemyIntent PlanIntent(Unit enemy)
    {
        ReleaseEmptyPost(enemy);
        // Not Me (Enchanter): while this enemy plans, units it is Named away from read
        // as untargetable to every planner (Unit.HasStatus).
        var prev = Unit.PlanningFor;
        Unit.PlanningFor = enemy;
        try { return CommitPlan(enemy, TelegraphBreach(enemy, PlanIntentCore(enemy))); }   // C10: a breach is shown as Work
        finally { Unit.PlanningFor = prev; }
    }

    private EnemyIntent PlanIntentCore(Unit enemy)
    {
        _behaviorPlanners ??= new Dictionary<string, Func<Unit, EnemyIntent>>(StringComparer.OrdinalIgnoreCase)
        {
            { "melee_advance",           PlanSoldier },
            { "melee_target_highest_hp", PlanBrute },
            { "hold_until_near",         PlanDefender },
            { "ranged_kite",             PlanRanger },
            { "ranged_charge",           PlanWizard },
            { "melee_hunt_wounded",      PlanStalker },   // units doc §4 'stalker'
            { "hold_ground",             PlanHoldGround }, // U3a: cycle-only wind-up beat
            { "imbue",                   PlanImbue },      // tile_interaction §7: telegraphed ground imbue
            { "shove",                   PlanShove },      // tile_interaction §7: telegraphed gust push
            { "warp_channeler",          PlanWarpChanneler }, // city siege: interruptible teleport assault
            { "lane_charge",             PlanLancer },     // phase 3: the lancer's straight charge (CombatManager.Lance.cs)
            { "hunt_ward",               PlanHuntWard },   // O3: protect-objective pressure
            { "hold_post",               PlanHoldPost },   // C3: runtime-only, assigned per fight (CombatManager.Posts.cs)
            { "light_signal",            PlanLightSignal }, // C9: runtime-only, the Signal Fire's runner (CombatManager.SignalFire.cs)
            { "man_winch",               PlanManWinch },    // C9: runtime-only, the barricade's gate keeper (CombatManager.GateKeeper.cs)
            { "inert",                   _ => null },      // C4 (E-1): a target that never acts; its abilities still fire
        };

        // Portal strike (campus corruption, SiegeBlight): a unit picked as a blight
        // ritualist runs the ritual routine whatever its authored key, because the
        // role is assigned per fight, not per unit type.
        if (IsRitualist(enemy))
            return ApplyPlanTags(enemy, PlanBlightRitualist(enemy));

        // U3a: an authored IntentCycle overrides BehaviorKey for THIS activation.
        // The index counts COMPLETED beats and is advanced in RunEnemyTurn, never
        // here. PlanAllEnemyIntents runs at the tail of every enemy phase and would
        // otherwise burn a beat per planning pass rather than per action.
        string key = CycleKeyFor(enemy);

        if (!_behaviorPlanners.TryGetValue(key ?? "", out var planner))
        {
            // Fail loudly once per unknown key, then run the safest routine.
            // The registry assertion catches authored typos before they get here.
            if (_warnedBehaviorKeys.Add(key ?? ""))
                GD.PrintErr($"[EnemyAI] Unknown behaviour key '{key}' on {enemy.Name}. Falling back to melee_advance.");
            planner = PlanSoldier;
        }

        if (enemy.FieldProfile.Length > 0 && key == enemy.BehaviorKey && enemy.CurrentTile != null &&
            key is "melee_advance" or "ranged_kite" or "hold_until_near" or "melee_target_highest_hp")
        {
            EnemyIntent field = PlanField(enemy);
            if (field != null)
            {
                SetPlanNote(enemy, field.FieldLabel);
                return field;
            }
        }
        return ApplyPlanTags(enemy, planner(enemy));
    }

    /// <summary>U3a: which planner key drives this activation. An empty cycle, which
    /// is every unit authored before U3a, returns BehaviorKey, so this is a no-op for
    /// the entire existing roster. A non-looping cycle that has run out also falls
    /// through to BehaviorKey, which is what makes "opening" scripts expressible
    /// (wind up once, then fight normally forever).</summary>
    private static string CycleKeyFor(Unit enemy)
    {
        int n = enemy.IntentCycle?.Count ?? 0;
        if (n == 0)
            return enemy.BehaviorKey;
        if (!enemy.CycleLoops && enemy.IntentCycleIndex >= n)
            return enemy.BehaviorKey;                 // script spent
        return enemy.IntentCycle[enemy.IntentCycleIndex % n];
    }

    /// <summary>U3d: rounds remaining until an everyNRounds ability next fires. The
    /// cadence is evaluated as roundNumber % n == 0 against the GLOBAL counter, so this
    /// is exact rather than an estimate, which is what lets the marker promise it.</summary>
    private int RoundsUntilCadence(UnitAbilityDef ab)
    {
        int n = Math.Max(1, ab.GetIntParam("n", 2));
        int rem = n - (roundNumber % n);
        return rem == n ? 0 : rem;     // 0 = fires on the round now being planned
    }

    /// <summary>U3c: swaps a unit onto another definition's profile: stats,
    /// behaviour key, tags, abilities and colour. Health carries across as a
    /// FRACTION, not reset: a Guardian that breaks open at 20% must not heal by
    /// transforming. Once per combat. The cycle index resets so the new profile's
    /// script, if it has one, starts at beat 1.</summary>
    private void ApplyPendingProfile(Unit enemy)
    {
        if (enemy == null || string.IsNullOrEmpty(enemy.PendingProfileId))
            return;
        var def = UnitRegistry.Get(enemy.PendingProfileId);
        enemy.PendingProfileId = "";
        if (def == null)
            return;

        float frac = enemy.Stats.MaxHealth > 0
                   ? (float)enemy.Stats.Health / enemy.Stats.MaxHealth : 1f;
        enemy.Stats.MaxHealth = def.MaxHealth;
        enemy.Stats.Health = Mathf.Clamp(Mathf.RoundToInt(def.MaxHealth * frac), 1, def.MaxHealth);
        enemy.Stats.Armor = def.Armor;
        enemy.Stats.BaseSpeed = def.BaseSpeed;
        enemy.Readiness = def.Readiness;
        enemy.MinimumRange = def.MinimumRange;
        enemy.AreaRadius = def.AreaRadius;
        enemy.AttackRange = def.AttackRange;
        enemy.AttackDamage = def.AttackDamage;
        enemy.BehaviorKey = def.BehaviorKey;
        enemy.BehaviorTags = new List<string>(def.BehaviorTags);
        enemy.ImbueOnHit = MapRecipe.ParseElement(def.ImbueOnHit);  // "" → None
        enemy.Abilities = def.Abilities;
        enemy.IntentCycle = new List<string>(def.IntentCycle);
        enemy.CycleLoops = def.CycleLoops;
        enemy.IntentCycleIndex = 0;
        enemy.MaxActionPoints = def.BaseSpeed + MartialAPCosts.AttackCost(def.AttackRange);
        enemy.CurrentActionPoints = enemy.MaxActionPoints;
        enemy.RecacheSelfAuras();
        enemy.SetBodyColor(def.BodyColor);
        enemy.HasModeShifted = true;
        enemy.RefreshHealthBar();

        string msg = UIContent.FormatLogLine(enemy.Name, "Mode Shift",
            $"becomes {def.ThreatLabel}", $"{enemy.Stats.Health}/{enemy.Stats.MaxHealth} HP");
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
        RefreshEnemyRoster();
    }

    /// <summary>U3a: cycle-only planner. Brace, strike nothing. Guard is the one
    /// IntentKind that already resolves to a non-offensive action, so a script that
    /// wants a wind-up beat (the Lagavulin opening) spends it here rather than
    /// inventing a new kind. Deliberately NOT authorable as a BehaviorKey: a unit
    /// whose only routine is hold_ground would never fight, and the registry
    /// validator rejects it outside an IntentCycle.</summary>
    private EnemyIntent PlanHoldGround(Unit enemy)
    {
        return new EnemyIntent
        {
            Kind = IntentKind.Guard,
            TargetUnit = enemy,
            Value = GuardArmorValue,
            BaseValue = GuardArmorValue
        };
    }

    /// <summary>tile_interaction §7 (telegraphed imbue intent). A cycle-only beat: the
    /// caster spends its turn writing ITS element (<see cref="Unit.ImbueOnHit"/>) onto
    /// the ground under/around the nearest player, telegraphed a full round ahead via
    /// the normal ThreatTiles pipeline. Imbuing GROUND is telegraph-honest, because the tiles
    /// cannot move between plan and execution the way an attack's victim can, so the
    /// player sees exactly where the terrain will change and can vacate it (area
    /// denial) or accept it. A unit with no element cannot imbue, so the beat falls
    /// back to a ranged plan rather than wasting the activation.
    ///
    /// Area is the aim tile + its walkable, non-water neighbours (radius 1). That
    /// footprint is the primary balance knob for the pack-tuning pass. Shrink to the
    /// centre tile for a precise curse, or promote to a per-unit radius later.</summary>
    private EnemyIntent PlanImbue(Unit enemy)
    {
        var element = enemy.ImbueOnHit;
        if (element == TileElementType.None)
            return PlanRanger(enemy);          // nothing to write, so act normally

        var target = FindNearestPlayerUnit(enemy);
        if (target?.CurrentTile == null)
            return PlanRanger(enemy);

        var center = target.CurrentTile.Axial;
        var enemyPos = enemy.CurrentTile?.Axial ?? center;

        // Footprint: the aim tile plus the imbuable neighbours NEAREST the caster,
        // capped small (4 total) so a repeatable cast denies a chokepoint without
        // carpeting the map. This is the fix for the 7-tiles-per-cast pile-up seen in
        // playtest. This cap is the primary balance knob for hazard-layer enemies.
        bool patch = enemy.FieldProfile is "caster_pyre_tender" or "caster_rimecaller";
        int maxTiles = patch ? (enemy.FieldProfile == "caster_pyre_tender" ? 1 : 2) : 4;
        var area = new List<Vector2I>();
        if (!patch && IsImbuableTile(center))
            area.Add(center);
        var neighbours = grid.GetNeighbors(center);
        neighbours.Sort((a, b) => grid.Distance(enemyPos, a).CompareTo(grid.Distance(enemyPos, b)));
        foreach (var n in neighbours)
        {
            if (area.Count >= maxTiles)
                break;
            if (!IsImbuableTile(n)) continue;
            if (patch && (grid.GetTile(n).IsOccupied || grid.Distance(enemyPos, n) > enemy.AttackRange ||
                !grid.HasLineOfSight(enemyPos, n) || enemy.LastShot == n ||
                (area.Count > 0 && grid.Distance(area[0], n) != 1) || !PreservesZoneRoute(area, n)))
                continue;
            area.Add(n);
        }
        if (area.Count == 0)
            return PlanRanger(enemy);           // nowhere writable near the mark

        return new EnemyIntent
        {
            Kind = IntentKind.Imbue,
            TargetUnit = target,
            TargetTile = patch ? area[0] : center,
            ThreatTiles = area,
            ImbueElement = element,
            Value = 0,
            BaseValue = 0
        };
    }

    /// <summary>A tile the imbue intent may write to: on the board, walkable, unblocked,
    /// not open water (real map water superseded the Water element; §2 ruling 10.1).</summary>
    private bool IsImbuableTile(Vector2I coord)
    {
        var t = grid.GetTile(coord);
        return t != null && t.IsWalkable && !t.IsBlocked
               && t.TerrainType != TileTerrainType.Water;
    }

    /// <summary>Tiles a gust elite shoves its victim, and how far. The shove itself
    /// deals no damage. The threat is WHERE you land (fire sear, ice slide, a
    /// collision, a fall), which the whole tile-interaction stack resolves for free
    /// because the push runs through Forced PlaceOnTile.</summary>
    private const int ShoveDistance = 3;

    /// <summary>tile_interaction §7 (telegraphed shover elite). Force-moves the player
    /// along a telegraphed path, weaponising the board: a gust that throws you onto
    /// your own fire, across an ice sheet, off a ledge. Locks the victim's tile like an
    /// attack, so the player DODGES by stepping off it before the enemy turn. Only
    /// plans when a mark is within reach; otherwise advances to close the gap.</summary>
    private EnemyIntent PlanShove(Unit enemy)
    {
        if (enemy?.CurrentTile == null)
            return PlanSoldier(enemy);
        var target = FindNearestPlayerUnit(enemy);
        if (target?.CurrentTile == null)
            return PlanSoldier(enemy);

        var shoverPos = enemy.CurrentTile.Axial;
        if (enemy.FieldProfile == "gale_caller" && !target.IsTaunting &&
            !HasTargetOverride(enemy) && GateTargets(enemy) == null)
        {
            target = playerUnits.Where(FieldTarget)
                .Where(p => grid.Distance(p.CurrentTile, enemy.CurrentTile) <= enemy.AttackRange)
                .OrderByDescending(p => PushWorth(enemy, p, shoverPos, ShoveDistance, out _))
                .FirstOrDefault() ?? target;
            if (enemy.FieldActions % 2 == 1 && !enemyUnits.Any(a => a != enemy &&
                IsValidActor(a) && a.AttackDamage > 0)) return PlanRanger(enemy);
        }
        int reach = Math.Max(1, enemy.AttackRange);
        if (grid.Distance(shoverPos, target.CurrentTile.Axial) > reach)
            return PlanSoldier(enemy);          // out of gust range, so close in first

        var path = ResolveShovePath(target, shoverPos, ShoveDistance, apply: false, ctx: null);
        var threat = new List<Vector2I> { target.CurrentTile.Axial };
        threat.AddRange(path);

        return new EnemyIntent
        {
            Kind = IntentKind.Shove,
            TargetUnit = target,
            TargetTile = target.CurrentTile.Axial,   // locked: leave this tile to dodge
            ThreatTiles = threat,
            Value = ShoveDistance,
            BaseValue = ShoveDistance
        };
    }

    /// <summary>Predicts (apply=false) or performs (apply=true) a shove through the
    /// shared resolver (forced_movement_v1): a straight line away from the shover,
    /// stopping at the first obstacle, unit, cask, edge, or cliff, with momentum
    /// collision damage. The telegraph uses <see cref="ForcedMove.Predict"/>, so the
    /// tiles the player sees are the tiles the gust will cross (slides and anchors
    /// that only exist at resolution can still shorten or bend the real path).</summary>
    private List<Vector2I> ResolveShovePath(Unit victim, Vector2I shoverPos, int distance, bool apply, MoveContext ctx, int collision = 0)
    {
        if (victim?.CurrentTile == null)
            return new List<Vector2I>();
        var dir = ForcedMove.StepAwayFrom(grid, shoverPos, victim.CurrentTile.Axial);
        if (!apply)
            return ForcedMove.Predict(grid, victim, dir, distance);

        var before = victim.CurrentTile.Axial;
        var r = ForcedMove.Push(grid, victim, dir, distance, collision, ctx, m => combatUI?.AppendActionLog(m));
        var path = new List<Vector2I>();
        var cur = before;
        for (int i = 0; i < r.Pushed; i++)
        {
            cur += dir;
            path.Add(cur);
        }
        return path;
    }

    private async Task ExecuteShoveIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || enemy.CurrentTile == null)
            return;

        // A body-check (1 tile) is a melee act: close to the locked tile first, pay
        // the melee AP, and whiff if the victim is no longer adjacent.
        if (intent.ShoveTiles == 1 && intent.TargetTile.HasValue)
        {
            if (grid.Distance(enemy.CurrentTile.Axial, intent.TargetTile.Value) > 1 && MayMove(enemy, out _))
                await MoveTowardTile(enemy, intent.TargetTile.Value, quiet: true);
            if (IsValidActor(enemy))
                FrontArcTile(enemy, intent, intent.TargetTile.Value);   // the shove follows its mark across the front
            if (!IsValidActor(enemy) || grid.Distance(enemy.CurrentTile.Axial, intent.TargetTile.Value) > 1)
            {
                combatUI?.AppendActionLog($"{enemy.Name} lunges at empty air.");
                return;
            }
            if (!enemy.TrySpendAP(MartialAPCosts.AttackMelee))
            {
                combatUI?.AppendActionLog($"{enemy.Name} has no AP left to shove.");
                return;
            }
        }

        // Re-acquire the victim on the LOCKED tile. If they stepped off it, the gust
        // catches empty ground (the telegraphed dodge).
        Unit victim = intent.TargetTile.HasValue
            ? grid.GetTile(intent.TargetTile.Value)?.Occupant : null;
        if (victim == null || !GodotObject.IsInstanceValid(victim) || !victim.Stats.IsAlive
            || victim.TeamId == enemy.TeamId)
        {
            string miss = $"{enemy.Name}'s gust catches only empty ground.";
            GD.Print(miss);
            combatUI?.AppendActionLog(miss);
            return;
        }

        if (ClauseStruck(enemy))
        {
            LogClause(enemy, "push");   // a shove is all rider: nobody moves
            return;
        }

        int tiles = intent.ShoveTiles > 0 ? intent.ShoveTiles : ShoveDistance;
        var ctx = new MoveContext(grid);
        var path = ResolveShovePath(victim, enemy.CurrentTile.Axial, tiles, apply: true, ctx: ctx, collision: intent.ShoveCollision);
        string msg = tiles == 1
            ? $"{enemy.Name} body-checks {victim.Name}."
            : $"{enemy.Name} hurls {victim.Name} {path.Count} tile(s) back.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
        if (path.Count > 0)
            await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }

    private EnemyIntent PlanSoldier(Unit enemy)
    {
        Unit target = FindNearestPlayerUnit(enemy);
        if (target?.CurrentTile == null)
            return null;

        Vector2I tile = target.CurrentTile.Axial;
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
        return new EnemyIntent
        {
            Kind = IntentKind.Attack,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = dmg,
            BaseValue = dmg
        };
    }

    /// <summary>O3 (2026-08-13): the ward-seeker. Built on playtest evidence
    /// (spec §3.5's deferred ruling, threshold met same day): default planners
    /// only struck the ward when it happened to be nearest, so protect fights
    /// carried no pressure. Hunts the objective ward through everything except
    /// spell-level target overrides (RedirectAll/decoys rewrite reality, not
    /// preference; the Stalker rule). Taunt does NOT divert it, same ruling as
    /// Stalker: taunt nudges nearest-selection, and ignoring nearest-selection
    /// is this key's identity. Body-blocking, shields, and heals are the
    /// counterplay, which is exactly the protect toolkit. No ward standing →
    /// behaves as melee_advance (authored hunters stay useful in reuse).</summary>
    private EnemyIntent PlanHuntWard(Unit enemy)
    {
        var target = FindTargetOverride(enemy);
        if (target == null && _wardUnit != null && IsInstanceValid(_wardUnit)
            && _wardUnit.Stats.IsAlive && _wardUnit.CurrentTile != null
            && !_wardUnit.HasStatus("untargetable"))
            target = enemy.FieldProfile == "fracture_keeper" ? WardApproachTarget(enemy) : _wardUnit;

        if (target?.CurrentTile == null)
            return PlanSoldier(enemy);   // no ward, no override → ordinary advance

        var tile = target.CurrentTile.Axial;
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
        return new EnemyIntent
        {
            Kind = IntentKind.Attack,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = dmg,
            BaseValue = dmg
        };
    }

    /// <summary>The units doc's 'stalker' routine: ignores nearest-target selection
    /// and hunts the lowest-current-HP player unit. That is assassin pressure that punishes
    /// leaving a wounded unit exposed. Spell-level target overrides (RedirectAll,
    /// decoy auras) still apply, because they rewrite reality, not preference. Taunting
    /// does NOT divert it: taunt is a nearest-selection nudge, and ignoring
    /// nearest-selection is this key's entire identity (ruling logged here).</summary>
    private EnemyIntent PlanStalker(Unit enemy)
    {
        var target = FindTargetOverride(enemy);

        if (target == null)
        {
            int worstHp = int.MaxValue;
            List<Unit> gate = GateTargets(enemy);   // null unless a gate stands (CombatManager.SiegeDoors.cs)
            foreach (var player in playerUnits)
            {
                if (player == null || !IsInstanceValid(player))
                    continue;
                if (!player.Stats.IsAlive || player.CurrentTile == null)
                    continue;
                if (player.HasStatus("untargetable"))
                    continue;
                if (gate != null && !gate.Contains(player))
                    continue;
                int score = player.Stats.Health;
                if (enemy.FieldProfile == "wenna_invigilator")
                    score = 10000 * score / Math.Max(1, player.Stats.MaxHealth);
                if (enemy.FieldProfile == "frost_stalker" && score < player.Stats.MaxHealth &&
                    (player.CurrentTile.IsSlick || grid.GetNeighbors(player.CurrentTile.Axial)
                        .Any(at => grid.GetTile(at).IsSlick)))
                    score -= 10000;
                if (score < worstHp || (score == worstHp && enemy.FieldProfile == "wenna_invigilator"
                    && target != null && DistanceToObjective(player.CurrentTile.Axial) < DistanceToObjective(target.CurrentTile.Axial)))
                {
                    worstHp = score;
                    target = player;
                }
            }
        }

        if (target?.CurrentTile == null)
            return null;

        // Targeting evidence for console transcripts (Session F finding: absolute
        // current HP is the metric, so a full-HP 14/14 companion outranks a wounded
        // 15/20 wizard. Doc-specified; kill-proximity, not wound-seeking.)
        GD.Print($"[Stalker] {enemy.Name} marks {target.Name} " +
                 $"({target.Stats.Health}/{target.Stats.MaxHealth} HP, lowest current).");

        var tile = target.CurrentTile.Axial;
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
        return new EnemyIntent
        {
            Kind = IntentKind.Attack,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = dmg,
            BaseValue = dmg
        };
    }

    // ── U2: plan-time tag pass (retargeting + telegraph estimates) ──────────

    /// <summary>Applies behavior-tag effects that belong to PLANNING: the scout
    /// break-off retarget, and telegraph (Value) estimates for pack/charge.
    /// Execution recomputes damage bonuses from BaseValue against the real board.</summary>
    private EnemyIntent ApplyPlanTags(Unit enemy, EnemyIntent intent)
    {
        if (intent == null || enemy.BehaviorTags.Count == 0)
            return intent;

        bool isStrike = intent.Kind is IntentKind.Attack or IntentKind.RangedAttack;

        // scout: when 2+ player units crowd within 2 tiles, break off and re-aim at
        // the nearest player unit OUTSIDE that radius (the flank target). If every
        // living target is crowding it, keep the original mark.
        if (isStrike && enemy.HasBehaviorTag("scout") && enemy.CurrentTile != null)
        {
            int crowding = 0;
            foreach (var player in playerUnits)
            {
                if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive || player.CurrentTile == null)
                    continue;
                if (grid.Distance(enemy.CurrentTile, player.CurrentTile) <= 2)
                    crowding++;
            }

            if (crowding >= 2)
            {
                Unit flankTarget = null;
                int bestDist = int.MaxValue;
                foreach (var player in playerUnits)
                {
                    if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive || player.CurrentTile == null)
                        continue;
                    if (player.HasStatus("untargetable"))
                        continue;
                    int d = grid.Distance(enemy.CurrentTile, player.CurrentTile);
                    if (d > 2 && d < bestDist)
                    { bestDist = d; flankTarget = player; }
                }

                if (flankTarget != null)
                {
                    var flankTile = flankTarget.CurrentTile.Axial;
                    intent.TargetUnit = flankTarget;
                    intent.TargetTile = flankTile;
                    intent.ThreatTiles.Clear();
                    intent.ThreatTiles.Add(flankTile);
                }
            }
        }

        // Telegraph estimates for damage tags (melee strikes only). These are
        // estimates by design: the locked VALUE the player reads. Execution
        // recomputes against the board they rearranged.
        if (intent.Kind == IntentKind.Attack && enemy.CurrentTile != null)
        {
            int estimate = intent.BaseValue;

            if (enemy.HasBehaviorTag("pack") &&
                CountAdjacentPackAllies(enemy, enemy.CurrentTile.Axial) > 0)
                estimate += 1;

            if (enemy.FieldCooldown == 0 && enemy.HasBehaviorTag("charge") && intent.TargetTile.HasValue)
            {
                // (2026-07-27) Predict against the REAL envelope: AP-after-reserve x
                // EffectiveMoveRange, charge bonus included, not the raw AP count.
                // The old check compared tiles against action points, which only
                // happened to line up while a move action was worth one hex.
                int dist = grid.Distance(enemy.CurrentTile.Axial, intent.TargetTile.Value);
                bool boar = enemy.FieldProfile == "wildlife_boar";
                if (dist > (boar ? 2 : 1) && dist - 1 <= PredictedMoveTiles(enemy))
                    estimate += boar ? 3 : 1;
            }

            intent.Value = estimate;
        }

        // unerring (2026-10-27): the shot finds its mark wherever it stands, so there is no
        // tile to mark. ExecuteRangedIntent re-aims it at TargetUnit when it fires. Last, so
        // it also clears a tile another tag aimed.
        if (intent.Kind == IntentKind.RangedAttack && enemy.HasBehaviorTag("unerring"))
        {
            intent.Unerring = true;
            intent.ThreatTiles.Clear();
        }

        return intent;
    }

    /// <summary>Living pack-tagged allies adjacent to <paramref name="coord"/>
    /// (excluding the unit itself). Both the damage check and the movement
    /// preference read this.</summary>
    private int CountAdjacentPackAllies(Unit unit, Vector2I coord)
    {
        int count = 0;
        foreach (var neighbor in grid.GetNeighbors(coord))
        {
            var occ = grid.GetTile(neighbor)?.Occupant;
            if (occ == null || occ == unit)
                continue;
            if (occ.TeamId == unit.TeamId && occ.Stats.IsAlive && occ.HasBehaviorTag("pack"))
                count++;
        }
        return count;
    }

    private EnemyIntent PlanBrute(Unit enemy)
    {
        // Brute targeting: highest current HP among living player units.
        Unit target = null;
        int bestHp = -1;
        List<Unit> gate = GateTargets(enemy);   // null unless a gate stands (CombatManager.SiegeDoors.cs)
        foreach (var u in playerUnits)
        {
            if (u == null || !IsInstanceValid(u) || !u.Stats.IsAlive || u.CurrentTile == null)
                continue;
            if (gate != null && !gate.Contains(u))
                continue;
            if (u.Stats.Health > bestHp)
            { bestHp = u.Stats.Health; target = u; }
        }

        if (target == null)
            return null;

        var tile = target.CurrentTile.Axial;
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;

        // Body-check (forced_movement_v1 §3): an adjacent brute shoves instead of
        // swinging when the shove lands somewhere that hurts more than the swing
        // would: into a cask or brazier, onto a hazard, or off a drop.
        // Phase 4: a Body Check or a Groundbreaker when it is worth more than the swing
        // (CombatManager.Brute.cs). PlanBodyCheck below is no longer called from here.
        var shove = PlanBruteDisplacement(enemy, target, dmg);
        if (shove != null)
            return shove;

        return new EnemyIntent
        {
            Kind = IntentKind.Attack,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = dmg,
            BaseValue = dmg
        };
    }

    /// <summary>Collision floor a martial body-check carries: half the shover's
    /// attack, at least 2. Shared by the player's Ctrl+click shove and the brute.</summary>
    public static int BodyCheckCollision(Unit shover)
        => Math.Max(2, (shover?.AttackDamage ?? 4) / 2);

    /// <summary>A 1-tile shove intent when the shove is worth more than a swing, else null.
    /// Worth it: the victim would hit a cask or brazier (it detonates or spills), land
    /// on a hazard tile, or fall two or more height steps. A plain wall collision is
    /// half damage for the same AP, so it stays a swing.</summary>
    private EnemyIntent PlanBodyCheck(Unit enemy, Unit target, int swingDmg)
    {
        if (enemy?.CurrentTile == null || target?.CurrentTile == null)
            return null;
        if (grid.Distance(enemy.CurrentTile.Axial, target.CurrentTile.Axial) != 1)
            return null;

        var dir = ForcedMove.StepAwayFrom(grid, enemy.CurrentTile.Axial, target.CurrentTile.Axial);
        var next = grid.GetTile(target.CurrentTile.Axial + dir);
        if (next == null)
            return null;

        int collision = BodyCheckCollision(enemy);
        int estimate = 0;
        string why = null;

        if (next.IsOccupied && next.Occupant != null && next.Occupant.IsMapObject
            && (next.Occupant.MapObjectKind == "powder_cask" || next.Occupant.MapObjectKind == "ember_brazier"))
        {
            estimate = collision + 4;   // the object's own death effect on top
            why = next.Occupant.DisplayName;
        }
        else if (next.CanEnter(target) && next.Height - target.CurrentTile.Height < 2)
        {
            int drop = target.CurrentTile.Height - next.Height;
            if (drop >= 2)
            { estimate = 3 * drop; why = "the drop"; }
            else if (next.IsHazardous)
            { estimate = 2 + 2; why = "the fire"; }   // sear on entry plus standing in it
        }

        if (why == null || estimate <= swingDmg)
            return null;

        var threat = new List<Vector2I> { target.CurrentTile.Axial };
        if (next.CanEnter(target))
            threat.Add(next.Axial);
        return new EnemyIntent
        {
            Kind = IntentKind.Shove,
            TargetUnit = target,
            TargetTile = target.CurrentTile.Axial,
            ThreatTiles = threat,
            Value = estimate,
            BaseValue = estimate,
            ShoveTiles = 1,
            ShoveCollision = collision,
        };
    }

    private EnemyIntent PlanDefender(Unit enemy)
    {
        // Phase 2: a defender with a living ward bashes, interposes or braces.
        if (enemy.BraceSuppressed)
            return PlanSoldier(enemy);
        var wardPlan = PlanWardDefender(enemy);
        if (wardPlan != null)
            return wardPlan;

        // Adjacent player at plan time → telegraph a locked strike on it.
        foreach (var neighbor in grid.GetNeighbors(enemy.CurrentTile.Axial))
        {
            var occ = grid.GetTile(neighbor)?.Occupant;
            if (occ != null && occ.TeamId != enemy.TeamId && occ.Stats.IsAlive)
            {
                int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
                return new EnemyIntent
                {
                    Kind = IntentKind.Attack,
                    TargetUnit = occ,
                    TargetTile = neighbor,
                    ThreatTiles = { neighbor },
                    Value = dmg,
                    BaseValue = dmg
                };
            }
        }

        // (2026-07-29 ward rework) A defender BOUND to a living ward does not
        // hunt. It closes on the WARD (Guard intent below; ExecuteGuardIntent
        // walks it in, and MayMove plants it on arrival). Only an unbound or
        // BEREAVED defender (ward slain) takes the advance-and-strike path.
        var boundWard = enemy.HasBehaviorTag("bulwark") ? GetBulwarkWard(enemy) : null;

        // (2026-07-27) Nothing adjacent → ADVANCE AND STRIKE. This key used to
        // return Guard here unconditionally, which meant a hold_until_near unit
        // never closed a single tile in its life: it attacked only what was already
        // adjacent at plan time, and its only movement (ExecuteGuardIntent) was
        // toward its own ALLIES. Ignoring it was free, and it farmed +2 armor a turn,
        // a 1:1 consumable damage pool, for the whole fight while contributing
        // nothing. It is now a slow armoured soldier: it walks at you and swings.
        //
        // Identity kept vs melee_advance: the adjacency check above wins FIRST, so a
        // defender never abandons the foe beside it to chase a nearer one. It holds
        // the ground it is standing on; it just no longer waits forever to be given
        // some.
        if (boundWard == null && MayMove(enemy, out _))
        {
            var mark = FindNearestPlayerUnit(enemy);
            if (mark?.CurrentTile != null)
            {
                var markTile = mark.CurrentTile.Axial;
                int advDmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
                return new EnemyIntent
                {
                    Kind = IntentKind.Attack,
                    TargetUnit = mark,
                    TargetTile = markTile,
                    ThreatTiles = { markTile },
                    Value = advDmg,
                    BaseValue = advDmg
                };
            }
        }

        // Planted (bulwark shielding a wounded ally), immobile, or nothing to hunt →
        // guard. Honest intent, with no surprise attacks at execution.
        return new EnemyIntent
        {
            Kind = IntentKind.Guard,
            TargetUnit = enemy,
            Value = GuardArmorValue,
            BaseValue = GuardArmorValue
        };
    }

    private EnemyIntent PlanRanger(Unit enemy)
    {
        var target = FindNearestPlayerUnit(enemy);
        if (target?.CurrentTile == null)
            return null;

        // Covering fire first (2026-08-11 ruling): a ranger prefers a LIVING
        // SOLDIER it can actually service: nearest non-structure with LoS
        // within range+1 (one reposition step). It shoots the DOOR only when
        // no such target exists. Taunt/untargetable semantics: taunters are
        // never structures, so a taunter pick survives this branch untouched;
        // the manual scan mirrors FindNearestPlayerUnit's untargetable skip.
        bool Viable(Unit u) =>
            u?.CurrentTile != null && u.Stats.IsAlive && !u.HasStatus("untargetable")
            && grid.Distance(enemy.CurrentTile.Axial, u.CurrentTile.Axial) <= enemy.AttackRange + 1
            && grid.HasLineOfSight(enemy.CurrentTile.Axial, u.CurrentTile.Axial)
            && grid.CoverBetween(u.CurrentTile.Axial, enemy.CurrentTile.Axial) != CoverKind.High;

        if (target.IsStructure || !Viable(target))
        {
            Unit bestSoldier = null;
            int bestD = int.MaxValue;
            Unit bestDoor = null;
            int bestDoorD = int.MaxValue;
            foreach (var u in playerUnits)
            {
                if (!Viable(u))
                    continue;
                int d = grid.Distance(enemy.CurrentTile.Axial, u.CurrentTile.Axial);
                if (!u.IsStructure && d < bestD) { bestD = d; bestSoldier = u; }
                if (u.IsStructure && d < bestDoorD) { bestDoorD = d; bestDoor = u; }
            }
            if (bestSoldier != null)
                target = bestSoldier;          // covering fire
            else if (bestDoor != null)
                target = bestDoor;             // no viable soldier, so the door
            // else: keep the original pick and let execution walk/report
        }

        if (enemy.FieldProfile == "generic_ranger" && !target.IsTaunting &&
            !HasTargetOverride(enemy) && GateTargets(enemy) == null)
            target = playerUnits.Where(FieldTarget).Where(Viable)
                .OrderByDescending(p => enemyUnits.Any(a => a != enemy && IsValidActor(a) &&
                    a.AttackRange == 1 && grid.Distance(a.CurrentTile, p.CurrentTile) <= 2))
                .ThenBy(p => grid.Distance(p.CurrentTile, enemy.CurrentTile)).FirstOrDefault() ?? target;
        var tile = target.CurrentTile.Axial;
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 4;

        // Volatile object (forced_movement_v1 §4): a cask or brazier the ranger can
        // reach whose death would catch two or more players (or one, when the
        // burst outdamages the arrow) is the better shot. The intent locks the
        // OBJECT's tile, so the telegraph says exactly what is about to blow.
        var boom = PickVolatileTarget(enemy, dmg);
        if (boom != null)
        {
            target = boom;
            tile = boom.CurrentTile.Axial;
        }

        return new EnemyIntent
        {
            Kind = IntentKind.RangedAttack,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            WakeStacks = enemy.FieldProfile == "conductor_wake_keeper" &&
                enemy.AbilityUseCounts.TryGetValue("requiem", out int bank) ? bank : 0,
            Value = dmg,
            BaseValue = dmg
        };
    }

    private EnemyIntent PlanWizard(Unit enemy)
    {
        // Already channelling: the release is locked to the tile chosen when
        // the channel began, NOT re-aimed. Two full player turns of warning.
        if (enemy.HasStatus("wizard_charging") && enemy.ChannelTile.HasValue)
        {
            var locked = enemy.ChannelTile.Value;
            int rdmg = ChannelDamage(enemy);

            // (2026-07-28, U3e) Ritardando, "their spells cost +1 this round", finally
            // does something. Enemies pay no mana, so the tax is charged in the only
            // currency a caster spends: the channel is HELD for N extra activations
            // before it lands. The player buys a round of safety and can see it: the
            // marker keeps reading Channel instead of flipping to Release.
            //
            // Returning Channel (not Release) is what makes this safe with the U3a
            // cycle: a Channel does not advance IntentCycleIndex, so a held channel
            // cannot desynchronise a scripted unit's beat count.
            // PURE READ. The counter is decremented at EXECUTION (ExecuteChannelStart),
            // never here: PlanAllEnemyIntents is documented "safe to call redundantly"
            // and runs once per enemy phase, so a decrement at plan time would burn the
            // delay without an activation ever happening. It is the same plan-time/execution
            // -time distinction that U3a's IntentCycleIndex is built on.
            if (enemy.ChannelDelayRemaining > 0)
            {
                return new EnemyIntent
                {
                    Kind = IntentKind.Channel,
                    TargetTile = locked,
                    ThreatTiles = BlastFootprint(enemy, locked),
                    Value = rdmg,
                    BaseValue = rdmg
                };
            }

            return new EnemyIntent
            {
                Kind = IntentKind.Release,
                TargetTile = locked,
                ThreatTiles = BlastFootprint(enemy, locked),
                Value = rdmg,
                BaseValue = rdmg
            };
        }

        var target = FindNearestPlayerUnit(enemy);
        if (target?.CurrentTile == null)
            return null;

        if (enemy.FieldProfile == "astrologer_foregone")
            return PlanPrediction(enemy, target);
        target = SpecialistAim(enemy, target);
        if (UsesBombardment(enemy))   // artillery picks its own aim point (CombatManager.Indirect.cs)
            return PlanBombardment(enemy, target);

        Vector2I tile = target.CurrentTile.Axial;
        if (IsFieldCaster(enemy) && !BlastCanReach(enemy, tile))
            return PlanCasterMove(enemy, tile);
        if (enemy.FieldProfile == "caster_hourglass_magus" && target.HasStatus("slowed") &&
            !playerUnits.Any(p => FieldTarget(p) && !p.HasStatus("slowed")))
            return PlanCasterMove(enemy, tile, wait: true);
        int dmg = ChannelDamage(enemy);
        return new EnemyIntent
        {
            Kind = IntentKind.Channel,
            SupportTarget = enemy.FieldProfile == "caster_forge_warden" ? ForgeRecipient(enemy) : null,
            TargetUnit = target,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = dmg,
            BaseValue = dmg
        };
    }

    // ════════════════════════════════════════════════════════════════════════
    // REVEAL API: what the per-school Mage Sight cards will call.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Fully reveals one enemy's intent (value + threat tiles). Lasts until it re-plans, or permanently if markPermanent (the Adept/Namer "true name" hook).</summary>
    public void RevealIntent(Unit enemy, bool markPermanent = false)
    {
        if (enemy?.CurrentIntent == null)
            return;

        enemy.CurrentIntent.Revealed = true;
        if (markPermanent)
            enemy.IntentPermanentlyRevealed = true;
        AdvanceTutorialStep(TutorialStepSight, 1);   // a checklist's "read its intent" step

        UpdateIntentDisplay(enemy);
        RefreshThreatTiles();
        combatUI?.AppendActionLog($"{enemy.Name}'s intent is revealed!");
    }

    /// <summary>Fully reveals every living enemy's intent for this round.</summary>
    public void RevealAllIntents()
    {
        foreach (var enemy in enemyUnits)
        {
            if (IsValidActor(enemy) && enemy.CurrentIntent != null)
            {
                enemy.CurrentIntent.Revealed = true;
                UpdateIntentDisplay(enemy);
            }
        }
        RefreshThreatTiles();
        combatUI?.AppendActionLog("All enemy intents are laid bare!");
    }

    // ════════════════════════════════════════════════════════════════════════
    // DISPLAY: intent glyph over each enemy + threat tile painting.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Tiles this unit will cover on its next activation:
    /// (MaxActionPoints - reserved attack AP) move actions x EffectiveMoveRange.
    /// Reads MaxActionPoints, NOT CurrentActionPoints, because intents are planned at the
    /// TAIL of the enemy phase when the budget is already spent, so the current
    /// value would read 0 all through the player's turn.</summary>
    private int PredictedMoveTiles(Unit enemy)
    {
        if (enemy == null || enemy.HasBehaviorTag("immobile"))
            return 0;
        if (!MayMove(enemy, out _))
            return 0;                                  // planted bulwark
        int reach = enemy.EffectiveMoveRange;
        if (reach <= 0)
            return 0;                                  // rooted / frozen
        return Mathf.Max(0, enemy.MaxActionPoints - ReservedAttackAP(enemy)) * reach;
    }

    /// <summary>PLACEHOLDER: the second display line, holding everything the new systems
    /// added that the player otherwise cannot see. ASCII only, see
    /// ShowDebugIntentMarkers.</summary>
    private string BuildIntentMarkers(Unit enemy)
    {
        if (enemy == null)
            return "";
        var parts = new List<string>();

        // Mobility: the most opaque thing after the tier-2 change.
        int tiles = PredictedMoveTiles(enemy);
        if (enemy.HasBehaviorTag("immobile"))
            parts.Add("IMM");
        else if (tiles <= 0)
            parts.Add("PLANT");
        else
            parts.Add($"MOV{tiles}");

        parts.Add($"AP{enemy.MaxActionPoints}");

        // U3a: script position and the NEXT beat. Per the units doc's mimic note the
        // cycle telegraphs ONE STEP AHEAD by design. A script the player cannot read
        // a beat early is not a telegraph, it is a surprise, and by the spec's own
        // test an identity the player cannot perceive at decision time is worth zero.
        if (enemy.IntentCycle != null && enemy.IntentCycle.Count > 0)
        {
            int n = enemy.IntentCycle.Count;
            int i = enemy.IntentCycleIndex;
            if (!enemy.CycleLoops && i >= n)
            {
                parts.Add($"CYC-/{n}");                       // opening spent
            }
            else
            {
                bool hasNextBeat = enemy.CycleLoops || i + 1 < n;
                string next = hasNextBeat
                            ? CycleToken(enemy.IntentCycle[(i + 1) % n])
                            : CycleToken(enemy.BehaviorKey);  // falls through after
                parts.Add($"CYC{(i % n) + 1}/{n}>{next}");
            }
        }

        // Behaviour tags: what the routine does that the glyph does not say.
        if (enemy.HasBehaviorTag("charge") && enemy.FieldCooldown == 0 && enemy.CurrentIntent?.FieldMove == null)
            parts.Add(enemy.FieldProfile == "wildlife_boar" ? "CHG+3" : "CHG+1");
        if (enemy.HasBehaviorTag("pack"))
            parts.Add(enemy.CurrentTile != null
                      && CountAdjacentPackAllies(enemy, enemy.CurrentTile.Axial) > 0
                      ? "PACK+1" : "PACK");
        if (enemy.HasBehaviorTag("scout"))
            parts.Add("FLANK");
        if (enemy.HasBehaviorTag("skirmisher"))
            parts.Add("SKIRM");     // shoots, then backs off to cover
        if (enemy.HasBehaviorTag("pinner"))
            parts.Add("PIN");       // ends beside a caster; leaving costs a strike
        if (enemy.HasBehaviorTag("unerring"))
            parts.Add("SURE");      // its shot finds its mark wherever the mark stands
        if (enemy.HasBehaviorTag("bulwark"))
            parts.Add("BLWK");
        if (string.Equals(enemy.BehaviorKey, "melee_hunt_wounded", StringComparison.OrdinalIgnoreCase))
            parts.Add("HUNTS-WEAK");

        // U3c defensive shapes: the reason a player's damage is not landing, stated
        // rather than left to be inferred from a health bar that will not move.
        if (enemy.ActiveChitin > 0)
            parts.Add($"CHITIN-{enemy.ActiveChitin}");
        if (enemy.HasVeil && enemy.FieldProfile != "mirage_hunter")
            parts.Add("VEIL");
        if (enemy.HasModeShifted)
            parts.Add("SHIFTED");
        if (enemy.BodyguardedBy != null)
            parts.Add("GUARDED");
        foreach (var ab in enemy.Abilities)
        {
            if (string.Equals(ab.Key, "bodyguard", StringComparison.OrdinalIgnoreCase))
                parts.Add($"GUARDS-r{ab.GetIntParam("radius", 1)}");
            else if (string.Equals(ab.Key, "ritual", StringComparison.OrdinalIgnoreCase))
            {
                int given = enemy.AbilityUseCounts.TryGetValue("ritual", out var rn) ? rn : 0;
                parts.Add($"RITUAL+{ab.GetIntParam("amount", 1)}({given}/{ab.GetIntParam("cap", 3)})");
            }
            else if (string.Equals(ab.Key, "summon_cadence", StringComparison.OrdinalIgnoreCase))
                parts.Add($"SUMMON{ab.GetIntParam("count", 1)}@{RoundsUntilCadence(ab)}");
            else if (string.Equals(ab.Key, "field_repair", StringComparison.OrdinalIgnoreCase))
                parts.Add($"REPAIR@{RoundsUntilCadence(ab)}");
            else if (string.Equals(ab.Key, "retaliate", StringComparison.OrdinalIgnoreCase))
                parts.Add($"THORNS{ab.GetIntParam("amount", 3)}");
            else if (enemy.FieldProfile != "mire_lurker" && string.Equals(ab.Key, "regrowth", StringComparison.OrdinalIgnoreCase))
                parts.Add($"REGROW>{ab.GetIntParam("threshold", 20)}/rnd");
            else if (string.Equals(ab.Key, "mode_shift", StringComparison.OrdinalIgnoreCase) && !enemy.HasModeShifted)
                parts.Add($"SHIFT@{Mathf.Max(0, ab.GetIntParam("threshold", 25) - enemy.DamageTakenThisCombat)}");
            // U3e resource denial. Every one of these taxes something the player is
            // ABOUT to spend, so an unstated one reads as the game cheating rather
            // than as a fight being hard. Per §1a, a mechanic the player cannot read at
            // decision time contributes zero identity.
            else if (string.Equals(ab.Key, "tithe_aura", StringComparison.OrdinalIgnoreCase))
                parts.Add($"TITHE+{ab.GetIntParam("amount", 1)}");
            else if (string.Equals(ab.Key, "redact", StringComparison.OrdinalIgnoreCase))
                parts.Add($"REDACT{ab.GetIntParam("count", 1)}(exile)");
            else if (string.Equals(ab.Key, "hand_cap", StringComparison.OrdinalIgnoreCase))
                parts.Add($"HANDCAP-{ab.GetIntParam("amount", 1)}");
            else if (string.Equals(ab.Key, "action_tax", StringComparison.OrdinalIgnoreCase))
                parts.Add($"TAX-{ab.GetIntParam("amount", 1)}AP/r{ab.GetIntParam("radius", 2)}");
            else if (string.Equals(ab.Key, "binding_geas", StringComparison.OrdinalIgnoreCase))
                parts.Add($"GEAS{ab.GetIntParam("amount", 2)}/move");
            else if (string.Equals(ab.Key, "school_grudge", StringComparison.OrdinalIgnoreCase))
            {
                int gst = enemy.AbilityUseCounts.TryGetValue("school_grudge", out var gn) ? gn : 0;
                string sch = ab.GetStringParam("school", "?");
                parts.Add(gst > 0
                    ? $"GRUDGE:{sch}+{ab.GetIntParam("amount", 2)}(x{gst})"
                    : $"GRUDGE:{sch}+{ab.GetIntParam("amount", 2)}");
            }
            else if (string.Equals(ab.Key, "overdraw_ward", StringComparison.OrdinalIgnoreCase))
                parts.Add(enemy.ExtraActivationPending
                    ? "OVERDRAWN>ACTS-TWICE"
                    : $"OVERDRAW@{ab.GetIntParam("n", 4)}cards");
        }

        // U3e: a held channel is the one state where the intent glyph alone LIES.
        // It reads Channel on a turn the player expected Release. Name the cause.
        if (enemy.ChannelDelayRemaining > 0)
            parts.Add($"DRAGGED@{enemy.ChannelDelayRemaining}");

        // Caster rider: which school blast comes out of the channel.
        if (!string.IsNullOrEmpty(enemy.CasterSpell))
            parts.Add($"SPELL:{enemy.CasterSpell}");

        // Triggered abilities: the death events the player cannot otherwise plan
        // around. Requiem shows LIVE stacks so the snowball is legible.
        foreach (var ab in enemy.Abilities)
        {
            if (string.Equals(ab.Key, "deathburst", StringComparison.OrdinalIgnoreCase))
                parts.Add($"ONDEATH:SPAWN{ab.GetIntParam("count", 2)}");
            else if (string.Equals(ab.Key, "requiem", StringComparison.OrdinalIgnoreCase))
            {
                int stacks = enemy.AbilityUseCounts.TryGetValue("requiem", out var n) ? n : 0;
                int amt = ab.GetIntParam("amount", 2);
                parts.Add(stacks > 0 ? $"REQ+{amt}(x{stacks})" : $"REQ+{amt}");
            }
        }

        if (enemy.Role == "elite")
            parts.Insert(0, "*ELITE*");

        return string.Join(" ", parts);
    }

    /// <summary>U3a: three-letter ASCII tag for a planner key, for the CYC marker.
    /// ASCII on purpose, because IntentGlyph's standing note is that the Label3D font is
    /// only known to cover the six glyphs it already uses, and a tofu box is worse
    /// than no marker.</summary>
    private static string CycleToken(string key) => (key ?? "").ToLowerInvariant() switch
    {
        "hold_ground"             => "GRD",
        "melee_advance"           => "ADV",
        "melee_target_highest_hp" => "BIG",
        "melee_hunt_wounded"      => "WEK",
        "hold_until_near"         => "HLD",
        "ranged_kite"             => "KIT",
        "ranged_charge"           => "CHN",
        _                         => "???",
    };

    /// <summary>One-time key to the marker tokens, for the developer console only. The player
    /// reads the same markers as sentences in the intent tooltip.</summary>
    private void LogMarkerLegend()
    {
        if (_markerLegendLogged || !ShowDebugIntentMarkers)
            return;
        _markerLegendLogged = true;
        const string legend =
            "[Markers] MOVn=tiles it can cover  APn=action points  CHG+1=charge rider  " +
            "PACK(+1)=pack rider, live  FLANK=breaks off when crowded  BLWK=plants for wounded allies  " +
            "SURE=its shot finds its mark wherever the mark stands  " +
            "IMM=cannot move  PLANT=held this turn  HUNTS-WEAK=targets lowest current HP  " +
            "SPELL:x=channel rider  ONDEATH:SPAWNn=deathburst  REQ+n(xN)=requiem, live stacks  " +
            "GUARDS-rN=intercepts damage for allies within N  GUARDED=an ally is taking its hits  " +
            "RITUAL+n(x/cap)=escalating ally damage  SUMMONn@r=spawns n in r rounds  REPAIR@r=armours an ally in r rounds  " +
            "CHITIN-n=every hit reduced by n  VEIL=immune beyond 1 tile  THORNSn=hits back  " +
            "REGROW>n/rnd=heals full unless it takes n this round  SHIFT@n=transforms in n more damage  " +
            "TITHE+n=your spells cost n more mana  REDACTn(exile)=its attacks BURN n cards from your hand  " +
            "HANDCAP-n=you hold n fewer cards; the overflow is discarded at end of turn  " +
            "TAX-nAP/rR=your units start with n fewer AP within R  GEASn/move=n damage every time you move  " +
            "GRUDGE:School+n=gains n damage per School half you cast  OVERDRAW@n=acts twice if you play n cards  " +
            "DRAGGED@n=its channel is held n more activations (Ritardando)  " +
            "SHIFTED=already transformed  " +
            "CYCi/n>XXX=intent script, beat i of n, next beat XXX " +
            "(GRD=brace ADV=nearest BIG=highest-HP WEK=lowest-HP HLD=hold KIT=kite CHN=channel)  *ELITE*";
        GD.Print(legend);
    }

    private void UpdateIntentDisplay(Unit enemy)
    {
        if (enemy == null || !IsInstanceValid(enemy))
            return;

        var intent = enemy.CurrentIntent;
        if (intent == null)
        {
            enemy.ClearIntentDisplay();
            return;
        }

        bool showKind = ShowIntentKindByDefault || intent.Revealed;
        if (!showKind)
        {
            enemy.ClearIntentDisplay();
            return;
        }

        string glyph = IntentGlyph(intent.Kind);
        string value = intent.Revealed ? intent.Value.ToString() : "?";
        string suffix = enemy.PostponedTurns > 0 ? "…" : "";
        // Edge M2 (spec §2a): the crack shows BEFORE the hit lands; Poise as a count.
        if (enemy.IsStaggered)
            suffix += "×";
        if (enemy.MaxPoise > 0)
            suffix += $" P{enemy.Poise}";
        if (enemy.Openings > 0)
            suffix += $" O{enemy.Openings}";   // Opportunist's Openings (M5)

        Color color = intent.Revealed ? UITheme.IntentAttack : UITheme.TextSecondary;

        string markers = ShowDebugIntentMarkers ? BuildIntentMarkers(enemy) : "";
        string body = string.IsNullOrEmpty(markers)
            ? $"{glyph} {value}{suffix}"
            : $"{glyph} {value}{suffix}\n{markers}";

        // class_identity_elementalist_v1 §2a item 7: an intent that will set off a
        // reaction names it under the glyph (plain letters: the Label3D font has no
        // symbol glyphs for reactions).
        // Predicted reaction (elementalist §2a item 7) and timing (chronomancer §2a) are
        // drawn by the nameplate from the intent and the unit, not written into this body.
        intent.PredictedReaction = enemy.AttackTiming == IntentTiming.Spent
            ? ElementReaction.None : PredictIntentReaction(intent);

        // The marker line is reference text, not a glyph, so shrink it and two lines
        // don't swallow the board.
        int size = !string.IsNullOrEmpty(markers) ? 24 : 40;
        enemy.SetIntentDisplay(body, color, size);
    }

    /// <summary>
    /// Repaints threat highlights from all locked intents. Two tiers (info-tier
    /// change 2026-07-08, from Session F confusion about a locked shot whiffing on a
    /// tile the player never knew was threatened): when ShowIntentKindByDefault,
    /// EVERY locked tile paints as a dim reticle (the kind tier now includes
    /// WHERE); revealed intents paint hot. Hidden-intent mode (kind flag off)
    /// keeps the old reveal-only behaviour. Public so death handling and
    /// player-side effects can refresh after changing the board.
    /// </summary>
    public void RefreshThreatTiles()
    {
        SyncPursuitTiles();   // a unit-locked attack's tile follows its mark
        StampActionOrder();   // each enemy's place in the enemy turn, for its nameplate

        foreach (var coord in _paintedThreatTiles)
            grid?.GetTileView(coord)?.SetThreatHighlight(false);
        _paintedThreatTiles.Clear();

        // 2026-10-04 crash fix: markers used to be QueueFree'd here and re-created
        // with a deferred add_child. Two refreshes in one frame (Grand Design and
        // The Hour Comes Due defer or advance several enemies at once, each calling
        // RefreshThreatTiles) freed a marker whose deferred add_child was still
        // queued, and the queued call then read the freed node: EXC_BAD_ACCESS in
        // Node::add_child from CallQueue::flush. Markers are now pooled per tile:
        // created once, hidden and re-shown, never freed during the fight.
        foreach (var marker in _threatMarkers.Values)
        {
            if (marker != null && IsInstanceValid(marker))
                marker.Visible = false;
        }

        // Merge first (OR on revealed) so an unrevealed intent sharing a tile
        // with a revealed one can never downgrade the hot tint to dim.
        var tiles = new Dictionary<Vector2I, bool>();
        var live = new HashSet<Vector2I>();
        var candidates = new HashSet<Vector2I>();
        var impacts = new HashSet<Vector2I>();
        var routes = new HashSet<Vector2I>();
        _arrivalTiles.Clear();
        foreach (Unit actor in enemyUnits)
            if (IsValidActor(actor))
                PreviewArrivals(actor);
        foreach (var enemy in enemyUnits)
        {
            if (!IsValidActor(enemy) || enemy.CurrentIntent == null)
                continue;

            if (enemy.AttackTiming == IntentTiming.Spent)
                continue;   // Advance: that blow has already landed
            bool revealed = enemy.CurrentIntent.Revealed;
            bool aimShown = revealed || enemy.AttackTiming == IntentTiming.Deferred || AimShownByDefault;
            if (!aimShown)
                continue;

            EnemyIntent plan = enemy.CurrentIntent;
            bool predicting = plan.HasTwoPredictions(enemy);
            foreach (Vector2I coord in plan.ThreatTiles)
            {
                tiles[coord] = tiles.TryGetValue(coord, out bool r) ? (r || revealed) : revealed;
                if (plan.FieldMove == FieldAction.LiveBeam)
                    live.Add(coord);
                else if (predicting)
                    candidates.Add(coord);
                else if (plan.FieldMove is FieldAction.FireRun or FieldAction.IceRun or FieldAction.Shoulder &&
                    coord != plan.TargetTile)
                    routes.Add(coord);
                else if (plan.FieldMove != FieldAction.ArmBeam)
                    impacts.Add(coord);
            }
        }

        // One pooled label per tile. Entering a live beam is an immediate
        // risk even when another attack or a reinforcement shares its tile.
        foreach (Vector2I coord in tiles.Keys.Concat(_arrivalTiles).Concat(_footnotes.Values).Distinct())
        {
            HexTile view = grid?.GetTileView(coord);
            if (view == null)
                continue;
            bool threatened = tiles.TryGetValue(coord, out bool revealed);
            string text = "";
            if (threatened)
            {
                view.SetThreatHighlight(true, revealed);
                _paintedThreatTiles.Add(coord);
                if (impacts.Contains(coord))
                    text = "◆";
                if (candidates.Contains(coord))
                    text += "?";
                if (live.Contains(coord))
                    text += "!";
                if (text.Length == 0)
                    text = routes.Contains(coord) ? "•" : "○";
            }
            if (_arrivalTiles.Contains(coord))
                text += "+";
            if (_footnotes.ContainsValue(coord))
                text += " Cost +1";
            SpawnThreatMarker(view, coord, revealed, text.Trim(), !threatened);
        }

        // BoardForecast: the board just changed, so both forecasts may have too.
        RefreshIntentReactions();
        QueueGrowthPreview();
    }

    /// <summary>Creates the floating reticle over a threatened tile. Label3D via
    /// the proven glyph-label pattern (billboard, NoDepthTest, CallDeferred
    /// add_child per README §8). It sits above terrain, grass, and every tile-tint
    /// overlay, so it stays readable inside the player's move zone.</summary>
    private void SpawnThreatMarker(HexTile view, Vector2I coord, bool revealed,
        string text, bool hint)
    {
        if (!_threatMarkers.TryGetValue(coord, out Label3D marker) || !IsInstanceValid(marker))
        {
            marker = new Label3D
            {
                Name = "ThreatReticle",
                FontSize = 48,
                OutlineSize = 13,
                OutlineModulate = UITheme.BgDeep,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Position = new Vector3(0f, 0.85f, 0f)
            };
            _threatMarkers[coord] = marker;
            view.CallDeferred(Node.MethodName.AddChild, marker);
        }
        marker.Text = text;
        marker.PixelSize = text.Length > 4 ? 0.009f : 0.016f;
        marker.Modulate = hint ? UITheme.Gold : revealed ? UITheme.TileThreatReticle : UITheme.TileThreatReticleDim;
        marker.Visible = true;
    }

    // ════════════════════════════════════════════════════════════════════════
    // EXECUTION: replaces the old RunEnemyTurn. Each unit carries out its
    // locked intent against the board as the player left it.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>U3a: closes out one executed beat by advancing the script position and dropping
    /// the spent intent and its marker. Extracted in U3e because overdraw_ward's second
    /// activation needs the same closing sequence mid-loop, and two copies of the
    /// Channel rule would eventually disagree.
    ///
    /// A Channel is HALF a beat, and the Release that follows completes it, so a
    /// `ranged_charge` entry costs two activations and cannot be severed mid-channel by
    /// the index. RunEnemyTurn's stun/postpone/negate branches `continue` before
    /// reaching either call site, so a fizzled beat is RETRIED next round rather than
    /// silently skipped.</summary>
    private static void CloseOutIntentBeat(Unit enemy)
    {
        if (enemy.CurrentIntent != null && enemy.FieldProfile.Length > 0)
        {
            enemy.FieldActions++;
            enemy.BraceSuppressed = false;
            if (enemy.FieldProfile == "joren_earths_argument")
                enemy.ResistStep = enemy.CurrentIntent.Kind == IntentKind.Guard ||
                    (enemy.CurrentIntent.FieldMove == FieldAction.Screen && enemy.BraceArmor > 0);
            if (enemy.FieldCooldown > 0)
                enemy.FieldCooldown--;
            if (enemy.FieldProfile == "wenna_proctor" && enemy.CurrentIntent.Kind == IntentKind.Shove)
                enemy.FieldCooldown = 1;
            if (enemy.FieldProfile == "clockwork_bulwark" &&
                (enemy.CurrentIntent.Kind == IntentKind.Shove ||
                 (string.IsNullOrEmpty(enemy.GuardingName) && enemy.FieldActions % 2 == 0)))
                enemy.OpenPlate = true;
        }
        if (enemy.IntentCycle.Count > 0 && enemy.CurrentIntent?.Kind != IntentKind.Channel)
            enemy.IntentCycleIndex++;

        enemy.CurrentIntent = null;
        enemy.ClearIntentDisplay();
    }

    private async Task RunEnemyTurn()
    {
        ExpireField();
        // U3: settle any triggers queued since the last drain (deaths from the
        // player's turn resolve their stack before enemies act, e.g. terrain
        // ticks killing a Wake-Keeper's ally at the turn boundary).
        await DrainTriggerStackAsync();

        // Time Bank (2026-07-10): reaction costs may draw on banked Foresight for
        // the rest of this phase; a FULL bank grants one free Reaction.
        State.EnemyPhaseContext = true;
        foreach (var pu in playerUnits)
            if (pu != null && IsInstanceValid(pu) && pu.Stats.IsAlive
                && pu.Attunement is FateAttunement fateWindow)
                fateWindow.OnEnemyTurnStart();

        // U3d: recompute radius auras before the enemies act. The player has just
        // spent a turn moving, killing and displacing, so last turn's guard assignments
        // are stale.
        ApplyEnemyAuras();

        // ── Activation order is SPD-descending, and now says so ───────────────────
        // (2026-08-05) This was ALREADY speed-ordered, but only by accident: the
        // spawn placer sorts pendingEnemySpawns by BaseSpeed to hand out tiles
        // nearest the player centroid first, and enemyUnits inherited that order
        // from its Add loop. Nothing declared it, nothing preserved it, and mid-fight
        // reinforcements append at the tail regardless of speed, so a spawned-in
        // scout activated after a siege bulwark and the implicit rule broke exactly
        // when the player most needed it to hold.
        //
        // Sorting here makes the order explicit, survives reinforcements, and turns
        // SPD into a stat the player can learn and plan against. OrderByDescending
        // is a STABLE sort, so equal-speed units keep their spawn order. For a
        // fight with no reinforcements this produces the identical sequence to
        // before the change, which is what makes it safe to land mid-playtest.
        ClearWardGuards();   // last round's braces come down (CombatManager.Protection.cs)
        var snapshot = EnemiesInActionOrder();   // readiness, highest first (CombatManager.ActionOrder.cs)

        foreach (var enemy in snapshot)
        {
            if (enemy == null || !IsInstanceValid(enemy) || !enemy.Stats.IsAlive)
                continue;

            // Edge (spec v1 §5): one activation, one id. Defensive and Guardian
            // claim against it at most once, however many blows this unit lands
            // (an overdraw double-activation is still the one activation).
            // A Deathburst during the player turn has had no planning pass.
            // Give its arrivals one visible plan before their first action.
            if (enemy.IsMidFightSummon && enemy.CurrentIntent == null && enemy.FieldActions == 0 &&
                enemy.FieldProfile is "engineer_bench_turret" or "hess_watching_pack"
                    or "conductor_honored_dead" or "astrologer_sealkeeper" or "wenna_proctor")
                continue;
            enemy.TurnUnderway = true;
            _edgeActivationId++;

            CombatCamera?.FocusOn(enemy);
            combatUI?.SetActiveEnemy(enemy);   // V2: roster row = enemy-phase progress bar
            await ToSignal(GetTree().CreateTimer(EnemyFocusBeat), "timeout");

            // U3e overdraw_ward: the charge armed last round is read AND SPENT here,
            // at the very head of the activation, before the negate/postpone/stun
            // branches below can `continue` past it. That is the ruling, not an
            // accident of ordering: a Counterspell, a Postpone or a stun answers the
            // overdraw, rather than deferring it to a round the player has stopped
            // expecting it. Banking the charge would make the punish arrive detached
            // from the turn that earned it, which is the one thing a telegraphed
            // mechanic must never do.
            bool actsTwice = enemy.ExtraActivationPending;
            enemy.ExtraActivationPending = false;

            // ── Negate (Adept Counterspell): the action is cancelled outright ──
            if (enemy.NegateNextAction)
            {
                enemy.NegateNextAction = false;
                GD.Print($"{enemy.Name}'s action is negated!");
                combatUI?.AppendActionLog($"{enemy.Name}'s action is negated!");
                NoteTutorialNegate(enemy);   // the practical's negate step
                enemy.CurrentIntent = null;
                enemy.ClearIntentDisplay();
                continue;
            }

            // ── Postpone (Chronomancer): the locked strike hangs un-executed ──
            if (enemy.PostponedTurns > 0)
            {
                enemy.PostponedTurns--;
                if (enemy.CurrentIntent != null && (enemy.CurrentIntent.FieldMove != null || enemy.FieldProfile == "astrologer_foregone"))
                    enemy.CurrentIntent.KeepFieldPlan = true;
                GD.Print($"{enemy.Name} is delayed. Its strike hangs " +
                         $"({enemy.PostponedTurns} more turn(s)).");
                combatUI?.AppendActionLog($"{enemy.Name} is delayed!");
                UpdateIntentDisplay(enemy); // refresh the "…" suffix
                continue;                   // intent persists into next phase
            }

            // ── Disabled units lose their action; channels break ─────────────
            if (!enemy.CanAct())
            {
                string reason = enemy.HasStatus("bound") ? "bound"
                            : enemy.HasStatus("stunned") ? "stunned"
                            : "frozen";

                if (enemy.CurrentIntent?.Kind is IntentKind.Channel or IntentKind.Release)
                {
                    enemy.ChannelTile = null;
                    enemy.RemoveStatus("wizard_charging");
                    enemy.ChannelDelayRemaining = 0;   // U3e: a broken channel owes nothing
                    combatUI?.AppendActionLog($"{enemy.Name}'s channel is broken!");
                }

                GD.Print($"{enemy.Name} is {reason}. Its plan fizzles.");
                combatUI?.AppendActionLog($"{enemy.Name} is {reason}!");
                enemy.CurrentIntent = null;
                enemy.ClearIntentDisplay();
                continue;
            }

            // ── Redirect (Chronomancer): retarget the locked tile ────────────
            if (enemy.CurrentIntent?.FieldMove != null)
                enemy.RedirectedChargeTile = null;
            if (enemy.RedirectedChargeTile.HasValue && enemy.CurrentIntent?.TargetTile != null)
            {
                var newTile = enemy.RedirectedChargeTile.Value;
                enemy.RedirectedChargeTile = null;
                enemy.CurrentIntent.TargetTile = newTile;
                enemy.CurrentIntent.ThreatTiles.Clear();
                enemy.CurrentIntent.ThreatTiles.Add(newTile);
                enemy.CurrentIntent.Unerring = false;   // a redirected shot lands where it was drawn
                enemy.CurrentIntent.Commitment = IntentCommitment.Tile;   // and so does a redirected pursuit
                if (enemy.CurrentIntent.Kind == IntentKind.Release)
                    enemy.ChannelTile = newTile;
                GD.Print($"{enemy.Name}'s intent is redirected to {newTile}.");
                // §9 reaction grammar: intent retarget reads as a Redirect line.
                combatUI?.AppendActionLog(UIContent.FormatLogLine(enemy.Name, "Redirect",
                    $"locked strike drawn to ({newTile.X}, {newTile.Y})"));
            }

            // U3c: a mode_shift armed last round lands HERE, at the head of the
            // unit's activation, before it plans or acts, so the intent it telegraphs
            // is the intent the new profile will actually execute.
            ApplyPendingProfile(enemy);

            // ── Stagger (Edge M2, spec §2a, D1) ─────────────────────────────
            // The intent is cancelled, the cycle index holds, Poise refills. A
            // Guard intent is not affected and keeps the stagger for the next beat.
            // everyNRounds and onTurnEnd abilities (summon_cadence, ritual) are
            // not queued: "Ritual, Summon, Shift do nothing this activation."
            if (enemy.IsStaggered && enemy.CurrentIntent == null)
            {
                enemy.CurrentIntent = PlanIntent(enemy);   // so the Guard exemption reads a real intent
                if (enemy.CurrentIntent != null)
                    enemy.CurrentIntent.Revealed = enemy.IntentPermanentlyRevealed
                        || AlwaysShowPlan(enemy);
            }
            if (enemy.IsStaggered && enemy.CurrentIntent?.Kind != IntentKind.Guard)
            {
                await ExecuteStaggeredActivation(enemy);
                await DrainTriggerStackAsync();
                if (CheckCombatEnd())
                    return;
                continue;
            }

            // U3b: everyNRounds is evaluated against the GLOBAL round counter rather
            // than a per-unit tally. Deterministic, save-safe, and legible: "every 3rd
            // round" is a fact the player can read off the phase banner, where a
            // per-unit countdown would drift silently whenever a unit lost a turn.
            foreach (var ab in enemy.Abilities)
            {
                if (!string.Equals(ab.Trigger, "everyNRounds", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (roundNumber % Math.Max(1, ab.GetIntParam("n", 2)) == 0)
                    QueueAbilityTrigger(enemy, ab);
            }

            // Chronomancer Defer / Advance (CombatManager.IntentTime.cs): an attack
            // moved in time is not struck here; the enemy still moves.
            _actingEnemy = enemy;
            BeginEnemyActionRecord(enemy);   // phase 0: one line per activation (CombatManager.EnemyActions.cs)
            if (!await RunTimedActivation(enemy))
                await ExecuteIntent(enemy);
            EndEnemyActionRecord(enemy);

            // Edge M4: a beat that never strikes (Guard, Shove, a channel start)
            // still ended its movement somewhere. Brace fires here for those; a
            // Brace already spent on the strike above is null and does nothing.
            FireMoveEndReactions(enemy);

            // U3e overdraw_ward: the SECOND activation lands here, after the first
            // beat is fully closed out (script position advanced, intent cleared) and
            // BEFORE onTurnEnd is queued. Both halves of that ordering are load-bearing:
            //
            //  - Closing the first beat first means a scripted unit spends TWO beats of
            //    its cycle, not one beat twice. `[attack, attack, ritual]` under an
            //    overdraw reaches the ritual a round early, which is legible escalation
            //    rather than a stutter.
            //  - onTurnEnd stays ONCE PER ROUND. Firing it per activation would double
            //    regrowth's heal and re-arm this very ability against a count that has
            //    not changed since. "Turn end" means the end of the turn, and the unit
            //    has had one turn containing two actions.
            if (actsTwice && IsValidActor(enemy))
            {
                if (!enemy.CanAct())
                {
                    // Beat 1 is deliberately NOT closed out here: the shared tail
                    // below closes it exactly once. Closing it in both places would
                    // advance IntentCycleIndex twice for a ward that only ever took
                    // one action, silently desynchronising its script.
                    string denied = UIContent.FormatLogLine(enemy.Name, "Overdraw Ward",
                        "cannot take its second action", "disabled");
                    GD.Print(denied);
                    combatUI?.AppendActionLog(denied);
                }
                else
                {
                    CloseOutIntentBeat(enemy);      // beat 1 done; the tail closes beat 2

                    // Refresh ONLY the action budget. Deliberately NOT StartTurn():
                    // that also runs TickStatuses, so a second activation would burn
                    // an extra turn off every status on the unit, so a ward under
                    // `slowed` would shrug it off early, i.e. the punish would come
                    // with a free cleanse attached. Nothing else StartTurn does is
                    // wanted here (mana is unused by enemies; the disable clamp is
                    // already covered by the CanAct gate above).
                    enemy.CurrentActionPoints = enemy.MaxActionPoints;
                    enemy.Stats.MovePoints = enemy.Stats.BaseSpeed;
                    enemy.TilesMovedThisTurn = 0;   // the charge rider measures THIS action
                    enemy.HasAttackedThisTurn = false;

                    enemy.AttackTiming = IntentTiming.Normal;   // the second beat is a fresh attack
                    enemy.CurrentIntent = PlanIntent(enemy);
                    if (enemy.CurrentIntent != null)
                        enemy.CurrentIntent.Revealed = true;   // never a hidden bonus turn
                    UpdateIntentDisplay(enemy);
                    RefreshThreatTiles();

                    string again = UIContent.FormatLogLine(enemy.Name, "Overdraw Ward",
                        "acts a second time", $"round {roundNumber}");
                    GD.Print(again);
                    combatUI?.AppendActionLog(again);
                    await ToSignal(GetTree().CreateTimer(EnemyFocusBeat), "timeout");

                    await ExecuteIntent(enemy);
                }
            }

            // U3b: onTurnEnd fires after the unit has acted, before the drain, so an
            // end-of-action ability resolves in the same window as the intent's kills.
            QueueAbilityTriggers(enemy, "onTurnEnd");

            // U3: an intent's kills queue triggers, so resolve the stack (with
            // priority windows) before the next enemy acts.
            await DrainTriggerStackAsync();

            if (enemy != null && IsInstanceValid(enemy))
                CloseOutIntentBeat(enemy);

            if (CheckCombatEnd())
                return;
        }

        // Chronomancer Defer: every deferred attack lands now, after all activations,
        // before the round's end ticks and the next plans.
        _actingEnemy = null;
        if (await ResolveDeferredAttacksAsync())
            return;

        GD.Print("=== Enemy Turn End ===");
        enemyPhaseRunning = false;
        combatUI?.SetActiveEnemy(null);   // V2: clear the acting-row marker

        // U3: settle stragglers BEFORE planning, so units risen by Deathburst
        // this turn lock visible intents for the coming player turn.
        await DrainTriggerStackAsync();

        // The enemies' turn is over: their harmful statuses lose a turn BEFORE the next
        // plans are made, so a plan never reads a stun that will not be there.
        EndSideTurn(enemyUnits);

        // Lock next round's plans NOW so they're visible all player turn.
        PlanAllEnemyIntentsTimed();   // the same call, timed and logged (CombatManager.Stages.cs)
    }

    /// <summary>Forbidden Word: a caster Named with Backfire has its spell land on its own
    /// tile. The release strike is aimed at its feet (and lands: see ResolveStrike); an
    /// imbue's footprint is moved so it is centred on the caster.</summary>
    private readonly HashSet<Unit> _backfiring = new();

    private void ApplyBackfire(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || enemy.CurrentTile == null || intent == null)
            return;
        if (!enemy.Names.Any(n => n.Backfire && n.TurnsRemaining > 0))
            return;
        var home = enemy.CurrentTile.Axial;
        var from = enemy.ChannelTile ?? intent.TargetTile;
        if (from != null && intent.ThreatTiles != null)
        {
            var offset = home - from.Value;
            intent.ThreatTiles = intent.ThreatTiles.Select(t => t + offset).ToList();
        }
        intent.TargetTile = home;
        if (enemy.ChannelTile != null || intent.Kind == IntentKind.Release)
            enemy.ChannelTile = home;
        if (intent.Kind == IntentKind.Release)
            _backfiring.Add(enemy);   // consumed by the self-strike in ResolveStrike
        string msg = $"The Forbidden Word turns {enemy.Name}'s spell back on itself!";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
    }

    private async Task ExecuteIntent(Unit enemy)
    {
        if (enemy != null)
            enemy.MovementInterrupted = false;   // Edge M4: an interrupt lasts one activation, not one phase
        var intent = enemy.CurrentIntent;
        if (intent == null)
        {
            // No plan (spawned mid-round, or planning found no target), so
            // fall back to one fresh decision, unannounced. U2: routed through
            // PlanIntent so the unit's own key/tags apply, not a soldier default.
            intent = PlanIntent(enemy);
            if (intent == null)
                return;
            // U3a: publish the improvised plan so the cycle advance below reads the
            // kind that ACTUALLY executed (a mid-round spawn can improvise a Channel,
            // which must not be counted as a completed beat).
            // Never improvise an unannounced field action on the spawn turn.
            if (intent.FieldMove != null) return;
            enemy.CurrentIntent = intent;
        }

        if (enemy.FieldProfile == "hess_watching_pack" && intent.FieldMove != FieldAction.Observe)
            enemy.AbilityUseCounts["awake"] = 1;
        if (intent.FieldMove != null)
        {
            await ExecuteField(enemy, intent);
            SpendClause(enemy, intent.Kind);
            return;
        }
        // Phase 3: a lancer's line-up and charge run their own routine (CombatManager.Lance.cs).
        if (await TryExecuteLance(enemy, intent))
        {
            SpendClause(enemy, intent.Kind);
            return;
        }

        // Phase 4: a brute's Body Check and Groundbreaker (CombatManager.Brute.cs).
        if (await TryExecuteBrute(enemy, intent))
        {
            SpendClause(enemy, intent.Kind);
            return;
        }

        switch (intent.Kind)
        {
            case IntentKind.Attack:
                await ExecuteMeleeIntent(enemy, intent);
                break;
            case IntentKind.RangedAttack:
                await ExecuteRangedIntent(enemy, intent);
                break;
            case IntentKind.Channel:
                Names.Break(enemy, NameTrigger.Cast, LogName);   // starting a spell is casting
                if (!IsValidActor(enemy))
                    break;
                OnEnemySpellCast(enemy);
                if (IsRitualist(enemy))
                    await ExecuteRitualStart(enemy, intent);
                else if (IsWarpChanneler(enemy))
                    await ExecuteWarpStart(enemy, intent);
                else
                    await ExecuteChannelStart(enemy, intent);
                break;
            case IntentKind.Release:
                Names.Break(enemy, NameTrigger.Cast, LogName);
                if (!IsValidActor(enemy))
                    break;
                OnEnemySpellCast(enemy);
                if (!IsRitualist(enemy) && !IsWarpChanneler(enemy))
                    ApplyBackfire(enemy, intent);
                if (IsRitualist(enemy))
                    await ExecuteRitualRelease(enemy, intent);
                else if (IsWarpChanneler(enemy))
                    await ExecuteWarpRelease(enemy, intent);
                else
                    await ExecuteChannelRelease(enemy, intent);
                break;
            case IntentKind.Guard:
                await ExecuteGuardIntent(enemy, intent);
                break;
            case IntentKind.Work:   // C10 (CombatManager.WorkIntent.cs)
                await ExecuteWorkIntent(enemy, intent);
                break;
            case IntentKind.Imbue:
                Names.Break(enemy, NameTrigger.Cast, LogName);
                if (!IsValidActor(enemy))
                    break;
                OnEnemySpellCast(enemy);
                ApplyBackfire(enemy, intent);
                await ExecuteImbueIntent(enemy, intent);
                break;
            case IntentKind.Shove:
                Names.Break(enemy, NameTrigger.Attack, LogName);
                if (!IsValidActor(enemy))
                    break;
                await ExecuteShoveIntent(enemy, intent);
                break;
        }
        SpendClause(enemy, intent.Kind);   // Strike the Clause lasts one attack or spell
    }

    /// <summary>Executes a telegraphed imbue (tile_interaction §7): writes the intent's
    /// element onto every tile it telegraphed. Imbuing sets terrain only, so a unit
    /// already STANDING on a written tile is not seared on the spot (verbs fire on
    /// ENTRY; standing fire is the end-of-turn hazard tick), exactly as a player's
    /// imbue_tile behaves. Re-checks each tile at execution because the board may have
    /// shifted since planning.</summary>
    private async Task ExecuteImbueIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy))
            return;
        if (ClauseStruck(enemy))
        {
            LogClause(enemy, "imbue");   // an imbue is all rider: nothing is written
            return;
        }

        TileElementType element = intent.ImbueElement;
        if (element == TileElementType.None || intent.ThreatTiles == null)
            return;

        int count = WriteIntentGround(enemy, intent);
        string msg = $"{enemy.Name} channels. {count} tile(s) imbued with {element}.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
        if (count > 0)
            await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }

    // Timed and ordinary casts must agree on terrain ownership and expiry.
    private int WriteIntentGround(Unit enemy, EnemyIntent intent)
    {
        int count = 0;
        foreach (Vector2I coord in intent.ThreatTiles)
        {
            if (!IsImbuableTile(coord))
                continue;
            if (enemy.FieldProfile is "caster_pyre_tender" or "caster_rimecaller")
            {
                if (!IsValidActor(enemy) || !BlastCanReach(enemy, coord) || grid.GetTile(coord).Occupant?.IsMapObject == true)
                    continue;
                FieldElement(enemy, coord, intent.ImbueElement);
                enemy.LastShot = coord;
            }
            else
                TileEntryReactions.ImbueTile(grid.GetTile(coord), intent.ImbueElement, 1f, enemy);
            count++;
        }
        return count;
    }

    // ── Melee: chase the LOCKED TILE, strike whatever stands on it ──────────

    private async Task ExecuteMeleeIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || intent.TargetTile == null)
            return;

        var tile = FollowMark(enemy, intent);   // unit-locked: go after the mark, not the tile it left
        bool chargedIn = false;

        if (grid.Distance(enemy.CurrentTile.Axial, tile) > 1)
        {
            if (!MayMove(enemy, out string plantReason))
            {
                if (plantReason != null)
                {
                    GD.Print(plantReason);
                    combatUI?.AppendActionLog(plantReason);
                }
            }
            else if (enemy.FieldProfile == "fracture_keeper" && intent.TargetUnit != null &&
                grid.GetPathTo(enemy, grid.GetTile(tile)) != null)
            {
                WalkFieldRoute(enemy, tile, stopShort: true);
            }
            else if (enemy.FieldCooldown == 0 && enemy.HasBehaviorTag("charge"))
            {
                // charge: sprint the full AP budget toward the mark instead of the
                // legacy single step; the +1 lands only if it MOVED and ARRIVED.
                Vector2I start = enemy.CurrentTile.Axial;
                bool moved = await SprintTowardTile(enemy, tile);
                chargedIn = moved && IsValidActor(enemy) && grid.Distance(enemy.CurrentTile.Axial, tile) <= 1
                    && (enemy.FieldProfile != "wildlife_boar" || grid.Distance(start, enemy.CurrentTile.Axial) >= 2);
            }
            else
            {
                await MoveTowardTile(enemy, tile);
            }
        }

        if (!IsValidActor(enemy))
            return;

        tile = FollowMark(enemy, intent);   // the mark may have been moved while this unit walked
        tile = FrontArcTile(enemy, intent, tile);   // a brute's blow covers the three tiles to its front

        if (grid.Distance(enemy.CurrentTile.Axial, tile) <= 1)
        {
            // Height gate (2026-08-11 ruling): melee reaches where feet reach.
            // No swording across a cliff edge (rampart tops). Ranged/magic only.
            var atkTd = grid.GetTile(enemy.CurrentTile.Axial);
            var defTd = grid.GetTile(tile);
            if (atkTd != null && defTd != null &&
                Math.Abs(atkTd.Height - defTd.Height) > grid.CliffHeightThreshold)
            {
                string tooHigh = $"{enemy.Name} finds the wall too high to reach!";
                GD.Print(tooHigh);
                combatUI?.AppendActionLog(tooHigh);
                return;
            }

            // Deferred or Spent (Chronomancer): it has closed in, but the blow is held.
            if (enemy == _holdStrikeFor)
                return;

            // U2: recompute tag bonuses against the board as the player left it.
            // Tag-evidence lines are GD.Print-mirrored: console transcripts are the
            // verification medium (u2_verification.md), and AppendActionLog alone
            // is invisible there, as caught in Session B, 2026-07-08.
            int dmg = intent.BaseValue;
            if (enemy.HasBehaviorTag("pack") &&
                CountAdjacentPackAllies(enemy, enemy.CurrentTile.Axial) > 0)
            {
                dmg += 1;
                string packMsg = $"{enemy.Name} strikes with the pack (+1).";
                GD.Print(packMsg);
                combatUI?.AppendActionLog(packMsg);
            }
            if (chargedIn)
            {
                int bonus = enemy.FieldProfile == "wildlife_boar" ? 3 : 1;
                dmg += bonus;
                string chargeMsg = $"{enemy.Name} gains {bonus} charge damage.";
                GD.Print(chargeMsg);
                combatUI?.AppendActionLog(chargeMsg);
            }
            LastStrikeVictim = null;
            await StrikeTile(enemy, tile, dmg, ranged: false);
            if (enemy.FieldProfile == "engineer_half_finished" && chargedIn && LastStrikeVictim == null &&
                enemy.AbilityUseCounts.TryAdd("stall", 1))
                enemy.HoldNext = true;
        }
        else if (!MayMove(enemy, out _))
        {
            // Planted mid-advance (a bulwark's ally dropped below half after the
            // plan locked). Brace rather than burn the turn doing nothing.
            ApplyGuardArmor(enemy, GuardArmorValue);
        }
        else
            combatUI?.AppendActionLog($"{enemy.Name} can't reach its mark.");
    }

    // ── U2: movement gates + tag-aware stepping ─────────────────────────────

    /// <summary>Ward bindings for bulwark defenders (2026-07-29 ruling). Keyed
    /// by defender; value is its designated ward, or null once the ward has
    /// been slain (bereaved, since the binding is deliberately NOT re-assigned).</summary>
    private readonly Dictionary<Unit, Unit> _bulwarkWards = new();

    /// <summary>Bind once by role. A guard whose ward dies fights on its own.</summary>
    private Unit GetBulwarkWard(Unit enemy)
    {
        if (_bulwarkWards.TryGetValue(enemy, out var bound))
        {
            if (bound != null && IsInstanceValid(bound) && bound.Stats.IsAlive)
                return bound;
            _bulwarkWards[enemy] = null;   // bereaved: engage from now on
            return null;
        }

        Unit ward = PickWardByRole(enemy);
        _bulwarkWards[enemy] = ward;
        if (ward != null)
            GD.Print($"[Bulwark] {enemy.Name} takes {ward.Name} as its ward.");
        return ward;
    }

    /// <summary>Movement gate for immobile/bulwark. False = the unit stays put
    /// this activation; <paramref name="reason"/> carries the log line (null for
    /// immobile, since a turret not moving is not news).</summary>
    private bool MayMove(Unit enemy, out string reason)
    {
        reason = null;

        if (enemy.HasBehaviorTag("immobile"))
            return false;

        // bulwark (2026-07-29 ward rework): plants only while standing beside
        // ITS designated ward (see GetBulwarkWard). Ward dead or unbound →
        // free to move, so the defender engages instead of turtling forever.
        if (enemy.HasBehaviorTag("bulwark") && enemy.CurrentTile != null)
        {
            var ward = GetBulwarkWard(enemy);
            if (ward?.CurrentTile != null &&
                grid.Distance(enemy.CurrentTile, ward.CurrentTile) == 1)
            {
                reason = $"{enemy.Name} plants itself in front of {ward.Name}.";
                return false;
            }
        }

        return true;
    }

    /// <summary>One pathfinder step toward <paramref name="goal"/>, with pack/scout
    /// destination preference applied on DISTANCE TIES only, because a tag never trades
    /// progress toward the mark for formation (units doc §4a: "when movement
    /// options tie").</summary>
    private TileData ChooseStepTowardTile(Unit enemy, Vector2I goal)
    {
        var baseline = grid.GetFirstStepToward(enemy, goal);
        if (baseline == null)
            return null;
        // Consider same-distance alternatives when a tag OR hazard-avoidance could
        // prefer a different tile. A reckless enemy (caution 0) with no formation tag
        // falls straight through to the baseline step and walks into the fire.
        if (!enemy.HasBehaviorTag("pack") && !enemy.HasBehaviorTag("scout")
            && enemy.HazardCaution <= 0f)
            return baseline;

        int baselineDist = grid.Distance(baseline.Axial, goal);
        var best = baseline;
        int bestScore = StepPreferenceScore(enemy, baseline.Axial, goal);

        foreach (var n in grid.GetNeighbors(enemy.CurrentTile.Axial))
        {
            var tile = grid.GetTile(n);
            if (tile == null || !tile.CanEnter(enemy))
                continue;
            if (grid.Distance(n, goal) != baselineDist)
                continue; // ties only
            int score = StepPreferenceScore(enemy, n, goal);
            if (score > bestScore)
            { bestScore = score; best = tile; }
        }

        return best;
    }

    private int StepPreferenceScore(Unit enemy, Vector2I coord, Vector2I goal)
    {
        int score = 0;

        if (enemy.HasBehaviorTag("pack"))
            score += 2 * CountAdjacentPackAllies(enemy, coord);

        if (enemy.HasBehaviorTag("scout") && grid.Distance(coord, goal) <= 1)
        {
            // Flanking destination: adjacent to the mark, NOT adjacent to any
            // OTHER player unit (the mark's occupant doesn't count against it).
            bool exposed = false;
            foreach (var n in grid.GetNeighbors(coord))
            {
                if (n == goal)
                    continue;
                var occ = grid.GetTile(n)?.Occupant;
                if (occ != null && occ.TeamId != enemy.TeamId && occ.Stats.IsAlive)
                { exposed = true; break; }
            }
            if (!exposed)
                score += 3;

            // A mark another friendly already holds is the better flank: the pinned
            // unit pays a free strike to turn on the scout, and cannot back away
            // from both. Still a tie-break, under the x100 distance term.
            var markUnit = grid.GetTile(goal)?.Occupant;
            if (!exposed && markUnit != null && IsHeldByFriendly(markUnit, enemy))
                score += 4;
        }

        // Hazard avoidance (tile_interaction §7): penalise stepping onto / ending on
        // an open hazard, scaled by caution. Applied here so BOTH the single-step
        // chooser's tie-break and ScoreTowardGoal's destination scoring inherit it.
        // Dominated by the x100 distance term in ScoreTowardGoal, so it only ever
        // breaks a tie. A hazard never outweighs real progress toward the mark.
        if (enemy.HazardCaution > 0f)
        {
            var t = grid.GetTile(coord);
            if (t != null && t.IsHazardous)
                score -= Mathf.RoundToInt(50 * enemy.HazardCaution);
        }

        // High-ground preference (E-track §6.3): a ranged unit favours tiles that
        // out-elevate its mark by >= 1, i.e. the shooter that actually holds the terrace.
        // Tie-break magnitude only, so it never trades real progress toward the mark.
        if (enemy.AttackRange > 1)
        {
            var here = grid.GetTile(coord);
            var mark = grid.GetTile(goal);
            if (here != null && mark != null && here.Height >= mark.Height + 1)
                score += 3;
        }

        return score;
    }

    /// <summary>True when a living melee unit on <paramref name="enemy"/>'s side stands
    /// adjacent to <paramref name="mark"/> (the mark is pinned).</summary>
    private bool IsHeldByFriendly(Unit mark, Unit enemy)
    {
        if (mark?.CurrentTile == null)
            return false;
        foreach (var n in grid.GetNeighbors(mark.CurrentTile.Axial))
        {
            var occ = grid.GetTile(n)?.Occupant;
            if (occ != null && occ != enemy && occ.TeamId == enemy.TeamId
                && occ.Stats.IsAlive && !occ.IsMapObject && occ.AttackRange <= 1)
                return true;
        }
        return false;
    }

    // ── Tier-2 movement economy (2026-07-27) ────────────────────────────────
    // A move action now covers the unit's FULL EffectiveMoveRange instead of one
    // adjacent hex, and attacks cost AP. This is the economy ShowEnemyThreatZone has
    // documented and rendered since 2026-07-13 but the AI never obeyed.

    /// <summary>AP the unit must keep back so its strike is still affordable after
    /// moving. Spawn budget is BaseSpeed + this, so a full-speed advance always
    /// leaves the attack paid for.</summary>
    private static int ReservedAttackAP(Unit enemy)
        => Mathf.Max(1, MartialAPCosts.AttackCost(enemy?.AttackRange ?? 1));

    /// <summary>True while another move action is affordable WITHOUT eating the
    /// strike. This is the gate every enemy mover loops on.</summary>
    private static bool CanSpendMoveAP(Unit enemy)
        => enemy != null && enemy.Stats.IsAlive
           && !enemy.MovementInterrupted   // Edge M4: Set Against Charge ended this activation's movement
           && enemy.CurrentActionPoints >= ReservedAttackAP(enemy) + 1;

    /// <summary>Best destination reachable in ONE move action (path cost less than or
    /// equal to EffectiveMoveRange), scored by <paramref name="score"/>. Higher wins,
    /// ties broken toward the cheaper path. Returns null when standing still already
    /// scores best, so a caller's loop terminates naturally.
    ///
    /// NOTE: GetReachableTilesWithBudget will not path THROUGH an occupied tile, which
    /// is stricter than the old GetFirstStep* helpers. Every caller therefore falls
    /// back to its original single-step helper when this returns null, so a unit boxed
    /// in by its own allies still shuffles forward rather than freezing.</summary>
    private TileData BestMoveDestination(Unit enemy, Func<Vector2I, int> score)
    {
        if (enemy?.CurrentTile == null)
            return null;
        int reach = enemy.EffectiveMoveRange;
        if (reach <= 0)
            return null;

        var start = enemy.CurrentTile.Axial;
        int bestScore = score(start) + PositionalScore(enemy, start);
        TileData best = null;
        int bestCost = 0;

        foreach (var kv in grid.GetReachableTilesWithBudget(enemy, reach))
        {
            if (kv.Key == start)
                continue;
            var tile = grid.GetTile(kv.Key);
            if (tile == null || !tile.CanEnter(enemy))
                continue;

            int s = score(kv.Key) + PositionalScore(enemy, kv.Key);
            if (s > bestScore || (s == bestScore && best != null && kv.Value < bestCost))
            {
                bestScore = s;
                best = tile;
                bestCost = kv.Value;
            }
        }
        return best;
    }

    // ── Positional scoring (cover_and_zoc_v1) ───────────────────────────────

    /// <summary>Score per point of free-strike damage a walk would cost. At 15 a
    /// typical 5-damage strike weighs 75: less than one tile of progress (100), so
    /// a mover still breaks away when it has somewhere to be, but never for free.</summary>
    private const int ZocDamageWeight = 15;

    /// <summary>Bonus for standing with Low cover toward every nearby player threat.
    /// Below one tile of progress on purpose: cover shapes the approach, it does not
    /// stall it. High cover earns nothing here because an enemy that hides behind a
    /// wall from its own mark cannot shoot it either (see the ranged penalty).</summary>
    private const int CoverBonus = 40;

    /// <summary>Position-quality term every mover inherits through
    /// <see cref="BestMoveDestination"/>: the free strikes the walk draws, the cover
    /// the destination offers against the players that could shoot it, and, for a
    /// ranged unit, whether its mark would sit behind full cover from there.</summary>
    private int PositionalScore(Unit enemy, Vector2I coord)
    {
        int score = 0;

        // Breaking contact is paid for in hit points.
        if (enemy.CurrentTile != null && coord != enemy.CurrentTile.Axial)
            score -= ZocDamageWeight * ZoneOfControlCostTo(enemy, coord);

        // Cover against the players who could plausibly shoot this tile.
        var threats = new List<Vector2I>();
        foreach (var p in playerUnits)
        {
            if (p == null || !IsInstanceValid(p) || !p.Stats.IsAlive || p.CurrentTile == null)
                continue;
            if (grid.Distance(p.CurrentTile.Axial, coord) <= 6)
                threats.Add(p.CurrentTile.Axial);
        }
        if (threats.Count > 0 && grid.WorstCoverAgainst(coord, threats) == CoverKind.Low)
            score += CoverBonus;

        // Pinner (forced_movement_v1 §4): a melee unit that wants to END its move
        // beside a caster, so the caster pays a free strike to leave. Worth most of
        // a tile of progress, never more: the pin is a way of arriving, not a
        // reason to stop short.
        if (enemy.HasBehaviorTag("pinner") && enemy.AttackRange <= 1)
        {
            foreach (var n in grid.GetNeighbors(coord))
            {
                var occ = grid.GetTile(n)?.Occupant;
                if (occ != null && occ.TeamId != enemy.TeamId && occ.Stats.IsAlive
                    && occ.IsPlayerControlled && !occ.IsMartial && !occ.IsMapObject)
                {
                    score += PinBonus;
                    break;
                }
            }
        }

        return score;
    }

    /// <summary>Bonus a pinner earns for a destination adjacent to an enemy caster.</summary>
    private const int PinBonus = 60;

    /// <summary>Penalty a ranged mover applies to a tile from which its mark on
    /// <paramref name="goal"/> sits behind full cover: the shot is impossible from
    /// there, which is worth a whole tile of standing elsewhere.</summary>
    private int RangedCoverPenalty(Unit enemy, Vector2I coord, Vector2I goal)
        => enemy.AttackRange > 1 && grid.CoverBetween(goal, coord) == CoverKind.High ? -100 : 0;

    /// <summary>Destination score for closing on a mark. Distance dominates at x100 so
    /// the pack/scout preference (max 15) still only breaks TIES, per the units-doc rule
    /// that a tag never trades progress for formation.</summary>
    private int ScoreTowardGoal(Unit enemy, Vector2I coord, Vector2I goal)
        => -100 * grid.Distance(coord, goal) + StepPreferenceScore(enemy, coord, goal);

    /// <summary>charge: step toward the goal until adjacent, out of AP, or blocked.
    /// Each step re-pathfinds (honors terrain costs, rooted/slowed via TryMoveTo's
    /// own gates). Returns whether the unit moved at all.</summary>
    private async Task<bool> SprintTowardTile(Unit enemy, Vector2I goal)
    {
        // Tier 2 gave every mover the full-reach AP loop, so the charge sprint and the
        // ordinary advance are now the same routine. Charge keeps its identity through
        // its AP-3 chassis, its +1 arrival rider, and its telegraph estimate, not
        // through being the only unit in the game allowed to walk more than one hex.
        var before = enemy?.CurrentTile?.Axial;
        await MoveTowardTile(enemy, goal, quiet: true);

        bool moved = IsValidActor(enemy) && before.HasValue
                     && enemy.CurrentTile.Axial != before.Value;
        if (moved)
        {
            string sprintMsg = $"{enemy.Name} charges toward its mark!";
            GD.Print(sprintMsg);
            combatUI?.AppendActionLog(sprintMsg);
        }
        return moved;
    }

    // ── Ranged: kite relative to the remembered unit, shoot the LOCKED TILE ──

    private async Task ExecuteRangedIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || intent.TargetTile == null)
            return;

        var tile = FollowMark(enemy, intent);   // unit-locked: aimed where the mark stands now

        // unerring: the shot goes where its mark stands now, not where it stood at planning.
        if (intent.Unerring)
        {
            var aim = UnerringAim(enemy, intent);
            if (aim == null)
                return;
            tile = aim.Value;
        }

        // Skirmisher (forced_movement_v1 §4): shoot FIRST from where it stands when
        // the shot is clear and in range, then spend what movement is left backing
        // off to cover. Moving first drew free strikes and gave the mark a turn of
        // breathing room; a skirmisher's whole identity is that it never stands
        // still after the arrow. Falls through to the ordinary order when the
        // shot is not available from here.
        if (enemy.HasBehaviorTag("skirmisher") && RangedShotAvailable(enemy, tile))
        {
            await FireRangedShot(enemy, intent, tile);
            if (IsValidActor(enemy) && IsValidActor(intent.TargetUnit) && MayMove(enemy, out _))
                await SkirmishRetreat(enemy, intent.TargetUnit);
            return;
        }

        // Reposition relative to the living target if it still exists. This is
        // orientation only; the shot stays locked to the tile.
        // U2: immobile turrets and planted bulwarks skip the kiting move.
        if (IsValidActor(intent.TargetUnit) && MayMove(enemy, out string kiteGate))
        {
            int dist = grid.Distance(enemy.CurrentTile, intent.TargetUnit.CurrentTile);
            int preferred = enemy.AttackRange;
            int minDist = preferred - 1;

            if (dist < minDist)
                await MoveAwayFrom(enemy, intent.TargetUnit, minDist);
            else if (dist > enemy.AttackRange && !(UsesPlaceDefence && RangedShotAvailable(enemy, tile)))
                await MoveToDistance(enemy, intent.TargetUnit, preferred);

            // Flank (cover_and_zoc_v1 §12): in range but the mark sits behind full
            // cover or out of sight from here. Spend the move on a tile with a clear
            // shot instead of wasting the arrow. A tile that also gives the shooter
            // Low cover against the mark wins ties. An unerring shot needs no clear
            // shot, so it never flanks.
            if (!intent.Unerring && IsValidActor(enemy) && !HasClearShot(enemy.CurrentTile.Axial, tile)
                && CanSpendMoveAP(enemy))
                await MoveForClearShot(enemy, tile, preferred);
        }

        if (!IsValidActor(enemy))
            return;

        // unerring: aim again after the kite, in case anything moved the mark meanwhile.
        if (intent.Unerring && UnerringAim(enemy, intent) is Vector2I late)
            tile = late;
        else if (intent.Commitment == IntentCommitment.Unit)
            tile = FollowMark(enemy, intent);

        await FireRangedShot(enemy, intent, tile);
    }

    /// <summary>An unerring shot's tile: where its mark stands now (the intent's TargetUnit, or
    /// the nearest player unit when that one is gone). Null when nobody is left to aim at.</summary>
    private Vector2I? UnerringAim(Unit enemy, EnemyIntent intent)
    {
        var mark = IsValidActor(intent.TargetUnit) ? intent.TargetUnit : FindNearestPlayerUnit(enemy);
        return mark?.CurrentTile?.Axial;
    }

    /// <summary>Effective ranged reach from the shooter's current tile to
    /// <paramref name="tile"/>: +1 from above (2026-08-11 ruling).</summary>
    private int EffectiveRangedReach(Unit enemy, Vector2I tile)
    {
        int effRange = enemy.AttackRange;
        var shooterTd = grid.GetTile(enemy.CurrentTile.Axial);
        var markTd = grid.GetTile(tile);
        if (shooterTd != null && markTd != null && shooterTd.Height > markTd.Height)
            effRange += 1;
        return effRange;
    }

    private bool RangedShotAvailable(Unit enemy, Vector2I tile)
        => enemy?.CurrentTile != null
           && grid.Distance(enemy.CurrentTile.Axial, tile) <= EffectiveRangedReach(enemy, tile)
           && HasClearShot(enemy.CurrentTile.Axial, tile);

    /// <summary>The shot itself: range, sight, and cover checks, then StrikeTile.
    /// Each refusal says why, so a wasted arrow is never silent. A wasted shot whose
    /// mark had stepped off the tile is the checklist's dodge. An unerring shot is
    /// never refused.</summary>
    private async Task FireRangedShot(Unit enemy, EnemyIntent intent, Vector2I tile)
    {
        if (!intent.Unerring)
        {
            int tileDist = grid.Distance(enemy.CurrentTile.Axial, tile);
            if (tileDist > EffectiveRangedReach(enemy, tile))
            {
                combatUI?.AppendActionLog($"{enemy.Name} finds its mark out of range. The shot is wasted.");
                NoteTutorialWhiff(enemy, tile, null);
                return;
            }
            if (!grid.HasLineOfSight(enemy.CurrentTile.Axial, tile))
            {
                combatUI?.AppendActionLog($"{enemy.Name} has no line of sight!");
                NoteTutorialWhiff(enemy, tile, null);
                return;
            }
            if (grid.CoverBetween(tile, enemy.CurrentTile.Axial) == CoverKind.High)
            {
                combatUI?.AppendActionLog($"{enemy.Name}'s shot thuds into full cover.");
                NoteTutorialWhiff(enemy, tile, null);
                return;
            }
        }

        int shotsBefore = _strikesResolved;
        await StrikeTile(enemy, tile, intent.Value, ranged: true);
        if (_strikesResolved > shotsBefore)
            FinishFieldShot(enemy, tile, intent.WakeStacks);
    }

    private void FinishFieldShot(Unit enemy, Vector2I tile, int wakeStacks)
    {
        if (!IsValidActor(enemy))
            return;
        if (enemy.FieldProfile == "aurel_second_verse")
            enemy.LastShot = tile;
        if (enemy.FieldProfile == "aurel_annotator")
        {
            _footnotes[enemy] = tile;
            combatUI?.AppendActionLog("Footnote costs 1 extra movement the first time you walk onto the marked tile this turn.");
        }
        if (wakeStacks > 0 && enemy.AbilityUseCounts.TryGetValue("requiem", out int bank))
        {
            int spent = Math.Min(wakeStacks, bank);
            enemy.AttackDamage -= 2 * spent;
            if (bank == spent)
                enemy.AbilityUseCounts.Remove("requiem");
            else
                enemy.AbilityUseCounts["requiem"] = bank - spent;
        }
    }

    /// <summary>After the shot: back off with what movement is left. Scores a tile
    /// by distance from the mark up to the preferred band (further is better until
    /// the band), and PositionalScore adds the cover bonus and the free-strike
    /// penalty, so a skirmisher beside a low wall stays behind it and one caught in
    /// melee only breaks away when the strike is cheaper than staying.</summary>
    private async Task SkirmishRetreat(Unit enemy, Unit mark)
    {
        const int SafetyCap = 3;
        int moves = 0;
        int band = Math.Max(2, enemy.AttackRange);
        for (int i = 0; i < SafetyCap; i++)
        {
            if (!IsValidActor(enemy) || !IsValidActor(mark) || mark.CurrentTile == null)
                break;
            // The shot is paid; a skirmisher may spend everything left on legs.
            if (enemy.CurrentActionPoints < 1)
                break;
            var goal = mark.CurrentTile.Axial;
            var dest = BestMoveDestination(enemy, c => 100 * Math.Min(grid.Distance(c, goal), band) + WardLeash(enemy, c));
            if (dest == null || !enemy.TryMoveTo(grid, dest))
                break;
            moves++;
            await ToSignal(GetTree().CreateTimer(0.15f), "timeout");
        }
        if (moves > 0)
            combatUI?.AppendActionLog($"{enemy.Name} looses and falls back ({moves} move{(moves == 1 ? "" : "s")}).");
    }

    /// <summary>Damage a map object's death effect deals to the players it reaches,
    /// per victim (MapObjectBurst radius 1 for casks and crystals; a brazier is
    /// fire on the ground, counted as one sear). Zero for inert objects.</summary>
    private static int VolatileBurstDamage(Unit obj) => obj?.MapObjectKind switch
    {
        "powder_cask" => 6,
        "resonant_crystal" => 4,
        "ember_brazier" => 2,
        _ => 0
    };

    /// <summary>The volatile map object worth shooting instead of the mark, or null.
    /// Candidates: within range+1 (one reposition step), a clear shot, and the burst
    /// would reach players standing beside it. Picks the largest total expected
    /// damage; needs 2+ victims, or 1 when the burst beats the plain arrow.</summary>
    private Unit PickVolatileTarget(Unit enemy, int arrowDmg)
    {
        if (enemy?.CurrentTile == null)
            return null;
        Unit best = null;
        int bestTotal = 0;
        foreach (var obj in fieldObjects)
        {
            if (obj == null || !IsInstanceValid(obj) || !obj.Stats.IsAlive || obj.CurrentTile == null)
                continue;
            int per = VolatileBurstDamage(obj);
            if (per <= 0)
                continue;
            var at = obj.CurrentTile.Axial;
            if (grid.Distance(enemy.CurrentTile.Axial, at) > enemy.AttackRange + 1)
                continue;
            if (!HasClearShot(enemy.CurrentTile.Axial, at))
                continue;

            int victims = 0;
            foreach (var coord in grid.BurstReach(at, 1))
            {
                var occ = grid.GetTile(coord)?.Occupant;
                if (occ != null && occ != obj && occ.Stats.IsAlive && occ.IsPlayerControlled && !occ.IsMapObject)
                    victims++;
            }
            if (victims == 0)
                continue;
            int total = victims * per;
            bool worth = victims >= 2 || total > arrowDmg;
            if (worth && total > bestTotal)
            {
                bestTotal = total;
                best = obj;
            }
        }
        return best;
    }

    /// <summary>A bolt from <paramref name="from"/> lands on <paramref name="target"/>:
    /// sight is clear and the target's facing side holds no High cover.</summary>
    private bool HasClearShot(Vector2I from, Vector2I target)
        => grid.HasLineOfSight(from, target) && grid.CoverBetween(target, from) != CoverKind.High;

    /// <summary>One or more hops toward a tile within <paramref name="preferred"/> of
    /// the mark from which the shot is clear. Scoring: a clear shot is worth ten
    /// tiles, distance from the preferred band costs a tile each, and the mover's
    /// own cover against the mark (PositionalScore, via BestMoveDestination) breaks
    /// ties. Stops as soon as the shot is clear or no hop improves it.</summary>
    private async Task MoveForClearShot(Unit enemy, Vector2I mark, int preferred)
    {
        const int SafetyCap = 4;
        int moves = 0;
        for (int i = 0; i < SafetyCap; i++)
        {
            if (!IsValidActor(enemy) || !CanSpendMoveAP(enemy))
                break;
            if (HasClearShot(enemy.CurrentTile.Axial, mark))
                break;

            var dest = BestMoveDestination(enemy, c =>
                (HasClearShot(c, mark) && grid.Distance(c, mark) <= enemy.AttackRange + 1 ? 1000 : 0)
                - 100 * Math.Abs(grid.Distance(c, mark) - preferred));
            if (dest == null || !enemy.TryMoveTo(grid, dest))
                break;
            moves++;
            await ToSignal(GetTree().CreateTimer(0.15f), "timeout");
        }
        if (moves > 0)
            combatUI?.AppendActionLog($"{enemy.Name} moves for a clear shot ({moves} move{(moves == 1 ? "" : "s")}).");
    }

    // ── Channel start: reposition, lock the tile, begin charging ────────────

    private async Task ExecuteChannelStart(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || intent.TargetTile == null)
            return;

        // (2026-07-28, U3e) Ritardando: a channel already under way, being HELD.
        // The counter is spent here rather than in PlanWizard because this is the one
        // place an activation has actually been consumed. Returns early: the tile was
        // locked when the channel began and must not be re-aimed by a delay, or the
        // player's Ritardando would hand the caster a free retarget onto whoever moved.
        if (enemy.ChannelDelayRemaining > 0 && enemy.HasStatus("wizard_charging"))
        {
            enemy.ChannelDelayRemaining--;
            enemy.ApplyStatus("wizard_charging", 2);   // hold the charge open
            string drag = UIContent.FormatLogLine(enemy.Name, "Ritardando",
                "the channel drags",
                enemy.ChannelDelayRemaining > 0
                    ? $"{enemy.ChannelDelayRemaining} more activation(s)"
                    : "releases next activation");
            GD.Print(drag);
            combatUI?.AppendActionLog(drag);
            await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
            return;
        }

        // Reposition relative to the remembered target (old wizard behaviour).
        // U2: immobile/planted-bulwark units channel from where they stand.
        if (IsValidActor(intent.TargetUnit) && MayMove(enemy, out string channelGate)
            && !IsFieldCaster(enemy)
            && !HoldsAtChannelStart(enemy))   // artillery keeps the reach it aimed from (CombatManager.Indirect.cs)
        {
            int dist = grid.Distance(enemy.CurrentTile, intent.TargetUnit.CurrentTile);
            int preferred = enemy.AttackRange;

            if (dist < preferred)
                await MoveAwayFrom(enemy, intent.TargetUnit, preferred);
            else if (dist > preferred + 2)
                await MoveToDistance(enemy, intent.TargetUnit, preferred);
        }

        if (!IsValidActor(enemy))
            return;

        NoteEnemyAction("channel_start " + BlastWhyNot(enemy, intent.TargetTile.Value));
        if (enemy.FieldProfile == "caster_forge_warden")
            enemy.ForgeTarget = intent.SupportTarget;
        enemy.ChannelTile = intent.TargetTile;
        if (enemy.FieldProfile == "astrologer_foregone" && intent.ThreatTiles.Count == 2)
        {
            Vector2I safe = intent.ThreatTiles[1];
            intent.ThreatTiles.RemoveAt(1);
            intent.WorkNote = "The remaining mark shows where the bolt will land.";
            combatUI?.AppendActionLog($"The Foregone Conclusion removes the mark at ({safe.X}, {safe.Y}). Only the remaining tile will be hit.");
            RefreshThreatTiles();
        }
        enemy.ApplyStatus("wizard_charging", 2);

        // U3e: the Ritardando tax is charged AT CHANNEL START and fixed for this cast,
        // so casting it after a channel has begun does not retroactively lengthen a
        // charge the player was already counting down. Read once, held on the unit.
        // A mana tax, Temporal Drag and a Mana Vortex are paid the same way: an enemy has no
        // mana to spend, so each extra mana is one more turn before the spell lands.
        enemy.ChannelDelayRemaining = Math.Max(0, State.EnemySpellCostIncrease)
            + (enemy.HasStatus("mana_taxed") ? enemy.ManaTax : 0)
            + (enemy.HasStatus("temporal_drag") ? 1 : 0)
            + ManaVortex.TaxOn(State, enemy);
        if (enemy.ChannelDelayRemaining > 0)
        {
            GD.Print($"[SpellTax] {enemy.Name}'s spell takes {enemy.ChannelDelayRemaining} more turn(s) to land.");
            combatUI?.AppendActionLog($"{enemy.Name}'s spell is slowed: it lands {enemy.ChannelDelayRemaining} turn(s) later.");
        }

        GD.Print($"{enemy.Name} begins channelling at {intent.TargetTile.Value}...");
        combatUI?.AppendActionLog($"{enemy.Name} begins channelling!");
        await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }

    // ── Channel release: the blast lands on the tile locked two phases ago ──

    private async Task ExecuteChannelRelease(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy))
            return;

        Vector2I? locked = enemy.ChannelTile ?? intent.TargetTile;
        enemy.ChannelTile = null;
        enemy.RemoveStatus("wizard_charging");
        enemy.ChannelDelayRemaining = 0;   // U3e: the drag is spent with the charge

        if (locked == null)
            return;

        var tile = locked.Value;

        if (!BlastCanReach(enemy, tile))   // range, the minimum range, and sight unless it is lobbed
        {
            NoteEnemyAction("release_failed " + BlastWhyNot(enemy, tile));
            string missMsg = $"{enemy.Name} finds the blast point beyond reach. The charge is wasted.";
            GD.Print(missMsg);
            combatUI?.AppendActionLog(missMsg);
            NoteTutorialWhiff(enemy, tile, null);   // the checklist's dodge, when its mark stepped off
            return;
        }

        GD.Print($"{enemy.Name} releases a charged blast!");
        combatUI?.AppendActionLog($"{enemy.Name} releases a charged blast!");

        LastStrikeVictim = null;
        // Arcanist (slice 14b): a Blot or a ready Red Ink cuts the blast as it lands.
        int blast = AnnotateEnemySpell(enemy, tile, intent.Value);
        int strikesBefore = _strikesResolved;
        await StrikeTile(enemy, tile, blast, ranged: true, label: "Charged Blast");
        if (_strikesResolved > strikesBefore)
            await SplashBlast(enemy, tile, blast);
        else if (IsFieldCaster(enemy))
            return;   // an interrupted specialist bolt cannot grant armor or apply a rider

        // Slow rider follows whoever was actually hit (dodge = nobody; redirect = new victim).
        var victim = LastStrikeVictim;
        if (ClauseStruck(enemy))
            LogClause(enemy, "rider");
        else
            ApplyCasterRider(enemy, victim);

        // Arcanist legendary: a Revised Edition within 3 copies the blast back.
        ReviseEnemyBlast(enemy, tile, blast);
    }

    // ── Per-school caster riders (Step 2): the signature effect each wizard
    // school lands on release, on top of the tile-strike damage. The generic
    // wizard (CasterSpell == "") keeps the legacy slowed-1 rider so nothing
    // regresses. Riders use only proven, symmetric statuses: burn/bleed tick
    // 3/2 per turn in ProcessStatusEffects; slowed/rooted halve/zero reach
    // read-side; stunned skips the action; poisoned drains max HP. Arcanist has
    // no rider (its signature is raw damage, baked into attackDamage). Tinker
    // forgoes the offensive rider to ward its most-wounded ally.
    private void ApplyCasterRider(Unit caster, Unit victim)
    {
        string spell = caster?.CasterSpell ?? "";

        // Tinker: repair the most-wounded ally instead of debuffing the victim.
        if (spell == "forge")
        {
            bool locked = caster.FieldProfile == "caster_forge_warden";
            Unit ally = locked ? caster.ForgeTarget : MostWoundedAlly(caster);
            if (IsValidActor(ally))
            {
                int grant = locked ? Math.Max(0, 3 - ally.ForgeArmor) : 3;
                if (grant == 0)
                    return;
                ally.Stats.Armor += grant;
                if (locked)
                    ally.ForgeArmor += grant;
                ally.RefreshHealthBar();
                combatUI?.AppendActionLog($"{caster.Name} shields {ally.Name} (+{grant} armor).");
            }
            return;
        }

        if (victim == null || !IsInstanceValid(victim) || !victim.Stats.IsAlive)
            return;

        switch (spell)
        {
            case "ember":                          // Elementalist: burn DoT
                victim.ApplyStatus("burn", 2);
                combatUI?.AppendActionLog($"{victim.Name} is set alight (burning)!");
                break;
            case "chrono":                         // Chronomancer: deeper slow
                victim.ApplyStatus("slowed", 2);
                combatUI?.AppendActionLog($"{victim.Name} is dragged through time (slowed)!");
                break;
            case "grave":                          // Necromancer: creeping poison
                if (caster.FieldProfile == "caster_grave_caller" && victim.HasStatus("poisoned")) break;
                victim.ApplyStatus("poisoned", 1);
                combatUI?.AppendActionLog($"{victim.Name} is poisoned. The tab grows!");
                break;
            case "thorn":                          // Druid: root in place
                if (caster.FieldProfile == "caster_thornspeaker" && victim.HasStatus("rooted"))
                    break;
                victim.ApplyStatus("rooted", 1);
                combatUI?.AppendActionLog($"{victim.Name} is Rooted for 1 turn.");
                break;
            case "mind":                           // Adept: stun (lose the action)
                if (caster.FieldProfile == "caster_mind_render")
                {
                    int heroes = 0;
                    foreach (Unit hero in playerUnits)
                        if (IsValidActor(hero) && IsPartyUnit(hero))
                            heroes++;
                    if (heroes <= 1 || victim.StunProtection > 0)
                    {
                        victim.ApplyStatus("slowed", 1);
                        combatUI?.AppendActionLog($"{victim.Name} is slowed instead of stunned.");
                        break;
                    }
                    victim.StunProtection = 2;
                }
                victim.ApplyStatus("stunned", 1);
                combatUI?.AppendActionLog($"{victim.Name} reels, mind struck (stunned)!");
                break;
            case "geas":                           // Enchanter: bleeding geas
                if (caster.FieldProfile == "caster_veil_witch")
                {
                    ReleaseOath(caster);
                    if (!victim.HasStatus("bleed")) caster.OathVictim = victim;
                }
                victim.ApplyStatus("bleed", 2);
                if (caster.OathVictim == victim) caster.OathRevision = victim.BleedRevision;
                combatUI?.AppendActionLog($"{victim.Name} is bound by a bleeding geas!");
                break;
            case "arclance":                       // Arcanist: pure damage, no rider
                break;
            default:                                // generic wizard: legacy rider
                victim.ApplyStatus("slowed", 1);
                combatUI?.AppendActionLog($"{victim.Name} is slowed by arcane energy!");
                break;
        }
    }

    // Prefer a wounded defender. The recipient is fixed when the channel is planned.
    private Unit ForgeRecipient(Unit caster) => enemyUnits
        .Where(a => IsValidActor(a) && a.TeamId == caster.TeamId && !a.IsMapObject && !a.IsStructure
            && a.Stats.Health < a.Stats.MaxHealth && a.ForgeArmor < 3)
        .OrderByDescending(a => a.HasBehaviorTag("bulwark"))
        .ThenBy(a => a == caster)
        .ThenBy(a => (float)a.Stats.Health / Math.Max(1, a.Stats.MaxHealth))
        .FirstOrDefault();

    private Unit MostWoundedAlly(Unit caster)
    {
        Unit best = null;
        float worst = -1f;
        foreach (var u in enemyUnits)
        {
            if (u == null || !IsInstanceValid(u) || !u.Stats.IsAlive)
                continue;
            float missing = 1f - (float)u.Stats.Health / Math.Max(1, u.Stats.MaxHealth);
            if (missing > worst) { worst = missing; best = u; }
        }
        return best ?? caster;
    }

    // ── Guard: defender repositioning + telegraphed armor ───────────────────

    /// <summary>True when some living player unit can actually SEE this unit.
    /// (2026-07-27) Guard armor is gated on this: a unit behind a wall or across the
    /// map can no longer farm +2 a turn while the fight happens elsewhere. Armor is a
    /// 1:1 consumable pool (Unit.MitigateCore), so every free tick was 2 permanent
    /// effective HP.</summary>
    private bool AnyPlayerCanSee(Unit enemy)
    {
        if (enemy?.CurrentTile == null)
            return false;
        foreach (var p in playerUnits)
        {
            if (p == null || !IsInstanceValid(p) || !p.Stats.IsAlive || p.CurrentTile == null)
                continue;
            if (grid.HasLineOfSight(p.CurrentTile.Axial, enemy.CurrentTile.Axial))
                return true;
        }
        return false;
    }

    /// <summary>Applies the Guard armor tick, or explains why it did not. Single
    /// place so both the planted branch and the repositioning branch obey the
    /// line-of-sight gate.</summary>
    private void ApplyGuardArmor(Unit enemy, int amount)
    {
        if (!AnyPlayerCanSee(enemy))
        {
            combatUI?.AppendActionLog($"{enemy.Name} holds position, unwatched.");
            return;
        }
        enemy.Stats.Armor += amount;
        enemy.RefreshHealthBar();
        combatUI?.AppendActionLog($"{enemy.Name} braces (+{amount} armor).");
    }

    private async Task ExecuteGuardIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy))
            return;

        if (enemy.BraceSuppressed)
        {
            combatUI?.AppendActionLog($"{enemy.Name} cannot brace after gaining Requiem.");
            return;
        }

        // C3: a post-holder stands, or walks back to its post, and gains no armour.
        if (await TryExecuteHoldPost(enemy))
            return;

        // C9: the Signal Fire's runner walks to the fire and lights it.
        if (await TryExecuteLightSignal(enemy))
            return;

        // C9: the gate keeper closes the barricade's gate when the party comes near.
        if (await TryExecuteManWinch(enemy))
            return;

        // Phase 2: a defender with a living ward interposes, then braces beside it.
        if (await TryExecuteWardGuard(enemy, intent))
            return;

        // U2: immobile/planted-bulwark units brace in place, skipping the
        // reposition, because the plant IS the guard.
        if (!MayMove(enemy, out string guardGate))
        {
            if (guardGate != null)
            {
                GD.Print(guardGate);
                combatUI?.AppendActionLog(guardGate);
            }
            ApplyGuardArmor(enemy, intent.Value);
            return;
        }

        // (2026-07-29 ward rework) A bound defender repositions toward ITS
        // ward, not the generic nearest-allies cluster. Arrival is handled by
        // MayMove next activation (adjacent to ward → plant).
        var guardWard = enemy.HasBehaviorTag("bulwark") ? GetBulwarkWard(enemy) : null;
        if (guardWard?.CurrentTile != null)
        {
            var stepToWard = grid.GetFirstStepToward(enemy, guardWard.CurrentTile.Axial);
            if (stepToWard != null && enemy.TryMoveTo(grid, stepToWard))
            {
                combatUI?.AppendActionLog($"{enemy.Name} moves to shield {guardWard.Name}.");
                await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
            }
            ApplyGuardArmor(enemy, intent.Value);
            return;
        }

        // Reposition toward the most allies (old defender logic, opportunistic
        // attack removed, so Guard does exactly what it telegraphed and nothing else).
        Unit nearestAlly = null;
        int nearestAllyDist = int.MaxValue;
        foreach (var u in enemyUnits)
        {
            if (u == null || u == enemy || !IsInstanceValid(u) || !u.Stats.IsAlive || u.CurrentTile == null)
                continue;
            int d = grid.Distance(enemy.CurrentTile, u.CurrentTile);
            if (d < nearestAllyDist)
            { nearestAllyDist = d; nearestAlly = u; }
        }

        var moveOptions = grid.GetReachableTiles(enemy);
        Vector2I bestMove = enemy.CurrentTile.Axial;
        int bestAllyCount = CountAdjacentAllies(enemy, enemy.CurrentTile.Axial);

        foreach (var coord in moveOptions)
        {
            int allyCount = CountAdjacentAllies(enemy, coord);
            if (allyCount > bestAllyCount)
            {
                bestAllyCount = allyCount;
                bestMove = coord;
            }
        }

        if (bestAllyCount == 0 && nearestAlly != null)
        {
            var nextStep = grid.GetFirstStepToward(enemy, nearestAlly.CurrentTile.Axial);
            if (nextStep != null && enemy.TryMoveTo(grid, nextStep))
            {
                combatUI?.AppendActionLog($"{enemy.Name} moves to rejoin allies.");
                await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
            }
        }
        else if (bestMove != enemy.CurrentTile.Axial)
        {
            var tile = grid.GetTile(bestMove);
            if (tile != null && enemy.TryMoveTo(grid, tile))
            {
                combatUI?.AppendActionLog($"{enemy.Name} moves to protect allies.");
                await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
            }
        }

        ApplyGuardArmor(enemy, intent.Value);
    }

    // ── Shared: tile-locked strike resolution ───────────────────────────────

    /// <summary>
    /// Resolves a locked strike against a TILE: hits whatever stands there, be it
    /// a player unit, the attacker's own ally (the push-into-harm payoff), or
    /// nothing (a visible whiff the player earned).
    /// </summary>
    private async Task StrikeTile(Unit attacker, Vector2I tile, int damage, bool ranged, string label = null)
    {
        // Deferred or Spent (Chronomancer): the activation runs, the blow does not.
        if (attacker != null && attacker == _holdStrikeFor)
            return;
        // (2026-07-27) Enemies pay for actions on the SAME table as the player:
        // MartialAPCosts.AttackMelee (1) / AttackRanged (2). The movers reserve this
        // before spending anything on movement, so a refusal here means the unit was
        // drained mid-turn (Chronomancer AP burn, a status), not a budgeting bug.
        // Edge M4 (spec §7a rule 4): Brace fires BEFORE the blow it was set for.
        // A reaction that kills the attacker ends its activation here.
        FireMoveEndReactions(attacker);
        if (attacker != null && !IsValidActor(attacker))
            return;

        int apCost = ranged ? MartialAPCosts.AttackRanged : MartialAPCosts.AttackMelee;
        if (attacker != null && !attacker.TrySpendAP(apCost))
        {
            combatUI?.AppendActionLog(
                $"{attacker.Name} has no AP left to strike (needs {apCost}).");
            return;
        }

        if (attacker?.FieldProfile == "mirage_hunter")
            attacker.OpenVeilPhases = 1;
        // R3 follow-on (2026-07-10): when anyone can actually respond, the strike
        // enters the stack as a respondable object: dodge by vacating the tile,
        // shield up, or redirect it. Otherwise resolve directly (pacing unchanged).
        if (!_triggerDrainRunning
            && (PlayerHoldsCastableReaction() || PlayerSession.DebugStopOnTriggers))
        {
            // A blow you may answer is shown in full: its tile is marked and its number read
            // for as long as the window is open (enemy_combat_integration_v1, 2026-12-14).
            var answered = attacker?.CurrentIntent;
            if (answered != null && !answered.Revealed)
            {
                answered.Revealed = true;
                if (!answered.ThreatTiles.Contains(tile))
                    answered.ThreatTiles.Add(tile);
                UpdateIntentDisplay(attacker);
                RefreshThreatTiles();
            }

            var victimNow = grid.GetTile(tile)?.Occupant;
            string name = label ?? (ranged ? "Shot" : "Strike");
            string intel = victimNow != null && IsInstanceValid(victimNow) && victimNow.Stats.IsAlive
                ? $"{damage} damage → {victimNow.Name}"
                : $"{damage} damage → tile ({tile.X}, {tile.Y})";

            var ability = new EnemyTriggeredAbility(name, attacker.Name,
                new EnemyStrikeEffect(this, attacker, tile, damage, ranged, victimNow), intel);
            var strikeTargets = new TargetSet();
            if (victimNow != null)
                strikeTargets.Items.Add(victimNow);

            State.Stack.Push(new StackItem
            {
                Ability = ability,
                Caster = Opp,
                Targets = strikeTargets,
                Snapshot = new EffectSnapshot(),
            });

            string entered = $"[Stack] {name} ({attacker.Name}) enters the stack (size {State.StackCount()}).";
            GD.Print(entered);
            combatUI?.AppendActionLog(entered);

            await DrainTriggerStackAsync();
            return;
        }

        ResolveStrike(attacker, tile, damage, ranged, null);
        RefreshSelectedUnitUI();
        RefreshEnemyRoster();
        RefreshPlayerUnitBar();
        RefreshDeckCounts();
        await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }

    /// <summary>Applies a strike's damage. <paramref name="redirected"/> is non-null when a
    /// Reaction replaced the victim. The strike then hits that unit directly wherever it
    /// stands; otherwise the tile's occupant is re-read at resolution so a dodge whiffs.
    /// <paramref name="originalVictim"/> is the unit listed when the strike entered the
    /// stack. When it vacated the tile, the whiff logs as a §9 Dodge reaction line
    /// instead of the generic empty-ground line. Records <see cref="LastStrikeVictim"/>
    /// for riders (channel slow).</summary>
    internal void ResolveStrike(Unit attacker, Vector2I tile, int damage, bool ranged,
                                Unit redirected, Unit originalVictim = null, EnemyIntent timedPlan = null)
    {
        _strikesResolved++;   // read by the blast's splash (CombatManager.Indirect.cs)
        LastStrikeVictim = null;
        // Enchanter Names: an attack breaks "if it attacks" (the blow still lands; Names punish, never forbid).
        if (attacker != null && IsInstanceValid(attacker))
            Names.Break(attacker, NameTrigger.Attack, LogName);
        bool wasRedirected = redirected != null && IsInstanceValid(redirected) && redirected.Stats.IsAlive;
        Unit victim = wasRedirected ? redirected : grid.GetTile(tile)?.Occupant;
        string verb = ranged ? "shoots" : "strikes";
        string noun = ranged ? "shot" : "strike";
        string attackerName = attacker != null && IsInstanceValid(attacker) ? attacker.Name : "The attack";

        if (victim == null || !IsInstanceValid(victim) || !victim.Stats.IsAlive)
        {
            // §9 reaction grammar: a listed victim that left the tile is a Dodge,
            // not an aimless whiff, so the log credits the vacate.
            bool dodged = originalVictim != null && IsInstanceValid(originalVictim)
                && originalVictim.Stats.IsAlive && originalVictim.CurrentTile?.Axial != tile;
            string whiff = dodged
                ? UIContent.ReactionDodgeLine(originalVictim.Name, attackerName, noun)
                : $"{attackerName} {verb} at empty ground!";
            GD.Print(whiff);
            combatUI?.AppendActionLog(whiff);
            NoteTutorialWhiff(attacker, tile, originalVictim);   // C4: the checklist's dodge step
        }
        else if (victim == attacker && _backfiring.Remove(attacker))
        {
            // Forbidden Word: the spell lands on its caster.
            string bf = $"{attackerName}'s spell lands on itself for {damage}!";
            GD.Print(bf);
            combatUI?.AppendActionLog(bf);
            victim.ApplyDamage(damage, attacker, Delivery.Bolt);
            LastStrikeVictim = victim;
        }
        else if (victim == attacker)
        {
            // (2026-07-29 playtest) A displaced attacker can end up STANDING ON
            // its own locked target tile (Compel pulled a Brute onto the glyph
            // it had aimed at, and then "struck its own ally Brute_1" for 13
            // and killed itself). A unit swinging at its own feet whiffs; the
            // push-into-harm payoff below stays for OTHER allies on the tile.
            string self = $"{attackerName} {verb} at the ground beneath it!";
            GD.Print(self);
            combatUI?.AppendActionLog(self);
        }
        else if (attacker != null && IsInstanceValid(attacker) && victim.TeamId == attacker.TeamId)
        {
            string ff = $"{attackerName} {verb} its own ally {victim.Name} for {damage}!";
            GD.Print(ff);
            combatUI?.AppendActionLog(ff);
            CombatPresenter.EmitStrike(attacker, victim, ranged ? Delivery.Bolt : Delivery.Melee);
            victim.ApplyDamage(damage, attacker, ranged ? Delivery.Bolt : Delivery.Melee);
            LastStrikeVictim = victim;
        }
        else
        {
            // Enchanter (slice 12a): a Sovereign Pillar blunts the blow; a Mirror Ward
            // under the victim turns it back on the attacker instead.
            damage = EnchanterStrikeDamage(attacker, damage);
            if (!TryReflectStrike(attacker, victim, damage))
            {
                // §9 reaction grammar: a redirected strike names its interceptor.
                string hit = wasRedirected
                    ? UIContent.ReactionRedirectLine(victim.Name, attackerName, noun, damage)
                    : $"{attackerName} {verb} {victim.Name} for {damage} damage.";
                GD.Print(hit);
                combatUI?.AppendActionLog(hit);
                CombatPresenter.EmitStrike(attacker, victim, ranged ? Delivery.Bolt : Delivery.Melee);   // spell_vfx_pipeline_v1 §5 phase 2
                int guardBefore = victim.Stats.Shield + victim.Stats.Armor;
                victim.ApplyDamage(damage, attacker, ranged ? Delivery.Bolt : Delivery.Melee);
                NoteTutorialBlock(attacker, victim, guardBefore);   // the trial's block step
                if (victim.IsConstruct && victim.TeamId == 0)
                    NoteMoment("tinker.construct_struck");   // the Tinker exam's decoy step
                LastStrikeVictim = victim;
                OnWardedStruck(attacker, victim);
            }
        }

        // U3b: onAttack. ResolveStrike is the ONE place both strike paths meet. The
        // stack route (EnemyStrikeEffect) and the direct route both land here, so a
        // single call site cannot be bypassed by whichever path a given strike took.
        // Queued, not resolved: the drain that follows every strike carries it.
        bool clauseStruck = ClauseStruck(attacker);
        if (clauseStruck)
            LogClause(attacker, "on-hit effect");
        else
            QueueAbilityTriggers(attacker, "onAttack", LastStrikeVictim);

        // Elemental strike rider (tile_interaction_spec): a tagged attacker leaves
        // its element on the ground it STRIKES - hit or miss. A fire spell scorches
        // where it lands even if the target dodged (Magos), so this is NOT gated on
        // damaging a unit: imbue the struck victim's tile if there was one, else the
        // aimed tile (the empty ground the shot hit).
        if (attacker != null && IsInstanceValid(attacker)
            && (timedPlan ?? attacker.CurrentIntent)?.FieldMove is not (FieldAction.FireRun or FieldAction.IceRun)
            && attacker.ImbueOnHit != TileElementType.None && !clauseStruck)
        {
            var groundTile = LastStrikeVictim?.CurrentTile ?? grid.GetTile(tile);
            if (groundTile != null)
            {
                TileEntryReactions.ImbueTile(groundTile, attacker.ImbueOnHit, 1f, attacker);
                combatUI?.AppendActionLog(
                    $"{attackerName}'s {noun} leaves {attacker.ImbueOnHit} on the ground.");
            }
        }
    }

    /// <summary>Enemies that found no way to step toward their mark on their last turn.</summary>
    private readonly HashSet<Unit> _heldLastTurn = new();

    /// <summary>Advance toward a coordinate, spending the WHOLE AP budget one step
    /// at a time. U2: routes through ChooseStepTowardTile so pack/scout tile
    /// preference applies.
    ///
    /// (2026-07-27) This used to take exactly ONE step regardless of AP, which made
    /// MaxActionPoints inert for every enemy that was not `charge`-tagged: ~90% of
    /// authored pool slots advanced 1 hex per turn while a 2-AP arcane companion
    /// covered 6 and a 3-AP martial covered 12. SprintTowardTile (the charge tag)
    /// was the only mover in the codebase that ever spent a second point. The loop
    /// shape below is deliberately the same as SprintTowardTile's so the two stay
    /// comparable; `charge` now differentiates on its higher base AP and its +1
    /// arrival rider, not on being the only unit allowed to walk.
    ///
    /// Stops on arrival (adjacent to the mark), AP exhaustion, or a blocked step.</summary>
    private async Task MoveTowardTile(Unit enemy, Vector2I goal, bool quiet = false)
    {
        int tiles = 0, moves = 0;
        const int SafetyCap = 6;

        // C9 handles closed walls. On place maps use the same walking distances
        // around natural obstacles without treating a rift as a breakable wall.
        Vector2I? breach = null;
        Unit winchToWork = null;
        var field = IsValidActor(enemy) ? WallAwareField(goal) : null;
        if (field == null && UsesPlaceDefence && IsValidActor(enemy))
        {
            var route = grid.WalkField(goal);
            if (route.ContainsKey(enemy.CurrentTile.Axial))
                field = route;
        }
        else if (field != null && !field.ContainsKey(enemy.CurrentTile.Axial))
        {
            // A post-holder never breaks out of its own post (the warden inside the barricade).
            // A winch it can walk to beats hammering: one action opens the whole gate.
            winchToWork = _posts.ContainsKey(enemy) ? null : FindWinchToOpen(enemy);
            if (winchToWork != null)
                breach = winchToWork.CurrentTile.Axial;
            else
                breach = _posts.ContainsKey(enemy) ? null : FindBreachTarget(enemy, field);
            if (breach != null)
            {
                goal = breach.Value;
                field = grid.WalkField(goal);
            }
            else
            {
                field = null;
            }
        }

        for (int i = 0; i < SafetyCap; i++)
        {
            if (!IsValidActor(enemy))
                break;
            if (grid.Distance(enemy.CurrentTile.Axial, goal) <= 1)
            {
                _heldLastTurn.Remove(enemy);
                break;                                  // arrived, so the strike follows
            }
            if (!CanSpendMoveAP(enemy))
                break;                                  // out of movement AP, or the
                                                        // rest is reserved for the hit

            // Tier 2: one AP buys a hop of up to EffectiveMoveRange, not one hex.
            var dest = BestMoveDestination(enemy, c => field != null
                           ? ScoreAlongField(enemy, c, goal, field)
                           : ScoreTowardGoal(enemy, c, goal))
                       ?? (field != null ? null : ChooseStepTowardTile(enemy, goal));   // ally-boxed fallback
            int cost = dest == null ? -1 : grid.GetMoveCostTo(enemy, dest);
            if (cost < 0 || cost > enemy.EffectiveMoveRange)   // honors rooted/slowed/grants
            {
                // Hazard caution is a price paid out of the same reach, so ground that keeps
                // burning could hold an enemy in place for the rest of the fight. It waits
                // one turn for the hazard to pass, then walks through it.
                if (moves == 0 && enemy.HazardCaution > 0f && !_heldLastTurn.Add(enemy))
                {
                    enemy.BravesHazards = true;
                    continue;
                }
                break;
            }
            if (!enemy.TryMoveTo(grid, dest))
                break;                                  // blocked / tile taken

            tiles += Mathf.Max(1, cost);
            moves++;
            await ToSignal(GetTree().CreateTimer(0.15f), "timeout");
        }

        if (IsInstanceValid(enemy))
        {
            enemy.BravesHazards = false;
            if (moves > 0 && enemy.CurrentTile?.IsHazardous != true)
                _heldLastTurn.Remove(enemy);
        }

        if (winchToWork != null)
        {
            EnemyWorksWinch(enemy, winchToWork);
            return;
        }
        if (breach != null)
        {
            StrikeBreach(enemy, breach.Value);
            return;
        }

        if (moves > 0 && !quiet)
            combatUI?.AppendActionLog(
                $"{enemy.Name} advances on its mark ({tiles} tile{(tiles == 1 ? "" : "s")}).");
    }
}
