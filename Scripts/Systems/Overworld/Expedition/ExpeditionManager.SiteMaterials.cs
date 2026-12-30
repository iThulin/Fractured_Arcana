// ============================================================
// ExpeditionManager.SiteMaterials.cs
//
// Purpose:        What a site finished without a fight pays in
//                 building materials, so a guild that avoids
//                 fights can still build its campus.
// Layer:          System
// Collaborators:  ExpeditionManager.cs (the sites themselves, and
//                 the banking when the party comes home)
// See:            docs/eternal_academy_v1.md section 17
// ============================================================

using Godot;

public partial class ExpeditionManager
{
    /// <summary>Building materials for each site finished without a fight. Magos ruled about 5 on
    /// 2026-12-30: half of what a won fight brought home in the playtests.</summary>
    public const int SiteMaterials = 5;

    /// <summary>What a site's card and result say it pays.</summary>
    private static string SiteMaterialsText => $"+{SiteMaterials} building materials.";

    /// <summary>Adds one finished site's materials to what the party carries. They are banked when it
    /// comes home, like the rest. Call it only where a site is used up, so none pays twice.</summary>
    private void TakeSiteMaterials() => MaterialEarned += SiteMaterials;

    /// <summary>True when the deal just signed belongs to a parley site on the map. A patrol talked
    /// down or an audience at court uses up no site. Neither does a campus project's table: the project
    /// stands on a place that is still unspent, which opens on its own afterwards.</summary>
    private bool DealUsedUpASite(Vector2I hex) =>
        !NegotiationContext.FromCompulsion
        && _window.TryLocalToWorld(hex, out int col, out int row)
        && _world.PoiAt(col, row) is { Kind: PoiKind.Negotiation, Consumed: true };
}
