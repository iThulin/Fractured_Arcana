using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CouncilTick.cs
//
// Purpose:        The council layer's lunation tick (Court &
//                 Council phase C2) plus its mission catalog and
//                 shared queries. Runs INSIDE the world tick,
//                 BEFORE CorruptionSpread.Tick (§13 order): envoy
//                 residency must be computable from missions that
//                 were still live when the moon turned.
//
//                 C4 report change: the Herald's Report is now a
//                 persisted List<HeraldReport> on CouncilState, not
//                 a session-only static List<string>. Lines carry
//                 KingdomId (court-card echo history) and Lunation
//                 (display grouping). CouncilPanel reads Council.Reports
//                 directly and reconstructs lunation headers for display.
// Layer:          System
// Collaborators:  CouncilState.cs (holds Reports), StrategicView.cs
//                 (calls Tick before CorruptionSpread), CouncilPanel.cs
//                 (dispatch UI + report display), CompanionRoster.cs
//                 (envoy-absence enforcement), WorldData.cs (intel)
// See:            court_council_system_v1_1.docx §5, §6, §8, §13
// ============================================================

/// <summary>One dispatchable mission type. Authored in code for C2
/// (consistent with C1's courtier pools); migrates to JSON later.</summary>
public class CouncilMissionDef
{
    public string Id = "";
    public string DisplayName = "";
    public int Lunations = 1;
    public int GoldCost = 0;
    public bool RequiresContact = false;
    public bool NeedsTargetCourtier = false;
    public string Blurb = "";

    /// <summary>Minimum standing band to dispatch (Unknown = no gate).</summary>
    public CourtStandingBand MinBand = CourtStandingBand.Unknown;

    /// <summary>Embassy tier required to dispatch (0 = no gate).</summary>
    public int RequiredEmbassyTier = 0;
}

/// <summary>The Tier A mission catalog (C2).</summary>
public static class CouncilMissions
{
    public const string AttendCourt = "attend_court";
    public const string PresentGifts = "present_gifts";
    public const string GatherIntelligence = "gather_intelligence";
    public const string PetitionMinor = "petition_minor";
    public const string PetitionCharter = "petition_charter";
    public const string CourtCourtier = "court_courtier";
    public const string SpreadRumor = "spread_rumor";
    public const string BrokerCompact = "broker_compact";

    /// <summary>Charge for a mission and put the envoy on it. The caller has checked the gates
    /// and set the price and the length: the council screen charges full, a force already at the
    /// gate half, and a Courtier's rank lowers both (the envoy overloads of GoldFor and
    /// MoonsFor). A Master Courtier gives the guild its contact at the court on arrival.</summary>
    public static void Dispatch(CycleState cycle, CouncilMissionDef def, string companionId, string kingdomId,
                                string targetCourtierId, int gold, int moons)
    {
        cycle.Gold = System.Math.Max(0, cycle.Gold - gold);
        var envoy = cycle.Companions?.Find(c => c != null && c.Id == companionId);
        if (Vocations.RankIf(envoy, Vocations.Courtier) >= 3
            && cycle.Council.Courts.TryGetValue(kingdomId, out var court))
        {
            court.HasContact = true;
        }
        cycle.Council.ActiveMissions.Add(new EnvoyMission
        {
            CompanionId = companionId,
            KingdomId = kingdomId,
            MissionType = def.Id,
            LunationsRemaining = moons,
            TargetCourtierId = targetCourtierId ?? "",
            Recalled = false,
        });
        GD.Print($"[Council] {companionId} sent to {kingdomId} ({def.Id}, {moons} moon(s), {gold}g, target '{targetCourtierId}').");
    }

    public static readonly List<CouncilMissionDef> All = new()
    {
        new CouncilMissionDef
        {
            Id = AttendCourt, DisplayName = "Attend Court",
            Lunations = 1, GoldCost = 25,
            RequiresContact = false, NeedsTargetCourtier = false,
            Blurb = "Establish or maintain a presence. +1 Regard with the most receptive power at court.",
        },
        new CouncilMissionDef
        {
            Id = PresentGifts, DisplayName = "Present Gifts",
            Lunations = 1, GoldCost = 75,
            RequiresContact = true, NeedsTargetCourtier = true,
            Blurb = "A gift matched to a courtier's tastes. Well-judged: +1 or +2 Regard. Misjudged: an insult.",
        },
        new CouncilMissionDef
        {
            Id = GatherIntelligence, DisplayName = "Gather Intelligence",
            Lunations = 2, GoldCost = 40,
            RequiresContact = true, NeedsTargetCourtier = false,
            Blurb = "Chart the kingdom's ground and uncover its places, and perhaps a courtier's secret. Raises Exposure.",
        },
        new CouncilMissionDef
        {
            Id = PetitionMinor, DisplayName = "Petition (Minor)",
            Lunations = 1, GoldCost = 75,
            RequiresContact = true, NeedsTargetCourtier = true,
            MinBand = CourtStandingBand.Welcome, RequiredEmbassyTier = 1,
            Blurb = "Ask a favor of a receptive power at court. Mints one minor favor owed to the guild.",
        },
        new CouncilMissionDef
        {
            Id = PetitionCharter, DisplayName = "Petition for a Charter",
            Lunations = 1, GoldCost = 75,
            RequiresContact = true, NeedsTargetCourtier = true,
            MinBand = CourtStandingBand.Welcome, RequiredEmbassyTier = 1,
            Blurb = $"Ask the Chancellor for a Political favor instead of safe passage. Spend it for +{FavorDeeds.CharterGain} influence "
                  + "in the province your party stands in, or to stop the worst news of you on its way to this court.",
        },
        new CouncilMissionDef
        {
            Id = CourtCourtier, DisplayName = "Court a Courtier",
            Lunations = 2, GoldCost = 100,
            RequiresContact = true, NeedsTargetCourtier = true,
            MinBand = CourtStandingBand.Welcome, RequiredEmbassyTier = 1,
            Blurb = "Cultivate a receptive power into a sworn Patron whose name lends weight at the negotiating table in this kingdom's territory. Requires deep personal regard (+2).",
        },
        new CouncilMissionDef
        {
            Id = SpreadRumor, DisplayName = "Spread Rumor / Discredit",
            Lunations = 2, GoldCost = 60,
            RequiresContact = true, NeedsTargetCourtier = true,
            MinBand = CourtStandingBand.Welcome, RequiredEmbassyTier = 0,
            Blurb = "Undermine a courtier you cannot win over: on success their Influence at court falls by 1. Clumsy work rebounds and lifts them instead. Raises Exposure sharply.",
        },
        new CouncilMissionDef
        {
            Id = BrokerCompact, DisplayName = "Broker the Compact",
            Lunations = Statecraft.CompactLunations, GoldCost = Statecraft.CompactGold,
            RequiresContact = true, NeedsTargetCourtier = false,
            MinBand = CourtStandingBand.Trusted, RequiredEmbassyTier = 3,
            Blurb = "Bind a Trusted court to the guild by treaty, for the rest of the timeline. An archmage's Seat is United by it, if the kingdom's corruption has not gone too deep. Under the Embassy's Concordat, the court's soldiers answer your Hold the Line postings.",
        },
    };

