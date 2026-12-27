using Godot;

// ============================================================
// FieldMarch.cs
//
// Purpose:        The field party's movement across the WORLD MAP.
//                 Ruled 2026-09-22 (Magos): the party is its own piece
//                 with its own marker, commanded independently of the
//                 castle, and it does everything the single expedition
//                 token used to do.
//
//                 This REPLACES the abstract phase journey that shipped
//                 on 2026-09-21. That model gave the party no marker, no
//                 visible position between anchors, and destinations
//                 restricted to the anchor list. It was a travel
//                 ACCOUNTING system, not a piece on a board, and it made
//                 the party something the player configured rather than
//                 something they moved.
//
//                 Two ways to cover ground, and the difference is the
//                 whole strategic texture:
//
//                   MARCH     walks, at TilesPerLunation a turn of the
//                             moon, anywhere charted. The marker moves,
//                             the lens charts a thin corridor as they go,
//                             and FieldThreats can catch them on the road.
//                   TELEPORT  instant, but only to a WAYSTONE: the parked
//                             castle, a built waypoint, or the guild dock.
//                             This is what the castle's mobile node is
//                             FOR, and it is why parking the fortress
//                             somewhere useful is a real decision rather
//                             than a place to leave it.
//
//                 Contrast with CastleMarch, deliberately: the castle
//                 relocates INSTANTLY and pays with fuel and an exposed
//                 camp at the far end. It is a machine that packs up and
//                 redeploys. The party walks, pays with time, and can be
//                 intercepted. Neither is the other with different
//                 numbers.
// Layer:          System (strategic)
// Collaborators:  CycleState, FieldParty (X/Y, DestX/DestY, State,
//                 TravelPhasesRemaining as the tile counter),
//                 ExpeditionAnchors (anchors, the castle park),
//                 FieldThreats (the road is watched),
//                 StrategicView.RunLunationTick (the caller)
// See:            claude/session_log_2026-09-21_expedition_v2_step1_data_layer.md
// ============================================================

/// <summary>Moves the field party across the world map.</summary>
public static class FieldMarch
{
    /// <summary>World tiles the party covers per turn of the moon.
    ///
    /// <para>Sized against the castle so the two pieces feel different rather
    /// than ranked. A full castle tank marches 40 to 45 tiles in one order and
    /// then owes a camp; the party covers 8 a lunation and owes nothing, so it
    /// is slower over a long haul and more responsive over a short one. Crossing
    /// the continent on foot is meant to be a bad idea, which is what makes the
    /// castle's node worth having.</para></summary>
    public const int TilesPerLunation = CalendarState.DaysPerLunation / DaysPerTile;

    /// <summary>Days on foot per world tile (2026-09-23, the day clock). Four,
    /// so a month is seven tiles: one fewer than the eight the lunation tick
    /// walked, and the interception table in FieldThreats counts tiles, so it
    /// is unaffected.</summary>
    public const int DaysPerTile = 4;

    /// <summary>Radius charted along the party's route. ONE, against the
    /// castle's two: a handful of people on foot see less than a fortress with a
    /// lens on top, and keeping survey value on the castle is what stops the
    /// party being a strictly better scout that also works sites.</summary>
    public const int ChartRadius = 1;

    // ── Marching ─────────────────────────────────────────────────────────

    /// <summary>Can the party be given a move order at all?</summary>
    public static bool CanOrderAtAll(CycleState cycle, FieldParty party, out string reason)
    {
        reason = "";
        if (cycle?.World == null || party == null)
        {
            reason = "There is no party to command.";
            return false;
        }
        if (party.State == FieldPartyState.Travelling)
        {
            reason = $"The party is already on the road, {party.TravelPhasesRemaining} tile(s) out.";
            return false;
        }
        if (party.State == FieldPartyState.Working)
        {
            reason = $"The party is {FieldWork.Describe(party)}. Stop the work first.";
            return false;
        }
        if (WorldClock.PartyBusy(cycle, party))
        {
            reason = $"The party is still out on their last dive; {party.BusyUntilDay - WorldClock.Now(cycle)} day(s) until they are free.";
            return false;
        }
        if (party.X < 0 || party.Y < 0)
        {
            reason = "The party has not taken the field yet.";
            return false;
        }
        return true;
    }

