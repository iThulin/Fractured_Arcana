using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.Field.cs
//
// Purpose:        Plan regional actions and resolve their locked routes,
//                 temporary ground, support targets and reactions.
// Layer:          System
// Collaborators:  CombatManager.EnemyIntents.cs, CombatManager.Lance.cs,
//                 CombatManager.Reactions.cs, ElementReactions.cs, Unit.cs
// See:            docs/enemy_field_actions_v1.md
// ============================================================

// Keep rule dispatch independent of the wording on the nameplate.
internal enum FieldAction
{
    Reposition,
    Roots,
    StalledStrike,
    Recover,
    Observe,
    Reload,
    LiveBeam,
    Relieve,
    Repair,
    Rally,
    BlindSpot,
    Stonefall,
    AisleShot,
    Rotate,
    Watch,
    CloseShot,
    ArmBeam,
    Reprise,
    SplitFire,
    Orbit,
    Screen,
    Intercept,
    Brace,
    Scout,
    Retreat,
    Regroup,
    Occupy,
    Canopy,
    Bind,
    Hook,
    Withdraw,
    IceRun,
    Shoulder,
    FireRun
}

public partial class CombatManager
{
#if DEBUG
    // Only affects the debug launcher, with an explicit environment variable.
    private void LoadFieldFixture()
    {
        string key = System.Environment.GetEnvironmentVariable("FA_FIELD_TEST");
        string[] ids = key switch
        {
            "workshop" => new[] { "bolt_sentry", "clockwork_bulwark", "generic_soldier" },
            "rescue" => new[] { "frost_tusk", "frost_stalker", "gale_caller" },
            "crossings" => new[] { "mire_lurker", "tidewrack_raider" },
            "caravan" => new[] { "cinder_charger", "dust_raider" },
            "ford" => new[] { "manor_shieldsworn", "generic_ranger", "carrion_hound" },
            "stacks" => new[] { "archive_ward", "basalt_sentinel" },
            "evacuation" => new[] { "caster_ember_adept", "beast_direboar" },
            "quarry" => new[] { "basalt_spitter", "crag_ambusher" },
            "veil" => new[] { "mirage_hunter" },
            "pack" => new[] { "dire_wolf", "carrion_hound", "carrion_hound" },
            "duel" => new[] { "caster_mind_render", "caster_veil_witch" },
            "engineer" => new[] { "engineer_grand_turret", "engineer_shop_frame", "engineer_half_finished" },
            "conductor" => new[] { "conductor_final_service", "conductor_wake_keeper", "conductor_honored_dead" },
            "namer" => new[] { "namer_first_layer", "namer_bound_servant", "namer_seventh_layer" },
            "astrologer" => new[] { "astrologer_read_ahead", "astrologer_sealkeeper", "astrologer_foregone" },
            "wenna" => new[] { "wenna_curriculum", "wenna_proctor", "wenna_invigilator" },
            "aurel" => new[] { "aurel_annotator", "aurel_marginalia", "aurel_second_verse" },
            "joren" => new[] { "joren_earths_argument", "joren_fires_argument", "joren_storms_argument" },
            "hess" => new[] { "hess_watching_pack", "hess_root_warden", "hess_old_growth" },
            "breach" => new[] { "veil_warper", "fracture_keeper" },
            _ => null
        };
        if (ids == null)
            return;
        pendingEnemySpawns.Clear();
        // The launcher uses its difficulty as the multiplier for every slot.
        float scale = (EncounterContextCarrier.Current?.DifficultyMult ?? 1f) * ScenarioEnemyMult();
        foreach (string id in ids)
        {
            UnitDefinition d = UnitRegistry.Get(id);
            int hp = Mathf.RoundToInt(d.MaxHealth * Mathf.Sqrt(scale));
            pendingEnemySpawns.Add(new PendingEnemySpawn
            {
                Def = d,
                MaxHealth = hp,
                Health = hp,
                BaseSpeed = d.BaseSpeed,
                Armor = d.Armor,
                AttackRange = d.AttackRange,
                AttackDamage = Mathf.RoundToInt(d.AttackDamage * scale),
                DamageScale = scale,
                BodyColor = d.BodyColor,
                NamePrefix = d.ThreatLabel
            });
        }
        GD.Print($"[FieldTest] {key} {string.Join(",", ids)}");
    }
#endif

    // Both initial enemies and reinforcements need their authored spell.
    // Keep the pre-overhaul profiles in the scripted hall and finale battles.
    private void SetEnemyAbilities(Unit unit, UnitDefinition def)
    {
        bool scripted = SunderingArmed || ConvergenceFightState() != null;
        unit.FieldProfile = scripted || unit.TeamId == 0 ? "" : def.Id;
        unit.Abilities = def.Abilities;
        unit.CasterSpell = def.CasterSpell;
        if (scripted)
        {
            string added = def.Id switch
            {
                "basalt_sentinel" => "retaliate",
                "clockwork_bulwark" => "chitin",
                "mirage_hunter" => "veil",
                "carrion_hound" => "requiem",
                "mire_lurker" => "regrowth",
                _ => null
            };
            if (added != null)
                unit.Abilities = def.Abilities.Where(a => a.Key != added).ToList();
        }
    }

    /// <summary>What the enemy panel says a unit does. The scripted hall and the finale switch
    /// field actions off (SetEnemyAbilities), so units described by one say what is left.</summary>
    private string EnemyIntel(UnitDefinition def)
    {
        if (Workshop && def.Id == GrandTurretUnit)   // its numbers depend on the parts it was built with
            return "Alternates one shot at full damage with up to 2 lighter shots. When you destroy it, up to 2 Bench Turrets appear on the tiles marked +.";
        if (!SunderingArmed && ConvergenceFightState() == null)
            return def.IntelDescription;
        return def.Id switch
        {
            "astrologer_foregone" => "Charges for 1 turn, then hits the marked tile. Move off that tile to avoid it. " +
                                     "When it dies, a Sealkeeper takes its place.",
            "astrologer_read_ahead" or "astrologer_sealkeeper" or "basalt_sentinel" or "clockwork_bulwark"
                or "mirage_hunter" or "carrion_hound" or "mire_lurker"
                => "In this fight it only moves and makes its basic attack.",
            _ => def.IntelDescription,
        };
    }

    private readonly HashSet<Vector2I> _fieldLandings = new();
    private readonly Dictionary<Unit, EnemyIntent> _liveWires = new();
    private readonly Dictionary<TileData, int> _shortImbues = new();
    private readonly Dictionary<TileData, int> _looseStone = new();
    private readonly Dictionary<Unit, Vector2I> _footnotes = new();
    private readonly Dictionary<Unit, TileData> _rootPatches = new();

