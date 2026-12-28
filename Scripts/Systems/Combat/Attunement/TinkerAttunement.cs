using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// TinkerAttunement.cs
//
// Purpose:        The Tinker school mechanic: "Contraption
//                 Assembly", tracked as the Schematics ledger.
//                 A monotonic per-combat counter that ticks up
//                 every time one of the player's constructs is
//                 destroyed (any cause, including Heat burnout).
//                 Each tier grants newly-deployed constructs a
//                 flat +HP / +primary-stat bonus. Does NOT decay.
//                 Losing hardware is how the Tinker iterates, so
//                 the lesson is permanent for the fight.
//                 Also holds the live construct cap (Capacity)
//                 and the Master Schematic pending-bonus queue.
// Layer:          System
// Collaborators:  Unit.cs (each Tinker unit owns one via
//                 InitializeAttunement), CombatManager.Constructs.cs
//                 (increments it; reads DeployBonus / ConstructCap /
//                 pending bonus on deploy), TinkerEffects.cs
//                 (Capacity / Master Schematic set these),
//                 ConstructRegistry.cs (cap enforcement)
// See:            ISchoolAttunement (ElementalAttunement.cs)
// ============================================================

/// <summary>
/// Schematics ledger for the Tinker school. Monotonic per-combat tier counter
/// (0..<see cref="MaxTier"/>) fed by construct destruction. <see cref="DeployBonus"/>
/// is the flat stat bump applied to each construct on deploy; <see cref="ConstructCap"/>
/// is the live simultaneous-construct limit (raised by Capacity); the pending-bonus
/// queue is the Master Schematic "next N constructs enter stronger" effect.
/// </summary>
public class TinkerAttunement : ISchoolAttunement
{
    public CardSchool School => CardSchool.Tinker;

    public const int MaxTier = 5;
    public const int BaseConstructCap = 5;

    /// <summary>Current Schematics tier (0..MaxTier). Climbs on construct loss, never falls.</summary>
    public int Tier { get; private set; } = 0;

    /// <summary>Live simultaneous-construct cap. Capacity raises this (e.g. 8, or int.MaxValue for unlimited).</summary>
    public int ConstructCap = BaseConstructCap;

    /// <summary>Flat +HP / +primary-stat granted to each construct on deploy from the Schematics tier alone. Linear with tier.</summary>
    public int DeployBonus => Tier;

    // ── Master Schematic: "the next N constructs enter with +amount" ──
    private int _pendingCharges = 0;
    private int _pendingAmount = 0;

    /// <summary>Fires when the tier changes so the attunement UI can refresh. Argument is the new tier.</summary>
    [field: NotSaved] public event Action<int> OnTierChanged;

    // ── Rules a card turns on for the rest of the fight ─────────────
    /// <summary>Write It Down: every gain counts twice.</summary>
    public bool DoublesGains;
    /// <summary>Write It Down: a destroyed construct's parts wait here for the next deploy.</summary>
    public bool KeepsParts;
    public List<ConstructPart> WaitingParts = new();
    /// <summary>Controlled Demolition: Burnout spares the caster's side.</summary>
    public bool SafeBurnout;
    /// <summary>Schematics for a construct lost to its own Burnout. Any other loss gives 1.</summary>
    public int BurnoutGain = 1;

    /// <summary>Adds Schematics, up to the highest tier. Returns how many were added.</summary>
    public int Gain(int amount)
    {
        if (DoublesGains)
            amount *= 2;
        int before = Tier;
        Tier = Math.Clamp(Tier + amount, before, MaxTier);
        if (Tier > before)
        {
            OnTierChanged?.Invoke(Tier);
            if (before == 0 && !CombatSim.Active)
                RegisterManager.Fire("tinker.first_schematics");
        }
        return Tier - before;
    }

    /// <summary>Attaches as many waiting parts as the construct can hold. The rest keep waiting.</summary>
    public void GiveWaitingParts(Unit construct)
    {
        foreach (var part in WaitingParts.ToList())
            if (ConstructParts.Attach(construct, part))
                WaitingParts.Remove(part);
    }

    /// <summary>Queues a temporary deploy bonus for the next <paramref name="charges"/> constructs (Master Schematic).</summary>
    public void AddPendingBonus(int charges, int amount)
    {
        if (charges <= 0 || amount <= 0)
            return;
        _pendingCharges += charges;
        _pendingAmount = Math.Max(_pendingAmount, amount);
    }

    /// <summary>Consumes one pending-bonus charge, returning the extra stat bump for a single deploy (0 if none queued).</summary>
    public int ConsumePendingBonus()
    {
        if (_pendingCharges <= 0)
            return 0;
        _pendingCharges--;
        return _pendingAmount;
    }

    // ── ISchoolAttunement ───────────────────────────────────────────

    /// <summary>No-op. Schematics is monotonic within a combat. It does not decay between turns.</summary>
    public void Decay() { }

    /// <summary>Resets the ledger at the start of each combat.</summary>
    public void OnCombatStart()
    {
        Tier = 0;
        ConstructCap = BaseConstructCap;
        _pendingCharges = 0;
        _pendingAmount = 0;
        DoublesGains = KeepsParts = SafeBurnout = false;
        BurnoutGain = 1;
        WaitingParts.Clear();
        OnTierChanged?.Invoke(Tier);
    }
}
