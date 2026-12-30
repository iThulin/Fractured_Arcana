using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.Objectives.cs
//
// Purpose:        O-track runtime: non-kill victory conditions and
//                 reinforcement waves. Deadlines sample before
//                 roundNumber++ and arrivals after it. Every win/loss is
//                 DECLARED inside CheckCombatEnd, so objectives
//                 inherit the trigger-settle ordering and the
//                 emit-once guard that kill-victories already have.
// Layer:          Combat / runtime
// Collaborators:  CombatObjectiveDef.cs (data),
//                 EncounterDefinition.cs (carrier),
//                 CombatManager.cs (boundary hook, end-check,
//                   spawn sizing, SpawnRegistryUnit),
//                 CombatManager.EnemyIntents.cs (PlanAllEnemyIntents),
//                 CombatUI.cs (SetObjectiveText)
// See:            docs/combat_objectives_spec_v1.md
//
// Scope: O1 (waves) + O2 (survive) + O4 (hold_zone, 2026-08-11 gate
// defense) + O3 (protect, 2026-08-13). All four kinds are implemented,
// so the O-track substrate is COMPLETE; the finale's Fracture and
// Restoration Threshold (convergence spec v1.1) are unblocked.
// ============================================================

public partial class CombatManager
{
    // ── Runtime state ────────────────────────────────────────────────────
    // All null/empty on a legacy encounter, which is every encounter
    // authored before the O-track. Combat state is not serialized today and
    // this spec keeps it that way. Nothing here survives a scene swap.

    /// <summary>Null on an annihilate fight. Never set to the annihilate kind.</summary>
    private CombatObjectiveDef _objective;

    /// <summary>Waves not yet spawned, sorted ascending by round. Drained as
    /// they arrive. NOTE this is populated even when <see cref="_objective"/>
    /// is null, because an ordinary kill-fight may carry waves, and ruling 4 says an
    /// empty board with a wave still pending is NOT a victory.</summary>
    private List<ReinforcementWave> _pendingWaves = new();

    /// <summary>Latched at the boundary, consumed by CheckCombatEnd. Kept as
    /// latches rather than direct declarations so an objective outcome cannot
    /// jump the trigger-settle deferral.</summary>
    private bool _objectiveVictory;
    private bool _objectiveDefeat;

    /// <summary>Guard so the banner does not re-announce every phase change.</summary>
    [NotSaved] private string _lastObjectiveBanner = "";

    // ── hold_zone (O4) state ─────────────────────────────────────────────
    /// <summary>Fixed once built (spec: "a fixed HashSet built once at map
    /// gen"). Built LAZILY at the first boundary/banner that needs it, because
    /// InitObjectiveState runs before the grid generates.</summary>
    private HashSet<Vector2I> _objectiveZone;
    private int _captureRounds;
    private bool CaptureActive => _objective?.Kind == CombatObjectiveDef.KindCapture;
    private bool RitualActive => _objective?.Kind == CombatObjectiveDef.KindRitual;

    private int _breaches;

    /// <summary>Latch: the gold zone overlay has been handed to the renderer.
    /// Attempted from RefreshObjectiveBanner (which re-fires on every phase
    /// change) so it lands as soon as grid + renderer both exist.</summary>
    [NotSaved] private bool _objectiveZoneShown;

    // ── protect (O3) state ───────────────────────────────────────────────
    /// <summary>The protect objective's ward, spawned player-side in
    /// SpawnTestUnits. Null on every other kind. Its death is the defeat.</summary>
    private Unit _wardUnit;
    private int _nextObjectivePoint;

    private static void MarkMissionTarget(Unit unit)
    {
        if (unit?.GetNodeOrNull<Label3D>("NameLabel") is Label3D label)
        {
            label.NoDepthTest = true;
            label.Modulate = UITheme.GlassLine;
        }
    }