    private void ReleaseRoots(Unit warden)
    {
        if (_rootPatches.Remove(warden, out TileData tile) &&
            _looseStone.Remove(tile, out int original) && tile.MoveCost == original + 1)
            tile.MoveCost = original;
    }

    private readonly HashSet<Vector2I> _arrivalTiles = new();
    [NotSaved] private bool _refreshMarksQueued;

    private void UpdateFieldMarks(Unit mover, TileData entered, MovementKind kind)
    {
        if (CombatSim.Active || entered == null || grid?.GetTile(entered.Axial) != entered)
            return;
        if (mover.FieldProfile == "hess_root_warden")
            ReleaseRoots(mover);
        bool refresh = _arrivalTiles.Count > 0 || enemyUnits.Any(e => IsValidActor(e) && e.ArrivalNote.Length > 0);
        if (kind == MovementKind.Walked && mover.TeamId == 0 && _footnotes.ContainsValue(entered.Axial))
        {
            foreach (Unit author in _footnotes.Where(pair => pair.Value == entered.Axial).Select(pair => pair.Key).ToList())
                _footnotes.Remove(author);
            refresh = true;
        }
        if (!refresh || _refreshMarksQueued)
            return;
        _refreshMarksQueued = true;
        Callable.From(RefreshFieldMarks).CallDeferred();
    }

    private void RefreshFieldMarks()
    {
        _refreshMarksQueued = false;
        if (IsInsideTree() && IsInstanceValid(grid))
            RefreshThreatTiles();
    }

    private void PreviewArrivals(Unit enemy)
    {
        enemy.ArrivalNote = "";
        if (enemy.CurrentIntent != null)
            enemy.CurrentIntent.ArrivalCount = -1;
        if (enemy.FieldProfile is not ("engineer_grand_turret" or "conductor_final_service"
            or "wenna_curriculum" or "hess_old_growth" or "astrologer_foregone"))
            return;
        if (enemy.FieldProfile == "conductor_final_service" && enemy.Stats.Health * 2 >= enemy.Stats.MaxHealth)
            return;
        UnitAbilityDef ability = enemy.Abilities.FirstOrDefault(a => a.Key == "deathburst");
        if (ability == null)
            return;
        string id = ability.GetStringParam("unit", "conductor_honored_dead");
        int count = ability.GetIntParam("count", 2);
        int open = 0;
        foreach (TileData tile in DeathburstEffect.OpenTiles(grid, enemy.CurrentTile.Axial).Take(count))
        {
            _arrivalTiles.Add(tile.Axial);
            open++;
        }
        string label = UnitRegistry.Get(id).ThreatLabel;
        if (enemy.CurrentIntent != null)
            enemy.CurrentIntent.ArrivalCount = open;
        enemy.ArrivalNote = open == 0
            ? $"No open tile for {label}. Keep the adjacent tiles occupied to prevent reinforcements."
            : $"If you defeat this enemy now, {label} reinforcements appear on the tiles marked + ({open} total).";
    }

    private void ExpireField()
    {
        // A postponed reload can keep its intent after the tripwire expires.
        foreach (Unit gun in _liveWires.Keys)
            if (IsValidActor(gun))
                ClearBeamMark(gun, "The beam has expired. You can cross safely.");
        _liveWires.Clear();
        _footnotes.Clear();
        foreach (var pair in _shortImbues)
            if (pair.Key.FieldRevision == pair.Value && pair.Key.Reaction == ElementReaction.None)
                ElementReactions.WriteRaw(pair.Key, TileElementType.None);
        _shortImbues.Clear();
        foreach (var pair in _looseStone)
            if (pair.Key.MoveCost == pair.Value + 1)
                pair.Key.MoveCost--;
        _looseStone.Clear();
        _rootPatches.Clear();
        foreach (Unit u in enemyUnits)
        {
            if (!IsValidActor(u))
                continue;
            if (u.OpenVeilPhases > 0)
                u.OpenVeilPhases--;
            if (u.DenShield > 0)
            {
                u.Stats.Shield = Math.Max(0, u.Stats.Shield - u.DenShield);
                u.DenShield = 0;
                u.RefreshHealthBar();
            }
            u.ResistStep = false;
            u.OpenPlate = false;
        }
        foreach (Unit u in playerUnits)
            if (IsValidActor(u) && u.StunProtection > 0)
                u.StunProtection--;
    }

    private void FieldElement(Unit owner, Vector2I at, TileElementType element)
    {
        if (CombatSim.Active || !IsImbuableTile(at) || ClauseStruck(owner))
            return;
        TileData tile = grid.GetTile(at);
        bool bare = tile.ElementType == TileElementType.None ||
            (_shortImbues.TryGetValue(tile, out int version) && version == tile.FieldRevision);
        TileEntryReactions.ImbueTile(tile, element, 1f, owner);
        if (bare && tile.ElementType == element && tile.Reaction == ElementReaction.None)
            _shortImbues[tile] = tile.FieldRevision;
    }

    private void ReleaseOath(Unit source)
    {
        if (source.FieldProfile != "caster_veil_witch")
            return;
        Unit victim = source.OathVictim;
        source.OathVictim = null;
        if (IsValidActor(victim) && source.OathRevision == victim.BleedRevision &&
            victim.HasStatus("bleed"))
            victim.RemoveStatus("bleed");
    }

    private bool FieldTarget(Unit u) => IsValidActor(u) && !u.IsStructure &&
        !u.IsDeathQueued && !u.HasStatus("untargetable");

    private int DistanceToObjective(Vector2I at) =>
        FieldObjective(at) is Vector2I goal ? grid.Distance(at, goal) : 0;

    private Vector2I? FieldObjective(Vector2I at)
    {
        if (IsValidActor(_wardUnit))
            return _wardUnit.CurrentTile.Axial;
        if (IsValidActor(_slayTarget))
            return _slayTarget.CurrentTile.Axial;
        if (ReachActive || CaptureActive || _objective?.Kind == CombatObjectiveDef.KindHoldZone)
        {
            EnsureObjectiveZone();
            if (_objectiveZone.Count > 0)
                return _objectiveZone.OrderBy(tile => grid.Distance(at, tile)).ThenBy(tile => tile.X).ThenBy(tile => tile.Y).First();
        }
        if (RitualActive || DestroyActive || SeizeActive)
        {
            string kind = RitualActive ? RitualAnchorKind : DestroyActive ? StoresKind : CacheKind;
            return fieldObjects.Where(o => IsValidActor(o) && o.MapObjectKind == kind)
                .OrderBy(o => grid.Distance(at, o.CurrentTile.Axial))
                .Select(o => (Vector2I?)o.CurrentTile.Axial).FirstOrDefault();
        }
        return null;
    }

