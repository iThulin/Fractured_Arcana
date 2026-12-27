using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.ConvergencePowers.cs  (partial)
//
// Purpose:        What the powers of the finale do on the field:
//                 • The archmages posted here, at the start of your turn.
//                 • The one-use powers of the shards and of overthrown
//                   archmages, from the Powers button.
//                 • The Warden's Watch, as the fight opens.
//                 Kassian never loses a turn to any of them.
// Layer:          Combat / runtime
// Collaborators:  ConvergencePowers.cs (who is here, what is left, the
//                 words), CombatManager.ConvergencePressure.cs (calls
//                 ConvergencePowersBegin), CombatManager.cs (the call in
//                 StartPlayerTurn), CombatManager.Spirits.cs (who fell,
//                 and the lethal save), CombatManager.Tally.cs (a unit
//                 that fights for you by itself), CombatUI.cs (the list)
// See:            docs/convergence_finale_v3_siege.md (section 6)
// ============================================================

public partial class CombatManager
{
    private const int ConvergenceHeal = 2;
    private const int ConvergenceStormDamage = 10;
    private const int ConvergenceFreeSpells = 3;
    private const int ConvergenceCardsDrawn = 5;
    private const int ConvergenceWolves = 3;
    private const int ConvergenceDead = 2;
    /// <summary>At most this many of the fallen the Conductor raised stand at once.</summary>
    private const int ConvergenceRaisedStanding = 2;
    private const int ConvergenceWatchTurns = 2;
    private const int ConvergenceTurretGrowth = 3;
    /// <summary>The scale a one-use power's units arrive at, near that of the enemies they meet.</summary>
    private const float ConvergenceAllyMult = 2f;

    private static readonly TileElementType[] ConvergenceStorm =
        { TileElementType.Fire, TileElementType.Frost, TileElementType.Lightning, TileElementType.Earth };

    /// <summary>Everyone who fell in this fight, for the Conductor.</summary>
    private readonly List<GameState.FallenRecord> _convergenceFallen = new();
    private readonly List<Unit> _convergenceRaised = new();
    /// <summary>What each enemy has done to the player's units in this fight.</summary>
    private readonly Dictionary<Unit, int> _convergenceDealt = new();
    /// <summary>Enemies whose abilities are off: the abilities they had, and the list they were
    /// left with. A change of form in between replaces the list, and is then left alone.</summary>
    private readonly Dictionary<Unit, (List<UnitAbilityDef> had, List<UnitAbilityDef> left)> _convergenceSilenced = new();
    private Unit _convergenceTurret;
    private int _convergenceTurretsBuilt;
    private int _convergenceSaves;
    [NotSaved] private string _powersShown = "";

    // ── The fight opens and ends ─────────────────────────────────────────

    private void ConvergencePowersBegin()
    {
        GuildSaveData save = SaveManager.ActiveSave;
        foreach (string id in ConvergencePowers.PostedNow(save))
        {
            ArchmageDefinition who = ArchmageRegistry.Get(id);
            bool every = ConvergencePowers.WorksInRound(save, id, 1);
            combatUI?.AppendActionLog($"{who.FullName} is posted here. At the start of {(every ? "each of your turns" : "every second turn, from round 2")}: {who.AllyAbilityDescription}");
        }
        if (ConvergencePowers.WardenWatches(save))
        {
            Unit held = ConvergenceStrongest(includeBoss: false);
            if (held != null)
            {
                held.ApplyStatus("rooted", ConvergenceWatchTurns);
                string phase = save.Cycle.Convergence.Step switch
                {
                    ConvergenceState.FractureFight => "fracture",
                    ConvergenceState.ThresholdFight => "threshold",
                    ConvergenceState.ReckoningFight or ConvergenceState.ReckoningSecondFight => "reckoning",
                    _ => "",
                };
                string line = phase.Length == 0 ? null : ChronicleScheduler.Line("chronicle_finale", "warden_banner",
                    new Dictionary<string, string> { ["phase"] = phase });
                if (!string.IsNullOrEmpty(line))
                    combatUI?.AppendActionLog($"── {line} ──");
                combatUI?.AppendActionLog($"The Warden's Watch: {held.DisplayName} cannot move for {ConvergenceWatchTurns} rounds.");
            }
        }
    }