    // Focus on a point so F still returns to the selected unit. In a
    // staged fight the first useful destination is the next gate.
    private bool FocusMission()
    {
        if (CombatCamera == null || grid == null || string.IsNullOrEmpty(grid.ActiveFightId) || ScriptedFight)
            return false;

        var points = new List<Vector2I>();
        if (_setPiece != null && SetPieceStage == 2)
            points.AddRange(SetPieceMarks().Select(m => m.At));
        else if ((ReachActive || _setPiece != null) && _placeStageNext <= _placeStageCount)
            points.Add(grid.PlaceStageWinch(_placeStageNext));
        else if (IsValidActor(_wardUnit))
            points.Add(_wardUnit.CurrentTile.Axial);
        else if (IsValidActor(_slayTarget))
            points.Add(_slayTarget.CurrentTile.Axial);
        else if (RitualActive || DestroyActive || SeizeActive)
        {
            string kind = RitualActive ? RitualAnchorKind : DestroyActive ? StoresKind : CacheKind;
            foreach (var obj in fieldObjects)
                if (IsValidActor(obj) && obj.MapObjectKind == kind)
                    points.Add(obj.CurrentTile.Axial);
            if (SeizeActive && _cacheCarriers.Count > 0 && ExitTiles() is { Count: > 0 } exits)
                points.Add(exits.First());
        }
        else if (CaptureActive || ReachActive || _objective?.Kind == CombatObjectiveDef.KindHoldZone)
        {
            EnsureObjectiveZone();
            if (_objectiveZone.Count != 0)
                points.Add(_objectiveZone.First());
        }
        else
        {
            foreach (var enemy in enemyUnits)
                if (IsValidActor(enemy))
                    points.Add(enemy.CurrentTile.Axial);
        }
        if (points.Count == 0)
            return false;
        var tile = grid.GetTileView(points[_nextObjectivePoint++ % points.Count]);
        if (tile == null)
            return false;
        CombatCamera.FocusOn(tile.GlobalPosition);
        return true;
    }

    private bool ObjectiveWavesPending => _pendingWaves != null && _pendingWaves.Count > 0;

    // ── Init ─────────────────────────────────────────────────────────────

    /// <summary>Reads the objective/wave payload off the encounter definition.
    /// Called from QueueEncounterFromContext (the one place a real encounter
    /// lands) and defensively from QueueDefaultEncounter with null, so a debug
    /// or fallback fight always resets to the legacy path.</summary>
    private void InitObjectiveState(EncounterDefinition def)
    {
        _objective = null;
        _pendingWaves = new List<ReinforcementWave>();
        _objectiveVictory = false;
        _objectiveDefeat = false;
        _lastObjectiveBanner = "";
        _objectiveZone = null;
        _breaches = 0;
        _objectiveZoneShown = false;
        _captureRounds = 0;
        _nextObjectivePoint = 0;
        _wardUnit = null;   // O3
        ResetScriptedFightState();   // C4 hook d: the fallen list is this fight's
        ArmReliefDrill();            // the Training Grounds' drill (CombatManager.ReliefDrill.cs)
        ArmTutorialSteps();          // C4: the trial's checklist (CombatManager.Tutorial.cs)
        ArmSundering();              // S1: the Sundering's sentence and volleys (CombatManager.Sundering.cs)
        _zoneRenderer?.ClearObjectiveZone();

        InitSetPiece(def);

        if (def == null)
            return;

        if (def.Objective != null
            && CombatObjectiveDef.IsKnownKind(def.Objective.Kind)
            && def.Objective.Kind != CombatObjectiveDef.KindAnnihilate)
        {
            _objective = def.Objective;
        }
        else if (def.Objective != null
                 && def.Objective.Kind != CombatObjectiveDef.KindAnnihilate)
        {
            // Belt and braces: the loader already refuses these, but a
            // hand-built definition (ConvergenceEncounterBuilder, a debug
            // launcher, a future caller) must not get a silent kill-fight.
            GD.PrintErr($"[Objective] Encounter '{def.Id}' asks for objective kind " +
                        $"'{def.Objective.Kind}', which this build does not implement. " +
                        "Running as annihilate.");
        }

        if (def.Waves != null && def.Waves.Count > 0)
        {
            foreach (var w in def.Waves)
            {
                if (w == null || w.Enemies == null || w.Enemies.Count == 0)
                    continue;
                if (w.Round <= 1)
                {
                    GD.PrintErr($"[Objective] Encounter '{def.Id}' has a wave at round " +
                                $"{w.Round}, so it was dropped (waves arrive at round 2 or later).");
                    continue;
                }
                _pendingWaves.Add(w);
            }
            _pendingWaves.Sort((a, b) => a.Round.CompareTo(b.Round));
        }

        if (_objective != null || ObjectiveWavesPending)
        {
            string kindLabel = _objective == null
                ? CombatObjectiveDef.KindAnnihilate
                : _objective.Kind;
            int roundsLabel = _objective == null ? 0 : _objective.Rounds;
            GD.Print($"[Objective] Armed: kind={kindLabel}, rounds={roundsLabel}, " +
                     $"waves={_pendingWaves.Count}.");
        }
    }

    // ── protect (O3): ward spawn + death ─────────────────────────────────

    /// <summary>The ward the places' own protect fights name. It takes the name of the place.</summary>
    private const string PlaceWardUnitId = "anchor_moment";