    /// <summary>Can the party march to this tile, and if not, why not.</summary>
    public static bool CanMarchTo(CycleState cycle, FieldParty party, int x, int y, out string reason)
    {
        if (!CanOrderAtAll(cycle, party, out reason))
        {
            return false;
        }
        if (Interval.Walking(cycle))
        {
            reason = Interval.FootLine;   // Standing Orders O1 (D146): a day on the road would turn the moon
            return false;
        }
        if (FieldPostings.IsDetachment(party))
        {
            reason = "A detachment does not move. Collect it with the party, or recall it through a waystone.";
            return false;
        }
        if (!cycle.World.InBounds(x, y))
        {
            reason = "That is off the map.";
            return false;
        }
        if (x == party.X && y == party.Y)
        {
            reason = "The party is already standing there.";
            return false;
        }

        var dest = cycle.World.GetTile(x, y);
        if (dest.IsWater)
        {
            reason = "They cannot cross open water on foot.";
            return false;
        }
        // FM2 (ruled 2026-11-10): unseen ground can be marched into. The party charts a
        // corridor as it walks.
        return true;
    }

    /// <summary>Lunations a march to this tile would take.</summary>
    public static int DaysTo(CycleState cycle, FieldParty party, int x, int y)
    {
        if (cycle?.World == null || party == null)
        {
            return 0;
        }
        // FM2: the days along the quickest way, by terrain.
        return DaysBetween(cycle, party.X, party.Y, x, y);
    }

    public static int LunationsTo(CycleState cycle, FieldParty party, int x, int y)
    {
        if (cycle?.World == null || party == null || TilesPerLunation <= 0)
        {
            return 0;
        }
        int dist = cycle.World.HexDistance(party.X, party.Y, x, y);
        if (dist <= 0)
        {
            return 0;
        }
        return (dist + TilesPerLunation - 1) / TilesPerLunation;
    }

    /// <summary>Order the march. Does NOT move anybody: the party steps off on
    /// the next turn of the moon, which is what makes the marker something the
    /// player watches cross the map rather than a value that changes.
    ///
    /// <para>Departing the castle's park loads the hold, exactly as the abstract
    /// journey did. That ruling is unchanged; only the movement under it is.</para>
    ///
    /// <para>Returns a line for the report, or null if refused.</para></summary>
    public static string Order(CycleState cycle, FieldParty party, int x, int y)
    {
        if (!CanMarchTo(cycle, party, x, y, out _))
        {
            return null;
        }

        string carried = "";
        bool leavingCastlePark = cycle.CastleParked
                                 && party.X == cycle.CastleX && party.Y == cycle.CastleY;
        if (leavingCastlePark)
        {
            var hold = cycle.CastleHold;
            if (hold != null && !hold.IsEmpty)
            {
                party.Carrying ??= new CastleHold();
                party.Carrying.Add(hold.Gold, hold.Splinters, hold.Materials, hold.Supplies);
                carried = $" They carry the hold: {hold}.";
                hold.Clear();
            }
        }

        int dist = cycle.World.HexDistance(party.X, party.Y, x, y);
        party.State = FieldPartyState.Travelling;
        party.DestX = x;
        party.DestY = y;
        party.DestinationAnchorKey = ExpeditionAnchors.StagingKeyOf(x, y);

        // Tiles, not phases. The field is the generic "distance still owed"
        // counter and it is read that way by FieldThreats, whose per-unit risk
        // means the same thing either way: a longer road is a riskier one.
        party.TravelPhasesRemaining = dist;
        party.InterceptedThisMarch = false;   // a new road, a new watch (2026-09-28)
        party.TravelDayAccum = 0;

        string line = $"{party.Name} sets out for ({x},{y}): {dist} tile(s), "
                    + $"{DaysTo(cycle, party, x, y)} day(s) on foot.{carried}";
        GD.Print($"[FieldMarch] {line}");
        return line;
    }

