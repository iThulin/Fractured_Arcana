using System;

// ============================================================
// ThreatRules.cs
//
// Purpose:        The arithmetic every threat roll on the world map
//                 shares: how the ground's stance shifts a chance, what
//                 company takes off it, how a raid's share is counted,
//                 how long a wound lasts, and the seeded roll.
//
//                 The numbers stay with the module that owns them. The
//                 castle, a marching party, a frozen sortie and a posting
//                 are balanced apart on purpose, so each passes its own.
// Layer:          System (strategic)
// Collaborators:  CastleThreats, FieldThreats, SortieThreats,
//                 PostingThreats
// ============================================================

public static class ThreatRules
{
    /// <summary>What the stance of whoever rules the ground adds to a chance. Neutral
    /// ground adds nothing.</summary>
    public static int StanceShift(KingdomStance stance, int hostile, int unfriendly, int friendly, int allied)
        => stance switch
        {
            KingdomStance.Hostile => hostile,
            KingdomStance.Unfriendly => unfriendly,
            KingdomStance.Friendly => friendly,
            KingdomStance.Allied => allied,
            _ => 0,
        };

    /// <summary>What company takes off a chance: so much for each one past the first, up
    /// to a limit.</summary>
    public static int CompanyReduction(int able, int percentEach, int max)
        => Math.Min(max, Math.Max(0, able - 1) * percentEach);

    /// <summary>A raid's share of one store: at least 1 when there is anything at all, and
    /// never more than there is.</summary>
    public static int Share(int amount, int percent)
        => amount <= 0 ? 0 : Math.Min(amount, Math.Max(1, amount * percent / 100));

    /// <summary>Take a raid's share out of a store and return what was taken.</summary>
    public static int Take(ref int pool, int percent)
    {
        int taken = Share(pool, percent);
        pool -= taken;
        return taken;
    }

    /// <summary>Hurt a companion for at least this many moons. A longer wound already
    /// carried stands.</summary>
    public static void Injure(Companion companion, int moons)
        => companion.InjuredLunationsRemaining = Math.Max(companion.InjuredLunationsRemaining, moons);

    /// <summary>The roll for one threat, seeded by the world and by everything that names the
    /// occasion, in order. The same occasion always rolls the same: a threat table you can
    /// reload away is not a threat table.</summary>
    public static Random Roll(int worldSeed, params int[] occasion)
    {
        unchecked
        {
            int seed = worldSeed;
            foreach (int part in occasion)
            {
                seed = (seed * 397) ^ part;
            }
            return new Random(seed);
        }
    }

    /// <summary>A string id as part of an occasion, or a stand-in where there is none.</summary>
    public static int IdPart(string id, int whenNull)
        => id == null ? whenNull : unchecked((int)GlyphCipher.Fnv1a32(id));
}
