using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.Constructs.cs
//
// Purpose:        Tinker construct subsystem as a partial of
//                 CombatManager. End-of-player-turn construct
//                 phase (auto-target + auto-attack, mirroring
//                 RunEnemyTurn), construct auras, Grand Turret
//                 line attack, Colossus drone-spawn + death nova,
//                 Heat burnout resolution, Schematics increment
//                 hook, and spawn-time configuration.
// Layer:          System
// Collaborators:  Unit.cs (fields), TinkerAttunement.cs
//                 (Schematics), ConstructRegistry.cs (cap),
//                 ConstructParts.cs (parts), ConduitLinkSystem.cs,
//                 CombatManager.cs (StepToward / IsValidActor / CheckCombatEnd /
//                 grid / playerUnits / enemyUnits / combatUI /
//                 schoolAttunementUI / RegisterSummonHandler /
//                 RefreshEnemyRoster / RefreshPlayerUnitBar)
//
// WIRING REQUIRED in CombatManager.cs (see accompanying notes):
//   1. EndPlayerTurn  → await RunConstructPhase() on the path
//                       that leads to StartEnemyTurn().
//   2. HandleUnitDeath → after HonoredDeadService.RecordDeath,
//                        `if (unit.IsConstruct) RegisterConstructLoss(unit);`
//   3. RegisterSummonHandler → cap check + ConsumeDeployBonus +
//                        Tinker unit-kind cases + ConfigureTinkerConstruct.
// ============================================================

public partial class CombatManager
{
    private static readonly Vector2I[] HexDirs6 = HexDirection.All;

    // ── Per-kind stat table ─────────────────────────────────────────

    private struct TConStat
    {
        public int Hp, Speed, Armor, Dmg, Range, Setup, Burnout;
        public bool Immobile;
    }

    /// <summary>
    /// True if the unit kind is a Tinker construct. Note: the Tinker "Colossus"
    /// and "Shield Wall" use distinct ids (tinker_colossus / tinker_barrier) to
    /// avoid colliding with the existing Elementalist colossus and shield_wall.
    /// </summary>
    public static bool IsTinkerConstructKind(string kind) => kind.ToLowerInvariant() switch
    {
        "drone" or "turret" or "cannon" or "grand_turret" or "siege_engine"
        or "sentinel" or "lattice_node" or "familiar" or "tinker_barrier"
        or "tinker_colossus" or "foundry" or "mortar" or "prototype" or "capacitor" or "disruptor" => true,
        _ => false
    };

    private static TConStat TinkerConstructStats(string kind) => kind.ToLowerInvariant() switch
    {
        //                                    Hp  Spd Arm Dmg Rng Setup  Immobile  Burnout
        "drone"           => new TConStat { Hp = 6,  Speed = 1, Armor = 0, Dmg = 3,  Range = 2, Setup = 0, Immobile = false, Burnout = 3 },
        "turret"          => new TConStat { Hp = 10, Speed = 0, Armor = 0, Dmg = 5,  Range = 3, Setup = 0, Immobile = true,  Burnout = 4 },
        "cannon"          => new TConStat { Hp = 8,  Speed = 0, Armor = 0, Dmg = 8,  Range = 5, Setup = 1, Immobile = true,  Burnout = 4 },
        "grand_turret"    => new TConStat { Hp = 16, Speed = 0, Armor = 0, Dmg = 6,  Range = 4, Setup = 1, Immobile = true,  Burnout = 5 },
        "siege_engine"    => new TConStat { Hp = 20, Speed = 0, Armor = 0, Dmg = 10, Range = 6, Setup = 2, Immobile = true,  Burnout = 6 },
        "sentinel"        => new TConStat { Hp = 8,  Speed = 0, Armor = 0, Dmg = 1,  Range = 1, Setup = 0, Immobile = true,  Burnout = 3 },
        "lattice_node"    => new TConStat { Hp = 6,  Speed = 0, Armor = 0, Dmg = 0,  Range = 0, Setup = 0, Immobile = true,  Burnout = 3 },
        "familiar"        => new TConStat { Hp = 12, Speed = 2, Armor = 0, Dmg = 3,  Range = 1, Setup = 0, Immobile = false, Burnout = 4 },
        "tinker_barrier"  => new TConStat { Hp = 8,  Speed = 0, Armor = 0, Dmg = 0,  Range = 0, Setup = 0, Immobile = true,  Burnout = 0 },
        "tinker_colossus" => new TConStat { Hp = 40, Speed = 2, Armor = 0, Dmg = 13, Range = 3, Setup = 0, Immobile = false, Burnout = 8 },
        "foundry"         => new TConStat { Hp = 30, Speed = 0, Armor = 2, Dmg = 0,  Range = 0, Setup = 0, Immobile = true,  Burnout = 0 },
        "mortar"          => new TConStat { Hp = 8,  Speed = 0, Armor = 0, Dmg = 6,  Range = 6, Setup = 1, Immobile = true,  Burnout = 4 },
        "prototype"       => new TConStat { Hp = 10, Speed = 1, Armor = 0, Dmg = 4,  Range = 3, Setup = 0, Immobile = false, Burnout = 6 },
        "capacitor"       => new TConStat { Hp = 10, Speed = 0, Armor = 0, Dmg = 0,  Range = 0, Setup = 0, Immobile = true,  Burnout = 4 },
        "disruptor"       => new TConStat { Hp = 6,  Speed = 0, Armor = 0, Dmg = 3,  Range = 2, Setup = 0, Immobile = true,  Burnout = 3 },
        _                 => new TConStat { Hp = 6,  Speed = 0, Armor = 0, Dmg = 0,  Range = 1, Setup = 0, Immobile = true,  Burnout = 3 },
    };

