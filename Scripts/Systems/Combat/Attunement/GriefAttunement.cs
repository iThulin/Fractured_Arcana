using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// GriefAttunement.cs
//
// Purpose:        The Necromancer school mechanic: a single
//                 Grief counter (0-4) that builds only from loss (a
//                 death, a memorial consumed, a card exiled from the
//                 discard pile) and decays each turn. Tiered
//                 thresholds unlock passive bonuses; at 4 a
//                 Flood triggers, refreshing all active spirits
//                 then resetting to 0.
// Layer:          System
// Collaborators:  Unit.cs (owns instance via Attunement),
//                 MemorialManager.cs (fires OnMemorialCreated),
//                 SchoolAttunementUI.cs (renders the lantern),
//                 CombatManager.cs (wires memorial events),
//                 NecromancerEffects.cs (GainGriefEffect etc.)
// See:            README §6, School Mechanics;
//                 docs/class_identity_necromancer_v1.md §2a
// ============================================================

public enum GriefTier
{
    Dim,      // 0: no bonus
    Kindled,  // 1: spirits you raise have 2 more HP
    Burning,  // 2: your spirits also deal 1 more damage
    Flooding, // 3: cards that heal by spending the dead also heal 2 more
    Flood     // 4: burst, refresh all spirits, reset to 0
}

public class GriefAttunement : ISchoolAttunement
{
    public CardSchool School => CardSchool.Necromancer;

    // ── Core state ───────────────────────────────────────────────────
    public int Charges { get; private set; } = 0;
    public const int MaxCharges = 4;
    public const int FloodThreshold = 4;

    /// <summary>What the tiers give (ruled 2026-12-27). They add up: 3 Grief gives all three.</summary>
    public const int KindledSpiritHp = 2;
    public const int BurningSpiritDamage = 1;
    public const int FloodingHeal = 2;

    public int RaisedSpiritHp => Charges >= (int)GriefTier.Kindled ? KindledSpiritHp : 0;
    public int SpiritDamage => Charges >= (int)GriefTier.Burning ? BurningSpiritDamage : 0;
    public int SpendingHeal => Charges >= (int)GriefTier.Flooding ? FloodingHeal : 0;

    // ── Events for UI and card effects ──────────────────────────────
    [field: NotSaved] public event Action<int> OnChargeChanged;       // new charge value
    [field: NotSaved] public event Action<GriefTier> OnTierReached;   // tier crossed upward
    [field: NotSaved] public event Action OnFloodTriggered;           // burst fired

    // ── ISchoolAttunement ────────────────────────────────────────────
    public void OnCombatStart() => SetCharges(0);

    public void Decay()
    {
        if (Charges > 0)
            SetCharges(Charges - 1);
    }

    // ── Called by CombatManager.LeaveMemorials when a death leaves a memorial ──
    public void OnDeath(MemorialData memorial, bool wasAlly)
    {
        // Ally deaths give more grief than enemy deaths
        int gain = wasAlly ? 2 : 1;

        // Stronger memorials (bosses, champions) give an extra charge
        if (memorial.Strength == MemorialStrength.Strong)
            gain += 1;

        GainCharges(gain);
    }

    // ── Add grief charges, fire tier events, trigger Flood at max ────
    public void GainCharges(int amount)
    {
        if (amount > 0 && !CombatSim.Active)
            RegisterManager.Fire("necro.first_grief");   // every Grief comes from a loss
        int previous = Charges;
        int next = Math.Min(MaxCharges, Charges + amount);

        // Fire tier events for any thresholds crossed upward
        for (int i = previous + 1; i <= next; i++)
        {
            var tier = ChargeToTier(i);
            if (tier != GriefTier.Dim)
                OnTierReached?.Invoke(tier);
        }

        SetCharges(next);

        if (Charges >= FloodThreshold)
            TriggerFlood();
    }

    // ── Called by GriefDischargeDamageEffect ─────────────────────────
    public void SetChargesDirectly(int value)
    {
        SetCharges(Math.Clamp(value, 0, MaxCharges));
    }

    // ── Called by TriggerFloodEffect (The Flood Within / Flood of Grief) ──
    /// <summary>Forces the Flood immediately, regardless of current charges. Fires OnFloodTriggered and resets to 0.</summary>
    public void ForceFlood() => TriggerFlood();

    // ── Private helpers ──────────────────────────────────────────────
    private void SetCharges(int value)
    {
        Charges = Math.Clamp(value, 0, MaxCharges);
        OnChargeChanged?.Invoke(Charges);
    }

    private void TriggerFlood()
    {
        OnFloodTriggered?.Invoke();
        SetCharges(0);
    }

    private static GriefTier ChargeToTier(int charges) => charges switch
    {
        0 => GriefTier.Dim,
        1 => GriefTier.Kindled,
        2 => GriefTier.Burning,
        3 => GriefTier.Flooding,
        _ => GriefTier.Flood
    };
}