    private static EnemyIntent PlanCasterMove(Unit enemy, Vector2I tile, bool wait = false) =>
        new EnemyIntent
        {
            Kind = IntentKind.Work,
            FieldMove = FieldAction.Reposition,
            FieldOrigin = enemy.CurrentTile.Axial,
            TargetTile = tile,
            WorkNote = wait
                ? "All targets are slowed. It can move but will not attack this turn."
                : "Moves into casting range without attacking.",
            Revealed = true
        };

    // The two marks are alternatives. Only the first becomes ChannelTile.
    private EnemyIntent PlanPrediction(Unit enemy, Unit nearest)
    {
        List<Unit> gate = GateTargets(enemy);
        bool forced = nearest.IsTaunting || HasTargetOverride(enemy);
        List<Unit> marks = playerUnits.Where(FieldTarget)
            .Where(p => !forced && (gate == null || gate.Contains(p)) && BlastCanReach(enemy, p.CurrentTile.Axial))
            .OrderBy(p => DistanceToObjective(p.CurrentTile.Axial))
            .ThenBy(p => grid.Distance(enemy.CurrentTile, p.CurrentTile))
            .ThenBy(p => p.CurrentTile.Axial.X).ThenBy(p => p.CurrentTile.Axial.Y)
            .Take(2).ToList();
        if (marks.Count == 0)
        {
            if (!BlastCanReach(enemy, nearest.CurrentTile.Axial))
                return PlanCasterMove(enemy, nearest.CurrentTile.Axial);
            marks.Add(nearest);
        }
        int damage = ChannelDamage(enemy);
        return new EnemyIntent
        {
            Kind = IntentKind.Channel,
            TargetUnit = marks[0],
            TargetTile = marks[0].CurrentTile.Axial,
            ThreatTiles = marks.Select(p => p.CurrentTile.Axial).ToList(),
            WorkNote = marks.Count == 2
                ? $"It will remove 1 mark when it starts charging. The other tile will take {damage} damage and Slow for 2 turns."
                : $"The marked tile will take {damage} damage and Slow for 2 turns.",
            Value = damage,
            BaseValue = damage
        };
    }

    private bool HasTargetOverride(Unit enemy) =>
        FindTargetOverride(enemy) != null;

    private Unit SpecialistAim(Unit u, Unit fallback)
    {
        int Score(Unit p) => u.FieldProfile switch
        {
            "caster_arclance_savant" => p.Stats.Health + p.Stats.Armor,
            "caster_grave_caller" => p.Stats.Health - (p.HasStatus("poisoned") ? 1000 : 0),
            "caster_hourglass_magus" => p.Stats.BaseSpeed - (p.HasStatus("slowed") ? 100 : 0),
            "caster_thornspeaker" => p.HasStatus("rooted") ? -100 : p.Stats.BaseSpeed,
            "caster_mind_render" => p.StunProtection > 0 ? -100 : p.Stats.BaseSpeed,
            "caster_veil_witch" => p.HasStatus("bleed") ? -100 : p.Stats.Health,
            _ => 0
        };
        if (u.FieldProfile is not ("caster_arclance_savant" or "caster_grave_caller"
            or "caster_hourglass_magus" or "caster_thornspeaker" or "caster_mind_render"
            or "caster_veil_witch"))
            return fallback;
        if (fallback.IsTaunting || HasTargetOverride(u) || GateTargets(u) != null)
            return fallback;
        return playerUnits.Where(FieldTarget)
            .Where(p => BlastCanReach(u, p.CurrentTile.Axial))
            .OrderByDescending(Score).ThenBy(p => grid.Distance(u.CurrentTile, p.CurrentTile))
            .FirstOrDefault() ?? fallback;
    }

    private bool FieldMobile(Unit u) => IsValidActor(u) && u.CanAct() && !u.IsStructure &&
        !u.HasBehaviorTag("immobile") && u.Stats.BaseSpeed > 0 &&
        !ForcedMove.IsAnchored(u) && !u.HasStatus("pinned") && u.EffectiveMovement(u.Stats.BaseSpeed) > 0;

    private int Pressure(Vector2I at) => playerUnits.Count(p =>
        FieldTarget(p) && grid.Distance(p.CurrentTile.Axial, at) == 1);

    private bool IsAlone(Unit p) => !playerUnits.Any(q => q != p && FieldTarget(q)
        && grid.Distance(p.CurrentTile, q.CurrentTile) == 1);

    private bool CanRelieve(Unit u, Unit ward) =>
        FieldMobile(u) && FieldMobile(ward) && u.TeamId == ward.TeamId &&
        grid.Distance(u.CurrentTile, ward.CurrentTile) == 1 &&
        u.CurrentTile.Occupant == u && ward.CurrentTile.Occupant == ward &&
        LaneGroundOpen(u.CurrentTile.Axial, ward.CurrentTile.Axial) &&
        LaneGroundOpen(ward.CurrentTile.Axial, u.CurrentTile.Axial) &&
        grid.StepLegal(u.CurrentTile.Axial, ward.CurrentTile.Axial) &&
        grid.StepLegal(ward.CurrentTile.Axial, u.CurrentTile.Axial) &&
        !ward.ZoneOfControlLeavers(grid, ward.CurrentTile, u.CurrentTile).Any(a => a.HasBehaviorTag("pinner")) &&
        !u.ZoneOfControlLeavers(grid, u.CurrentTile, ward.CurrentTile).Any(a => a.HasBehaviorTag("pinner")) &&
        !u.CurrentTile.IsHazardous && !ward.CurrentTile.IsHazardous &&
        !u.CurrentTile.IsSlick && !ward.CurrentTile.IsSlick &&
        Pressure(ward.CurrentTile.Axial) > Pressure(u.CurrentTile.Axial);

    private List<Vector2I> Beam(Unit u, Vector2I direction)
    {
        var cells = new List<Vector2I>();
        Vector2I at = u.CurrentTile.Axial;
        for (int n = 1; n <= u.AttackRange; n++)
        {
            Vector2I next = at + direction * n;
            TileData tile = grid.GetTile(next);
            if (tile == null || tile.BlocksLineOfSight || !grid.HasLineOfSight(at, next))
                break;
            cells.Add(next);
        }
        return cells;
    }