    // ── Spawn-time configuration ────────────────────────────────────

    /// <summary>
    /// Stamps construct identity, behavior, auras, and Heat onto a freshly spawned
    /// unit. Call from the summon handler AFTER AddChild/PlaceOnTile, for Tinker
    /// kinds only. The HP deploy bonus is folded in earlier (StartMaxHealth must be
    /// set before _Ready); the damage bonus is applied here.
    /// </summary>
    private void ConfigureTinkerConstruct(Unit unit, string kind, int teamId, int deployBonus)
    {
        if (unit == null)
            return;

        var st = TinkerConstructStats(kind);
        string k = kind.ToLowerInvariant();

        unit.IsConstruct = true;
        unit.ConstructKind = k;
        if (teamId == 0 && !CombatSim.Active)
            RegisterManager.Fire("tinker.first_construct");   // C4
        unit.SummonerTeamId = teamId;
        unit.AttackDamage = st.Dmg > 0 ? st.Dmg + deployBonus : 0;
        unit.AttackRange = st.Range;
        unit.SetupTurnsRemaining = st.Setup;
        unit.IsImmobileConstruct = st.Immobile;
        unit.BurnoutThreshold = st.Burnout;
        unit.MoveRange = st.Immobile ? 0 : Math.Max(1, st.Speed);

        unit.LineAttack = k == "grand_turret";
        unit.SpawnsDronesEachTurn = k == "tinker_colossus";
        unit.DeathNova = k == "tinker_colossus";

        unit.PulseAttack = k == "disruptor";
        if (k == "mortar") { unit.MinimumRange = 4; unit.BehaviorTags.Add("indirect"); }
        if (k == "prototype") { unit.PartSlots = 3; unit.DoublesParts = true; }
        if (k == "capacitor") unit.MaxVolts = 6;
        if (k == "sentinel") { unit.AuraArmor = 2; unit.AuraArmorRange = 1; }
        if (k == "lattice_node") { unit.AuraDamage = 2; unit.AuraDamageRange = 2; }
        if (k == "foundry") { unit.AuraDamage = 2; unit.AuraDamageRange = 99; } // The Foundry: board-wide construct damage aura

        // Familiar: bind an echo aura that replays the owner's spells while it lives.
        if (k == "familiar")
        {
            var ownerUnit = State?.ActiveCasterUnit;
            Entity ownerEntity = teamId == 0 ? Me : Opp;
            if (State?.ActiveEffects != null && ownerUnit != null)
            {
                State.ActiveEffects.Add(new FamiliarEchoAura(unit, ownerEntity, ownerUnit));
                GD.Print($"[Familiar] {unit.Name} bound to echo {ownerUnit.Name}'s spells.");
            }
        }

        SchematicsOf(teamId)?.GiveWaitingParts(unit);   // Write It Down

        GD.Print($"[Construct] {unit.Name} ready. DMG:{unit.AttackDamage} RNG:{unit.AttackRange} " +
                 $"setup:{unit.SetupTurnsRemaining} immobile:{unit.IsImmobileConstruct} " +
                 $"burnout:{unit.BurnoutThreshold} (deploy +{deployBonus}).");
    }