    private void NoteConvergenceDamage(Unit victim, Unit source, int healthLost, int absorbed)
    {
        if (source != null && victim != null && source.TeamId != 0 && source.Stats.IsAlive && victim.TeamId == 0)
            _convergenceDealt[source] = _convergenceDealt.GetValueOrDefault(source) + healthLost + absorbed;
    }

    /// <summary>From LeaveMemorials: a unit fell. The Conductor may raise it, and nothing here
    /// goes on pointing at it.</summary>
    private void NoteConvergenceFallen(Unit unit, GameState.FallenRecord record)
    {
        if (record != null)
            _convergenceFallen.Add(record);
        _convergenceDealt.Remove(unit);
        _convergenceSilenced.Remove(unit);
        _convergenceRaised.Remove(unit);
        if (_convergenceTurret == unit)
            _convergenceTurret = null;
    }

    // ── The archmages posted here ────────────────────────────────────────

    /// <summary>From StartPlayerTurn, once a round: what was switched off for a round comes
    /// back, then each archmage posted here acts.</summary>
    private void ConvergencePowersTurnStart()
    {
        if (ConvergenceFightState() == null)
            return;
        foreach ((Unit enemy, (List<UnitAbilityDef> had, List<UnitAbilityDef> left)) in _convergenceSilenced)
            if (IsInstanceValid(enemy) && ReferenceEquals(enemy.Abilities, left))
            {
                enemy.Abilities = had;
                enemy.RecacheSelfAuras();
            }
        _convergenceSilenced.Clear();

        GuildSaveData save = SaveManager.ActiveSave;
        foreach (string id in ConvergencePowers.PostedNow(save))
            if (ConvergencePowers.WorksInRound(save, id, roundNumber) && ConvergenceAllyActs(id) is string done)
                combatUI?.AppendActionLog($"{ArchmageRegistry.Get(id).FullName}: {done}");
    }

    /// <summary>One posted archmage's power. Returns what it did, or null when there was
    /// nothing for it to do.</summary>
    private string ConvergenceAllyActs(string id)
    {
        switch (id)
        {
            case "wenna":
            {
                Unit wizard = ConvergenceCaster();
                var pool = wizard == null ? null : CardDatabase.Blueprints
                    .Where(b => b.Prebuilt != null && (wizard.School == CardSchool.Adept || b.School == wizard.School)).ToList();
                if (pool == null || pool.Count == 0)
                    return null;
                Card card = CardDatabase.Instantiate(pool[(int)(GD.Randi() % (uint)pool.Count)]);
                wizard.DeckData.Hand.Add(card);
                State.OnDrawCards?.Invoke(wizard);
                RefreshDeckCounts();
                return $"{card.CardName} is added to {wizard.DisplayName}'s hand.";
            }
            case "aurel":
            {
                Unit enemy = ConvergenceEnemies().Where(e => e.Abilities?.Exists(a => a.Key != "mode_shift") == true)
                    .OrderByDescending(e => e.Stats.Health).FirstOrDefault();
                if (enemy == null)
                    return null;
                ConvergenceSilence(enemy);
                return $"{enemy.DisplayName}'s abilities are off until your next turn.";
            }
            case "hess":
            {
                foreach (Unit enemy in ConvergenceEnemies().Where(e => e.CurrentIntent != null))
                {
                    enemy.CurrentIntent.Revealed = true;
                    UpdateIntentDisplay(enemy);
                }
                RefreshThreatTiles();
                int healed = 0;
                foreach (Unit unit in playerUnits.Where(u => IsValidActor(u) && !u.IsStructure && u.Stats.Health < u.Stats.MaxHealth))
                {
                    unit.Stats.Health = Math.Min(unit.Stats.MaxHealth, unit.Stats.Health + ConvergenceHeal);
                    unit.RefreshHealthBar();
                    healed++;
                }
                return "every enemy's plan is shown." + (healed > 0 ? $" {healed} of your units heal up to {ConvergenceHeal}." : "");
            }
            case "joren":
            {
                Unit enemy = ConvergenceStrongest(includeBoss: true);
                if (enemy == null)
                    return null;
                TileElementType element = ConvergenceStorm[(roundNumber - 1) % ConvergenceStorm.Length];
                Vector2I at = enemy.CurrentTile.Axial;
                foreach (Vector2I near in grid.GetNeighbors(at).Append(at))
                    if (grid.GetTile(near) is { IsBlocked: false } tile)
                        TileEntryReactions.ImbueTile(tile, element);
                return $"the ground under and around {enemy.DisplayName} is imbued with {element.ToString().ToLowerInvariant()}.";
            }
            case "namer":
            {
                Unit enemy = ConvergenceEnemies().OrderByDescending(e => e.AttackDamage).FirstOrDefault();
                if (enemy == null)
                    return null;
                enemy.ApplyStatus("named", 1);
                enemy.ApplyStatus("rooted", 1);
                return $"{enemy.DisplayName} deals half damage and cannot move until your next turn.";
            }
            case "conductor":
            {
                _convergenceRaised.RemoveAll(u => !IsValidActor(u));
                if (_convergenceRaised.Count >= ConvergenceRaisedStanding)
                    return null;
                for (int i = _convergenceFallen.Count - 1; i >= 0; i--)
                    if (RaiseFallen(_convergenceFallen[i], 0, 0) is Unit raised)
                    {
                        _convergenceRaised.Add(raised);
                        return $"{raised.DisplayName} fights for you with {raised.Stats.Health} health.";
                    }
                return null;
            }
            case "engineer":
            {
                if (IsValidActor(_convergenceTurret) || ConvergenceCaster()?.CurrentTile == null)
                    return null;
                Unit turret = SpawnConvergenceAlly("engineer_bench_turret", ConvergenceCaster().CurrentTile.Axial, "Bram's Turret", 1f);
                if (turret == null)
                    return null;
                turret.AttackDamage += ConvergenceTurretGrowth * _convergenceTurretsBuilt++;
                PlanRisen(turret);
                _convergenceTurret = turret;
                return $"a turret stands beside your wizard. It has {turret.Stats.Health} health and deals {turret.AttackDamage} damage.";
            }
        }
        return null;
    }