    /// <summary>Spawns the protect objective's ward player-side, after the
    /// party (SpawnTestUnits tail). Stats from UnitRegistry; 0 speed, 0 AP.
    /// It takes damage and benefits from shields/heals/auras normally, but
    /// never acts. Protecting it with the existing toolkit IS the mission.
    /// Registry-miss falls back loudly to a plain 20-HP ward rather than
    /// degrading the objective (UnitRegistry.Get already returns a fallback
    /// def and prints).</summary>
    private void SpawnObjectiveWard()
    {
        if (_objective == null || _objective.Kind != CombatObjectiveDef.KindProtect)
            return;
        if (string.IsNullOrEmpty(_objective.WardUnitId))
        {
            GD.PrintErr("[Objective] protect objective with no WardUnitId. " +
                        "Running as annihilate.");
            _objective = null;
            return;
        }

        var def = UnitRegistry.Get(_objective.WardUnitId);
        // castle_defense_v1: a recipe with a heart tile puts the ward THERE.
        var ward = SpawnWardAtHeart(def);
        if (ward == null && grid?.PlaceWardSite is Vector2I site && grid.GetTile(site) is TileData tile
            && tile.CanEnter(null))
            ward = SpawnRegistryUnit(_objective.WardUnitId, tile, teamId: 0, isMidFightSummon: false);
        ward ??= SpawnUnitFromSide(HexGridManager.SpawnSide.Player, PlayerUnitScene,
            teamId: 0, isPlayerControlled: true,
            namePrefix: "Ward",
            maxHealth: def.MaxHealth, health: def.MaxHealth,
            baseSpeed: 0, maxMana: 0, mana: 0,
            armor: def.Armor, shield: 0);
        if (ward == null)
        {
            GD.PrintErr("[Objective] Ward spawn failed (no slot). Protect degrades " +
                        "to annihilate rather than an unwinnable fight.");
            _objective = null;
            return;
        }

        ward.IsObjectiveWard = true;
        ward.IsMartial = false;
        ward.DisplayName = string.IsNullOrEmpty(def.ThreatLabel)
            ? "The Ward" : def.ThreatLabel;
        if (grid?.PlaceWardSite != null && _objective.WardUnitId == PlaceWardUnitId)
        {
            ward.DisplayName = grid.ActivePlaceId == "ruined_abbey" ? "Abbey Relic" : "Observatory Anchor";
            ward.Name = ward.DisplayName;
            MarkMissionTarget(ward);
            ward.RefreshNameLabel();
        }
        ward.MaxActionPoints = 0;
        ward.CurrentActionPoints = 0;
        ward.MoveRange = 0;
        _wardUnit = ward;
        if (!playerUnits.Contains(ward))
            playerUnits.Add(ward);   // the heart path registers through SpawnRegistryUnit already

        GD.Print($"[Objective] Ward '{ward.DisplayName}' fielded " +
                 $"({def.MaxHealth} HP, {def.Armor} armor). Its death is the defeat.");
        combatUI?.AppendActionLog($"── Protect {ward.DisplayName}. ──");
        WoundConvergenceAnchor(ward);
    }

    /// <summary>Called from HandleUnitDeath right after QueueDeathTriggers, so the
    /// corpse tile is still valid and trigger order is intact. Declaration still flows
    /// through CheckCombatEnd (the latch), so trigger-settle deferral and the
    /// emit-once guard hold.</summary>
    private void NoteObjectiveUnitDeath(Unit unit)
    {
        NoteOutcomeDeath(unit);   // C1: the outcome tallies, and the slay leader (CombatManager.Outcome.cs)
        if (_wardUnit == null || unit != _wardUnit)
            return;
        _objectiveDefeat = true;
        GD.Print("[Objective] The ward has fallen. Objective failed.");
        combatUI?.AppendActionLog("── The ward falls. The field is lost. ──");
    }

    // ── The round boundary ───────────────────────────────────────────────