    /// <summary>
    /// Total deploy bonus for the given team: Schematics tier + one consumed
    /// Master Schematic pending charge. Call once per construct spawn.
    /// </summary>
    private int ConsumeDeployBonus(int teamId) =>
        SchematicsOf(teamId) is { } ledger ? ledger.DeployBonus + ledger.ConsumePendingBonus() : 0;

    /// <summary>The Schematics of the Tinker on this side, or null when it has none.</summary>
    private TinkerAttunement SchematicsOf(int teamId) =>
        playerUnits.Where(u => u != null && IsInstanceValid(u) && u.TeamId == teamId)
            .Select(u => u.Attunement).OfType<TinkerAttunement>().FirstOrDefault();

    /// <summary>Live construct cap for the given team. A party without a Tinker may keep 2.</summary>
    private int GetConstructCap(int teamId) =>
        SchematicsOf(teamId)?.ConstructCap ?? (teamId == 0 ? ConstructRegistry.GuestCap : ConstructRegistry.DefaultCap);

    // ── Schematics increment + death nova on construct loss ─────────

    /// <summary>A lost construct gives 1 Schematics and 1 more for each part lost with it. Parts
    /// that Write It Down keeps are not lost.</summary>
    private void RegisterConstructLoss(Unit construct)
    {
        if (construct == null)
            return;

        // Death nova fires while CurrentTile is still valid (OnDied runs before Die()).
        if (construct.DeathNova)
            ConstructDeathNova(construct);

        SeatConstructLost(construct);
        int times = ConstructParts.Times(construct);
        State.LastLostConstruct = construct.TeamId != 0 || construct.ConstructKind.Length == 0 ? State.LastLostConstruct
            : new LostConstruct
            {
                Kind = construct.ConstructKind,
                Name = construct.Name,
                TeamId = construct.SummonerTeamId,
                MaxHealth = construct.Stats.MaxHealth - construct.Parts.Sum(p => p.Hp) * times,
                AttackDamage = construct.AttackDamage - construct.AuraDamageReceived - construct.Parts.Sum(p => p.Damage) * times,
                AttackRange = construct.AttackRange,
                Parts = construct.Parts.ToList(),
            };

        if (SchematicsOf(construct.SummonerTeamId) is not { } ledger)
            return;
        int lostParts = construct.Parts.Count;
        if (ledger.KeepsParts && lostParts > 0)
        {
            ledger.WaitingParts.AddRange(construct.Parts);
            combatUI?.AppendActionLog($"{lostParts} part(s) from {construct.Name} go to the next construct you deploy.");
            lostParts = 0;
        }
        int gained = ledger.Gain((construct.BurnedOut ? ledger.BurnoutGain : 1) + lostParts);
        if (gained > 0)
            combatUI?.AppendActionLog($"+{gained} Schematics, now {ledger.Tier}. New constructs get +{ledger.Tier} HP and +{ledger.Tier} damage.");
        schoolAttunementUI?.Refresh();
    }

    private void ConstructDeathNova(Unit c)
    {
        if (c?.CurrentTile == null || grid == null)
            return;

        const int nova = 6;
        combatUI?.AppendActionLog($"{c.Name} collapses in a violent discharge!");
        foreach (var n in grid.GetNeighbors(c.CurrentTile.Axial))
        {
            var occ = grid.GetTile(n)?.Occupant;
            if (occ != null && occ.Stats.IsAlive && occ.TeamId != c.SummonerTeamId)
            {
                occ.ApplyDamage(nova);
                combatUI?.AppendActionLog($"  {occ.Name} takes {nova} from the blast.");
            }
        }
    }

    // ── The construct phase ─────────────────────────────────────────

