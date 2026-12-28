using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// TinkerLinkEffects.cs
//
// Purpose:        JSON-driven effects for the Conduit Link
//                 layer: create a link (Split or Mirror, with
//                 optional line-cross damage), arc damage along
//                 a target's links, and collapse all of a team's
//                 links onto the lowest-HP enemy (Singularity).
// Layer:          Effects
// Collaborators:  ConduitLinkSystem.cs, Effect.cs (EffectBase),
//                 TinkerEffects.cs (TinkerFx helpers)
// ============================================================

// ── Create Conduit Link ────────────────────────────────────────────
/// <summary>
/// Links units together. With one targeted unit, links the caster to it. With two or
/// more, chains them consecutively (a web). Mode is Split (defensive damage-share) or
/// Mirror (offensive spread); lineDamage > 0 makes the hex line between linked units
/// zap enemies that step onto it.
/// </summary>
public sealed class CreateConduitLinkEffect : EffectBase
{
    private readonly LinkMode _mode;
    private readonly int _lineDamage;
    /// <summary>Daisy Chain: the first unit fires at whatever the second attacks.</summary>
    public bool Relay;

    public CreateConduitLinkEffect(LinkMode mode, int lineDamage)
    {
        _mode = mode;
        _lineDamage = lineDamage;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        int team = TinkerFx.CasterTeam(s);

        var units = new List<Unit>();
        if (targets != null)
        {
            foreach (var o in targets.Items)
            {
                var u = TinkerFx.ResolveUnit(s, o);
                if (u != null && u.Stats.IsAlive && !units.Contains(u))
                    units.Add(u);
            }
        }

        var casterUnit = s?.ActiveCasterUnit;

        if (units.Count == 1 && casterUnit != null && casterUnit != units[0])
        {
            ConduitLinkSystem.CreatePair(casterUnit, units[0], _mode, team, _lineDamage);
            s?.Log($"[Link] {casterUnit.Name} \u21C4 {units[0].Name} ({_mode}).");
            return;
        }

        if (units.Count < 2)
        {
            s?.Log("[Link] Need at least two units to link.");
            return;
        }

        for (int i = 0; i < units.Count - 1; i++)
            ConduitLinkSystem.CreatePair(units[i], units[i + 1], _mode, team, _lineDamage, Relay && i == 0 ? units[0] : null);

        s?.Log($"[Link] Wove a {units.Count}-unit {_mode} web (line dmg {_lineDamage}).");
    }
}

// ── Arc Damage ──────────────────────────────────────────────────────
/// <summary>Damages the primary target, then arcs a smaller amount to each of its link partners.</summary>
public sealed class ArcDamageEffect : EffectBase
{
    private readonly int _amount, _arc;
    /// <summary>Skip link partners on the caster's own side.</summary>
    public bool EnemiesOnly;

    public ArcDamageEffect(int amount, int arc)
    {
        _amount = amount;
        _arc = arc;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        Unit primary = null;
        if (targets != null)
        {
            foreach (var o in targets.Items)
            {
                var u = TinkerFx.ResolveUnit(s, o);
                if (u != null && u.Stats.IsAlive) { primary = u; break; }
            }
        }

        if (primary == null)
        {
            s?.Log("[Arc] No target.");
            return;
        }

        // Skip the primary's own link redistribution so the arc is the only spread.
        var casterUnit = FindCasterUnit(s, caster);
        primary.ApplyDamageSkippingLinks(SpellDamage(s, caster, snap, _amount), casterUnit);

        if (_arc > 0)
        {
            foreach (var p in ConduitLinkSystem.PartnersOf(primary))
            {
                if (p.Stats.IsAlive && !(EnemiesOnly && p.TeamId == TinkerFx.CasterTeam(s)))
                {
                    p.ApplyDamageSkippingLinks(_arc, casterUnit);
                    s?.Log($"[Arc] Arcs {_arc} to {p.Name}.");
                }
            }
        }
    }
}

// ── Conduit Singularity ────────────────────────────────────────────
/// <summary>Collapses all of the caster team's links, dealing per-link damage focused on the lowest-HP living enemy.</summary>
public sealed class ConduitSingularityEffect : EffectBase
{
    private readonly int _perLink;

    public ConduitSingularityEffect(int perLink) { _perLink = perLink; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.UnitsInPlay == null)
            return;