    private EnemyIntent PlanField(Unit u)
    {
        string id = u.FieldProfile;
        int sling = u.FieldDamage(4);
        int impact = u.FieldDamage(5);
        int light = u.FieldDamage(3);
        Vector2I from = u.CurrentTile.Axial;
        EnemyIntent Mark(FieldAction name, string note, Vector2I dest, Unit unit = null, int value = 0)
            => new EnemyIntent
            {
                Kind = IntentKind.Work,
                FieldMove = name,
                WorkNote = note,
                FieldOrigin = from,
                TargetTile = dest,
                TargetUnit = unit,
                ThreatTiles = { dest },
                BaseValue = value,
                Value = value,
                Revealed = true
            };
        if (HessWaits(u))   // archmage set pieces
            return Mark(FieldAction.Observe, "Does nothing until you damage her.", from);
        if (id == "wildlife_bear")
        {
            foreach (Vector2I cell in grid.GetNeighbors(from))
            {
                Unit target = grid.GetTile(cell).Occupant;
                if (FieldTarget(target) && target.TeamId != u.TeamId && LaneGroundOpen(from, cell))
                    return Mark(FieldAction.StalledStrike, $"Holds position and strikes for {u.AttackDamage} damage.",
                        cell, target, u.AttackDamage);
            }
            return Mark(FieldAction.Brace, "Holds position and gains 4 shield for 1 turn.", from);
        }
        if (id == "wildlife_crows")
        {
            if (u.RetreatAfterScout)
            {
                Unit threat = FindNearestPlayerUnit(u);
                Vector2I shelter = grid.GetReachableTilesWithBudget(u, u.EffectiveMoveRange).Keys
                    .Where(at => grid.GetTile(at).CanEnter(u) && !grid.GetTile(at).IsHazardous)
                    .OrderByDescending(grid.HasAnyCover)
                    .ThenByDescending(at => IsValidActor(threat) ? grid.Distance(at, threat.CurrentTile.Axial) : 0)
                    .DefaultIfEmpty(from).First();
                return Mark(FieldAction.Retreat, "Moves toward cover without attacking.", shelter);
            }
            TileData hidden = grid.Tiles.Values.Where(t => t.Glyph is { Invisible: true, Consumed: false } &&
                    t.Glyph.OwnerTeam != u.TeamId)
                .OrderBy(t => grid.Distance(from, t.Axial)).FirstOrDefault(t => grid.GetPathTo(u, t) != null);
            if (hidden != null)
                return Mark(FieldAction.Scout, "Moves beside this tile to reveal a hidden glyph.", hidden.Axial);
        }
        if (id == "hess_root_warden" && GetBulwarkWard(u) == null &&
            u.FieldActions % 2 == 0 && Pressure(from) == 0)
        {
            Unit runner = FindNearestPlayerUnit(u);
            if (IsValidActor(runner))
                foreach (Vector2I cell in grid.GetNeighbors(from).OrderBy(at => grid.Distance(at, runner.CurrentTile.Axial)))
                    if (grid.GetTile(cell).CanEnter(u))
                        return Mark(FieldAction.Roots, "Gains 2 armor. This tile costs 1 extra movement until the next enemy turn.", cell);
        }
        if (u.HoldNext)
        {
            if (id == "engineer_half_finished")
            {
                Unit adjacent = FindNearestPlayerUnit(u);
                if (IsValidActor(adjacent) && grid.Distance(u.CurrentTile, adjacent.CurrentTile) == 1)
                    return Mark(FieldAction.StalledStrike, $"Cannot move. Strikes for {u.AttackDamage} damage.",
                        adjacent.CurrentTile.Axial, adjacent, u.AttackDamage);
            }
            return Mark(FieldAction.Recover, "Holds position for 1 action.", from);
        }
        if (id == "hess_watching_pack" && !u.IsMidFightSummon &&
            !u.AbilityUseCounts.ContainsKey("awake") &&
            enemyUnits.Any(a => IsValidActor(a) && a.FieldProfile == "hess_root_warden") &&
            !enemyUnits.Any(a => IsValidActor(a) && a.Stats.Health < a.Stats.MaxHealth) &&
            !playerUnits.Any(p => FieldTarget(p) && grid.Distance(p.CurrentTile, u.CurrentTile) <= 3))
            return Mark(FieldAction.Observe, "Wakes when a unit approaches or an ally is hurt.", from);
        if (u.FieldCooldown > 0)
        {
            if (id == "joren_fires_argument" && FieldMobile(u) && Pressure(from) == 0)
            {
                Unit earth = NearestFormationAlly(u, "joren_earths_argument");
                Unit victim = FindNearestPlayerUnit(u);
                if (earth != null && IsValidActor(victim) && !victim.IsTaunting && !HasTargetOverride(u))
                {
                    Vector2I aimAt = victim.CurrentTile.Axial;
                    foreach (Vector2I next in grid.GetNeighbors(from)
                        .Where(n => !_fieldLandings.Contains(n) && FreeStep(u, n)
                            && grid.Distance(n, earth.CurrentTile.Axial) > grid.Distance(from, earth.CurrentTile.Axial))
                        .OrderBy(n => grid.Distance(n, aimAt)))
                        return Mark(FieldAction.Orbit, "Moves away from Earth to prepare another charge.", next);
                }
            }
            if (id is "basalt_spitter" or "bolt_sentry")
            {
                EnemyIntent rest = Mark(FieldAction.Reload, "It cannot fire again this action.", from);
                rest.ThreatTiles.Clear();
                if (_liveWires.TryGetValue(u, out EnemyIntent wire))
                {
                    rest.FieldMove = FieldAction.LiveBeam;
                    rest.WorkNote = $"The first time you walk onto a marked tile this turn, you take {wire.Value} damage. Forced movement is safe.";
                    rest.Value = wire.Value;
                    rest.TargetTile = wire.TargetTile;
                    rest.FieldStep = wire.FieldStep;
                    rest.ThreatTiles.AddRange(wire.ThreatTiles);
                }
                return rest;
            }
            return null;
        }
        EnemyIntent formation = PlanFieldPosition(u);
        if (formation != null)
            return formation;
        if (id == "manor_shieldsworn")
        {
            Unit ward = GetBulwarkWard(u);
            if (!CanRelieve(u, ward))
                return null;
            EnemyIntent rescue = Mark(FieldAction.Relieve, $"Swaps with {ward.Name} instead of bracing.", ward.CurrentTile.Axial, ward);
            rescue.ThreatTiles.Add(from);
            return rescue;
        }
        if (id == "tidewrack_raider")
        {
            Unit ally = enemyUnits.Where(a => a != u && IsValidActor(a) && !a.IsStructure &&
                    !a.IsMapObject && a.Stats.Health < a.Stats.MaxHealth && a.RepairArmor == 0)
                .OrderBy(a => (float)a.Stats.Health / Math.Max(1, a.Stats.MaxHealth))
                .ThenBy(a => grid.Distance(a.CurrentTile, u.CurrentTile)).FirstOrDefault();
            if (ally == null)
                return null;
            int dist = grid.Distance(u.CurrentTile, ally.CurrentTile);
            if (u.FieldActions % 2 == 1 && dist <= 2)
                return Mark(FieldAction.Repair, $"Grants {ally.Name} 2 armor within 2 tiles.", ally.CurrentTile.Axial, ally);
            if (dist > 2 && u.FieldActions % 2 == 0)
                return Mark(FieldAction.Rally, $"Moves toward {ally.Name}.", ally.CurrentTile.Axial, ally);
            return null;
        }
        if (id is not ("cinder_charger" or "frost_tusk" or "beast_direboar" or "joren_fires_argument"
            or "dust_raider" or "crag_ambusher" or "archive_ward" or "bolt_sentry" or "basalt_spitter"
            or "aurel_second_verse" or "engineer_grand_turret" or "joren_storms_argument"
            or "hess_old_growth" or "aurel_marginalia" or "namer_first_layer" or "engineer_bench_turret"
            or "wenna_aldric"))
            return null;
        Unit near = FindNearestPlayerUnit(u);
        if (!IsValidActor(near))
            return null;
        Vector2I aim = near.CurrentTile.Axial;
        int distance = grid.Distance(from, aim);
        List<Unit> options = playerUnits.Where(FieldTarget)
            .Where(p => !near.IsTaunting || p == near)
            .OrderBy(p => grid.Distance(from, p.CurrentTile.Axial)).ToList();
        if (SpreadTargets)
            options = options.OrderBy(p => _spreadDamage.TryGetValue(p, out int dmg) &&
                dmg >= p.Stats.Health + p.Stats.Shield ? 1 : 0).ToList();
        List<Unit> gate = GateTargets(u);
        if (gate != null)
            options.RemoveAll(p => !gate.Contains(p));
        if (HasTargetOverride(u))
            options = new List<Unit> { near };
        if (id == "engineer_bench_turret")
        {
            Unit mark = options.Where(p => RangedShotAvailable(u, p.CurrentTile.Axial))
                .OrderBy(p => _benchTargets.Contains(p))
                .ThenBy(p => grid.Distance(from, p.CurrentTile.Axial)).FirstOrDefault();
            if (mark == null)
                return Mark(FieldAction.Watch, "No visible target in range.", from);
            return Mark(FieldAction.CloseShot, $"Fires at this tile for {u.AttackDamage} damage.",
                mark.CurrentTile.Axial, mark, u.AttackDamage);
        }
        if (id == "wenna_aldric")
        {
            // Three attacks in order. The first is the ordinary shot, planned like anyone's.
            int question = u.FieldActions % 3;
            if (question == 1)
            {
                List<Vector2I> shots = options.Where(p => RangedShotAvailable(u, p.CurrentTile.Axial))
                    .Take(2).Select(p => p.CurrentTile.Axial).ToList();
                if (shots.Count == 0)
                    return null;
                int each = Math.Max(1, u.AttackDamage - 2);
                EnemyIntent split = Mark(FieldAction.SplitFire, $"{each} damage on each marked tile.", shots[0], null, each);
                split.ThreatTiles = shots;
                return split;
            }
            Unit under = question != 2 ? null
                : options.FirstOrDefault(x => grid.Distance(u.CurrentTile, x.CurrentTile) is >= 2 and <= 4);
            if (under == null)
                return null;
            int stone = Math.Max(1, u.AttackDamage - 1);
            return Mark(FieldAction.Stonefall, $"{stone} damage over cover. Rubble costs 1 extra movement for one turn.",
                under.CurrentTile.Axial, under, stone);
        }
        if (id == "basalt_spitter")
        {
            Unit p = options.FirstOrDefault(x => grid.Distance(u.CurrentTile, x.CurrentTile) is >= 2 and <= 4);
            if (p == null)
                return Mark(FieldAction.BlindSpot, "No target at range 2 to 4.", from);
            return Mark(FieldAction.Stonefall, $"{sling} damage over cover. Rubble costs 1 extra movement for one turn.", p.CurrentTile.Axial, p, sling);
        }
        if (id == "archive_ward")
        {
            if (u.Aisle.HasValue)
                foreach (Vector2I at in Beam(u, u.Aisle.Value))
                {
                    Unit occ = grid.GetTile(at).Occupant;
                    if (occ == null)
                        continue;
                    if (options.Contains(occ))
                        return Mark(FieldAction.AisleShot, $"Fires for {impact} along its current aisle.", at, occ, impact);
                    break;
                }
            foreach (Vector2I dir in FacingDirs)
            {
                List<Vector2I> line = Beam(u, dir);
                Unit first = line.Select(a => grid.GetTile(a).Occupant).FirstOrDefault(p => p != null);
                if (first == null || !options.Contains(first))
                    continue;
                EnemyIntent turn = Mark(FieldAction.Rotate, "Turns without firing.", line[0]);
                turn.FieldStep = dir;
                turn.ThreatTiles = line;
                return turn;
            }
            return Mark(FieldAction.Watch, "No occupied aisle in sight.", from);
        }
        if (id == "bolt_sentry")
        {
            if (distance <= 1)
                return Mark(FieldAction.CloseShot, $"Fires at this tile for {impact} damage.", aim, near, impact);
            Vector2I dir = FacingToward(from, aim);
            if (dir == Vector2I.Zero)
                return null;
            List<Vector2I> cells = Beam(u, dir);
            if (cells.Count == 0)
                return Mark(FieldAction.Watch, "No clear line of sight.", from);
            EnemyIntent wire = Mark(FieldAction.ArmBeam, $"You can cross safely now. Next turn the first unit you walk into the beam takes {impact} damage.", cells[^1], null, impact);
            wire.FieldStep = dir;
            wire.ThreatTiles = cells;
            return wire;
        }
        if (id == "aurel_second_verse" && u.FieldActions % 2 == 1 && u.LastShot.HasValue)
            return Mark(FieldAction.Reprise, $"Repeats the previous shot for {light}.", u.LastShot.Value, null, light);
        if (id == "engineer_grand_turret" && u.FieldActions % 2 == 1)
        {
            List<Vector2I> shots = options.Where(p => RangedShotAvailable(u, p.CurrentTile.Axial))
                .Take(2).Select(p => p.CurrentTile.Axial).ToList();
            if (shots.Count == 0)
                return Mark(FieldAction.Watch, "No visible target for split fire.", from);
            EnemyIntent split = Mark(FieldAction.SplitFire, $"{light} damage on each marked tile.", shots[0], null, light);
            split.ThreatTiles = shots;
            return split;
        }
        if (id == "joren_storms_argument" && u.FieldActions % 2 == 1)
        {
            Unit earth = NearestFormationAlly(u, "joren_earths_argument");
            Vector2I pivot = earth?.CurrentTile.Axial ?? FieldObjective(from) ?? aim;
            int radius = grid.Distance(from, pivot);
            foreach (Vector2I cell in grid.GetNeighbors(from)
                .Where(cell => !_fieldLandings.Contains(cell) && FreeStep(u, cell))
                .OrderBy(cell => Math.Abs(grid.Distance(cell, pivot) - radius)))
                if (grid.Distance(cell, aim) >= 2 && grid.HasLineOfSight(cell, aim))
                    return Mark(FieldAction.Orbit, "Moves to a different firing angle.", cell);
            Unit mark = options.FirstOrDefault(p => RangedShotAvailable(u, p.CurrentTile.Axial));
            if (mark != null)
                return Mark(FieldAction.CloseShot, $"Cannot circle. Fires for {sling} damage.",
                    mark.CurrentTile.Axial, mark, sling);
        }
        if (id == "hess_old_growth" && u.Stats.Health * 2 < u.Stats.MaxHealth &&
            !u.AbilityUseCounts.ContainsKey("canopy"))
        {
            List<Vector2I> ground = grid.GetNeighbors(from).Where(a => grid.GetTile(a).CanEnter(u))
                .OrderBy(a => grid.Distance(a, aim)).Take(2).ToList();
            if (ground.Count == 0)
                return null;
            EnemyIntent roots = Mark(FieldAction.Canopy, "These tiles cost 1 extra movement for one turn.", ground[0]);
            roots.ThreatTiles = ground;
            return roots;
        }
        if (id == "namer_first_layer" && u.Stats.Health < u.Stats.MaxHealth &&
            !u.AbilityUseCounts.ContainsKey("binding"))
        {
            Unit layer = enemyUnits.FirstOrDefault(a => IsValidActor(a) && a.FieldProfile == "namer_seventh_layer" &&
                grid.Distance(a.CurrentTile, u.CurrentTile) == 1);
            if (layer != null)
                return Mark(FieldAction.Bind, "Grants 2 shield if still adjacent.", layer.CurrentTile.Axial, layer);
        }
        if (id == "namer_first_layer" && FieldMobile(u) && distance > 1)
        {
            Unit servant = NearestFormationAlly(u, "namer_bound_servant");
            if (servant != null && grid.Distance(servant.CurrentTile, near.CurrentTile) <= distance)
            {
                foreach (Vector2I next in grid.GetNeighbors(servant.CurrentTile.Axial)
                    .Where(n => !_fieldLandings.Contains(n) && grid.GetTile(n).CanEnter(u) &&
                        !grid.GetTile(n).IsHazardous && grid.Distance(n, aim) < grid.Distance(servant.CurrentTile.Axial, aim))
                    .OrderBy(n => grid.Distance(from, n)))
                    if (grid.GetPathTo(u, grid.GetTile(next)) != null)
                        return Mark(FieldAction.Regroup, "Moves in front of the nearest servant.", next);
            }
        }
        if (!FieldMobile(u))
            return null;
        if (id is "dust_raider" or "crag_ambusher" or "aurel_marginalia")
        {
            if (distance != 1)
                return null;
            bool pull = id == "crag_ambusher";
            if (pull && !grid.GetNeighbors(aim).Any(a => grid.GetTile(a).IsHazardous ||
                !LaneGroundOpen(aim, a)))
                return null;
            if (id == "dust_raider" && !IsAlone(near))
                return null;
            if (id == "aurel_marginalia" && grid.GetNeighbors(from).Count == 6)
                return null;
            foreach (Vector2I step in grid.GetNeighbors(from).OrderByDescending(x => grid.Distance(x, aim)))
            {
                if (_fieldLandings.Contains(step) || !FreeStep(u, step) || (pull && step != from + (from - aim)))
                    continue;
                if (id == "aurel_marginalia" && grid.GetNeighbors(step).Count == 6)
                    continue;
                EnemyIntent move = Mark(pull ? FieldAction.Hook : FieldAction.Withdraw, pull ?
                    $"Deals {light} damage, steps back and pulls you 1 tile. Block the retreat to stop the pull." :
                    $"Deals {u.AttackDamage} damage and retreats 1 tile on a hit." +
                    (id == "dust_raider" ? " Stand beside an ally to stop the retreat." : ""),
                    aim, near, pull ? light : u.AttackDamage);
                move.FieldStep = step;
                move.ThreatTiles.Add(step);
                if (pull)
                    move.ThreatTiles.Add(from);
                return move;
            }
            return null;
        }
        if (id is not ("cinder_charger" or "frost_tusk" or "beast_direboar" or "joren_fires_argument"))
            return null;
        foreach (Unit p in options)
        {
            Vector2I dest = p.CurrentTile.Axial;
            int run = LaneRun(from, dest, u, out Vector2I d);
            if (run < 3 || run > 4 || run - 1 > u.EffectiveMovement(3))
                continue;
            if (_fieldLandings.Contains(dest - d))
                continue;
            FieldAction name = id switch
            {
                "frost_tusk" => FieldAction.IceRun,
                "beast_direboar" => FieldAction.Shoulder,
                _ => FieldAction.FireRun
            };
            EnemyIntent action = Mark(name, $"Runs {run - 1} steps and strikes for {impact}. " +
                (name == FieldAction.Shoulder ? "Pushes 1." : "Leaves a trail even on a miss."), dest, p, impact);
            action.FieldStep = d;
            action.LockedDirection = d;
            action.Commitment = IntentCommitment.Direction;
            action.ThreatTiles.Clear();
            for (int j = 0; j <= run; j++)
                action.ThreatTiles.Add(from + d * j);
            if (name == FieldAction.Shoulder && grid.GetTile(dest + d)?.CanEnter(p) == true)
                action.ThreatTiles.Add(dest + d);
            return action;
        }
        return null;
    }