    /// <summary>A mission-specific refusal the def's fields cannot express, or
    /// null. Read by every dispatch surface (council screen, field postings).</summary>
    public static string ExtraRefusal(CycleState cycle, CourtState court, string missionId)
        => missionId == BrokerCompact ? Statecraft.CannotBrokerReason(cycle, court) : null;

    /// <summary>Gold a mission costs now: half under Tainted Gifts (a blighted
    /// Embassy, design §21). Every dispatch surface prices through here.</summary>
    public static int GoldFor(GuildSaveData save, CouncilMissionDef def)
        => def == null ? 0
           : BlightedForms.Active(save, BlightedForms.Embassy)
               ? BlightedForms.Percent(def.GoldCost, BlightedForms.TaintedGiftsPercent)
               : def.GoldCost;

    /// <summary>The same with <paramref name="envoy"/> going: a Courtier goes for a third of the
    /// gold (2026-09-25).</summary>
    public static int GoldFor(GuildSaveData save, CouncilMissionDef def, Companion envoy)
        => Vocations.RankIf(envoy, Vocations.Courtier) >= 1
            ? GoldFor(save, def) / Vocations.CourtierGoldDivisor
            : GoldFor(save, def);

    /// <summary>Moons a mission takes with <paramref name="envoy"/> going: one less for a
    /// Journeyman Courtier, never under one.</summary>
    public static int MoonsFor(CouncilMissionDef def, Companion envoy)
        => Vocations.RankIf(envoy, Vocations.Courtier) >= 2 ? System.Math.Max(1, def.Lunations - 1) : def.Lunations;

    /// <summary>True for the missions that ask a courtier for a favor.</summary>
    public static bool IsPetition(string missionId) => missionId == PetitionMinor || missionId == PetitionCharter;

    /// <summary>The courtiers a targeted mission may name. Read by both dispatch surfaces and again
    /// when the envoy leaves.</summary>
    public static List<CourtierState> ValidTargets(CourtState court, string missionId)
    {
        if (IsPetition(missionId))
        {
            return CouncilLedger.PetitionTargets(court, missionId == PetitionCharter);
        }
        if (missionId == CourtCourtier)
        {
            return court.Courtiers.FindAll(c => c.Regard >= 2 && !court.IsPatron(c.Id));
        }
        return court.Courtiers;
    }

    public static CouncilMissionDef Get(string id)
    {
        foreach (var m in All)
        {
            if (m.Id == id)
            {
                return m;
            }
        }
        return null;
    }
}