    /// <summary>The single evaluation point. Called from StartEnemyTurn
    /// immediately after roundNumber++, so roundNumber is now the round the
    /// player is ABOUT to play, and the round just finished was roundNumber-1.
    ///
    /// <para>Order: rounds check, then wave spawn, then declare. A wave due on
    /// the very round the objective completes is skipped rather than spawned
    /// and instantly discarded. That is a deviation from the spec's literal ordering,
    /// made because spawning bodies onto a board that is already won reads as
    /// a bug to the player and costs a frame of unit setup for nothing.</para></summary>
    /// <summary>battlefield_variety v1.2 §8: the field turns. An `objective_turns`
    /// map event swaps the active objective at a round boundary. Fires from
    /// EvaluateMapEvents, which runs BEFORE EvaluateObjectiveRoundBoundary, so the new
    /// objective is judged from this very boundary. Keys on the event: `to` (kind:
    /// annihilate | survive | hold_zone; protect is refused, there is no ward to
    /// spawn mid-fight), `rounds` (RELATIVE: how many more rounds from this one),
    /// `zoneAnchor`, `zoneRadius`, `breachLimit`, `description`. Zone state and the
    /// breach tally reset with the change; pending waves are untouched. Returns false
    /// (and logs) when the target is invalid, leaving the current objective as is.</summary>
    private bool ChangeObjectiveMidFight(MapEventDef ev)
    {
        if (ev == null)
            return false;
        string to = ev.GetStr("to", "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(to))
        {
            GD.PrintErr("[Objective] objective_turns with no 'to' kind. Ignored.");
            return false;
        }
        if (to is CombatObjectiveDef.KindCapture or CombatObjectiveDef.KindRitual)
        {
            GD.PrintErr($"[Objective] {to} needs a prepared battlefield. Ignoring mid-fight change.");
            return false;
        }
        if (to == CombatObjectiveDef.KindProtect)
        {
            GD.PrintErr("[Objective] objective_turns to 'protect' is not supported mid-fight (no ward spawn). Ignored.");
            return false;
        }

        CombatObjectiveDef next = null;
        if (to != CombatObjectiveDef.KindAnnihilate)
        {
            int relRounds = ev.GetInt("rounds", 0);
            var data = new ObjectiveData
            {
                Kind = to,
                Rounds = relRounds,
                BreachLimit = ev.GetInt("breachLimit", 2),
                ZoneAnchor = ev.GetStr("zoneAnchor", "midpoint"),
                ZoneRadius = ev.GetInt("zoneRadius", 2),
                Description = ev.GetStr("description", ""),
            };
            next = EncounterPoolLoader.BuildObjective(data, $"objective_turns:{ev.Id}");
            if (next == null)
                return false;   // BuildObjective already logged why
            // Rounds on the def are ABSOLUTE (victory when roundNumber > Rounds).
            // roundNumber is already the round now starting, so "N more rounds"
            // means this round plus N-1 further ones.
            if (next.Rounds > 0)
                next.Rounds = roundNumber + next.Rounds - 1;
        }

        string was = _objective == null ? CombatObjectiveDef.KindAnnihilate : _objective.Kind;
        _objective = next;
        _objectiveZone = null;
        _breaches = 0;
        _objectiveZoneShown = false;
        _zoneRenderer?.ClearObjectiveZone();
        _lastObjectiveBanner = "";

        string label = next == null ? "kill them all" : (string.IsNullOrEmpty(next.Description)
            ? DefaultObjectiveLabel(next.Kind) : next.Description);
        GD.Print($"[Objective] The field turns at round {roundNumber}: {was} → {to} ({label}" +
                 $"{(next != null && next.Rounds > 0 ? $", until the end of round {next.Rounds}" : "")}).");
        combatUI?.AppendActionLog($"── The objective changes: {label}. ──");
        RefreshObjectiveBanner();
        return true;
    }

    // Sample the ground before the next round brings in arrivals or moves units.
    private bool ResolveDeadline()
    {
        if (!CaptureActive && !RitualActive)
            return false;
        if (CaptureActive)
        {
            EnsureObjectiveZone();
            bool clear = CountInObjectiveZone(playerUnits) > 0 && CountInObjectiveZone(enemyUnits) == 0;
            int previous = _captureRounds;
            _captureRounds = clear ? previous + 1 : 0;
            if (clear)
                combatUI?.AppendActionLog($"You control the marked ground for {_captureRounds} of 2 rounds.");
            else if (previous > 0)
                combatUI?.AppendActionLog("You lost control. Capture progress resets.");
            if (_captureRounds >= 2)
                _objectiveVictory = true;
        }
        if (!_objectiveVictory && roundNumber >= _objective.Rounds)
        {
            _objectiveDefeat = true;
            combatUI?.AppendActionLog(CaptureActive ? "Time ran out before you captured the ground."
                : "The ritual is complete. You ran out of time.");
        }
        if (!_objectiveDefeat && !_objectiveVictory)
            return false;

        RefreshObjectiveBanner();
        CheckCombatEnd();
        return true;
    }

    private string CaptureBanner()
    {
        EnsureObjectiveZone();
        string status = CountInObjectiveZone(enemyUnits) > 0 ? "Enemy present"
            : CountInObjectiveZone(playerUnits) > 0 ? "You control it" : "Empty";
        return $"Keep a party member in the zone and enemies out for 2 consecutive round ends · {status} · {_captureRounds}/2";
    }

    /// <summary>Living units of <paramref name="side"/> standing in the objective zone.
    /// Structures (a gate's door panels stand in the gap) are not counted.</summary>
    private int CountInObjectiveZone(List<Unit> side)
    {
        if (_objectiveZone == null || side == null)
            return 0;
        int count = 0;
        foreach (Unit u in side)
        {
            if (u == null || !IsInstanceValid(u) || u.CurrentTile == null || u.Stats == null || !u.Stats.IsAlive)
                continue;
            if (u.IsStructure || (CaptureActive && (u.IsAwaitingArrival ||
                (u.IsPlayerControlled && (!IsPartyUnit(u) || u.IsMidFightSummon)))))
                continue;
            if (_objectiveZone.Contains(u.CurrentTile.Axial))
                count++;
        }
        return count;
    }

    private void EvaluateObjectiveRoundBoundary()
    {
        if (DrillArmed)
        {
            EvaluateReliefDrill();
            return;
        }
        if (_objective == null && !ObjectiveWavesPending)
            return;

        // 1. Breach check (hold_zone), O4. One breach per round-end with >=1
        //    living enemy on a zone tile, regardless of enemy count (legible),
        //    per spec §2. breaches > BreachLimit → defeat.
        if (_objective != null && _objective.Kind == CombatObjectiveDef.KindHoldZone)
        {
            EnsureObjectiveZone();
            // Outnumber (the finale's walls): a breach only when the enemies in the zone
            // outnumber the party's units in it. Otherwise any one enemy there is a breach.
            int attackersIn = CountInObjectiveZone(enemyUnits);
            int defendersIn = _objective.Outnumber ? CountInObjectiveZone(playerUnits) : 0;
            bool breachedNow = attackersIn > defendersIn;
            if (_objective.Outnumber && attackersIn > 0 && !breachedNow)
                combatUI?.AppendActionLog($"The line holds: {defendersIn} of yours against {attackersIn} of theirs in the zone.");
            if (breachedNow)
            {
                _breaches++;
                GD.Print($"[Objective] BREACH. {attackersIn} enemy unit(s) against {defendersIn} in the zone at round end " +
                         $"({_breaches}/{_objective.BreachLimit} tolerated).");
                string how = _objective.Outnumber
                    ? $"You are outnumbered in the zone, {attackersIn} to {defendersIn}"
                    : "The zone is overrun";
                combatUI?.AppendActionLog(_breaches > _objective.BreachLimit
                    ? "── The line is broken. ──"
                    : $"── Breach! {how} ({_breaches}/{_objective.BreachLimit}). ──");
                if (_breaches > _objective.BreachLimit)
                {
                    _objectiveDefeat = true;
                    GD.Print("[Objective] Breach limit exceeded. Objective failed.");
                }
            }
        }

        // 2. Rounds check (survive; later, protect-with-rounds).
        //    roundNumber has just been incremented, so "roundNumber > Rounds"
        //    means the player finished round Rounds and lived.
        if (_objective != null && !CaptureActive && !RitualActive && _objective.Rounds > 0 && roundNumber > _objective.Rounds)
        {
            _objectiveVictory = true;
            GD.Print($"[Objective] Survived {_objective.Rounds} round(s). Objective met.");
            combatUI?.AppendActionLog($"You held for {_objective.Rounds} rounds. The objective is met.");
        }

        // 2b. C2 reach is no longer judged at the round boundary. Since C6 it is met
        //     when units leave by the far exit (CombatManager.Reach.cs, NoteReachExit).

        // 3. Wave arrivals.
        if (!_objectiveVictory && !_objectiveDefeat)
            SpawnDueWaves();

        RefreshObjectiveBanner();

        if (_objectiveVictory || _objectiveDefeat)
            CheckCombatEnd();
    }

    /// <summary>Builds the hold_zone tile set on first use (the grid does not
    /// exist yet when InitObjectiveState runs). Fixed thereafter. Seeds by
    /// ZoneAnchor. "gate" reads the compiled siege recipe's gap tiles; empty
    /// gate on a non-siege map, "ward" (O3 absent), and unknown anchors all
    /// fall back to player_spawn. Growth is a walkable BFS to ZoneRadius, so
    /// walls and building shells never count as holdable ground.</summary>
    private void EnsureObjectiveZone()
    {
        if (_objectiveZone != null)
            return;
        _objectiveZone = new HashSet<Vector2I>();
        if (grid == null || _objective == null)
            return;

        var seeds = new List<Vector2I>();
        switch (_objective.ZoneAnchor)
        {
            case "gate":
                // Compiler-computed zone wins outright: it is inside-only
                // (door + courtyard pocket), where a runtime BFS from the gap
                // would spread OUTWARD through the door too and let enemies
                // "breach" from the approach without entering the city.
                if (grid.SiegeObjectiveZone.Count > 0)
                {
                    foreach (var t in grid.SiegeObjectiveZone)
                        _objectiveZone.Add(t);
                    GD.Print($"[Objective] hold_zone zone from siege recipe: " +
                             $"{_objectiveZone.Count} tile(s).");
                    return;
                }
                foreach (var t in grid.SiegeGateGap)
                    seeds.Add(t);
                if (seeds.Count == 0)
                    GD.PrintErr("[Objective] ZoneAnchor 'gate' on a map with no siege " +
                                "gate gap. Falling back to player_spawn.");
                break;
            case "center":
                seeds.Add(grid.RecipeMidpoint);
                break;
            case "":
            case "player_spawn":
                break;   // explicit default: seeds stay empty and the player zone anchor is used below
            default:
                // battlefield_variety_spec_v1 §3.3 / §4: any recipe coord token
                // (midpoint, axis:N, flank:N, enemy_anchor, "q,r"...) sites the zone,
                // so a rolled hold_zone lands on the archetype's feature whichever
                // axis was rolled. ResolveRecipeCoord returns the map centre for an
                // unknown token, which is still a sane zone; log it so the author sees.
                seeds.Add(grid.ResolveRecipeCoord(_objective.ZoneAnchor));
                GD.Print($"[Objective] hold_zone anchor token '{_objective.ZoneAnchor}' → {seeds[0]}.");
                break;
        }
        if (seeds.Count == 0)
        {
            var pz = grid.SpawnZones.Find(z => z.Side == HexGridManager.SpawnSide.Player);
            if (pz != null)
                seeds.Add(pz.Anchor);
        }

        var depth = new Dictionary<Vector2I, int>();
        var queue = new Queue<Vector2I>();
        foreach (var s in seeds)
        {
            if (depth.ContainsKey(s))
                continue;
            depth[s] = 0;
            queue.Enqueue(s);
            _objectiveZone.Add(s);
        }
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            if (depth[c] >= _objective.ZoneRadius)
                continue;
            foreach (var n in grid.GetNeighbors(c))
            {
                if (depth.ContainsKey(n))
                    continue;
                var td = grid.GetTile(n);
                if (td == null || td.IsBlocked || !td.IsWalkable || (CaptureActive && !grid.StepLegal(c, n)))
                    continue;
                depth[n] = depth[c] + 1;
                queue.Enqueue(n);
                _objectiveZone.Add(n);
            }
        }

        GD.Print($"[Objective] hold_zone zone built: {_objectiveZone.Count} tile(s), " +
                 $"anchor='{_objective.ZoneAnchor}', radius={_objective.ZoneRadius}.");
    }