    private bool FreeStep(Unit u, Vector2I at)
    {
        TileData t = grid.GetTile(at);
        return FieldMobile(u) && t != null && t.CanEnter(u) && !t.IsHazardous &&
            grid.Distance(u.CurrentTile.Axial, at) == 1 && LaneGroundOpen(u.CurrentTile.Axial, at) &&
            !u.ZoneOfControlLeavers(grid, u.CurrentTile, t).Any(a => a.HasBehaviorTag("pinner"));
    }

    private void RoughGround(Vector2I at)
    {
        TileData t = grid.GetTile(at);
        if (CombatSim.Active || t == null || !t.IsWalkable || t.IsBlocked || _looseStone.ContainsKey(t))
            return;
        _looseStone[t] = t.MoveCost;
        t.MoveCost++;
    }

    private void ClearBeamMark(Unit gun, string note)
    {
        EnemyIntent intent = gun.CurrentIntent;
        if (intent?.FieldMove != FieldAction.LiveBeam)
            return;
        intent.FieldMove = FieldAction.Reload;
        intent.Value = 0;
        intent.TargetTile = gun.CurrentTile.Axial;
        intent.WorkNote = note;
        intent.ThreatTiles.Clear();
        UpdateIntentDisplay(gun);
        RefreshThreatTiles();
    }

