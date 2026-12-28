using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ConstructParts.cs
//
// Purpose:        Parts bolted onto Tinker constructs. A part stays
//                 until its construct is destroyed. A construct has
//                 2 part slots, the Prototype has 3 and doubles what
//                 its parts do. Each part shows as a chip on the
//                 nameplate (StatusCatalog.Collect).
// Layer:          System
// Collaborators:  Unit.cs (Parts, PartSlots, DoublesParts),
//                 TinkerPartEffects.cs (the cards),
//                 CombatManager.Constructs.cs (attack riders, loss)
// See:            docs/class_identity_tinker_v1.md section 2a
// ============================================================

/// <summary>One part. The numbers are for a construct that does not double its parts.</summary>
public sealed class ConstructPart
{
    public string Name = "Part";
    public string Abbrev = "PART";
    public int Damage, Hp, Armor;
    /// <summary>Heat gained and tiles pulled each time the construct attacks.</summary>
    public int Heat, Pull;
    /// <summary>Enemies within this many tiles prefer to attack the construct. 0 for none.</summary>
    public int DrawsWithin;

    /// <summary>Does nothing on a construct that never attacks.</summary>
    public bool NeedsAttack => Hp == 0 && Armor == 0 && DrawsWithin == 0;

    public string Describe(int times)
    {
        var says = new List<string>();
        if (Damage > 0)
            says.Add($"+{Damage * times} damage.");
        if (Hp > 0)
            says.Add($"+{Hp * times} HP.");
        if (Armor > 0)
            says.Add($"+{Armor * times} armor when attached.");
        if (Heat > 0)
            says.Add($"Gains {Heat * times} Heat each time it attacks.");
        if (Pull > 0)
            says.Add($"Its attacks pull the target {Pull * times} toward it.");
        if (DrawsWithin > 0)
            says.Add($"Enemies within {DrawsWithin * times} prefer to attack it.");
        return string.Join(" ", says);
    }
}

public static class ConstructParts
{
    /// <summary>How many times over a part counts on this construct.</summary>
    public static int Times(Unit c) => c.DoublesParts ? 2 : 1;

    public static bool HasRoom(Unit c) => c != null && c.IsConstruct && c.Parts.Count < c.PartSlots;

    /// <summary>Whether the construct makes attacks at all, ready or not.</summary>
    public static bool Attacks(Unit c) => c != null && c.AttackDamage > 0 && c.AttackRange > 0;

    public static bool Fits(Unit c, ConstructPart part) => HasRoom(c) && (!part.NeedsAttack || Attacks(c));

    public static int HeatPerAttack(Unit c) => c.Parts.Sum(p => p.Heat) * Times(c);

    public static int PullPerAttack(Unit c) => c.Parts.Sum(p => p.Pull) * Times(c);

    public static bool Attach(Unit c, ConstructPart part)
    {
        if (!Fits(c, part))
            return false;
        int times = Times(c);
        c.Parts.Add(part);
        if (Attacks(c))
            c.AttackDamage += part.Damage * times;
        c.Stats.MaxHealth += part.Hp * times;
        c.Stats.Health += part.Hp * times;
        c.Stats.Armor += part.Armor * times;
        c.DrawsWithin = Draw(c);
        c.RefreshHealthBar();
        if (c.TeamId == 0 && !CombatSim.Active)
            RegisterManager.Fire("tinker.first_part");
        return true;
    }

    /// <summary>Takes a part off a standing construct. It never kills the construct.</summary>
    public static void Detach(Unit c, ConstructPart part)
    {
        if (!c.Parts.Remove(part))
            return;
        int times = Times(c);
        if (Attacks(c))
            c.AttackDamage = Math.Max(1, c.AttackDamage - part.Damage * times);
        c.Stats.MaxHealth -= part.Hp * times;
        c.Stats.Health = Math.Clamp(c.Stats.Health, 1, c.Stats.MaxHealth);
        c.Stats.Armor = Math.Max(0, c.Stats.Armor - part.Armor * times);
        c.DrawsWithin = Draw(c);
        c.RefreshHealthBar();
    }

    private static int Draw(Unit c) => c.Parts.Count == 0 ? 0 : c.Parts.Max(p => p.DrawsWithin) * Times(c);
}

/// <summary>The last construct lost this fight, kept as plain values because its node is freed
/// soon after. The stats leave out parts and auras.</summary>
public sealed class LostConstruct
{
    public string Kind = "";
    public string Name = "";
    public int TeamId, MaxHealth, AttackDamage, AttackRange;
    public List<ConstructPart> Parts = new();
}
