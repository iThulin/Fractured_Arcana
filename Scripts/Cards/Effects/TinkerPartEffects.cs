using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// TinkerPartEffects.cs
//
// Purpose:        The Tinker's Modular cards: attach a part, move a
//                 part, gain Schematics, and Write It Down's two
//                 halves (keep parts from the lost, deploy a copy of
//                 the last construct lost).
// Layer:          Effects
// Collaborators:  ConstructParts.cs, TinkerAttunement.cs,
//                 GameState.LastLostConstruct,
//                 CombatManager.Constructs.cs (loss, deploy)
// See:            docs/class_identity_tinker_v1.md
// ============================================================

/// <summary>Attaches a part to the targeted construct.
/// JSON: { "type": "attach_part", "part": "Furnace", "abbrev": "FURN", "damage": 3, "heat": 1 }</summary>
public sealed class AttachPartEffect : EffectBase
{
    private readonly ConstructPart _part;
    public AttachPartEffect(ConstructPart part) { _part = part; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var target = TinkerFx.FirstFriendlyConstruct(s, targets);
        if (ConstructParts.Attach(target, _part))
            s.Log($"[Part] {_part.Name} attached to {target.Name} ({target.Parts.Count}/{target.PartSlots}).");
        else
            s?.Log($"[Part] {_part.Name} does not fit on {target?.Name ?? "nothing"}.");
    }
}

/// <summary>Moves a part from the first construct to the second. With several parts that fit,
/// the player chooses. JSON: { "type": "move_part", "repair": 0 }. Repair mends the second.</summary>
public sealed class MovePartEffect : EffectBase
{
    private readonly int _repair;
    public MovePartEffect(int repair) { _repair = repair; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (!TwoStep.Read(s, targets, "MovePart", out var from, out var tile) || tile.Occupant is not { } to)
            return;
        var fits = from.Parts.Where(p => ConstructParts.Fits(to, p)).ToList();
        if (fits.Count == 0)
        {
            s.Log($"[Part] {from.Name} has no part that fits on {to.Name}.");
            return;
        }

        var options = fits.Select(p => new Card
        {
            CardName = p.Name,
            TopHalf = new CardHalf { Name = p.Name, RulesText = p.Describe(ConstructParts.Times(to)), School = CardSchool.Tinker },
        }).ToList();
        s.RequestCardChoice(new CardChoiceRequest
        {
            Title = "Move a part",
            Prompt = $"Choose the part that goes from {from.Name} to {to.Name}.",
            Candidates = options,
            SyntheticOptions = true,
            Source = "MovePart",
            OnChosen = picked =>
            {
                var part = fits[Math.Max(0, picked.Count > 0 ? options.IndexOf(picked[0]) : 0)];
                if (!from.Stats.IsAlive || !to.Stats.IsAlive || !ConstructParts.Fits(to, part))
                    return;
                ConstructParts.Detach(from, part);
                ConstructParts.Attach(to, part);
                TinkerFx.Repair(to, _repair);
                s.Log($"[Part] {part.Name} moved from {from.Name} to {to.Name}.");
            },
        });
    }
}

/// <summary>Adds Schematics. JSON: { "type": "gain_schematics", "amount": 1 }</summary>
public sealed class GainSchematicsEffect : EffectBase
{
    private readonly int _amount;
    public GainSchematicsEffect(int amount) { _amount = amount; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.Schematics(s) is { } ledger)
            s.Log($"[Schematics] +{ledger.Gain(_amount)}, now {ledger.Tier}.");
        else
            s?.Log("[Schematics] The caster keeps no Schematics.");
    }
}

/// <summary>For the rest of the fight Schematics gains count twice and a destroyed construct's
/// parts wait for the next one deployed. JSON: { "type": "write_it_down" }</summary>
public sealed class WriteItDownEffect : EffectBase
{
    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (TinkerFx.Schematics(s) is not { } ledger)
        {
            s?.Log("[WriteItDown] The caster keeps no Schematics.");
            return;
        }
        ledger.DoublesGains = ledger.KeepsParts = true;
        s.Log("[WriteItDown] Schematics gains are doubled and parts outlive their construct.");
    }
}

/// <summary>Deploys a copy of the last construct lost this fight on the targeted tile. Its own
/// parts go on first, then any that were waiting. JSON: { "type": "deploy_copy", "hp_bonus": 0 }</summary>
public sealed class DeployCopyEffect : EffectBase
{
    private readonly int _hp;
    public DeployCopyEffect(int hp) { _hp = hp; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var tile = targets?.Items.Select(o => InterfaceHelpers.ResolveTile(s, o)).FirstOrDefault(t => t != null && t.Occupant == null);
        if (s?.LastLostConstruct is not { } lost || tile == null || s.OnSummonRequested == null)
        {
            s?.Log("[Copy] No lost construct, or no free tile.");
            return;
        }

        // Hold the waiting parts back while it deploys, so its own parts have the slots.
        var ledger = TinkerFx.Schematics(s);
        var waiting = ledger?.WaitingParts;
        if (ledger != null)
            ledger.WaitingParts = new List<ConstructPart>();
        var copy = s.OnSummonRequested(lost.Kind, tile, TinkerFx.CasterTeam(s));
        if (ledger != null)
            ledger.WaitingParts = waiting;
        if (copy == null)
            return;

        copy.Stats.MaxHealth = copy.Stats.Health = Math.Max(copy.Stats.MaxHealth, lost.MaxHealth) + _hp;
        copy.AttackDamage = Math.Max(copy.AttackDamage, lost.AttackDamage);
        copy.AttackRange = Math.Max(copy.AttackRange, lost.AttackRange);
        foreach (var part in lost.Parts)
            ConstructParts.Attach(copy, part);
        ledger?.GiveWaitingParts(copy);
        copy.RefreshHealthBar();
        s.Log($"[Copy] {lost.Name} is back with {copy.Parts.Count} part(s).");
    }
}

/// <summary>True if the caster controls a construct with at least one part.</summary>
public sealed class HasPartPredicate : IPredicate
{
    public bool Evaluate(PredicateContext ctx) =>
        ConstructRegistry.All(ctx?.Game, TinkerFx.CasterTeam(ctx?.Game)).Any(c => c.Parts.Count > 0);
}