    /// <summary>
    /// Resolves every player-owned construct's action. Runs at the end of the
    /// player turn (after the player has deployed / Overclocked / Redeployed) and
    /// before the enemy turn. Mirrors RunEnemyTurn but targets the enemy team.
    /// </summary>
    private async Task RunConstructPhase()
    {
        var constructs = playerUnits
            .Where(u => u != null && IsInstanceValid(u) && u.IsConstruct && u.Stats.IsAlive)
            .ToList();

        if (constructs.Count == 0)
            return;

        // Refresh auras up front so Lattice damage boosts the attacks below and
        // Sentinel armor is up for the enemy turn that follows.
        ApplyConstructAuras();

        foreach (var c in constructs)
        {
            if (!IsValidActor(c))
                continue;

            if (c.SetupTurnsRemaining > 0)
            {
                c.SetupTurnsRemaining--;
                combatUI?.AppendActionLog($"{c.Name} calibrating ({c.SetupTurnsRemaining} turn(s) left).");
                continue;
            }

            int activations = c.ActsTwiceThisTurn ? 2 : 1;
            c.ActsTwiceThisTurn = false;
            if (!ConstructReady(c))
            {
                combatUI?.AppendActionLog($"{c.Name} cannot act this turn.");
                continue;
            }

            for (int i = 0; i < activations && ConstructReady(c); i++)
            {
                if (ConstructStep(c))
                    await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
                if (!ConstructAttack(c))
                    break;
                if (!CombatSim.Active)
                    RegisterManager.Fire("tinker.construct_fires");   // C4: it acted unbidden
                await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
            }

            FinishConstructAction(c);
            if (c.BurnedOut)
                await ToSignal(GetTree().CreateTimer(0.2f), "timeout");

            if (CheckCombatEnd())
                return;
        }

        foreach (var c in constructs)
            if (IsInstanceValid(c))
                c.SitsOut = false;
        PruneDeadUnits();
    }

    // ── One construct's action. Cards use the same steps (GameState.ConstructFire,
    //    ConstructTarget, ConstructActNow, ConstructBurnout) ─────────

    private void InstallConstructHooks()
    {
        UninstallConstructHooks();
        State.ConstructFire = ConstructFire;
        State.ConstructTarget = ConstructTarget;
        State.ConstructActNow = ConstructActNow;
        State.ConstructBurnout = BurnoutConstruct;
        Unit.DamageResolved += NoteLinkedDamage;
    }

    private void UninstallConstructHooks() => Unit.DamageResolved -= NoteLinkedDamage;

    private bool ConstructReady(Unit c) =>
        IsValidActor(c) && c.IsConstruct && c.SetupTurnsRemaining <= 0 && !c.SitsOut && c.CanAct();

    /// <summary>Whether the construct could attack this unit from where it stands. A piercing
    /// line and a pulse go through walls. Everything else needs sight unless it is lobbed.</summary>
    private bool ConstructCanHit(Unit c, Unit target)
    {
        if (!IsValidActor(target) || target.TeamId == c.TeamId || !ConstructParts.Attacks(c))
            return false;
        var at = target.CurrentTile.Axial;
        if (BlastCanReach(c, at))
            return true;
        int dist = grid.Distance(c.CurrentTile.Axial, at);
        return dist <= c.AttackRange && dist >= c.MinimumRange && (c.PulseAttack || PiercingLine(c, target) != Vector2I.Zero);
    }

    /// <summary>The direction of the straight line from a line attacker to the target, or zero
    /// when it has none.</summary>
    private Vector2I PiercingLine(Unit c, Unit target)
    {
        if (!c.LineAttack)
            return Vector2I.Zero;
        int dist = grid.Distance(c.CurrentTile, target.CurrentTile);
        return HexDirs6.FirstOrDefault(d => c.CurrentTile.Axial + d * dist == target.CurrentTile.Axial);
    }

    private Unit ConstructTarget(Unit c) =>
        !IsValidActor(c) ? null : enemyUnits.Where(e => IsValidActor(e) && ConstructCanHit(c, e))
            .MinBy(e => grid.Distance(c.CurrentTile, e.CurrentTile));