/// <summary>Shared read-only queries against the council layer. Envoy
/// status is DERIVED from ActiveMissions, never stored on Companion
/// (single-source rule, same as corruption in CampaignState).</summary>
public static class CouncilQueries
{
    public static bool IsOnMission(string companionId)
    {
        var council = SaveManager.ActiveSave?.Cycle?.Council;
        if (council == null || string.IsNullOrEmpty(companionId))
        {
            return false;
        }
        foreach (var m in council.ActiveMissions)
        {
            if (m.CompanionId == companionId)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>True if the companion is held captive after Imprisonment (§8).
    /// Derived from CouncilState.Imprisoned, never a flag on Companion.</summary>
    public static bool IsImprisoned(string companionId)
    {
        var council = SaveManager.ActiveSave?.Cycle?.Council;
        if (council == null || string.IsNullOrEmpty(companionId))
        {
            return false;
        }
        foreach (var e in council.Imprisoned)
        {
            if (e.CompanionId == companionId)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The active mission at a court, or null.</summary>
    public static EnvoyMission MissionAt(string kingdomId)
    {
        var council = SaveManager.ActiveSave?.Cycle?.Council;
        if (council == null)
        {
            return null;
        }
        foreach (var m in council.ActiveMissions)
        {
            if (m.KingdomId == kingdomId)
            {
                return m;
            }
        }
        return null;
    }

    /// <summary>Embassy tier from the campus (0 if the building doesn't
    /// exist in the save, since the template may not be authored yet).</summary>
    public static int EmbassyTier(GuildSaveData save) => CampusBuildings.WorkingTier(save, "embassy");

    // ── Standing unification (v1.2 ruling): court standing is the SINGLE
    // source of truth for how a kingdom regards the guild. Stance is a
    // derived read; nothing stores it. ─────────────────────────────────────

    /// <summary>Derived kingdom stance from the court's standing band.
    /// Kingdoms without a court (the convergence) read Hostile.</summary>
    public static KingdomStance StanceFor(CycleState cycle, string kingdomId)
    {
        if (cycle?.Council == null ||
            !cycle.Council.Courts.TryGetValue(kingdomId, out var court))
        {
            return KingdomStance.Hostile; // the convergence, or no court
        }
        return court.Band() switch
        {
            CourtStandingBand.Hostile => KingdomStance.Hostile,
            CourtStandingBand.Welcome => KingdomStance.Friendly,
            CourtStandingBand.Favored => KingdomStance.Friendly,
            CourtStandingBand.Trusted => KingdomStance.Allied,
            _ => KingdomStance.Neutral, // Unknown, Received
        };
    }

    /// <summary>Derived reputation integer for the negotiation system's
    /// starting-tension formula, for KINGDOM-aligned NPCs. Matches the
    /// scale NegotiationState.Initialize expects (>=2 Allied ... <=-2
    /// Hostile). Non-kingdom factions keep FactionReputation.</summary>
    public static int NegotiationReputationFor(CycleState cycle, string kingdomId)
    {
        return StanceFor(cycle, kingdomId) switch
        {
            KingdomStance.Allied => 2,
            KingdomStance.Friendly => 1,
            KingdomStance.Hostile => -2,
            KingdomStance.Unfriendly => -1, // unreachable in v1; future granularity
            _ => 0,
        };
    }

    /// <summary>Concurrent envoy cap: 1 with no Embassy, +1 per tier (§2b).</summary>
    public static int EnvoyCap(GuildSaveData save) => 1 + EmbassyTier(save);

    /// <summary>Total Patron slots across ALL courts (§2b): none without an
    /// Embassy, then one per tier (ruled 2026-09-29: Embassy III holds 3), and
    /// one more under Patronage.</summary>
    public static int PatronSlots(GuildSaveData save)
    {
        int tier = EmbassyTier(save);
        if (tier <= 0)
        {
            return 0;
        }
        return System.Math.Min(tier, 3) + (Statecraft.PatronageActive(save) ? Statecraft.PatronageExtraSlots : 0);
    }

    /// <summary>Patron seats at one court: one, or two under Patronage.</summary>
    public static int PatronSeatsPerCourt(GuildSaveData save)
        => Statecraft.PatronageActive(save) ? Statecraft.PatronSeatsPatronage : Statecraft.PatronSeatsBase;

    /// <summary>Patrons currently sworn across all courts (scalar per court).</summary>
    public static int PatronsUsed(CycleState cycle)
    {
        if (cycle?.Council == null)
        {
            return 0;
        }
        int used = 0;
        foreach (var c in cycle.Council.Courts.Values)
        {
            used += c?.PatronCount ?? 0;
        }
        return used;
    }
}

/// <summary>The per-lunation council resolution. The Herald's Report is now
/// persisted on CouncilState.Reports (cycle tier); this class no longer owns
/// report state, only writes to it.</summary>
public static class CouncilTick
{
    private const int MaxReportLines = 60;

    // Exposure thresholds + consequences (§8). Edge-triggered on upward
    // crossing; exposure is NOT reset on fire (v1.2 latch ruling, because reset
    // semantics capped reachable exposure at 6, making Expulsion/Imprisonment
    // impossible; doc erratum).
    private const int ScandalThreshold = 4;
    private const int ExpulsionThreshold = 7;
    private const int ImprisonmentThreshold = 10;
    private const int ScandalStandingPenalty = 4;
    private const int ExpulsionFreezeLunations = 2;

    /// <summary>Run one lunation of council resolution. Call from the
    /// lunation-boundary branch in StrategicView.Deploy, BEFORE
    /// CorruptionSpread.Tick.</summary>
    public static void Tick(CycleState cycle)
    {
        if (cycle?.Council == null)
        {
            return;
        }
        var council = cycle.Council;
        int lun = cycle.Calendar.CurrentLunation;
        var reports = new List<HeraldReport>();

        // Snapshot per-court exposure BEFORE mission resolution (step 4) mutates
        // it, so step 5 can detect UPWARD threshold crossings (edge-triggered):
        // a consequence fires when exposure moves from below a line to at/above
        // it this tick. No persisted "already fired" field is needed, because the
        // exposure value itself is the memory. Re-firing a tier requires the
        // court to decay below the line and then be pushed back across it.
        var exposureBefore = new Dictionary<string, int>();
        foreach (var court in council.Courts.Values)
        {
            exposureBefore[court.KingdomId] = court.Exposure;
        }

        // Which courts ran an intrigue-class mission this lunation. Those courts
        // skip idle exposure decay (§13 step 5), or the Exposure a mission raises
        // would be shed the same tick and never cross a threshold. Both Gather
        // Intelligence and Spread Rumor / Discredit raise Exposure, so both shield
        // their court from decay this tick.
        var intelCourts = new HashSet<string>();
        foreach (var m in council.ActiveMissions)
        {
            if (!m.Recalled &&
                (m.MissionType == CouncilMissions.GatherIntelligence ||
                 m.MissionType == CouncilMissions.SpreadRumor))
            {
                intelCourts.Add(m.KingdomId);
            }
        }

        // ── Step 1: land echoes whose lunation has come (§13) ────────────
        // Echoes carry per-court attribution: each landed / dissipated /
        // buried line is tagged with its target kingdom (echo.KingdomId) so
        // court-card echo history can filter on it. LandEchoes appends
        // HeraldReports directly, with no guild-wide bridge.
        CouncilEcho.LandEchoes(cycle, reports);

        // ── Step 2: obligation decay on overdue favors the guild owes ────
        CouncilLedger.TickObligationDecay(cycle, reports);
        // Promises whose moon has come are kept or broken (negotiation_promises_v1).
        CouncilLedger.TickPromises(cycle, reports);

        // ── Step 4: resolve / advance missions ───────────────────────────
        // Iterate a copy: resolution removes entries. Record which envoy resolved
        // at each court this tick (transient, rebuilt each tick like exposureBefore)
        // so step-5 consequences can name/seize the caught envoy. The mission is
        // removed here, BEFORE step 5, so MissionAt can no longer find them.
        var resolverThisTick = new Dictionary<string, string>();
        foreach (var mission in council.ActiveMissions.ToList())
        {
            mission.LunationsRemaining -= 1;
            if (mission.LunationsRemaining > 0)
            {
                continue;
            }

            council.ActiveMissions.Remove(mission);
            resolverThisTick[mission.KingdomId] = mission.CompanionId;
            ResolveMission(cycle, mission, reports);
            // Tainted Gifts (blighted Embassy, §21): the mark must survive this
            // moon's decay, or it would cancel out.
            if (!mission.Recalled && BlightedForms.Active(SaveManager.ActiveSave, BlightedForms.Embassy))
                intelCourts.Add(mission.KingdomId);
        }

        // ── Step 4b (espionage): informant passive yields + Access ripen ──
        ShadowTick.ResolveYields(cycle, reports);

        // ── Step 4c (espionage): Concord contract completions. After yields so a
        // just-planted asset does not also act this tick. dealt shields Marked
        // from idle decay in step 6b.
        bool shadowDealt = ShadowTick.ResolveContracts(cycle, reports);

        // ── Step 5a (espionage): counter-intelligence burns. Runs BEFORE the
        // exposure loop so a court-embedded burn's Exposure spike is present
        // for the edge-check below, and adds the burned court to intelCourts so
        // the spike is not decayed away the same tick (§2e / §5).
        ShadowTick.ResolveCounterIntel(cycle, reports, intelCourts);

        // Loose Lips (blighted Courier Station, design §21): the couriers talk.
        // Each moon the court that trusts the guild least hears too much.
        CourtState leastTrusting = null;
        if (BlightedForms.Active(SaveManager.ActiveSave, BlightedForms.Courier))
        {
            foreach (var c in council.Courts.Values)
            {
                if (c == null || !c.HasContact)
                {
                    continue;
                }
                if (leastTrusting == null || c.StandingScore() < leastTrusting.StandingScore()
                    || (c.StandingScore() == leastTrusting.StandingScore()
                        && string.CompareOrdinal(c.KingdomId, leastTrusting.KingdomId) < 0))
                {
                    leastTrusting = c;
                }
            }
        }

        if (leastTrusting != null)
            intelCourts.Add(leastTrusting.KingdomId);   // Loose Lips: no decay there this moon

        // ── Step 5: exposure decay, freeze decrement, threshold consequences ─
        foreach (var court in council.Courts.Values)
        {
            if (court.MissionFreezeLunations > 0)
            {
                court.MissionFreezeLunations -= 1;
            }
            if (court.Exposure > 0 && !intelCourts.Contains(court.KingdomId))
            {
                court.Exposure -= 1;
            }
            if (court == leastTrusting)
            {
                court.Exposure = Mathf.Clamp(court.Exposure + 1, 0, 10);
                Emit(reports, lun, court.KingdomId,
                    $"Loose lips: the guild's couriers talk, and {CourtDisplayName(cycle, court.KingdomId)} grows warier (exposure {court.Exposure}).");
            }

            int before = exposureBefore.TryGetValue(court.KingdomId, out var b) ? b : 0;
            CheckExposureThresholds(cycle, court, before, court.Exposure, lun, reports, resolverThisTick);
        }

        // ── Step 6b (espionage): Marked decay + threshold status ─────────
        ShadowTick.ResolveMarked(cycle, reports, shadowDealt);

        // ── Step 8: append to the persisted report and trim ──────────────
        if (reports.Count > 0)
        {
            foreach (var r in reports)
            {
                council.Reports.Add(r);
                GD.Print($"[Herald] L{r.Lunation} {r.Text}");
            }
            while (council.Reports.Count > MaxReportLines)
            {
                council.Reports.RemoveAt(0);
            }
            SaveManager.MarkDirty();
        }
    }

    // ── Mission resolution ────────────────────────────────────────────────

    private static void ResolveMission(CycleState cycle, EnvoyMission mission,
                                       List<HeraldReport> reports)
    {
        var council = cycle.Council;
        int lun = cycle.Calendar.CurrentLunation;
        if (!council.Courts.TryGetValue(mission.KingdomId, out var court))
        {
            return; // court vanished (should be impossible); mission simply ends
        }

        var envoy = cycle.Companions.Find(c => c.Id == mission.CompanionId);
        string envoyName = envoy?.Name ?? mission.CompanionId;
        string courtName = CourtDisplayName(cycle, mission.KingdomId);

        if (mission.Recalled)
        {
            Emit(reports, lun, mission.KingdomId,
                $"{envoyName} returns early from {courtName}. Nothing was gained.");
            return;
        }

        switch (mission.MissionType)
        {
            case CouncilMissions.AttendCourt:
                ResolveAttendCourt(court, lun, envoy, envoyName, courtName, reports);
                break;
            case CouncilMissions.PresentGifts:
                ResolvePresentGifts(court, lun, mission, envoy, envoyName, courtName, reports);
                break;
            case CouncilMissions.GatherIntelligence:
                ResolveGatherIntelligence(cycle, court, lun, envoy, envoyName, courtName, reports);
                break;
            case CouncilMissions.PetitionMinor:
            case CouncilMissions.PetitionCharter:
                ResolvePetition(cycle, court, lun, mission, envoyName, courtName, reports);
                break;
            case CouncilMissions.CourtCourtier:
                ResolveCourtship(cycle, court, lun, mission, envoyName, courtName, reports);
                break;
            case CouncilMissions.SpreadRumor:
                ResolveSpreadRumor(court, lun, mission, envoy, envoyName, courtName, reports);
                break;
            case CouncilMissions.BrokerCompact:
                ResolveCompact(cycle, court, lun, envoyName, courtName, reports);
                break;
        }

        // Tainted Gifts (blighted Embassy, design §21): cheap missions leave a mark.
        if (BlightedForms.Active(SaveManager.ActiveSave, BlightedForms.Embassy))
        {
            court.Exposure = Mathf.Clamp(court.Exposure + 1, 0, 10);
            Emit(reports, lun, court.KingdomId,
                $"Tainted gifts: {envoyName}'s work leaves a mark at {courtName} (exposure {court.Exposure}).");
        }

        SaveManager.MarkDirty();
    }

    private static void ResolveAttendCourt(CourtState court, int lun, Companion envoy,
                                           string envoyName, string courtName,
                                           List<HeraldReport> reports)
    {
        bool firstContact = !court.HasContact;
        court.HasContact = true;

        // Highest-Influence receptive courtier (Regard > -3) who can still be
        // won further (Regard < +3); ties broken by higher Regard, then list
        // order. A courtier already at +3 is passed over, so the moon is never
        // spent on someone it cannot move.
        CourtierState target = null;
        bool anyReceptive = false;
        foreach (var c in court.Courtiers)
        {
            if (c.Regard <= -3)
            {
                continue;
            }
            anyReceptive = true;
            if (c.Regard >= 3)
            {
                continue;
            }
            if (target == null ||
                c.Influence > target.Influence ||
                (c.Influence == target.Influence && c.Regard > target.Regard))
            {
                target = c;
            }
        }
        if (target == null)
        {
            Emit(reports, lun, court.KingdomId, anyReceptive
                ? $"{envoyName} attended {courtName}. Everyone there who will hear the guild " +
                  $"already holds it at Regard +3, so nothing changed."
                : $"{envoyName} attended {courtName}, but found no willing ear.");
            return;
        }

        // Seal of Introduction (item batch v1): a first reception counts double.
        bool hasSeal = firstContact && EnvoyWears(envoy, CourtItemIntroduction);
        target.Regard = Mathf.Clamp(target.Regard + (hasSeal ? 2 : 1), -3, 3);
        string opener = firstContact
            ? $"{envoyName} has been received at {courtName} for the first time."
            : $"{envoyName} attended {courtName}.";
        if (hasSeal)
        {
            opener += " The Seal of Introduction was honoured.";
        }
        Emit(reports, lun, court.KingdomId,
            $"{opener} {FirstName(target.DisplayName)} the {OfficeDisplay(target.Office)} " +
            $"warms to the guild (Regard {Signed(target.Regard)}). " +
            $"Standing: {court.Band()}.");
    }

    private static void ResolvePresentGifts(CourtState court, int lun, EnvoyMission mission,
        Companion envoy, string envoyName, string courtName, List<HeraldReport> reports)
    {
        var target = court.GetCourtier(mission.TargetCourtierId);
        if (target == null)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s gift found no recipient at {courtName}.");
            return;
        }
        court.HasContact = true;

        // Match-quality roll, shifted by the K5 fitness vector (standing +
        // arc + trait-vs-archetype + school-vs-archmage).
        int roll = (int)(GD.Randi() % 100) + 15 * FitnessMod(envoy, court, target);
        int delta;
        string verdict;
        if (roll < 20)
        {
            delta = -1;
            verdict = "the gift missed its mark, and an insult was taken";
        }
        else if (roll < 70)
        {
            delta = 1;
            verdict = "the gift was well received";
        }
        else
        {
            delta = 2;
            verdict = "the gift was perfectly judged";
        }

        target.Regard = Mathf.Clamp(target.Regard + delta, -3, 3);
        Emit(reports, lun, court.KingdomId,
            $"{envoyName} presented gifts to {FirstName(target.DisplayName)} " +
            $"the {OfficeDisplay(target.Office)} at {courtName}: {verdict} " +
            $"(Regard {Signed(target.Regard)}). Standing: {court.Band()}.");
    }

    private static void ResolveGatherIntelligence(CycleState cycle, CourtState court, int lun,
        Companion envoy, string envoyName, string courtName, List<HeraldReport> reports)
    {
        court.HasContact = true;
        var world = cycle.World;

        // Reveal up to 2 undiscovered POIs in the kingdom and chart the
        // ground around them (Unseen -> Charted; never downgrades Explored).
        int revealed = 0, charted = 0;
        foreach (var poi in world.Pois)
        {
            if (revealed >= 2)
            {
                break;
            }
            if (poi.KingdomId != court.KingdomId || poi.Discovered)
            {
                continue;
            }
            poi.Discovered = true;
            revealed++;

            for (int dy = -3; dy <= 3; dy++)
            {
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = poi.X + dx, y = poi.Y + dy;
                    if (!world.InBounds(x, y))
                    {
                        continue;
                    }
                    int idx = y * world.Width + x;
                    if (world.Tiles[idx].Discovery == TileDiscovery.Unseen)
                    {
                        world.Tiles[idx].Discovery = TileDiscovery.Charted;
                        charted++;
                    }
                }
            }
        }

        // Secret discovery roll (the mission's second lunation of work).
        // K5: no specific counterpart, so the archetype term sits this one out.
        CourtierState secretHolder = null;
        int roll = (int)(GD.Randi() % 100) + 15 * FitnessMod(envoy, court);
        bool secretFound = roll >= 25; // 75% base
        if (secretFound)
        {
            foreach (var c in court.Courtiers)
            {
                if (!c.SecretKnown)
                {
                    secretHolder = c;
                    c.SecretKnown = true;
                    break;
                }
            }
        }

        // Exposure: +1 on a clean job, +2 when the digging got noticed (§13).
        court.Exposure = Mathf.Clamp(court.Exposure + (secretFound ? 1 : 2), 0, 10);

        string intel = revealed > 0
            ? $"charted {charted} tiles and located {revealed} site(s)"
            : "found little ground left to chart";
        string secret = secretHolder != null
            ? $" A secret of {FirstName(secretHolder.DisplayName)} the {OfficeDisplay(secretHolder.Office)} is now known to the guild."
            : (secretFound ? "" : " The court's secrets stayed buried, and questions were asked.");
        Emit(reports, lun, court.KingdomId,
            $"{envoyName} worked the shadows of {courtName}: {intel}.{secret} " +
            $"(Exposure {court.Exposure}/10.)");
    }

    private static void ResolveSpreadRumor(CourtState court, int lun, EnvoyMission mission,
        Companion envoy, string envoyName, string courtName, List<HeraldReport> reports)
    {
        court.HasContact = true;

        // Resolution-time backstop for the Welcome gate. Standing may have
        // slipped since dispatch, and not every dispatch path is UI-gated.
        if (court.Band() < CourtStandingBand.Welcome)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s whispers at {courtName} found no purchase. The guild's " +
                $"standing does not yet move the court's talk.");
            return;
        }

        var target = court.GetCourtier(mission.TargetCourtierId);
        if (target == null)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s rumor at {courtName} had no subject left to name.");
            return;
        }

