using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// TinkerRedlineEffects.cs
//
// Purpose:        The Tinker's Emplacement and Redline cards: fire the
//                 turrets now, cut a setup short, ram, vent Heat, run
//                 every construct hot, detonate one, and rebuild one
//                 from the hand.
// Layer:          Effects
// Collaborators:  CombatManager.Constructs.cs through
//                 GameState.ConstructFire, ConstructActNow and
//                 ConstructBurnout, TinkerAttunement.cs
// See:            docs/class_identity_tinker_v1.md
// ============================================================

/// <summary>Each ready turret fires at the target. Every shot carries a bonus, so the target
/// takes that much more per turret. JSON: { "type": "turrets_fire", "bonus": 1 }</summary>
public sealed class TurretsFireEffect : EffectBase
{
    private readonly int _bonus;
    public TurretsFireEffect(int bonus) { _bonus = bonus; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var target = TinkerFx.FirstTarget(s, targets);
        if (target == null || s.ConstructFire == null)
            return;
        int shots = 0;
        foreach (var turret in ConstructRegistry.All(s, TinkerFx.CasterTeam(s)).Where(TinkerFx.IsReadyTurret).ToList())
            if (target.Stats.IsAlive && s.ConstructFire(turret, target, _bonus))
                shots++;
        s.Log($"[FiringSolution] {shots} turret(s) fired at {target.Name}.");
    }
}

/// <summary>Takes turns off the targeted construct's setup. JSON: { "type": "reduce_setup", "turns": 1 }</summary>
public sealed class ReduceSetupEffect : EffectBase
{
    private readonly int _turns;
    public ReduceSetupEffect(int turns) { _turns = turns; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.FirstFriendlyConstruct(s, targets) is not { } target)
            return;
        target.SetupTurnsRemaining = Math.Max(0, target.SetupTurnsRemaining - _turns);
        target.RefreshHealthBar();
        s.Log($"[Setup] {target.Name}: {target.SetupTurnsRemaining} turn(s) left.");
    }
}

/// <summary>Repairs one construct and may add Heat or armor to it.
/// JSON: { "type": "repair_construct", "amount": 4, "heat": 0, "armor": 0 }</summary>
public sealed class RepairConstructEffect : EffectBase
{
    private readonly int _amount, _heat, _armor;
    public RepairConstructEffect(int amount, int heat, int armor) { _amount = amount; _heat = heat; _armor = armor; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.FirstFriendlyConstruct(s, targets) is not { } target)
            return;
        target.AddHeat(_heat);
        target.Stats.Armor += _armor;
        TinkerFx.Repair(target, _amount);
        s.Log($"[Repair] {target.Name} at {target.Stats.Health}/{target.Stats.MaxHealth} HP, {target.Heat} Heat.");
    }
}

/// <summary>Your construct nearest the target rams it. The construct does not leave its tile.
/// JSON: { "type": "ram", "damage": 8, "recoil": 4 }</summary>
public sealed class RamEffect : EffectBase
{
    private readonly int _damage, _recoil;
    public RamEffect(int damage, int recoil) { _damage = damage; _recoil = recoil; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var target = TinkerFx.FirstTarget(s, targets);
        if (TinkerFx.NearestConstruct(s, TinkerFx.CasterTeam(s), target) is not { } ram)
            return;
        target.ApplyDamage(SpellDamage(s, caster, snap, _damage), FindCasterUnit(s, caster));
        ram.ApplyDamage(_recoil, ram);
        s.Log($"[Ram] {ram.Name} rams {target.Name}.");
    }
}

/// <summary>Removes all Heat from a construct and deals that much to each enemy next to it.
/// JSON: { "type": "vent_heat", "bonus": 0 }</summary>
public sealed class VentHeatEffect : EffectBase
{
    private readonly int _bonus;
    public VentHeatEffect(int bonus) { _bonus = bonus; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.FirstFriendlyConstruct(s, targets) is not { Heat: > 0, CurrentTile: not null } target)
            return;
        int damage = SpellDamage(s, caster, snap, target.Heat + _bonus);
        target.Heat = 0;
        target.RefreshHealthBar();
        foreach (var n in s.Grid.GetNeighbors(target.CurrentTile.Axial).ToList())
            if (s.Grid.GetTile(n)?.Occupant is { } enemy && enemy.Stats.IsAlive && enemy.TeamId != target.TeamId)
                enemy.ApplyDamage(damage, FindCasterUnit(s, caster));
        s.Log($"[Vent] {target.Name} vents for {damage}.");
    }
}