    // ── The one-use powers ───────────────────────────────────────────────

    private bool ConvergencePowersReady => PlayerMayAct && !_triggerDrainRunning
        && !_priorityWindowOpen && _activeChoice == null && _choiceQueue.Count == 0 && State.Stack.IsEmpty;

    /// <summary>On the slow tick: offer the powers in hand, with the reason when none can be
    /// used now. The list is rebuilt only when something in it changed.</summary>
    private void RefreshConvergencePowers()
    {
        if (combatUI == null)
            return;
        bool live = ConvergenceFightState() != null && currentPhase is CombatPhase.PlayerTurn or CombatPhase.EnemyTurn;
        List<ConvergencePowers.Power> powers = live
            ? ConvergencePowers.Invocations(SaveManager.ActiveSave) : new List<ConvergencePowers.Power>();
        bool ready = ConvergencePowersReady;
        string shown = powers.Count == 0 ? "" : $"{ready}|{string.Join("|", powers.Select(p => p.Id + p.Uses))}";
        if (shown == _powersShown)
            return;
        _powersShown = shown;
        combatUI.SetPowers(powers, ready);
    }

    /// <summary>The player uses a power. It costs no mana and no action.</summary>
    private void UseConvergencePower(string id)
    {
        ConvergenceState conv = ConvergenceFightState();
        ConvergencePowers.Power power = conv == null || !ConvergencePowersReady ? null
            : ConvergencePowers.Invocations(SaveManager.ActiveSave).Find(p => p.Id == id && p.Uses > 0);
        if (power == null)
            return;
        ConvergenceState.UsedThisFight.Add(id);
        if (power.IsShard && ConvergencePowers.ShardsAreFree(conv))
            combatUI?.AppendActionLog($"── {ConvergencePowers.WeaponLine(id)} ──");
        combatUI?.AppendActionLog($"You use {power.Name}: {ConvergencePowerActs(id)}");
        GD.Print($"[Convergence] Power used: {id}.");

        ApplyEnemyAuras();
        RefreshConvergencePowers();
        RefreshSelectedUnitUI();
        RefreshPlayerUnitBar();
        RefreshEnemyRoster();
        _ = DrainTriggerStackAsync();   // what the damage set off
        CheckCombatEnd();
    }