        // Intrigue roll (~60% base, better with a capable envoy). Success discredits
        // the target: Influence -1 (weight at court, floor 1). Failure rebounds +1
        // (ceiling 3) as the smear is traced back, matching the doc's "Influence +/-1".
        // Exposure rises +2 on a clean job, +3 when fingers point at the guild.
        // K5: full vector, because the smear's target IS the counterpart being read.
        int roll = (int)(GD.Randi() % 100) + 15 * FitnessMod(envoy, court, target);
        bool success = roll >= 40;

        int delta = success ? -1 : +1;
        target.Influence = Mathf.Clamp(target.Influence + delta, 1, 3);
        court.Exposure = Mathf.Clamp(court.Exposure + (success ? 2 : 3), 0, 10);

        string verdict = success
            ? $"the whispers took root, and {FirstName(target.DisplayName)} the " +
              $"{OfficeDisplay(target.Office)} loses weight at court (Influence {target.Influence})"
            : $"the smear was traced to the guild and rebounded, so {FirstName(target.DisplayName)} " +
              $"the {OfficeDisplay(target.Office)} stands the stronger for it (Influence {target.Influence})";
        Emit(reports, lun, court.KingdomId,
            $"{envoyName} moved to discredit a power at {courtName}: {verdict}. " +
            $"(Exposure {court.Exposure}/10.)");
    }

    private static void ResolvePetition(CycleState cycle, CourtState court, int lun,
        EnvoyMission mission, string envoyName, string courtName, List<HeraldReport> reports)
    {
        court.HasContact = true;

        // Resolution-time backstop for the Welcome gate. It covers standing
        // dropping mid-mission and any un-gated dispatch path.
        if (court.Band() < CourtStandingBand.Welcome)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s petition at {courtName} was heard politely and " +
                $"declined. The guild's standing does not yet command favors.");
            return;
        }

        bool charter = mission.MissionType == CouncilMissions.PetitionCharter;
        var target = court.GetCourtier(mission.TargetCourtierId);
        if (!CouncilLedger.PetitionTargets(court, charter).Contains(target))
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s petition at {courtName} found no willing patron.");
            return;
        }

        var favor = CouncilLedger.MintPetitionFavor(cycle, court, target,
            $"Petitioned of {target.DisplayName} the {OfficeDisplay(target.Office)} at {courtName}", charter);
        Emit(reports, lun, court.KingdomId,
            $"{envoyName} secured a favor at {courtName}: {favor.Type} (minor), " +
            $"owed by {FirstName(target.DisplayName)} the {OfficeDisplay(target.Office)}.");
    }

    /// <summary>Court a Courtier (C5, automated portion). Cultivates a courtier
    /// of sufficient personal regard into the court's sworn Patron, setting
    /// CourtState.PatronCourtierIds (read by NegotiationManager to grant a
    /// Connections token in this kingdom's negotiations). Gated by a Regard
    /// floor (+2), the court's Patron seats (two under Patronage), and the guild's global
    /// Patron slots (Embassy-derived, §2b). All refusals are no-ops with an
    /// attributed line, consistent with C3 call-in refusal semantics.</summary>
    private static void ResolveCourtship(CycleState cycle, CourtState court, int lun,
        EnvoyMission mission, string envoyName, string courtName, List<HeraldReport> reports)
    {
        court.HasContact = true;

        var target = court.GetCourtier(mission.TargetCourtierId);
        if (target == null)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName}'s courtship at {courtName} found no one to court.");
            return;
        }

        // Already sworn here, so there is nothing to win twice.
        if (court.IsPatron(target.Id))
        {
            Emit(reports, lun, court.KingdomId,
                $"{FirstName(target.DisplayName)} the {OfficeDisplay(target.Office)} is already " +
                $"sworn to the guild at {courtName}.");
            return;
        }

        // The court's Patron seats (one, two under Patronage) are all held.
        int seats = CouncilQueries.PatronSeatsPerCourt(SaveManager.ActiveSave);
        if (court.PatronCount >= seats)
        {
            var held = court.GetCourtier(court.PatronCourtierIds[0]);
            string heldName = held != null
                ? $"{FirstName(held.DisplayName)} the {OfficeDisplay(held.Office)}"
                : "another";
            Emit(reports, lun, court.KingdomId,
                seats <= 1
                    ? $"{envoyName} courted at {courtName}, but the guild's patron there is already " +
                      $"{heldName}. A court answers to one sworn friend of the guild (Patronage allows two)."
                    : $"{envoyName} courted at {courtName}, but both of the court's patron seats are held.");
            return;
        }

        // Relationship floor: the oath is sworn from deep regard, not bought cold.
        const int PatronRegardFloor = 2;
        if (target.Regard < PatronRegardFloor)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName} courted {FirstName(target.DisplayName)} the {OfficeDisplay(target.Office)} " +
                $"at {courtName}, but regard is not yet deep enough for an oath " +
                $"(Regard {Signed(target.Regard)}; needs {Signed(PatronRegardFloor)}).");
            return;
        }

        // Global Patron slots (§2b, Embassy-gated, +1 under Patronage).
        int slots = CouncilQueries.PatronSlots(SaveManager.ActiveSave);
        int used = CouncilQueries.PatronsUsed(cycle);
        if (used >= slots)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName} won the friendship of {FirstName(target.DisplayName)} the " +
                $"{OfficeDisplay(target.Office)} at {courtName}, but the guild has no Patron seat " +
                $"to offer ({used}/{slots} sworn). Expand the Embassy to take on another.");
            return;
        }

        // Swear the oath; the courtship deepens the bond to its peak.
        court.AddPatron(target.Id);
        target.Regard = Mathf.Clamp(target.Regard + 1, -3, 3);
        Emit(reports, lun, court.KingdomId,
            $"{FirstName(target.DisplayName)} the {OfficeDisplay(target.Office)} is now sworn Patron " +
            $"of the guild at {courtName} (Regard {Signed(target.Regard)}). Their name will lend " +
            $"weight at the table in {courtName}'s territory.");
    }

    /// <summary>Broker the Compact (automated, §17 of the building design; the
    /// interactive climax is later). The treaty is signed if the court still
    /// stands Trusted; an archmage's Seat is United by it when the kingdom's
    /// corruption is within the archmage's Unite limit. A regent court signs
    /// the treaty but has no Seat to unite.</summary>
    private static void ResolveCompact(CycleState cycle, CourtState court, int lun,
        string envoyName, string courtName, List<HeraldReport> reports)
    {
        court.HasContact = true;
        if (court.CompactBrokered)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName} found the Compact with {courtName} already sealed.");
            return;
        }
        if (court.Band() < CourtStandingBand.Trusted)
        {
            Emit(reports, lun, court.KingdomId,
                $"{envoyName} came home from {courtName} without a treaty: the court's trust " +
                $"slipped while the terms were argued (now {court.Band()}). Win it back and try again.");
            return;
        }

        court.CompactBrokered = true;
        Emit(reports, lun, court.KingdomId,
            $"{envoyName} sealed the Compact with {courtName}. The court is bound to the guild " +
            $"by treaty for the rest of this timeline.");

        var campaign = cycle.Campaign;
        string amId = Statecraft.SeatArchmageId(cycle, court);
        if (campaign == null || string.IsNullOrEmpty(amId))
        {
            return;
        }
        var def = ArchmageRegistry.Get(amId);
        var disp = campaign.GetDisposition(amId);
        if (disp == ArchmageDisposition.Allied || disp == ArchmageDisposition.Coerced
            || disp == ArchmageDisposition.Overthrown || disp == ArchmageDisposition.Corrupted)
        {
            return;   // the Seat is already resolved; the treaty stands on its own
        }
        string region = campaign.GetRegionForArchmage(amId);
        int corruption = campaign.GetCorruption(region);
        int limit = def?.MaxCorruptionForUnite ?? 1;
        if (corruption > limit)
        {
            Emit(reports, lun, court.KingdomId,
                $"{def?.DisplayName ?? "The archmage"} will not stand with the guild: the land is " +
                $"too far gone (corruption {corruption}, the Seat unites at {limit} or less). " +
                $"The treaty holds all the same.");
            return;
        }
        campaign.SetDisposition(amId, ArchmageDisposition.Allied);
        Emit(reports, lun, court.KingdomId,
            $"{def?.DisplayName ?? "The archmage"} stands with the guild. The Seat of {courtName} is United.");
        foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageUnited, region, amId))
        {
            Emit(reports, lun, court.KingdomId, qt.Text);
        }
        string adept = RecruitmentSources.OnArchmageUnited(amId);
        if (adept != null)
        {
            Emit(reports, lun, court.KingdomId, adept);
        }
    }

    // ── Exposure thresholds (§8) ──────────────────────────────────────────

    /// <summary>Fire every exposure threshold the court crossed upward this
    /// tick (Scandal, Expulsion; Imprisonment deferred), ascending. Downward
    /// or flat movement fires nothing.</summary>
    private static void CheckExposureThresholds(CycleState cycle, CourtState court,
        int before, int after, int lun, List<HeraldReport> reports,
        Dictionary<string, string> resolvers)
    {
        if (after <= before)
        {
            return;
        }
        // The envoy who resolved a mission here this tick is the one caught. Null if
        // the crossing came from some non-mission source (none exist today).
        string caughtId = resolvers.TryGetValue(court.KingdomId, out var cid) ? cid : null;
        if (Crossed(before, after, ScandalThreshold))
        {
            FireScandal(cycle, court, lun, caughtId, reports);
        }
        if (Crossed(before, after, ExpulsionThreshold))
        {
            FireExpulsion(cycle, court, lun, caughtId, reports);
        }
        if (Crossed(before, after, ImprisonmentThreshold))
        {
            FireImprisonment(cycle, court, lun, caughtId, reports);
        }
    }

    /// <summary>Raise a court's exposure outside the moon's tick (a traced forgery, a secret
    /// sold), with the same consequences at the same lines. The tick measures from where a moon
    /// begins, so a rise between ticks has to be judged when it happens.</summary>
    public static void RaiseExposure(CycleState cycle, CourtState court, int amount,
        List<HeraldReport> reports)
    {
        int before = court.Exposure;
        court.Exposure = Mathf.Clamp(before + amount, 0, 10);
        CheckExposureThresholds(cycle, court, before, court.Exposure, cycle.Calendar.CurrentLunation,
            reports, new Dictionary<string, string>());
        SaveManager.MarkDirty();
    }

    /// <summary>True if exposure moved from strictly below a threshold to at or
    /// above it this tick.</summary>
    private static bool Crossed(int before, int after, int threshold)
        => before < threshold && after >= threshold;

    /// <summary>Scandal (§8): a lasting standing penalty and a report naming both
    /// who caught the scent and the envoy who slinks home in disgrace. The
    /// mission has already resolved (envoy returns to the pool); Scandal does not
    /// hold them; only Imprisonment does.</summary>
    private static void FireScandal(CycleState cycle, CourtState court, int lun,
        string caughtId, List<HeraldReport> reports)
    {
        court.StandingPenalty += ScandalStandingPenalty;

        string envoyClause = "";
        if (!string.IsNullOrEmpty(caughtId))
        {
            var envoy = cycle.Companions.Find(c => c.Id == caughtId);
            envoyClause = $" {envoy?.Name ?? caughtId} slinks home in disgrace.";
        }

        var catcher = ScentCatcher(court);
        string catcherClause = catcher != null
            ? $"{catcher.DisplayName} the {OfficeDisplay(catcher.Office)} caught the scent"
            : "the court caught the scent";

        Emit(reports, lun, court.KingdomId,
            $"SCANDAL at {CourtDisplayName(cycle, court.KingdomId)}: {catcherClause}. " +
            $"The guild's standing suffers (-{ScandalStandingPenalty}).{envoyClause} " +
            $"Standing: {court.Band()}.");
    }

    /// <summary>Expulsion (§8): the court casts the guild out, with missions frozen
    /// and standing capped at Received (via CourtState.Band) for the freeze. Names
    /// the envoy expelled alongside the guild.</summary>
    private static void FireExpulsion(CycleState cycle, CourtState court, int lun,
        string caughtId, List<HeraldReport> reports)
    {
        court.MissionFreezeLunations = ExpulsionFreezeLunations;

        string envoyClause = "";
        if (!string.IsNullOrEmpty(caughtId))
        {
            var envoy = cycle.Companions.Find(c => c.Id == caughtId);
            envoyClause = $" {envoy?.Name ?? caughtId} is marched to the border.";
        }

        Emit(reports, lun, court.KingdomId,
            $"EXPULSION from {CourtDisplayName(cycle, court.KingdomId)}: the guild is cast out.{envoyClause} " +
            $"No envoys may be sent for {ExpulsionFreezeLunations} moons, and standing is " +
            $"capped at Received until the doors reopen.");
    }

    /// <summary>Imprisonment (§8): the caught envoy is seized. They are held via
    /// CouncilState.Imprisoned (blocked from the party by the derived TryAddToParty
    /// guard) until a rescue Prison POI, sited near the kingdom's seat, is
    /// stormed and won (ExpeditionManager.ReleaseImprisonedAt). If no gaol can be
    /// sited the captive would be unrecoverable, so they flee instead. That avoids
    /// a soft-lock. If no envoy resolved here this tick, only a report fires.</summary>
    private static void FireImprisonment(CycleState cycle, CourtState court, int lun,
        string caughtId, List<HeraldReport> reports)
    {
        court.MissionFreezeLunations = ExpulsionFreezeLunations; // cast out as well

        if (string.IsNullOrEmpty(caughtId))
        {
            Emit(reports, lun, court.KingdomId,
                $"The guild's intrigues at {CourtDisplayName(cycle, court.KingdomId)} reached a " +
                $"breaking point, but no envoy was on hand to seize.");
            return;
        }

        var envoy = cycle.Companions.Find(c => c.Id == caughtId);
        string envoyName = envoy?.Name ?? caughtId;

        if (CouncilQueries.IsImprisoned(caughtId))
        {
            return; // already held elsewhere; defensive, shouldn't recur
        }

        int poiIndex = cycle.World != null
            ? WorldGenerator.SiteRuntimePoi(cycle.World, PoiKind.Prison, court.KingdomId)
            : -1;
        if (poiIndex < 0)
        {
            // No gaol could be sited (no seat, or no free tile). Without a rescue
            // POI the captive would be unrecoverable, so they slip away instead.
            Emit(reports, lun, court.KingdomId,
                $"IMPRISONMENT loomed at {CourtDisplayName(cycle, court.KingdomId)}, but {envoyName} " +
                $"slipped the noose and fled home. The guild's welcome there is spent all the same.");
            return;
        }

        // Persist the gaol's stable tile coordinates, not the Pois list index:
        // poiIndex is a transient handle used only to read the coords back here,
        // while the rescue matches on world position, which never shifts.
        var prisonPoi = cycle.World.Pois[poiIndex];

        cycle.Council.Imprisoned.Add(new ImprisonedEnvoy
        {
            CompanionId = caughtId,
            KingdomId = court.KingdomId,
            PrisonX = prisonPoi.X,
            PrisonY = prisonPoi.Y,
            LunationImprisoned = lun,
        });
        SaveManager.MarkDirty();

        Emit(reports, lun, court.KingdomId,
            $"IMPRISONMENT at {CourtDisplayName(cycle, court.KingdomId)}: {envoyName} is seized and " +
            $"cast into a gaol near the kingdom's seat. Storm it to bring them home.");
    }

    /// <summary>Seize a companion into a fresh gaol in <paramref name="kingdomId"/>
    /// (espionage E5, the Astrologer's shadow contract). Sites a Prison POI and
    /// records the captive by STABLE coordinates, exactly as Imprisonment does, so
    /// the same rescue path (ExpeditionManager.ReleaseImprisonedAt) or a Concord
    /// Extraction frees them. Returns false if already held or no gaol could be
    /// sited (the captive slips away, which avoids a soft-lock).</summary>
    public static bool SeizeEnvoyToGaol(CycleState cycle, string kingdomId, string companionId, int lun)
    {
        if (cycle?.Council == null || string.IsNullOrEmpty(companionId))
        {
            return false;
        }
        if (CouncilQueries.IsImprisoned(companionId))
        {
            return false;
        }
        int poiIndex = cycle.World != null
            ? WorldGenerator.SiteRuntimePoi(cycle.World, PoiKind.Prison, kingdomId)
            : -1;
        if (poiIndex < 0)
        {
            return false;
        }
        var prisonPoi = cycle.World.Pois[poiIndex];
        // A prisoner is no longer an envoy: the mission ends here and pays nothing.
        cycle.Council.ActiveMissions.RemoveAll(m => m.CompanionId == companionId);
        cycle.Council.Imprisoned.Add(new ImprisonedEnvoy
        {
            CompanionId = companionId,
            KingdomId = kingdomId,
            PrisonX = prisonPoi.X,
            PrisonY = prisonPoi.Y,
            LunationImprisoned = lun,
        });
        SaveManager.MarkDirty();
        return true;
    }

    /// <summary>Who catches the intrigue: the Spymaster if the court has one,
    /// else the highest-Influence courtier.</summary>
    private static CourtierState ScentCatcher(CourtState court)
    {
        CourtierState best = null;
        foreach (var c in court.Courtiers)
        {
            if (c.Office == CourtVocab.OfficeSpymaster)
            {
                return c;
            }
            if (best == null || c.Influence > best.Influence)
            {
                best = c;
            }
        }
        return best;
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    /// <summary>Append one attributed report line. KingdomId "" = guild-wide.</summary>
    private static void Emit(List<HeraldReport> reports, int lunation,
                             string kingdomId, string text)
    {
        reports.Add(new HeraldReport
        {
            Lunation = lunation,
            KingdomId = kingdomId ?? "",
            Text = text,
        });
    }

    /// <summary>K5 envoy fitness vector (companion_item_systems v2.1 §6),
    /// replacing the C2 arc-only stub. Four terms, each read from state the
    /// player already develops, with no second track:
    ///   standing (loyalty): Wary −2 ("they are not yours"), Sworn +1
    ///   experience: completed arc (ArcStage 4) +1, since people with history perform
    ///   archetype matchup: trait vs the TARGET courtier (CourtVocab table), ±1
    ///   school: envoy school == the court's archmage school, +1
    /// Sum clamped to [−3, +3]; callers multiply by 15 on a d100, so a Wary
    /// mismatched envoy swings −45 and a Sworn matched veteran +45. K5
    /// STARTING VALUES. <paramref name="target"/> null where the mission has
    /// no specific counterpart (e.g. the secret sweep).</summary>
    private static int FitnessMod(Companion envoy, CourtState court = null,
        CourtierState target = null)
    {
        if (envoy == null) return 0;
        int mod = 0;

        // Standing (loyalty tier)
        switch (envoy.GetLoyaltyTier())
        {
            case LoyaltyTier.Wary: mod -= 2; break;
            case LoyaltyTier.Sworn: mod += 1; break;
        }

        // Experience (completed arc: the old stub, preserved as one term)
        if (envoy.ArcStage >= 4) mod += 1;

        // Archetype matchup (trait vs the specific counterpart)
        if (target != null)
            mod += CourtVocab.TraitArchetypeAffinity(
                envoy.PersonalityTrait, target.Archetype);

        // School (envoy school vs the court's archmage school)
        if (court != null && !string.IsNullOrEmpty(envoy.School) && envoy.School != "None")
        {
            var cycle = SaveManager.ActiveSave?.Cycle;
            if (cycle != null &&
                cycle.Kingdoms.TryGetValue(court.KingdomId, out var ks) &&
                !string.IsNullOrEmpty(ks.TemplateRegionId))
            {
                string amId = cycle.Campaign?.GetArchmageForRegion(ks.TemplateRegionId);
                var am = string.IsNullOrEmpty(amId) ? null : ArchmageRegistry.Get(amId);
                if (am != null && am.School == envoy.School) mod += 1;
            }
        }

        mod = Mathf.Clamp(mod, -3, 3);

        // Gift of Standing (item batch v1): added after the clamp, so an envoy
        // already at the ceiling still gains from carrying it.
        if (EnvoyWears(envoy, CourtItemStanding))
        {
            mod += 1;
        }
        return mod;
    }

    // ── Court items (item batch v1) ──────────────────────────────────────

    /// <summary>Passive key of the Gift of Standing: +1 fitness on every
    /// rolled court mission (gifts, intelligence, rumour).</summary>
    public const string CourtItemStanding = "court_standing";

    /// <summary>Passive key of the Seal of Introduction: a first reception
    /// at a court moves Regard by 2, not 1.</summary>
    public const string CourtItemIntroduction = "court_introduction";

    /// <summary>True when the envoy has an item with this passive key equipped.
    /// An envoy's loadout stays theirs while they are away, so the item is
    /// at court with them and missing from the field. The keys are not
    /// ItemPassiveTag names and carry no trigger, so combat ignores them.</summary>
    private static bool EnvoyWears(Companion envoy, string passiveKey)
    {
        var armory = SaveManager.ActiveSave?.Armory;
        if (envoy == null || armory == null)
        {
            return false;
        }
        foreach (var (_, item) in armory.GetEquipped(envoy.Id))
        {
            var def = ItemDatabase.Get(item.DefinitionId);
            if (def != null && string.Equals(def.Passive, passiveKey, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static string CourtDisplayName(CycleState cycle, string kingdomId)
        => ProvinceControl.RealmName(cycle, kingdomId);

    /// <summary>Insert spaces into CamelCase office ids for display
    /// ("CourtWizard" -> "Court Wizard"). The id itself stays CamelCase.</summary>
    public static string OfficeDisplay(string office)
    {
        if (string.IsNullOrEmpty(office))
        {
            return "";
        }
        var sb = new System.Text.StringBuilder(office.Length + 2);
        for (int i = 0; i < office.Length; i++)
        {
            if (i > 0 && char.IsUpper(office[i]) && char.IsLower(office[i - 1]))
            {
                sb.Append(' ');
            }
            sb.Append(office[i]);
        }
        return sb.ToString();
    }

    private static string FirstName(string display)
    {
        int sp = display.IndexOf(' ');
        return sp > 0 ? display.Substring(0, sp) : display;
    }

    private static string Signed(int v) => v > 0 ? $"+{v}" : v.ToString();
}