    /// <summary>Spawns every wave whose round has arrived (<c>&lt;=</c>, not
    /// <c>==</c>, so a wave can never be skipped by a boundary that somehow
    /// advanced twice). Arrivals get one full player turn to be answered:
    /// RunEnemyTurn snapshots its actor list at its head, so a unit that
    /// appears at the start of the player's turn does not act until the NEXT
    /// enemy phase.</summary>
    private void SpawnDueWaves()
    {
        if (!ObjectiveWavesPending)
            return;

        var due = new List<ReinforcementWave>();
        for (int i = _pendingWaves.Count - 1; i >= 0; i--)
        {
            if (_pendingWaves[i].Round <= roundNumber)
            {
                due.Add(_pendingWaves[i]);
                _pendingWaves.RemoveAt(i);
            }
        }
        if (due.Count == 0)
            return;
        due.Reverse();   // restore authored order after the reverse walk

        int needed = 0;
        foreach (var w in due)
            needed += w.Enemies.Count;

        var arrivalTiles = CollectEnemyArrivalTiles(needed);
        int taken = 0;
        int spawned = 0;

        foreach (var w in due)
        {
            int spawnedThisWave = 0;
            foreach (var slot in w.Enemies)
            {
                if (taken >= arrivalTiles.Count)
                {
                    GD.PrintErr($"[Objective] Wave (round {w.Round}): out of arrival tiles. " +
                                $"{spawnedThisWave}/{w.Enemies.Count} placed.");
                    break;
                }

                var tile = arrivalTiles[taken++];
                var unit = SpawnRegistryUnit(slot.UnitId, tile, teamId: 1,
                                             difficultyMult: slot.DifficultyMult,
                                             isMidFightSummon: false);
                if (unit == null)
                    continue;
                spawnedThisWave++;
                spawned++;
            }

            string announce = string.IsNullOrEmpty(w.Announce)
                ? "Reinforcements arrive."
                : w.Announce;
            GD.Print($"[Objective] Wave round {w.Round}: {spawnedThisWave} arrival(s). {announce}");
            combatUI?.AppendActionLog($"── {announce} ──");
        }

        if (spawned > 0)
        {
            // Arrivals must show real intent markers on the turn they land, not
            // fall through to the improvise branch. Documented safe to call
            // redundantly.
            PlanAllEnemyIntents();
            RefreshEnemyRoster();
        }
    }