    /// <summary>A construct on legs walks one step when it can hit nothing from here.</summary>
    private bool ConstructStep(Unit c)
    {
        if (c.IsImmobileConstruct || !ConstructReady(c) || ConstructTarget(c) != null)
            return false;
        var nearest = FindNearestEnemyTo(c);
        return nearest != null && StepToward(c, nearest);
    }

    private bool ConstructAttack(Unit c) => ConstructTarget(c) is { } target && ConstructFire(c, target, 0);

    /// <summary>One attack: Heat, bonus damage and what its parts add. A line attacker pierces
    /// when the target stands on a straight line and shoots once when it does not. A pulse
    /// strikes every enemy in range.</summary>
    private bool ConstructFire(Unit c, Unit target, int bonus)
    {
        if (CombatSim.Active || !ConstructReady(c) || !ConstructCanHit(c, target))
            return false;

        var line = PiercingLine(c, target);
        var struck = new List<Unit> { target };
        if (c.PulseAttack)
            struck = enemyUnits.Where(e => IsValidActor(e) && ConstructCanHit(c, e)).ToList();
        else if (line != Vector2I.Zero)
            struck = Enumerable.Range(1, c.AttackRange)
                .Select(step => grid.GetTile(c.CurrentTile.Axial + line * step)?.Occupant)
                .Where(u => IsValidActor(u) && u.TeamId != c.TeamId).ToList();

        var delivery = c.PulseAttack || line != Vector2I.Zero ? Delivery.Untyped : IsIndirect(c) ? Delivery.Arc : Delivery.Bolt;
        int damage = c.ModifyOutgoingAttackDamage(c.AttackDamage + c.Heat + bonus);
        if (damage <= 0)
            combatUI?.AppendActionLog($"{c.Name}'s shot misses {target.Name}.");
        else
        {
            int pull = ConstructParts.PullPerAttack(c);
            foreach (var victim in struck)
            {
                string msg = $"{c.Name} hits {victim.Name} for {damage} damage.";
                GD.Print(msg);
                combatUI?.AppendActionLog(msg);
                if (delivery != Delivery.Untyped)
                    CombatPresenter.EmitStrike(c, victim, delivery);
                victim.ApplyDamage(damage, c, delivery);
                if (c.PulseAttack && IsValidActor(victim))
                    victim.ApplyStatus("slowed", 1);
                if (pull > 0 && IsValidActor(victim) && IsValidActor(c))
                    PullEffect.Toward(grid, victim, c.CurrentTile.Axial, pull);
            }
        }
        c.AddHeat(ConstructParts.HeatPerAttack(c));
        c.RefreshHealthBar();

        RefreshSelectedUnitUI();
        RefreshEnemyRoster();
        RefreshPlayerUnitBar();
        return true;
    }

    /// <summary>What follows a construct's action: a Colossus builds, a corrupted build heats
    /// up, and Heat at the threshold detonates it.</summary>
    private void FinishConstructAction(Unit c)
    {
        if (c.SpawnsDronesEachTurn && IsValidActor(c))
            ColossusSpawnDrone(c);
        if (c.PassiveHeat && IsValidActor(c))
            c.AddHeat(1);
        if (IsValidActor(c) && c.IsOverheated)
            BurnoutConstruct(c, BurnoutDamage, false);
    }

    private void ConstructActNow(Unit c)
    {
        if (CombatSim.Active || !ConstructReady(c))
            return;
        c.CurrentActionPoints = Math.Max(1, c.CurrentActionPoints);
        ConstructStep(c);
        ConstructAttack(c);
        FinishConstructAction(c);
    }