    /// <summary>Advance every marching party by ONE DAY (2026-09-23, the day
    /// clock; this replaced the per-lunation Tick). A party steps one tile
    /// every DaysPerTile days, along the straight line toward the destination,
    /// charting a thin corridor behind them. Called from WorldClock.StepDay.
    /// FieldThreats still rolls at the new moon against tiles left, so a party
    /// turned back on the road is turned back at the moon, as before.
    /// Returns a line for the report on arrival, or null.</summary>
    public static string StepDay(CycleState cycle)
    {
        if (cycle?.FieldParties == null || cycle.World == null)
        {
            return null;
        }

        string report = null;
        foreach (var party in cycle.FieldParties)
        {
            if (party == null || party.State != FieldPartyState.Travelling)
            {
                continue;
            }
            if (party.DestX < 0 || party.DestY < 0)
            {
                // A destination that went missing is a stop, not a crash.
                party.State = FieldPartyState.AtAnchor;
                party.TravelPhasesRemaining = 0;
                party.TravelDayAccum = 0;
                continue;
            }

            // FM2: the next tile on the quickest way, and the days that tile costs to enter.
            int fromX = party.X, fromY = party.Y;
            var (nx, ny) = NextStep(cycle, party.X, party.Y, party.DestX, party.DestY);
            if (nx == fromX && ny == fromY)
            {
                party.State = FieldPartyState.AtAnchor;
                party.TravelPhasesRemaining = 0;
                party.TravelDayAccum = 0;
                string stuck = $"{party.Name} can find no way on from ({fromX},{fromY}) and halts there.";
                report = report == null ? stuck : report + " " + stuck;
                continue;
            }
            party.TravelDayAccum++;
            if (party.TravelDayAccum < StepDays(cycle, fromX, fromY, nx, ny))
            {
                continue;
            }
            party.TravelDayAccum = 0;

            party.X = nx;
            party.Y = ny;
            ChartCorridor(cycle.World, fromX, fromY, nx, ny);
            ChronicleScheduler.RaisePartyStepped(cycle, party, fromX, fromY);   // C1: on_shard_zone

            int remaining = cycle.World.HexDistance(party.X, party.Y, party.DestX, party.DestY);
            party.TravelPhasesRemaining = remaining;
            if (remaining > 0)
            {
                // The road is watched a tile at a time (2026-09-28). Never on
                // the destination tile: they are caught on the way, not there.
                string waylaid = FieldThreats.RollForStep(cycle, party);
                if (!string.IsNullOrEmpty(waylaid))
                {
                    report = report == null ? waylaid : report + " " + waylaid;
                }
                continue;
            }

            Arrive(cycle, party, ref report);
        }
        return report;
    }

    /// <summary>Land the party and settle what arriving means: the anchor they
    /// are standing on, and the hold if there is anywhere here to bank it.</summary>
    private static void Arrive(CycleState cycle, FieldParty party, ref string report)
    {
        party.State = FieldPartyState.AtAnchor;
        party.TravelPhasesRemaining = 0;
        party.TravelDayAccum = 0;
        party.DestX = -1;
        party.DestY = -1;
        party.DestinationAnchorKey = "";

        var here = ExpeditionAnchors.FindAt(cycle, party.X, party.Y);
        party.AnchorKey = here != null ? here.Key : ExpeditionAnchors.StagingKeyOf(party.X, party.Y);

        string where = here != null && !string.IsNullOrEmpty(here.Name)
            ? here.Name
            : $"({party.X},{party.Y})";
        string line = $"{party.Name} reaches {where}.";
        line += BankHere(cycle, party, here);
        ChronicleScheduler.RaisePartyArrived(cycle, party);   // C1: on_fallen_seat

        GD.Print($"[FieldMarch] {line}");
        report = report == null ? line : report + " " + line;
    }

    // ── Wand charges (spec v1 §11: per expedition, refilled at campus) ─────