    private void CheckTripwire(Unit mover, TileData entered, MovementKind kind)
    {
        if (kind != MovementKind.Walked || CombatSim.Active || entered == null ||
            !playerUnits.Contains(mover) || _liveWires.Count == 0)
            return;
        foreach (var pair in _liveWires.ToArray())
        {
            Unit gun = pair.Key;
            EnemyIntent plan = pair.Value;
            if (!IsValidActor(mover) || mover.CurrentTile != entered)
                break;
            if (!IsValidActor(gun) || !gun.CanAct() || gun.CurrentTile.Axial != plan.FieldOrigin ||
                !plan.ThreatTiles.Contains(entered.Axial) ||
                !Beam(gun, plan.FieldStep).Contains(entered.Axial) || !_liveWires.Remove(gun))
                continue;
            ClearBeamMark(gun, "The beam has fired. You can cross safely.");
            combatUI?.AppendActionLog($"{gun.Name} fires its beam at {mover.Name} for {plan.Value} damage.");
            mover.ApplyDamage(plan.Value, gun, Delivery.Bolt);
        }
    }

    private async Task ExecuteField(Unit u, EnemyIntent plan)
    {
        if (!IsValidActor(u) || plan.TargetTile == null)
            return;
        Vector2I at = plan.TargetTile.Value;
        Unit target = plan.TargetUnit;
        Vector2I from = plan.FieldOrigin;
        Vector2I step = plan.FieldStep;
        FieldAction action = plan.FieldMove.Value;
        // CloseOutIntentBeat also counts this activation.
        if (action == FieldAction.Relieve)
            u.FieldCooldown = 3;
        if (action is FieldAction.ArmBeam or FieldAction.Stonefall or FieldAction.Hook or FieldAction.Withdraw or
            FieldAction.FireRun or FieldAction.IceRun or FieldAction.Shoulder)
            u.FieldCooldown = 2;
        if (action is FieldAction.Recover or FieldAction.StalledStrike)
            u.HoldNext = false;
        if (u.CurrentTile.Axial != from)
            return;
        if (u == _holdStrikeFor && action is not (FieldAction.FireRun or FieldAction.IceRun or FieldAction.Shoulder or FieldAction.Intercept))
            return;
        if (action is FieldAction.LiveBeam or FieldAction.Reload or FieldAction.BlindSpot or FieldAction.Watch or FieldAction.Observe or FieldAction.Recover)
            return;
        switch (action)
        {
            case FieldAction.Brace:
                u.DenShield = 4;
                u.Stats.Shield += u.DenShield;
                u.RefreshHealthBar();
                break;
            case FieldAction.Scout:
                WalkFieldRoute(u, at, stopShort: true);
                TileData tile = grid.GetTile(at);
                if (IsValidActor(u) && grid.Distance(u.CurrentTile.Axial, at) <= 1 &&
                    tile?.Glyph is { Invisible: true, Consumed: false } glyph && glyph.OwnerTeam != u.TeamId)
                {
                    glyph.Invisible = false;
                    tile.TileView?.ShowGlyph(glyph);
                    u.RetreatAfterScout = true;
                    combatUI?.AppendActionLog($"{u.Name} reveals the glyph on the marked tile.");
                }
                break;
            case FieldAction.Retreat:
                u.RetreatAfterScout = false;
                WalkFieldRoute(u, at);
                break;
            case FieldAction.Intercept:
                if (grid.GetTile(step)?.CanEnter(u) == true)
                    WalkFieldRoute(u, step);
                if (IsValidActor(u) && grid.Distance(u.CurrentTile.Axial, at) == 1 && LaneGroundOpen(u.CurrentTile.Axial, at))
                    await StrikeTile(u, at, plan.Value, false, plan.FieldLabel);
                break;
            case FieldAction.StalledStrike:
                if (grid.Distance(from, at) == 1 && LaneGroundOpen(from, at))
                    await StrikeTile(u, at, plan.Value, false, plan.FieldLabel);
                break;
            case FieldAction.Relieve:
                if (!CanRelieve(u, target) || target.CurrentTile.Axial != at ||
                    !u.TrySpendAP(1))
                    return;
                TileData a = u.CurrentTile;
                TileData b = target.CurrentTile;
                a.ClearOccupant(u);
                b.ClearOccupant(target);
                u.PlaceOnTile(b);
                target.PlaceOnTile(a);
                break;
            case FieldAction.Reposition:
                if (!FieldMobile(u))
                    return;
                if (grid.Distance(from, at) > u.AttackRange)
                    await MoveTowardTile(u, at);
                if (IsValidActor(u) && !grid.HasLineOfSight(u.CurrentTile.Axial, at))
                    await MoveForClearShot(u, at, u.AttackRange);
                break;
            case FieldAction.Rally:
                if (FieldMobile(u))
                    await MoveTowardTile(u, at);
                break;
            case FieldAction.Repair:
            case FieldAction.Bind:
                bool bind = action == FieldAction.Bind;
                if (!IsValidActor(target) || target.TeamId != u.TeamId ||
                    grid.Distance(u.CurrentTile, target.CurrentTile) > (bind ? 1 : 2) ||
                    !u.TrySpendAP(1))
                    return;
                if (bind)
                {
                    target.Stats.Shield += 2;
                    u.AbilityUseCounts["binding"] = 1;
                }
                else if (target.Stats.Health < target.Stats.MaxHealth && target.RepairArmor == 0)
                {
                    target.Stats.Armor += 2;
                    target.RepairArmor = 2;
                }
                target.RefreshHealthBar();
                break;
            case FieldAction.Roots:
                TileData ground = grid.GetTile(at);
                if (ground != null && ground.CanEnter(u) && !_looseStone.ContainsKey(ground))
                {
                    RoughGround(at);
                    _rootPatches[u] = ground;
                }
                ApplyGuardArmor(u, GuardArmorValue);
                break;
            case FieldAction.Canopy:
                u.AbilityUseCounts["canopy"] = 1;
                foreach (Vector2I cell in plan.ThreatTiles)
                    RoughGround(cell);
                break;
            case FieldAction.Occupy:
                u.VacatedTurret = null;
                if (grid.GetTile(at)?.CanEnter(u) == true)
                    WalkFieldRoute(u, at);
                break;
            case FieldAction.Screen:
            case FieldAction.Regroup:
                WalkFieldRoute(u, at);
                if (action == FieldAction.Screen && IsValidActor(u) && u.CurrentTile.Axial == at)
                {
                    u.BraceArmor += GuardArmorValue;
                    u.Stats.Armor += GuardArmorValue;
                    u.RefreshHealthBar();
                }
                break;
            case FieldAction.Orbit:
                if (FreeStep(u, at) && u.TrySpendAP(1))
                    u.PlaceOnTile(grid.GetTile(at), MovementKind.Walked, new MoveContext(grid));
                break;
            case FieldAction.ArmBeam:
                if (u.TrySpendAP(MartialAPCosts.AttackRanged))
                    _liveWires[u] = plan;
                break;
            case FieldAction.Rotate:
                if (u.TrySpendAP(1))
                    u.Aisle = step;
                break;
            case FieldAction.CloseShot:
                await FireRangedShot(u, plan, at);
                break;
            case FieldAction.AisleShot:
                if (!u.Aisle.HasValue)
                    return;
                foreach (Vector2I cell in Beam(u, u.Aisle.Value))
                {
                    if (cell == at)
                    {
                        await FireRangedShot(u, plan, at);
                        break;
                    }
                    if (grid.GetTile(cell).IsOccupied)
                        break;
                }
                break;
            case FieldAction.Stonefall:
                if (grid.Distance(from, at) is < 2 or > 4 || grid.GetTile(at) == null)
                    return;
                int before = _strikesResolved;
                await StrikeTile(u, at, plan.Value, true, plan.FieldLabel);
                if (_strikesResolved > before)
                    RoughGround(at);
                break;
            case FieldAction.Reprise:
                if (RangedShotAvailable(u, at))
                    await StrikeTile(u, at, plan.Value, true, plan.FieldLabel);
                break;
            case FieldAction.SplitFire:
                // A single paid shot with a second area tile, like splash.
                if (!RangedShotAvailable(u, at))
                    return;
                int count = _strikesResolved;
                await StrikeTile(u, at, plan.Value, true, plan.FieldLabel);
                if (IsValidActor(u) && _strikesResolved > count && plan.ThreatTiles.Count == 2 &&
                    RangedShotAvailable(u, plan.ThreatTiles[1]))
                    ResolveStrike(u, plan.ThreatTiles[1], plan.Value, true, null);
                break;
            case FieldAction.Hook:
            case FieldAction.Withdraw:
                if (grid.Distance(from, at) != 1 || !LaneGroundOpen(from, at))
                    return;
                LastStrikeVictim = null;
                await StrikeTile(u, at, plan.Value, false, plan.FieldLabel);
                FinishFieldRetreat(u, plan, at);
                break;
            case FieldAction.IceRun:
            case FieldAction.FireRun:
            case FieldAction.Shoulder:
                await RunFieldLane(u, plan, at);
                break;
            default:
                return;
        }
        combatUI?.AppendActionLog($"{u.Name} uses {plan.FieldLabel}.");
    }