    /// <summary>What a power does. Returns it in words.</summary>
    private string ConvergencePowerActs(string id)
    {
        switch (id)
        {
            case "wenna":
            {
                Unit wizard = ConvergenceCaster();
                int drawn = wizard?.DeckData.Draw(ConvergenceCardsDrawn).Count ?? 0;
                if (wizard != null)
                    State.OnDrawCards?.Invoke(wizard);
                RefreshDeckCounts();
                return $"{wizard?.DisplayName ?? "nobody"} draws {drawn} cards.";
            }
            case "aurel":
                State.ActiveEffects.Add(new FreeSpellsEffect(ConvergenceFreeSpells, Me));
                State.OnDrawCards?.Invoke(ConvergenceCaster() ?? selectedUnit);   // the hand shows its new prices
                return $"your next {ConvergenceFreeSpells} spells cost no mana.";
            case "hess":
                return $"{ConvergenceJoin(ConvergenceWolves, "dire_wolf", _ => "Dire Wolf")} dire wolves join you.";
            case "namer":
            {
                int bound = 0;
                foreach (Unit enemy in ConvergenceEnemies())
                {
                    if (ConvergenceIsBoss(enemy))
                    {
                        enemy.ApplyStatus("named", 1);
                        enemy.ApplyStatus("rooted", 1);
                        continue;
                    }
                    enemy.ApplyStatus("bound", 1);
                    bound++;
                }
                return $"{bound} enemies cannot move or act until your next turn.";
            }
            case "conductor":
            {
                int total = 0;
                foreach (Unit enemy in ConvergenceEnemies())
                    if (_convergenceDealt.TryGetValue(enemy, out int dealt) && dealt > 0)
                    {
                        enemy.ApplyDamage(dealt);
                        total += dealt;
                    }
                return total > 0 ? $"the enemies take {total} damage between them." : "no enemy here has dealt any damage yet, so none takes any.";
            }
            case "joren":
            case Pinnacles.Hearth:
            {
                foreach ((Vector2I at, TileData tile) in grid.Tiles)
                    if (tile is { IsBlocked: false, IsWalkable: true, IsOccupied: false, ElementType: TileElementType.None })
                        ElementReactions.WriteRaw(tile, ConvergenceStorm[Mathf.PosMod(at.X + 2 * at.Y, ConvergenceStorm.Length)]);
                foreach (Unit enemy in ConvergenceEnemies())
                    enemy.ApplyDamage(ConvergenceStormDamage);
                return $"the ground is imbued, and every enemy takes {ConvergenceStormDamage} damage.";
            }
            case Pinnacles.Athenaeum:
                foreach (Unit enemy in ConvergenceEnemies())
                    ConvergenceSilence(enemy);
                return "every enemy's abilities are off until your next turn.";
            case Pinnacles.StilledHour:
                _convergenceSaves++;
                return "the next time you or a companion would fall in this fight, they stay up at half health.";
            case "engineer":
            case Pinnacles.PatternFoundry:
                return ConvergenceJoin(1, "engineer_grand_turret", _ => "Grand Turret", grid.RecipeMidpoint) == 1
                    ? "a Grand Turret stands at the centre of the battlefield." : "there is no free ground for a Grand Turret.";
            case Pinnacles.Ossuary:
            {
                // They come under the names of your own dead, the latest first.
                List<string> names = (SaveManager.ActiveSave.HonoredDead ?? new List<HonoredDeadRecord>())
                    .Where(d => d.WasAlly && !string.IsNullOrEmpty(d.Name)).Select(d => d.Name).Reverse().Distinct().ToList();
                return $"{ConvergenceJoin(ConvergenceDead, "conductor_honored_dead", i => i < names.Count ? names[i] : "Honored Dead")} honored dead fight for you.";
            }
        }
        throw new InvalidOperationException($"The finale has no power '{id}'.");
    }