        int team = TinkerFx.CasterTeam(s);

        Unit focus = null;
        int lowest = int.MaxValue;
        foreach (var u in s.UnitsInPlay)
        {
            if (u == null || !u.Stats.IsAlive || u.TeamId == team)
                continue;
            if (u.Stats.Health < lowest)
            {
                lowest = u.Stats.Health;
                focus = u;
            }
        }

        if (focus == null)
        {
            s.Log("[Singularity] No enemy to converge on.");
            return;
        }

        int linkCount = ConduitLinkSystem.CountLinksForTeam(team);
        int dmg = SpellDamage(s, caster, snap, _perLink * Math.Max(1, linkCount));

        focus.ApplyDamageSkippingLinks(dmg, FindCasterUnit(s, caster));
        s.Log($"[Singularity] {linkCount} link(s) converge on {focus.Name} for {dmg} damage.");

        ConduitLinkSystem.ClearTeam(team);
    }
}

// ── Ground Fault ───────────────────────────────────────────────────
/// <summary>Damages every enemy Linked to anything, more for each link the caster's side made.
/// JSON: { "type": "ground_fault", "amount": 3, "per_link": 1, "max": 4 }</summary>
public sealed class GroundFaultEffect : EffectBase
{
    private readonly int _amount, _perLink, _max;

    public GroundFaultEffect(int amount, int perLink, int max)
    {
        _amount = amount;
        _perLink = perLink;
        _max = max;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.UnitsInPlay == null)
            return;
        int team = TinkerFx.CasterTeam(s);
        int damage = SpellDamage(s, caster, snap,
            _amount + Math.Min(_max, _perLink * ConduitLinkSystem.CountLinksForTeam(team)));
        // Each takes the whole amount, so the hit does not spread along the links again.
        foreach (var enemy in s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive && u.TeamId != team && ConduitLinkSystem.IsLinked(u)).ToList())
            enemy.ApplyDamageSkippingLinks(damage, FindCasterUnit(s, caster));
        s.Log($"[GroundFault] {damage} to every Linked enemy.");
    }
}

/// <summary>Breaks the newest link of the target. Both units it joined gain shield.
/// JSON: { "type": "break_link", "shield": 4 }</summary>
public sealed class BreakLinkEffect : EffectBase
{
    private readonly int _shield;
    public BreakLinkEffect(int shield) { _shield = shield; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (ConduitLinkSystem.BreakNewest(TinkerFx.FirstTarget(s, targets)) is not { } link)
            return;
        foreach (var unit in new[] { link.A, link.B })
        {
            unit.Stats.Shield += _shield;
            unit.RefreshHealthBar();
        }
        s.Log($"[Link] {link.A.Name} and {link.B.Name} are no longer Linked. Each gains {_shield} shield.");
    }
}

/// <summary>Empties the caster's fullest Capacitor into the enemy nearest it and every enemy
/// Linked to that one. JSON: { "type": "discharge_capacitor", "per_volt": 2 }</summary>
public sealed class DischargeCapacitorEffect : EffectBase
{
    private readonly int _perVolt;
    public DischargeCapacitorEffect(int perVolt) { _perVolt = perVolt; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        int team = TinkerFx.CasterTeam(s);
        var bank = ConstructRegistry.All(s, team).Where(c => c.Volts > 0 && c.CurrentTile != null).MaxBy(c => c.Volts);
        if (bank == null)
        {
            s?.Log("[Capacitor] No Capacitor holds a Volt.");
            return;
        }
        var nearest = s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive && u.TeamId != team && u.CurrentTile != null)
            .MinBy(u => s.Grid.Distance(bank.CurrentTile.Axial, u.CurrentTile.Axial));
        if (nearest == null)
            return;

        int damage = SpellDamage(s, caster, snap, bank.Volts * _perVolt);
        var struck = ConduitLinkSystem.PartnersOf(nearest).Where(p => p.Stats.IsAlive && p.TeamId != team).Prepend(nearest).ToList();
        foreach (var enemy in struck)
            enemy.ApplyDamageSkippingLinks(damage, FindCasterUnit(s, caster));
        bank.Volts = 0;   // after the hits, which would have charged it again
        bank.RefreshHealthBar();
        s.Log($"[Capacitor] {damage} to {string.Join(", ", struck.Select(u => u.Name))}.");
    }
}