    /// <summary>Why a Tinker card cannot be played, or null when it can. The keys are the card's
    /// "requires".</summary>
    private string ConstructGate(string key, Unit target)
    {
        int team = selectedUnit?.TeamId ?? 0;
        var mine = ConstructRegistry.All(State, team).ToList();
        return key switch
        {
            "part_room" when !ConstructParts.HasRoom(target) => $"{target?.Name} has no free part slot!",
            "attacker_part_room" when !ConstructParts.HasRoom(target) => $"{target?.Name} has no free part slot!",
            "attacker_part_room" when !ConstructParts.Attacks(target) => $"{target?.Name} does not attack!",
            "part_on_target" when target == null || target.Parts.Count == 0 => $"{target?.Name} has no part!",
            "setup_target" when target == null || target.SetupTurnsRemaining <= 0 => $"{target?.Name} has no setup left!",
            "overheated_target" when target?.IsOverheated != true => $"{target?.Name} is not at its Burnout threshold!",
            "heated_target" when target == null || target.Heat <= 0 => $"{target?.Name} has no Heat!",
            "linked_target" when target == null || !ConduitLinkSystem.IsLinked(target) => $"{target?.Name} is not Linked!",
            "any_construct" when mine.Count == 0 => "Requires a construct you control!",
            "any_turret" when !mine.Any(c => TinkerFx.IsReadyTurret(c) && ConstructCanHit(c, target)) => $"None of your turrets can fire at {target?.Name} now!",
            "any_linked_enemy" when !enemyUnits.Any(e => IsValidActor(e) && ConduitLinkSystem.IsLinked(e)) => "Requires a Linked enemy!",
            "any_linked_construct" when !mine.Any(ConduitLinkSystem.IsLinked) => "Requires a Linked construct!",
            "charged_capacitor" when !mine.Any(c => c.Volts > 0) => "Requires a Capacitor with at least 1 Volt!",
            "construct_in_hand" when !RebuildFromHandEffect.Candidates(selectedUnit).Any() => "Requires a construct card in your hand!",
            "lost_construct" when State.LastLostConstruct == null => "You have not lost a construct this fight!",
            _ => null,
        };
    }

    // ── Links that do something when damage lands ───────────────────

    private readonly List<(Unit attacker, Unit victim)> _relayShots = new();
    private bool _relaying;

    /// <summary>A Capacitor stores 1 Volt for each Linked unit that is hit. Daisy Chain notes the
    /// first enemy each attack strikes and answers once the attack is over.</summary>
    private void NoteLinkedDamage(Unit victim, Unit source, int hpLoss, int absorbed)
    {
        if (CombatSim.Active || State == null || victim == null || hpLoss + absorbed <= 0)
            return;

        if (ConduitLinkSystem.IsLinked(victim))
            foreach (var c in playerUnits)
                if (IsValidActor(c) && c.Volts < c.MaxVolts)
                {
                    c.Volts++;
                    c.RefreshHealthBar();
                }

        if (_relaying || source == null || !IsInstanceValid(source) || source.TeamId == victim.TeamId
            || _relayShots.Any(r => r.attacker == source) || ConduitLinkSystem.RelaysOf(source).Count == 0)
            return;
        _relayShots.Add((source, victim));
        if (_relayShots.Count == 1)
            CallDeferred(nameof(FireRelays));
    }

    private void FireRelays()
    {
        var shots = _relayShots.ToList();
        _relayShots.Clear();
        if (State == null || grid == null || currentPhase is CombatPhase.Victory or CombatPhase.Defeat)
            return;
        _relaying = true;   // a shot from Daisy Chain never sets off another
        foreach (var (attacker, victim) in shots)
            foreach (var c in ConduitLinkSystem.RelaysOf(attacker))
                ConstructFire(c, victim, 0);
        _relaying = false;
        CheckCombatEnd();
    }

    /// <summary>Colossus: spawn a Drone on the first walkable, empty adjacent tile. Respects the construct cap (the summon handler enforces it).</summary>
    private void ColossusSpawnDrone(Unit c)
    {
        if (c?.CurrentTile == null || State?.OnSummonRequested == null)
            return;

        foreach (var n in grid.GetNeighbors(c.CurrentTile.Axial))
        {
            var td = grid.GetTile(n);
            if (td != null && td.IsWalkable && !td.IsBlocked && td.Occupant == null)
            {
                var spawned = State.OnSummonRequested("drone", td, c.SummonerTeamId);
                if (spawned != null)
                    combatUI?.AppendActionLog($"{c.Name} fabricates a drone.");
                return;
            }
        }
    }

    private const int BurnoutDamage = 4;