    /// <summary>Free tiles for wave arrivals, farthest-from-the-party first.
    ///
    /// <para>Deliberately NOT the deployment placer. SpawnAndPlaceEnemies solves
    /// a different problem: it places into an empty board using a local
    /// "claimed" set (nothing is on a tile yet) and sorts arrivals NEAREST the
    /// party so the opening fight has contact. A wave lands on a LIVE board
    /// (occupancy is real, so IsOccupied is authoritative) and should enter
    /// from the rear, because a body materialising in the player's face is a
    /// gotcha, not a mission.</para></summary>
    private List<TileData> CollectEnemyArrivalTiles(int needed)
    {
        var result = new List<TileData>();
        if (grid == null || needed <= 0)
            return result;

        var seen = new HashSet<Vector2I>();
        var frontier = new Queue<Vector2I>();

        foreach (var zone in grid.SpawnZones)
        {
            if (zone.Side != HexGridManager.SpawnSide.Enemy)
                continue;
            foreach (var coord in zone.Tiles)
            {
                if (!seen.Add(coord))
                    continue;
                frontier.Enqueue(coord);
                var td = grid.GetTile(coord);
                if (td != null && td.IsWalkable && !td.IsBlocked && !td.IsOccupied)
                    result.Add(td);
            }
        }

        // Ring-widen outward when the enemy zone cannot host the wave. The
        // usual cause is simply that the original roster is still standing in
        // it. Mirrors the deployment placer's shortfall fallback.
        while (result.Count < needed && frontier.Count > 0)
        {
            var cur = frontier.Dequeue();
            foreach (var n in grid.GetNeighbors(cur))
            {
                if (!seen.Add(n))
                    continue;
                if (!grid.StepLegal(cur, n))
                    continue;   // cliff rule: waves don't arrive on rampart tops
                frontier.Enqueue(n);
                var td = grid.GetTile(n);
                if (td != null && td.IsWalkable && !td.IsBlocked && !td.IsOccupied)
                    result.Add(td);
            }
        }

        Vector2I centroid = ComputePlayerCentroid();
        return result
            .OrderByDescending(t => grid.Distance(t.Axial, centroid))
            .ToList();
    }