    /// <summary>From the lethal-blow hook: the Moment Eternal keeps the wizard or a companion
    /// up at half health.</summary>
    private bool ConvergenceSaves(Unit unit)
    {
        if (_convergenceSaves <= 0 || unit.TeamId != 0 || string.IsNullOrEmpty(unit.CompanionId))
            return false;
        _convergenceSaves--;
        unit.Stats.Health = Math.Max(1, unit.Stats.MaxHealth / 2);
        combatUI?.AppendActionLog($"{ConvergencePowers.ShardName(Pinnacles.StilledHour)}: {unit.DisplayName} would have fallen, and stays up at {unit.Stats.Health} health.");
        return true;
    }

    // ── Shared pieces ────────────────────────────────────────────────────

    private List<Unit> ConvergenceEnemies() =>
        enemyUnits.Where(e => IsValidActor(e) && !e.IsStructure && e.CurrentTile != null).ToList();

    private static bool ConvergenceIsBoss(Unit unit) => UnitRegistry.Get(unit.DefinitionId)?.IsBoss == true;

    private Unit ConvergenceStrongest(bool includeBoss) => ConvergenceEnemies()
        .Where(e => includeBoss || !ConvergenceIsBoss(e)).OrderByDescending(e => e.Stats.Health).FirstOrDefault();

    /// <summary>The wizard, or the first unit with a hand when the wizard is off the board.</summary>
    private Unit ConvergenceCaster() => playerUnits.Where(u => IsValidActor(u) && u.DeckData != null)
        .OrderByDescending(u => u.CompanionId == "wizard").FirstOrDefault();

    /// <summary>Switch an enemy's abilities off until the next turn begins. A change of form
    /// is not an ability to switch off: Kassian still changes at half health.</summary>
    private void ConvergenceSilence(Unit enemy)
    {
        if (enemy.Abilities == null || _convergenceSilenced.ContainsKey(enemy))
            return;
        List<UnitAbilityDef> left = enemy.Abilities.Where(a => a.Key == "mode_shift").ToList();
        _convergenceSilenced[enemy] = (enemy.Abilities, left);
        enemy.Abilities = left;
        enemy.RecacheSelfAuras();
    }

    private int ConvergenceJoin(int count, string unitId, Func<int, string> name, Vector2I? near = null)
    {
        Vector2I at = near ?? ConvergenceCaster()?.CurrentTile?.Axial ?? grid.RecipeMidpoint;
        int joined = 0;
        for (int i = 0; i < count; i++)
            if (SpawnConvergenceAlly(unitId, at, name(i), ConvergenceAllyMult) is Unit unit)
            {
                PlanRisen(unit);
                joined++;
            }
        return joined;
    }

    /// <summary>A unit that fights for the player by itself after their turn, as a raised enemy
    /// does, on the free tile nearest to <paramref name="near"/>. Null when there is none.</summary>
    private Unit SpawnConvergenceAlly(string unitId, Vector2I near, string name, float mult)
    {
        TileData tile = grid.Tiles.Values.Where(t => t is { IsWalkable: true, IsBlocked: false, IsOccupied: false })
            .OrderBy(t => grid.Distance(near, t.Axial)).ThenBy(t => t.Axial.X).FirstOrDefault();
        if (tile == null)
            return null;
        Unit unit = SpawnRegistryUnit(unitId, tile, teamId: 0, difficultyMult: mult, risen: true);
        unit.IsPlayerControlled = false;
        unit.SummonerTeamId = 0;
        unit.IsCardSummon = true;
        unit.DisplayName = name;
        unit.RefreshNameLabel();
        unit.RefreshHealthBar();
        RefreshPlayerUnitBar();
        return unit;
    }
}

/// <summary>Aurel's one-use power in the finale: the next spells the player casts cost no mana,
/// whoever casts them.</summary>
public sealed class FreeSpellsEffect : PersistentEffect
{
    private int _left;

    public FreeSpellsEffect(int spells, Entity owner)
    {
        _left = spells;
        Owner = owner;
        TurnsRemaining = 99;   // it ends with its last spell, not with a turn
    }

    public override void Tick(GameState s) { }

    public override int CostReduction(Unit caster) => caster?.IsPlayerControlled == true ? 99 : 0;

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (--_left <= 0)
            TurnsRemaining = 0;
    }
}
