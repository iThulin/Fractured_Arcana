using System;

// ============================================================
// YearTurn.cs
//
// Purpose:        Moves every saved moon number back when a kept timeline
//                 begins a new year. ContinueCampaign restarts the calendar
//                 at moon 1, so a stamp written in moon 12 would otherwise
//                 stay in the future for a whole year: a doctrine would not
//                 take effect, a harvest site would not regrow and a promise
//                 would not fall due.
//
//                 A stamp is moved by the number of moons the old year ran,
//                 so an age (now minus stamp) and a wait (stamp minus now)
//                 both read the same on either side of the turn. A stamp from
//                 the old year therefore becomes zero or negative.
//
//                 A new saved field that holds a moon number must be added
//                 here, or it breaks in year 2.
// Layer:          Data (static)
// Collaborators:  SaveManager.ContinueCampaign (the one caller),
//                 CycleState, CouncilState, WorldData
// ============================================================

/// <summary>Rebases saved moon numbers onto a new year's calendar.</summary>
public static class YearTurn
{
    /// <summary>Call after the calendar has been replaced. <paramref name="endedOnMoon"/> is the
    /// moon the old calendar stood at.</summary>
    public static void Rebase(CycleState cycle, int endedOnMoon)
    {
        int shift = endedOnMoon - (cycle?.Calendar?.CurrentLunation ?? 1);
        if (cycle == null || shift <= 0)
        {
            return;
        }

        if (cycle.Charters != null)
        {
            foreach (var c in cycle.Charters)
            {
                if (c != null)
                {
                    c.ActiveFromLunation -= shift;
                }
            }
        }

        var world = cycle.World;
        if (world?.Pois != null)
        {
            foreach (var p in world.Pois)
            {
                if (p == null)
                {
                    continue;
                }
                if (p.RegenReadyLunation > 0)
                {
                    p.RegenReadyLunation = Math.Max(1, p.RegenReadyLunation - shift);   // 0 is "not regrowing"
                }
                if (p.BrokenOnLunation != 0)
                {
                    int broken = p.BrokenOnLunation - shift;
                    p.BrokenOnLunation = broken == 0 ? -1 : broken;   // 0 is "never broken"
                }
            }
        }
        if (world?.Provinces != null)
        {
            foreach (var p in world.Provinces)
            {
                if (p == null)
                {
                    continue;
                }
                if (p.YieldDoubledLunation >= 0)
                {
                    p.YieldDoubledLunation = Math.Max(0, p.YieldDoubledLunation - shift);
                }
                // Display only ("since moon 9"): a moon of an earlier year is not worth naming.
                p.ControlSinceLunation = -1;
            }
        }

        var council = cycle.Council;
        if (council != null)
        {
            if (council.Ledger != null)
            {
                foreach (var f in council.Ledger)
                {
                    if (f == null)
                    {
                        continue;
                    }
                    f.LunationMinted -= shift;
                    if (CouncilLedger.IsPromise(f))
                    {
                        f.PromiseEndsLunation -= shift;
                    }
                }
            }
            if (council.EchoesInFlight != null)
            {
                foreach (var e in council.EchoesInFlight)
                {
                    if (e != null)
                    {
                        e.LandsOnLunation -= shift;
                    }
                }
            }
            if (council.Informants != null)
            {
                foreach (var i in council.Informants)
                {
                    if (i != null)
                    {
                        i.LunationPlaced -= shift;
                    }
                }
            }
        }

        var united = cycle.Campaign?.UniteLunations;
        if (united != null)
        {
            foreach (string id in new System.Collections.Generic.List<string>(united.Keys))
            {
                united[id] -= shift;
            }
        }

        // "Already done this moon" marks. The old year's numbers would match the new year's
        // moons as they come round, so they are cleared.
        cycle.LastAudienceLunation?.Clear();
        cycle.InfirmaryMoon = cycle.RecoveryMoon = cycle.CleansingMoon = cycle.GlassMoon = 0;
        cycle.LinkMoons?.Clear();
        if (cycle.LeadRecords != null)
        {
            foreach (var r in cycle.LeadRecords)
            {
                if (r != null)
                {
                    r.LastLunation = 0;
                }
            }
        }
        if (cycle.HiringHalls != null)
        {
            foreach (var h in cycle.HiringHalls)
            {
                if (h != null)
                {
                    h.LastRefreshLunation = 0;
                }
            }
        }
        if (cycle.CityMarkets != null)
        {
            foreach (var m in cycle.CityMarkets)
            {
                if (m != null)
                {
                    m.LastRefreshLunation = 0;
                }
            }
        }
        if (cycle.CityContractBoards != null)
        {
            foreach (var b in cycle.CityContractBoards)
            {
                if (b != null)
                {
                    b.LastRefreshLunation = -1;
                }
            }
        }
        if (cycle.Maneuvers != null)
        {
            cycle.Maneuvers.VerdantLunation = -1;
            cycle.Maneuvers.RetraceLunation = -1;
            cycle.Maneuvers.LastMarchLunation = -1;
            cycle.Maneuvers.LastMarchValid = false;
        }
        cycle.ExpeditionTurn = new ExpeditionTurnState();
    }

    /// <summary>A saved moon number as the player reads it: "moon 4", or "last year" for one
    /// written before the calendar began again.</summary>
    public static string MoonLabel(int moon) => moon >= 1 ? $"moon {moon}" : "last year";
}