    private void FinishFieldRetreat(Unit u, EnemyIntent plan, Vector2I at)
    {
        Unit target = plan.TargetUnit;
        Vector2I from = plan.FieldOrigin;
        Vector2I step = plan.FieldStep;
        Unit hit = LastStrikeVictim;
        if (hit != target || !IsValidActor(hit) || hit.CurrentTile.Axial != at ||
            !IsValidActor(u) || u.CurrentTile.Axial != from ||
            (u.FieldProfile == "dust_raider" && !IsAlone(hit)) || !FreeStep(u, step))
            return;
        u.PlaceOnTile(grid.GetTile(step), MovementKind.Walked, new MoveContext(grid));
        if (plan.FieldMove == FieldAction.Hook && IsValidActor(u) && !ClauseStruck(u) && u.CurrentTile.Axial == step &&
            IsValidActor(hit) && hit.CurrentTile.Axial == at && grid.GetTile(from).CanEnter(hit))
            ForcedMove.Push(grid, hit, from - at, 1, 0, new MoveContext(grid), m => combatUI?.AppendActionLog(m));
    }

    private async Task RunFieldLane(Unit u, EnemyIntent plan, Vector2I at)
    {
        Vector2I from = plan.FieldOrigin;
        Vector2I dir = plan.FieldStep;
        int steps = grid.Distance(from, at) - 1;
        if (steps is < 2 or > 3 || from + dir * (steps + 1) != at || !FieldMobile(u) ||
            u.EffectiveMovement(3) < steps || u.CurrentActionPoints < 1 + MartialAPCosts.AttackMelee ||
            !u.TrySpendAP(1))
            return;
        var ctx = new MoveContext(grid);
        var trail = new List<Vector2I>();
        for (int i = 0; i < steps; i++)
        {
            Vector2I here = from + dir * i;
            Vector2I next = here + dir;
            if (!FieldMobile(u) || u.MovementInterrupted || u.CurrentTile.Axial != here ||
                !LaneGroundOpen(here, next) || !grid.StepLegal(here, next) || !grid.GetTile(next).CanEnter(u))
                break;
            u.PlaceOnTile(grid.GetTile(next), MovementKind.Walked, ctx);
            trail.Add(here);
            if (!IsValidActor(u) || u.CurrentTile.Axial != next || ctx.HaltForced ||
                Unit.WalkStepReaction?.Invoke(u, u.CurrentTile) == true)
                break;
            await ToSignal(GetTree().CreateTimer(LanceStepBeat), "timeout");
        }
        if (!IsValidActor(u))
            return;
        if (plan.FieldMove != FieldAction.Shoulder)
        {
            TileElementType element = plan.FieldMove == FieldAction.FireRun ? TileElementType.Fire : TileElementType.Frost;
            IEnumerable<Vector2I> tiles = u.FieldProfile == "joren_fires_argument" ? trail.Take(1) : trail.Skip(Math.Max(0, trail.Count - 2));
            foreach (Vector2I cell in tiles)
                FieldElement(u, cell, element);
        }
        if (!IsValidActor(u) || ctx.HaltForced || u.MovementInterrupted || trail.Count != steps ||
            u.CurrentTile.Axial != at - dir || !LaneGroundOpen(at - dir, at))
            return;
        LastStrikeVictim = null;
        if (u == _holdStrikeFor)
            return;
        await StrikeTile(u, at, plan.Value, false, plan.FieldLabel);
        Unit victim = LastStrikeVictim;
        if (plan.FieldMove == FieldAction.Shoulder && IsValidActor(victim) && victim.CurrentTile.Axial == at &&
            IsValidActor(u) && !ClauseStruck(u) && u.CurrentTile.Axial == at - dir)
            ResolveShovePath(victim, u.CurrentTile.Axial, 1, true, ctx);
    }
}
