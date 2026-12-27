using Godot;

// ============================================================
// Unit.ConduitLink.cs
//
// Purpose:        Tinker damage-interception hooks on the Unit
//                 partial: the Conduit Link re-entrancy guard +
//                 ApplyDamageSkippingLinks entry, and the
//                 Redirector Field one-shot damage reroute.
// Layer:          System
// Collaborators:  ConduitLinkSystem.cs (calls
//                 ApplyDamageSkippingLinks), TinkerPipelineEffects.cs
//                 (RedirectorFieldEffect sets RedirectCharges),
//                 Unit.cs (ApplyDamage reads both)
// ============================================================

public partial class Unit
{
    /// <summary>When true, ApplyDamage skips link redistribution for this call. Set only around link-routed damage so redistribution is one hop and never recurses.</summary>
    private bool _skipLinkRedistribution = false;

    /// <summary>Redirector Field: names the construct that takes a rerouted hit, asked when the hit lands.</summary>
    public System.Func<Unit> RedirectPicker = null;

    /// <summary>How many more hits the Redirector Field will pass on. A hit that finds no construct to take it spends nothing.</summary>
    public int RedirectCharges = 0;

    /// <summary>Applies damage to this unit without triggering link redistribution. Used by the link system for partner shares and line-cross zaps.</summary>
    public void ApplyDamageSkippingLinks(int amount, Unit source = null)
    {
        if (amount <= 0)
            return;
        _skipLinkRedistribution = true;
        ApplyDamage(amount, source);
        _skipLinkRedistribution = false;
    }
}