    // ── Banner ───────────────────────────────────────────────────────────

    /// <summary>Pushes the objective line. Safe to call before CombatUI is
    /// built, because SetObjectiveText carries the same pending-replay guard the
    /// phase and hint lines use.</summary>
    private void RefreshObjectiveBanner()
    {
        // Zone indicator: attempted here rather than at init because this
        // re-fires on every phase change. The first call where grid AND renderer
        // exist wins, and the latch makes the rest no-ops.
        if (_objective != null
            && (CaptureActive || _objective.Kind == CombatObjectiveDef.KindHoldZone
                || _objective.Kind == CombatObjectiveDef.KindReach)   // C2: the marked ground
            && !_objectiveZoneShown && grid != null && _zoneRenderer != null)
        {
            EnsureObjectiveZone();
            if (_objectiveZone.Count > 0)
            {
                _zoneRenderer.ShowObjectiveZone(_objectiveZone, grid);
                _objectiveZoneShown = true;
            }
        }

        if (DrillArmed)
            ShowDrillMarks();

        if (combatUI == null)
            return;
        string text = ObjectiveBannerText();
        if (text == _lastObjectiveBanner)
            return;
        _lastObjectiveBanner = text;
        combatUI.SetObjectiveText(text);
    }

    // Use the movement preview budget. A path is possible even when an
    // enemy's intent will take it elsewhere. Stop at the first open route.
    private bool EnemyCanEnterHoldZone()
    {
        if (currentPhase != CombatPhase.PlayerTurn || grid == null || _objectiveZone == null)
            return false;
        foreach (Unit enemy in enemyUnits)
        {
            if (!IsValidActor(enemy) || enemy.IsStructure || enemy.IsAwaitingArrival ||
                enemy.HasBehaviorTag("immobile") || enemy.HasStatus("rooted"))
                continue;
            int budget = enemy.MaxActionPoints * enemy.EffectiveMoveRange;
            if (budget <= 0 || !_objectiveZone.Any(a => grid.Distance(a, enemy.CurrentTile.Axial) <= budget))
                continue;
            if (grid.GetReachableTilesWithBudget(enemy, budget).Keys.Any(_objectiveZone.Contains))
                return true;
        }
        return false;
    }

