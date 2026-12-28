using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// TinkerPipelineEffects.cs
//
// Purpose:        The Tinker cards that touch the cast / damage
//                 pipeline rather than the construct phase:
//                   • Redirector Field: reroute the owner's next
//                     incoming damage to a construct.
//                   • Familiar: an echo aura (created on deploy)
//                     that replays the owner's spells while alive.
// Layer:          Effects
// Collaborators:  CombatManager.Constructs.cs (ConfigureTinkerConstruct
//                 creates FamiliarEchoAura), Unit.ConduitLink.cs
//                 (RedirectCharges), PersistentEffect.cs,
//                 GameState.cs (LastResolvedItem), TinkerEffects.cs
//                 (TinkerFx)
// ============================================================

// ── Redirector Field ────────────────────────────────────────────────
/// <summary>Arms the caster so the next instance of damage they would take is rerouted in full to their sturdiest construct. Each cast adds one more.</summary>
public sealed class RedirectorFieldEffect : EffectBase
{
    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var owner = s?.ActiveCasterUnit;
        if (owner == null)
        {
            s?.Log("[Redirector] No caster.");
            return;
        }

        owner.RedirectPicker = () => Sturdiest(s, owner.TeamId);
        owner.RedirectCharges++;
        var now = Sturdiest(s, owner.TeamId);
        s.Log($"[Redirector] {owner.RedirectCharges} hit(s) on {owner.Name} will reroute to "
            + (now != null ? $"{now.Name}." : "your sturdiest construct, once you have one."));
    }

    /// <summary>The living construct with the most HP. Chosen when the hit lands, so a second charge still works after the first construct falls.</summary>
    private static Unit Sturdiest(GameState s, int team)
    {
        Unit best = null;
        foreach (var c in ConstructRegistry.All(s, team))
            if (c.Stats.IsAlive && !c.IsDeathQueued && (best == null || c.Stats.Health > best.Stats.Health))
                best = c;
        return best;
    }
}

// ── Familiar echo aura ──────────────────────────────────────────────
/// <summary>
/// Created when a Familiar is deployed. Once per turn, when its owner's spell
/// resolves, the Familiar replays that spell's effects. Lives as long as the
/// Familiar; culled the turn the Familiar dies. Does not echo the spell that
/// summoned it (starts the first turn already "spent").
/// </summary>
public sealed class FamiliarEchoAura : PersistentEffect
{
    public Unit Familiar;
    public Unit OwnerUnit;
    private bool _echoed = true;   // suppress echoing the summoning spell

    public FamiliarEchoAura(Unit familiar, Entity owner, Unit ownerUnit)
    {
        Familiar = familiar;
        Owner = owner;
        OwnerUnit = ownerUnit;
        TurnsRemaining = 1;   // stays alive (not decremented) until the Familiar dies
    }

    public override void Tick(GameState s)
    {
        if (Familiar == null || !Familiar.Stats.IsAlive || Familiar.IsDeathQueued)
        {
            TurnsRemaining = 0;   // Familiar gone, so expire
            return;
        }
        _echoed = false;          // refresh: ready to echo again this turn
        // intentionally no decrement: lifetime is tied to the Familiar
    }

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (_echoed || casterUnit != OwnerUnit)
            return;
        if (Familiar == null || !Familiar.Stats.IsAlive)
            return;

        var item = s?.LastResolvedItem;
        if (item?.Ability?.Effects == null)
            return;

        _echoed = true;
        s.Log($"[Familiar] {Familiar.Name} echoes {item.Ability.Name ?? "the spell"}.");
        foreach (var eff in item.Ability.Effects)
            eff.Resolve(s, item.Caster, item.Targets, item.Snapshot);
    }
}