    /// <summary>Everyone posted to a field party or detachment. They carry their
    /// wands with them, so the guild's bench cannot recharge those.</summary>
    public static System.Collections.Generic.HashSet<string> FieldMemberIds(CycleState cycle)
    {
        var ids = new System.Collections.Generic.HashSet<string>();
        if (cycle?.FieldParties == null)
        {
            return ids;
        }
        foreach (var p in cycle.FieldParties)
        {
            if (p?.MemberCompanionIds == null)
            {
                continue;
            }
            foreach (var id in p.MemberCompanionIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    ids.Add(id);
                }
            }
        }
        return ids;
    }

    /// <summary>Recharge every wand that is at home: in the armory, or worn by
    /// someone not posted to a field party (the wizard, the castle's crew, the
    /// dormitory). Called when a sortie ends and at each new moon.</summary>
    public static int RefillWandsAtHome(CycleState cycle, ArmoryData armory)
    {
        if (armory == null)
        {
            return 0;
        }
        var away = FieldMemberIds(cycle);
        return armory.RefillWandCharges(holder => !away.Contains(holder));
    }

    /// <summary>Recharge the wands this party's members wear. Called from
    /// BankHere at a staging anchor, the parked castle, or on held ground
    /// (provinces 7i).</summary>
    public static int RefillPartyWands(CycleState cycle, FieldParty party)
    {
        var armory = SaveManager.ActiveSave?.Armory;
        if (armory == null || party?.MemberCompanionIds == null || party.MemberCompanionIds.Count == 0)
        {
            return 0;
        }
        var members = new System.Collections.Generic.HashSet<string>(party.MemberCompanionIds);
        int n = armory.RefillWandCharges(holder => members.Contains(holder));
        if (n > 0)
        {
            SaveManager.MarkDirty();
        }
        return n;
    }

    /// <summary>Bank what the party is carrying, if this is somewhere with
    /// people and a counting house: a staging anchor, or any tile of a province
    /// held for its benefits (provinces 7i, PR45). A shard zone and a bare tile
    /// elsewhere are neither, so the hold rides on and the report says so rather
    /// than silently keeping it.</summary>
    public static string BankHere(CycleState cycle, FieldParty party, AnchorRef here)
    {
        // Field Party v1 (2026-09-24): an overrun outpost is retaken by
        // standing on it. Both arrival and teleport come through here.
        string retaken = PostingThreats.Resecure(cycle, party.X, party.Y);
        string prefix = string.IsNullOrEmpty(retaken) ? "" : " " + retaken;
        // Contact by foot: reaching a Concord node once is what opens the
        // Veiled Concord (espionage spec 3a, "mirrors court first contact").
        // The node was unreachable outside debug until this line.
        string concord = FieldPostings.ContactConcordAt(cycle, party.X, party.Y);
        if (!string.IsNullOrEmpty(concord))
        {
            prefix += " " + concord;
        }

        // Provinces 7i (PR45): a province held for its benefits keeps the guild's
        // people and a counting house on every tile.
        bool heldGround = ProvinceBenefits.HeldForBenefitsAt(cycle, party.X, party.Y);

        // Wands refill where the guild keeps people and a scribe's bench: a
        // staging anchor, the parked castle or held ground, once the Scribe's
        // Tower reaches its second tier (2026-09-29, spec D7). Before the hold
        // check, so an empty-handed arrival still recharges.
        if ((heldGround || (here != null && (here.Kind == AnchorKind.Staging || here.Kind == AnchorKind.CastlePark)))
            && ScribesTower.RechargesAfield(SaveManager.ActiveSave))
        {
            int recharged = RefillPartyWands(cycle, party);
            if (recharged > 0)
            {
                prefix += $" {recharged} wand{(recharged == 1 ? " is" : "s are")} recharged.";
            }
        }

        var carrying = party.Carrying;
        if (carrying == null || carrying.IsEmpty)
        {
            return prefix;
        }
        bool atStaging = here != null && here.Kind == AnchorKind.Staging;
        if (!atStaging && !heldGround)
        {
            return $"{prefix} They still carry {carrying}, with nowhere here to bank it.";
        }

        cycle.Gold += carrying.Gold;
        cycle.ArcaneSplinters += carrying.Splinters;
        cycle.BuildMaterials += carrying.Materials;
        cycle.Supplies += carrying.Supplies;
        string where = atStaging ? "" : $" in {ProvinceBenefits.NameAt(cycle, party.X, party.Y)}";
        string line = $"{prefix} The hold is banked{where}: {carrying}.";
        carrying.Clear();
        return line;
    }

    // ── Teleporting ──────────────────────────────────────────────────────

    /// <summary>Is this tile a WAYSTONE the party can step to instantly?
    ///
    /// <para>Deliberately narrow. The parked castle is the mobile node the whole
    /// redesign is built around; a built waypoint is a waystone the guild paid
    /// materials to raise; the dock is home. Cities and secured outposts are
    /// places you WALK to, because if every anchor were a teleport target the
    /// map would have no distance in it and the castle's node would be one
    /// convenience among many instead of the reason to move the fortress.</para></summary>
    public static bool IsWaystone(CycleState cycle, int x, int y, out string what)
    {
        what = "";
        if (cycle?.World == null)
        {
            return false;
        }

        if (cycle.CastleParked && cycle.CastleRepairLunations <= 0
            && cycle.CastleX == x && cycle.CastleY == y)
        {
            what = "the castle";
            return true;
        }

        // Provinces PV5 (PR83): the forward camp the font raised is a waystone while it stands.
        if (CastleReach.IsForwardCamp(cycle, x, y))
        {
            what = "the forward camp";
            return true;
        }

        if (cycle.Waypoints != null)
        {
            foreach (var w in cycle.Waypoints)
            {
                if (w != null && !w.IsSpent && w.X == x && w.Y == y)
                {
                    what = "a waystone";
                    return true;
                }
            }
        }

        if (cycle.World.StagingPoints != null)
        {
            foreach (var sp in cycle.World.StagingPoints)
            {
                // Not while the interval's door is not set (Standing Orders O1, D150).
                if (sp != null && sp.Source == "Start" && sp.X == x && sp.Y == y && !Interval.DoorShut(cycle))
                {
                    what = "the guild dock";
                    return true;
                }
            }
        }

        // The Teleport Sigil widens the network (2026-09-29): the guild's own
        // outposts and caches at T1, Allied settlements under the Gate Network.
        return TeleportSigil.IsSigilWaystone(cycle, x, y, out what);
    }

    public static bool CanTeleportTo(CycleState cycle, FieldParty party, int x, int y, out string reason)
    {
        // Teleport Sigil T2 (Recall): a party on the road may abandon the march
        // and step home to the dock. Every other refusal still applies.
        bool recallHome = party != null && party.State == FieldPartyState.Travelling
                          && TeleportSigil.RecallAnywhere(SaveManager.ActiveSave)
                          && TeleportSigil.IsDock(cycle, x, y);
        if (!recallHome && !CanOrderAtAll(cycle, party, out reason))
        {
            return false;
        }
        reason = "";
        if (FieldPostings.IsDetachment(party))
        {
            reason = "A detachment does not move. Collect it with the party, or recall it through a waystone.";
            return false;
        }
        // A party that set out from the dock and has not stepped off it yet may
        // still recall: stepping home there simply cancels the march.
        if (x == party.X && y == party.Y && !recallHome)
        {
            reason = "The party is already standing there.";
            return false;
        }
        if (!IsWaystone(cycle, x, y, out _))
        {
            reason = "There is no waystone there. The party can only step to the castle, "
                   + "a raised waystone, the dock, or the places the Teleport Sigil opens; anywhere else they walk.";
            return false;
        }
        if (cycle.CastleParked && cycle.CastleX == x && cycle.CastleY == y
            && cycle.CastleRepairLunations > 0)
        {
            reason = "The castle's waystone is busy with the resupply.";
            return false;
        }
        return true;
    }

    /// <summary>Step the party to a waystone. Instant and free: the cost was
    /// paid when the castle was marched there, or when the waypoint was raised.
    /// Charging again for using the thing you already bought is the kind of
    /// second toll that makes a mechanic feel like an obstacle.</summary>
    public static string Teleport(CycleState cycle, FieldParty party, int x, int y)
    {
        if (!CanTeleportTo(cycle, party, x, y, out _))
        {
            return null;
        }

        IsWaystone(cycle, x, y, out string what);
        int fromX = party.X, fromY = party.Y;
        party.X = x;
        party.Y = y;
        party.State = FieldPartyState.AtAnchor;
        party.TravelPhasesRemaining = 0;
        party.TravelDayAccum = 0;   // a recalled march leaves nothing half-walked
        party.DestX = -1;
        party.DestY = -1;
        party.DestinationAnchorKey = "";

        var here = ExpeditionAnchors.FindAt(cycle, x, y);
        party.AnchorKey = here != null ? here.Key : ExpeditionAnchors.StagingKeyOf(x, y);

        string line = $"{party.Name} steps through to {what} at ({x},{y}).";
        line += BankHere(cycle, party, here);
        ChronicleScheduler.RaisePartyStepped(cycle, party, fromX, fromY);   // C1: on_shard_zone
        ChronicleScheduler.RaisePartyArrived(cycle, party);                 // C1: on_fallen_seat
        GD.Print($"[FieldMarch] {line}");
        return line;
    }

    // ── Geometry ─────────────────────────────────────────────────────────

    /// <summary>The tile `steps` along the straight line from one tile toward
    /// another, in axial space. Interpolated rather than pathfound: the party
    /// walks a corridor across charted ground, and a true path would need a
    /// cost model the world map does not have.</summary>
    internal static (int x, int y) StepToward(WorldData world, int fromX, int fromY,
                                             int toX, int toY, int steps)
    {
        int total = world.HexDistance(fromX, fromY, toX, toY);
        if (total <= 0 || steps <= 0)
        {
            return (fromX, fromY);
        }
        if (steps >= total)
        {
            return (toX, toY);
        }

        // FM1 (2026-11-10): one step at a time follows the shortest way over land. The
        // straight line below stalled for good when its first tile was water, as it is for a
        // seat on a lake shore. The line stays as the fallback for a destination that cannot
        // be walked to.
        if (steps == 1 && PathStep(world, fromX, fromY, toX, toY, out int px, out int py))
        {
            return (px, py);
        }

        var (aq, ar) = HexCoord.OffsetToAxial(fromX, fromY);
        var (bq, br) = HexCoord.OffsetToAxial(toX, toY);
        float t = (float)steps / total;
        int q = Mathf.RoundToInt(Mathf.Lerp(aq, bq, t));
        int r = Mathf.RoundToInt(Mathf.Lerp(ar, br, t));
        var (col, row) = HexCoord.AxialToOffset(q, r);

        // Never stop in water or off the map: back off toward the origin until
        // the tile is one people could stand on.
        for (int back = 0; back < total && !Standable(world, col, row); back++)
        {
            float bt = (float)(steps - back - 1) / total;
            q = Mathf.RoundToInt(Mathf.Lerp(aq, bq, bt));
            r = Mathf.RoundToInt(Mathf.Lerp(ar, br, bt));
            (col, row) = HexCoord.AxialToOffset(q, r);
        }
        return Standable(world, col, row) ? (col, row) : (fromX, fromY);
    }

    private static bool Standable(WorldData world, int x, int y)
        => world.InBounds(x, y) && !world.GetTile(x, y).IsWater;

    // ── The march by terrain (FM2, ruled 2026-11-10) ─────────────
    //    Open ground and roads cost 1 day a tile. Forest, hills, swamp, marsh and snow cost 2.
    //    Mountains and volcanic ground cost 3. A river with no bridge adds 1. Crossing into a
    //    province whose court is Hostile adds 3, once, at the border. Within the castle's
    //    reach every tile costs 1.

    public const int OpenDays = 1;
    public const int RoughDays = 2;
    public const int MountainDays = 3;
    public const int RiverDays = 1;
    public const int HostileBorderDays = 3;

    /// <summary>Days to step from one tile onto the tile beside it.</summary>
    public static int StepDays(CycleState cycle, int fromX, int fromY, int toX, int toY)
        => StepDays(cycle, CastleManeuvers.Reach(cycle), fromX, fromY, toX, toY);

    private static int StepDays(CycleState cycle, System.Collections.Generic.HashSet<int> reach,
                                int fromX, int fromY, int toX, int toY)
    {
        var world = cycle.World;
        int toProvince = world.HasProvinces() ? world.ProvinceIndexAt(toX, toY) : -1;
        if (toProvince >= 0 && reach != null && reach.Contains(toProvince))
        {
            return CastleReach.RoadDaysPerTile;
        }

        var from = world.GetTile(fromX, fromY);
        var to = world.GetTile(toX, toY);
        var (fq, fr) = HexCoord.OffsetToAxial(fromX, fromY);
        var (tq, tr) = HexCoord.OffsetToAxial(toX, toY);
        int d = OverworldMovementCost.EdgeDirection(new Vector2I(fq, fr), new Vector2I(tq, tr));
        bool road = d >= 0 && (from.RoadEdges & (1 << d)) != 0;
        bool river = d >= 0 && (from.RiverEdges & (1 << d)) != 0;

        int days;
        if (road || to.Terrain == OverworldHex.TerrainType.Road)
        {
            days = OpenDays;
        }
        else
        {
            switch (to.Terrain)
            {
                case OverworldHex.TerrainType.Mountain:
                case OverworldHex.TerrainType.Volcanic:
                    days = MountainDays;
                    break;
                case OverworldHex.TerrainType.Forest:
                case OverworldHex.TerrainType.Hills:
                case OverworldHex.TerrainType.Swamp:
                case OverworldHex.TerrainType.Marsh:
                case OverworldHex.TerrainType.Snow:
                    days = RoughDays;
                    break;
                default:
                    days = OpenDays;
                    break;
            }
        }
        if (river && !road)
        {
            days += RiverDays;
        }
        if (toProvince >= 0 && toProvince != world.ProvinceIndexAt(fromX, fromY)
            && ProvinceControl.StanceAt(cycle, toX, toY, KingdomStance.Neutral) == KingdomStance.Hostile)
        {
            days += HostileBorderDays;
        }
        return days;
    }

    private static CycleState _daysCycle;
    private static int _daysToX = -1, _daysToY = -1, _daysStamp = -1;
    private static int[] _days;

    /// <summary>Days on foot from every tile to one destination, by the quickest way. Kept for
    /// the last destination asked about, and thrown away when the day or the castle changes.
    /// -1 marks a tile with no way there.</summary>
    private static int[] DayDistances(CycleState cycle, int toX, int toY)
    {
        var world = cycle.World;
        int stamp = System.HashCode.Combine(WorldClock.Now(cycle), cycle.CastleX, cycle.CastleY, cycle.CastleParked);
        if (_days != null && ReferenceEquals(_daysCycle, cycle) && _daysToX == toX && _daysToY == toY
            && _daysStamp == stamp && _days.Length == world.Width * world.Height)
        {
            return _days;
        }
        var reach = CastleManeuvers.Reach(cycle);
        var dist = new int[world.Width * world.Height];
        System.Array.Fill(dist, -1);
        var frontier = new System.Collections.Generic.PriorityQueue<(int x, int y), int>();
        dist[toY * world.Width + toX] = 0;
        frontier.Enqueue((toX, toY), 0);
        while (frontier.TryDequeue(out var cell, out int soFar))
        {
            if (soFar > dist[cell.y * world.Width + cell.x])
            {
                continue;
            }
            foreach (var (nx, ny) in HexCoord.Neighbors(cell.x, cell.y, world.Width, world.Height))
            {
                if (!Standable(world, nx, ny))
                {
                    continue;
                }
                // The march runs the other way: from the neighbour onto this tile.
                int total = soFar + StepDays(cycle, reach, nx, ny, cell.x, cell.y);
                int at = ny * world.Width + nx;
                if (dist[at] < 0 || total < dist[at])
                {
                    dist[at] = total;
                    frontier.Enqueue((nx, ny), total);
                }
            }
        }
        _daysCycle = cycle;
        _daysToX = toX;
        _daysToY = toY;
        _daysStamp = stamp;
        _days = dist;
        return dist;
    }

    /// <summary>Days on foot between two tiles by the quickest way. Where there is no way
    /// over land, the old count along the straight line.</summary>
    public static int DaysBetween(CycleState cycle, int fromX, int fromY, int toX, int toY)
    {
        var world = cycle?.World;
        if (world == null || !world.InBounds(fromX, fromY) || !world.InBounds(toX, toY))
        {
            return 0;
        }
        int days = DayDistances(cycle, toX, toY)[fromY * world.Width + fromX];
        return days >= 0 ? days : CastleReach.DaysAlong(cycle, fromX, fromY, toX, toY);
    }

    /// <summary>Days until a marching party arrives.</summary>
    public static int DaysLeft(CycleState cycle, FieldParty party)
    {
        if (cycle?.World == null || party == null || party.DestX < 0 || party.DestY < 0)
        {
            return 1;
        }
        return Mathf.Max(1, DaysBetween(cycle, party.X, party.Y, party.DestX, party.DestY) - party.TravelDayAccum);
    }

    /// <summary>The next tile on the quickest way. The party's own tile when there is none.</summary>
    private static (int x, int y) NextStep(CycleState cycle, int fromX, int fromY, int toX, int toY)
    {
        var world = cycle.World;
        if (!world.InBounds(fromX, fromY) || !world.InBounds(toX, toY))
        {
            return (fromX, fromY);
        }
        var dist = DayDistances(cycle, toX, toY);
        var reach = CastleManeuvers.Reach(cycle);
        int best = int.MaxValue, bx = fromX, by = fromY;
        foreach (var (nx, ny) in HexCoord.Neighbors(fromX, fromY, world.Width, world.Height))
        {
            int d = dist[ny * world.Width + nx];
            if (d < 0)
            {
                continue;
            }
            int total = d + StepDays(cycle, reach, fromX, fromY, nx, ny);
            if (total < best)
            {
                best = total;
                bx = nx;
                by = ny;
            }
        }
        return best != int.MaxValue ? (bx, by) : StepToward(world, fromX, fromY, toX, toY, 1);
    }

    // ── The way over land (FM1) ──────────────────────────────────

    private static WorldData _pathWorld;
    private static int _pathToX = -1, _pathToY = -1;
    private static int[] _pathDist;

    /// <summary>Steps over land from every tile to one destination, by a flood from the
    /// destination. Kept for the last destination asked about, since a march asks for the
    /// same one every step. -1 marks a tile with no way there.</summary>
    private static int[] LandDistances(WorldData world, int toX, int toY)
    {
        if (_pathDist != null && ReferenceEquals(_pathWorld, world) && _pathToX == toX && _pathToY == toY
            && _pathDist.Length == world.Width * world.Height)
        {
            return _pathDist;
        }
        var dist = new int[world.Width * world.Height];
        System.Array.Fill(dist, -1);
        var queue = new System.Collections.Generic.Queue<(int x, int y)>();
        dist[toY * world.Width + toX] = 0;
        queue.Enqueue((toX, toY));
        while (queue.Count > 0)
        {
            var (cx, cy) = queue.Dequeue();
            int next = dist[cy * world.Width + cx] + 1;
            foreach (var (nx, ny) in HexCoord.Neighbors(cx, cy, world.Width, world.Height))
            {
                int at = ny * world.Width + nx;
                if (dist[at] >= 0 || !Standable(world, nx, ny))
                {
                    continue;
                }
                dist[at] = next;
                queue.Enqueue((nx, ny));
            }
        }
        _pathWorld = world;
        _pathToX = toX;
        _pathToY = toY;
        _pathDist = dist;
        return dist;
    }

    /// <summary>The next tile on the shortest way over land. False when there is no way, or
    /// when either end is off the map.</summary>
    private static bool PathStep(WorldData world, int fromX, int fromY, int toX, int toY,
                                 out int stepX, out int stepY)
    {
        stepX = fromX;
        stepY = fromY;
        if (!world.InBounds(fromX, fromY) || !world.InBounds(toX, toY))
        {
            return false;
        }
        var dist = LandDistances(world, toX, toY);
        int best = int.MaxValue;
        foreach (var (nx, ny) in HexCoord.Neighbors(fromX, fromY, world.Width, world.Height))
        {
            int d = dist[ny * world.Width + nx];
            if (d >= 0 && d < best)
            {
                best = d;
                stepX = nx;
                stepY = ny;
            }
        }
        return best != int.MaxValue;
    }

    /// <summary>Chart a thin corridor along the leg just walked. Unseen to
    /// Charted only, never Explored: walking past a place is not working it.</summary>
    private static void ChartCorridor(WorldData world, int fromX, int fromY, int toX, int toY)
    {
        int steps = world.HexDistance(fromX, fromY, toX, toY);
        if (steps <= 0)
        {
            return;
        }

        var (aq, ar) = HexCoord.OffsetToAxial(fromX, fromY);
        var (bq, br) = HexCoord.OffsetToAxial(toX, toY);

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            int q = Mathf.RoundToInt(Mathf.Lerp(aq, bq, t));
            int r = Mathf.RoundToInt(Mathf.Lerp(ar, br, t));
            var (col, row) = HexCoord.AxialToOffset(q, r);

            foreach (var (cx, cy) in world.Disc(col, row, ChartRadius))
            {
                if (world.TryIndex(cx, cy, out int idx)
                    && world.Tiles[idx].Discovery == TileDiscovery.Unseen)
                {
                    world.Tiles[idx].Discovery = TileDiscovery.Charted;
                }
            }
        }
    }
}