    private string ObjectiveBannerText()
    {
        if (DrillArmed)
            return DrillBannerText();
        if (TutorialStepsArmed)
            return TutorialBannerText();   // C4: the checklist replaces the line
        if (SunderingArmed)
            return SunderingBannerText();  // S1: the sentence so far replaces the line
        if (_setPiece != null)
            return SetPieceBanner();       // the stage, its task and what is left of it
        if (_objective == null && !ObjectiveWavesPending)
            return EncounterDirector.Active?.Objective.Kind == CombatObjectiveDef.KindAnnihilate
                ? $"Clear the position · Enemies left {CountEnemiesLeft()}" : "";

        string line = _objective == null && EncounterDirector.Active?.Objective.Kind == CombatObjectiveDef.KindAnnihilate
            ? "Clear the position" : "";

        if (_objective != null)
        {
            string label = string.IsNullOrEmpty(_objective.Description)
                ? DefaultObjectiveLabel(_objective.Kind)
                : _objective.Description;
            if (CaptureActive)
                label = CaptureBanner();
            if (RitualActive)
                label = $"Break {MissionNeeded} Ritual Anchors before time runs out · {_storesBroken}/{MissionNeeded}";
            if (_objective.Kind == CombatObjectiveDef.KindProtect && grid?.PlaceWardSite != null && IsInstanceValid(_wardUnit))
                label = $"Protect the {_wardUnit.DisplayName} · {_wardUnit.Stats.Health} HP";
            if (_objective.Kind == CombatObjectiveDef.KindSlay)
                label = SlayBannerLabel();   // C1: names the leader and its health
            if (_objective.Kind == CombatObjectiveDef.KindReach)
                label = ReachBannerLabel();  // C2: who is on the marked ground
            if (_objective.Kind == CombatObjectiveDef.KindDestroy)
                label = DestroyBannerLabel();   // C11
            if (_objective.Kind == CombatObjectiveDef.KindSeize)
                label = SeizeBannerLabel();     // C11

            if (_objective.Rounds > 0)
            {
                // roundNumber is the round in progress; clamp so the banner
                // reads "8 / 8" on the last round rather than "9 / 8".
                int shown = Mathf.Min(roundNumber, _objective.Rounds);
                line = $"{label}   ·   Round {shown} / {_objective.Rounds}";
            }
            else
            {
                line = label;
            }

            if (_objective.Kind == CombatObjectiveDef.KindHoldZone && _objective.Outnumber)
            {
                EnsureObjectiveZone();
                line += $"   ·   in the zone: yours {CountInObjectiveZone(playerUnits)}, theirs {CountInObjectiveZone(enemyUnits)}"
                      + $"   ·   breaches {_breaches} / {_objective.BreachLimit}";
            }
            else if (_objective.Kind == CombatObjectiveDef.KindHoldZone)
            {
                EnsureObjectiveZone();
                int inside = CountInObjectiveZone(enemyUnits);
                line += $" · Breaches {_breaches}/{_objective.BreachLimit} · ";
                line += inside > 0 ? $"{inside} inside. Clear the zone by round end."
                    : EnemyCanEnterHoldZone() ? "An enemy can reach the zone. Block its path."
                    : "Keep enemies out at round end.";
                if (_breaches >= _objective.BreachLimit)
                    line += " One more breach ends the fight in defeat.";
            }
        }

        if (NextArrival() is MapEventDef arrival)
        {
            string approach = ArrivalOrigin(arrival, roundNumber + 1) switch
            {
                "player_anchor" => "at your start",
                "enemy_anchor" => "at the enemy start",
                "midpoint" => "in the middle",
                _ => "on the marked tiles",
            };
            line += $" · Reinforcements {approach} next round.";
        }

        if (ObjectiveWavesPending)
        {
            var rounds = new List<string>();
            foreach (var w in _pendingWaves)
                rounds.Add(w.Round.ToString());
            string waveLine = rounds.Count == 1
                ? $"Reinforcements: round {rounds[0]}"
                : $"Reinforcements: rounds {string.Join(", ", rounds)}";
            line = line.Length > 0 ? $"{line}   ·   {waveLine}" : waveLine;
        }

        return line;
    }

    private static string DefaultObjectiveLabel(string kind) => kind switch
    {
        CombatObjectiveDef.KindSurvive => "Survive",
        CombatObjectiveDef.KindProtect => "Protect the ward",
        CombatObjectiveDef.KindHoldZone => "Hold the ground",
        CombatObjectiveDef.KindSlay => "Kill the enemy leader",
        CombatObjectiveDef.KindReach => "Leave by the far exit",
        CombatObjectiveDef.KindCapture => "Capture the marked ground",
        CombatObjectiveDef.KindRitual => "Stop the ritual",
        CombatObjectiveDef.KindDestroy => "Break the Supply Stores",
        CombatObjectiveDef.KindSeize => "Carry the Caches out",
        _ => "",
    };
}
