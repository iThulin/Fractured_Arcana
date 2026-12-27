using System.Collections.Generic;
using System.Text;

// ============================================================
// ProvinceSaveAssert.Waystones.cs  (partial of ProvinceSaveAssert)
//
// Purpose:        The asserts of the field party's "Raise a waystone" order,
//                 on the scratch world: where it is offered, what it costs,
//                 the refund when the work stops early, a save and load in
//                 the middle of the work, and the stone that stands after
//                 the last day and closes after its last expedition.
// Layer:          Verification
// Collaborators:  ProvinceSaveAssert.cs (AssertAll calls AssertWaystones;
//                 Check, RoundTrip), ProvinceSaveAssert.Bastion.cs
//                 (BastionCycle), FieldPostings.cs, FieldWork.cs,
//                 ExpeditionAnchors.cs, FieldMarch.cs
// See:            docs/waystones_v1.md
// ============================================================

public static partial class ProvinceSaveAssert
{
    private const int StoneX = 30;
    private const int StoneY = 15;

    private static bool AssertWaystones(StringBuilder sb)
    {
        var cycle = BastionCycle("Adept");
        var world = cycle.World;
        world.StagingPoints?.RemoveAll(s => s != null && s.X == StoneX && s.Y == StoneY);
        world.Pois.Add(new WorldPoi { X = StoneX, Y = StoneY, Kind = PoiKind.Rest });
        world.TryIndex(StoneX, StoneY, out int tile);
        world.Tiles[tile].PoiIndex = world.Pois.Count - 1;
        var site = world.Pois[world.Pois.Count - 1];

        cycle.Companions = new List<Companion>
        {
            new Companion { Id = "stone_a", Name = "Assert A", IsRecruited = true },
        };
        var party = new FieldParty
        {
            Id = "field_stone",
            Name = "Assert Party",
            X = StoneX,
            Y = StoneY,
            State = FieldPartyState.AtAnchor,
            MemberCompanionIds = new List<string> { "stone_a" },
        };
        cycle.FieldParties = new List<FieldParty> { party };
        FieldPostings.Option Offer() => FieldPostings.OptionsAt(cycle, party).Find(o => o.Kind == FieldPostings.RaiseStone);
        string Begin(out string why) => FieldPostings.Begin(cycle, party, Offer(), new List<string> { "stone_a" }, out why);

        bool ok = Check(sb, "no waystone is offered on a site you have not discovered", Offer() == null);
        site.Discovered = true;
        ok &= Check(sb, "a waystone is offered on a discovered site", Offer() != null);
        if (!ok)
        {
            return false;
        }

        cycle.BuildMaterials = FieldPostings.RaiseStoneMaterials - 1;
        string refused = Begin(out string poor);
        ok &= Check(sb, $"one material short is refused and costs nothing ({poor})",
            refused == null && poor.Length > 0 && cycle.BuildMaterials == FieldPostings.RaiseStoneMaterials - 1
            && party.State == FieldPartyState.AtAnchor);

        cycle.BuildMaterials = 100;
        string begun = Begin(out string why);
        ok &= Check(sb, $"the work takes its materials when it starts ({begun}{why})",
            begun != null && cycle.BuildMaterials == 100 - FieldPostings.RaiseStoneMaterials
            && party.State == FieldPartyState.Working && party.WorkDaysLeft == FieldPostings.RaiseStoneDays);
        string stopped = FieldPostings.Stop(cycle, party);
        ok &= Check(sb, $"stopping early gives every material back ({stopped})",
            cycle.BuildMaterials == 100 && party.State == FieldPartyState.AtAnchor && (cycle.Waypoints?.Count ?? 0) == 0);

        Begin(out _);
        FieldWork.StepDay(cycle);
        cycle = RoundTrip(cycle);
        party = cycle.FieldParties[0];
        ok &= Check(sb, "the work survives a save on its second day",
            party.WorkKind == FieldPostings.RaiseStone && party.WorkDaysLeft == FieldPostings.RaiseStoneDays - 1
            && cycle.BuildMaterials == 100 - FieldPostings.RaiseStoneMaterials);
        for (int day = 1; day < FieldPostings.RaiseStoneDays - 1; day++)
        {
            FieldWork.StepDay(cycle);
        }
        ok &= Check(sb, "nothing stands the day before the work is done",
            (cycle.Waypoints?.Count ?? 0) == 0 && party.WorkDaysLeft == 1);
        string done = FieldWork.StepDay(cycle);
        ok &= Check(sb, $"the waystone stands when the work is done ({done})",
            cycle.Waypoints?.Count == 1 && cycle.Waypoints[0].Charges >= 1 && cycle.Waypoints[0].CreatedBy == "party"
            && cycle.Waypoints[0].Affixes.Count >= 1
            && party.State == FieldPartyState.AtAnchor
            && cycle.BuildMaterials == 100 - FieldPostings.RaiseStoneMaterials);
        ok &= Check(sb, "a second waystone is not offered on the same site", Offer() == null);

        party.X = 6;
        party.Y = 15;
        ok &= Check(sb, "a party elsewhere can step to the new waystone",
            FieldMarch.CanTeleportTo(cycle, party, StoneX, StoneY, out _));

        while (ExpeditionAnchors.SpendWaypointCharge(cycle, StoneX, StoneY))
        {
        }
        ExpeditionAnchors.PruneSpentWaypoints(cycle);
        ok &= Check(sb, "the waystone closes after its last expedition",
            cycle.Waypoints.Count == 0
            && !cycle.World.StagingPoints.Exists(s => s != null && s.X == StoneX && s.Y == StoneY));

        sb.AppendLine(ok ? "  Waystones: PASS" : "  Waystones: FAIL");
        return ok;
    }
}