/// <summary>Every construct gains Heat, then acts at once. One that ends at its Burnout threshold
/// detonates. JSON: { "type": "redline", "heat": 2, "repair": 0 }</summary>
public sealed class RedlineEffect : EffectBase
{
    private readonly int _heat, _repair;
    public RedlineEffect(int heat, int repair) { _heat = heat; _repair = repair; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var mine = ConstructRegistry.All(s, TinkerFx.CasterTeam(s)).ToList();
        foreach (var c in mine)
        {
            c.AddHeat(_heat);
            TinkerFx.Repair(c, _repair);
        }
        foreach (var c in mine)
            s.ConstructActNow?.Invoke(c);
        s.Log($"[Redline] {mine.Count} construct(s) run hot.");
    }
}

/// <summary>Detonates the targeted construct if it is at its Burnout threshold. Only enemies are hurt.
/// JSON: { "type": "detonate_construct", "per_heat": 2 }</summary>
public sealed class DetonateConstructEffect : EffectBase
{
    private readonly int _perHeat;
    public DetonateConstructEffect(int perHeat) { _perHeat = perHeat; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.FirstFriendlyConstruct(s, targets) is { IsOverheated: true } target)
            s.ConstructBurnout?.Invoke(target, target.Heat * _perHeat, true);
        else
            s?.Log("[Detonate] The construct is not at its Burnout threshold.");
    }
}

/// <summary>For the rest of the fight your Burnouts spare your own side and give more Schematics.
/// JSON: { "type": "controlled_demolition", "amount": 2 }</summary>
public sealed class ControlledDemolitionEffect : EffectBase
{
    private readonly int _schematics;
    public ControlledDemolitionEffect(int schematics) { _schematics = schematics; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.Schematics(s) is not { } ledger)
        {
            s?.Log("[Demolition] The caster keeps no Schematics.");
            return;
        }
        ledger.SafeBurnout = true;
        ledger.BurnoutGain = Math.Max(ledger.BurnoutGain, _schematics);
        s.Log($"[Demolition] Burnout spares your side and gives {ledger.BurnoutGain} Schematics.");
    }
}

/// <summary>Destroys the targeted construct and deploys a construct card from the hand onto its
/// tile for free. The card is discarded. JSON: { "type": "rebuild_from_hand" }</summary>
public sealed class RebuildFromHandEffect : EffectBase
{
    /// <summary>Cards in this unit's hand with a half that deploys a construct.</summary>
    public static IEnumerable<Card> Candidates(Unit unit) =>
        unit?.DeckData?.Hand.Where(c => DeployHalf(c) != null) ?? Enumerable.Empty<Card>();

    /// <summary>The half that deploys. The top wins when both do.</summary>
    public static CardHalf DeployHalf(Card card) =>
        new[] { card?.TopHalf, card?.BottomHalf }.FirstOrDefault(h => h?.Effects != null && !h.OncePerFight && h.Effects.Any(Deploys));

    private static bool Deploys(IEffect effect) => effect switch
    {
        SummonEffect summon => CombatManager.IsTinkerConstructKind(summon.UnitKind),
        SequenceEffect sequence => sequence.Steps.Any(Deploys),
        _ => false,
    };

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var target = TinkerFx.FirstFriendlyConstruct(s, targets);
        var unit = s?.ActiveCasterUnit;
        var cards = Candidates(unit).ToList();
        if (target?.CurrentTile == null || cards.Count == 0)
        {
            s?.Log("[Rebuild] No construct to replace, or no construct card in hand.");
            return;
        }

        s.RequestCardChoice(new CardChoiceRequest
        {
            Title = "Rebuild",
            Prompt = $"Choose a construct card. It replaces {target.Name} for free.",
            Candidates = cards,
            Source = "Rebuild",
            OnChosen = picked =>
            {
                var card = picked.FirstOrDefault() ?? cards[0];
                if (target.CurrentTile is not { } tile || !unit.DeckData.Hand.Contains(card))
                    return;
                target.KillFromEffect();
                unit.DeckData.Discard(card);
                var before = s.ActiveCasterUnit;
                s.ActiveCasterUnit = unit;   // the choice can be answered after the cast has ended
                foreach (var effect in DeployHalf(card).Effects)
                    effect.Resolve(s, caster, new TargetSet { Items = { tile } }, new EffectSnapshot());
                s.ActiveCasterUnit = before;
                s.OnDrawCards?.Invoke(unit);   // redraws the hand
                s.Log($"[Rebuild] {target.Name} makes way for {card.CardName}.");
            },
        });
    }
}