    /// <summary>Destroys a construct in a blast that hurts every unit next to it, its own side
    /// too unless a card spares them. The loss feeds Schematics as any other.</summary>
    private void BurnoutConstruct(Unit c, int damage, bool spareOwnSide)
    {
        if (CombatSim.Active || !IsValidActor(c))
            return;

        bool spared = spareOwnSide || SchematicsOf(c.SummonerTeamId)?.SafeBurnout == true;
        c.BurnedOut = true;
        combatUI?.AppendActionLog($"{c.Name} overheats and detonates!");
        GD.Print($"[Burnout] {c.Name} detonates (Heat {c.Heat}/{c.BurnoutThreshold}).");
        if (c.SummonerTeamId == 0)
            RegisterManager.Fire("tinker.first_burnout");

        foreach (var n in grid.GetNeighbors(c.CurrentTile.Axial).ToList())
        {
            var occ = grid.GetTile(n)?.Occupant;
            if (occ == null || !occ.Stats.IsAlive || (spared && occ.TeamId == c.SummonerTeamId))
                continue;
            occ.ApplyDamage(damage);
            combatUI?.AppendActionLog($"  {occ.Name} takes {damage} from the blast.");
        }

        c.KillFromEffect();   // → OnDied → HandleUnitDeath → RegisterConstructLoss
        RefreshEnemyRoster();
        RefreshPlayerUnitBar();
    }

    // ── Auras ───────────────────────────────────────────────────────

    /// <summary>
    /// Recomputes Sentinel armor auras and Lattice damage auras for the player's
    /// units. Stack-safe: each round it first removes what it granted last round,
    /// then reapplies from current sources.
    /// </summary>
    private void ApplyConstructAuras()
    {
        // 1. Strip last round's aura contributions.
        foreach (var u in playerUnits)
        {
            if (u == null || !IsInstanceValid(u))
                continue;
            if (u.AuraArmorReceived != 0)
            {
                u.Stats.Armor = Math.Max(0, u.Stats.Armor - u.AuraArmorReceived);
                u.AuraArmorReceived = 0;
                u.RefreshHealthBar();
            }
            if (u.AuraDamageReceived != 0)
            {
                u.AttackDamage = Math.Max(0, u.AttackDamage - u.AuraDamageReceived);
                u.AuraDamageReceived = 0;
            }
        }

        // 2. Sentinel armor auras → friendly units in range.
        foreach (var src in playerUnits)
        {
            if (src == null || !IsValidActor(src) || src.AuraArmor <= 0)
                continue;
            foreach (var u in playerUnits)
            {
                if (u == null || u == src || !u.Stats.IsAlive || u.CurrentTile == null)
                    continue;
                if (u.TeamId != src.TeamId)
                    continue;
                if (grid.Distance(src.CurrentTile, u.CurrentTile) <= src.AuraArmorRange)
                {
                    u.Stats.Armor += src.AuraArmor;
                    u.AuraArmorReceived += src.AuraArmor;
                    u.RefreshHealthBar();
                }
            }
        }

        // 3. Lattice damage auras → friendly constructs in range.
        foreach (var src in playerUnits)
        {
            if (src == null || !IsValidActor(src) || src.AuraDamage <= 0)
                continue;
            foreach (var u in playerUnits)
            {
                if (u == null || u == src || !u.IsConstruct || !u.Stats.IsAlive || u.CurrentTile == null)
                    continue;
                if (grid.Distance(src.CurrentTile, u.CurrentTile) <= src.AuraDamageRange)
                {
                    u.AttackDamage += src.AuraDamage;
                    u.AuraDamageReceived += src.AuraDamage;
                }
            }
        }
    }

    // ── Targeting helper (player-team → enemy) ──────────────────────

    /// <summary>Nearest living enemy unit to the given construct, by hex distance.</summary>
    private Unit FindNearestEnemyTo(Unit source)
    {
        if (source == null || !IsInstanceValid(source) || source.CurrentTile == null)
            return null;

        Unit best = null;
        int bestDist = int.MaxValue;
        foreach (var enemy in enemyUnits)
        {
            if (enemy == null || !IsInstanceValid(enemy))
                continue;
            if (!enemy.Stats.IsAlive || enemy.CurrentTile == null)
                continue;

            int dist = grid.Distance(source.CurrentTile, enemy.CurrentTile);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = enemy;
            }
        }
        return best;
    }
}
