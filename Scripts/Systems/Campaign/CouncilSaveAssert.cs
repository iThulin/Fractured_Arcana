using Godot;
using System.Text;
using System.Text.Json;

// ============================================================
// CouncilSaveAssert.cs
//
// Purpose:        Round-trip assertions for the council's save-adjacent
//                 structs: the save-file-paranoia rule made real in
//                 code, not just promised in a header comment. Each
//                 struct is built with distinctive non-default values,
//                 pushed through the EXACT serializer the save uses
//                 (SaveManager.JsonOptions), read back, and compared
//                 field-by-field. A dropped or renamed field flips the
//                 comparison and is reported loudly.
//
//                 Covers the three structs flagged as owed:
//                   - HeraldReport
//                   - CourtState (emphasis: StandingPenalty, plus a
//                     nested CourtierState so the list round-trips)
//                   - ImprisonedEnvoy
//
//                 Read-only: builds throwaway instances, touches no
//                 ActiveSave, marks nothing dirty. Safe to run anytime.
// Layer:          System (debug / verification)
// Collaborators:  SaveManager.cs (JsonOptions, the real path),
//                 CouncilState.cs (the structs under test)
// See:            court_council_system_v1_1.docx §8; save-file-paranoia
//                 rule (every save-adjacent struct asserted before ship)
//
// Usage: wired to the CampusScreen debug panel ("Assert Round-Trips"),
//        or call directly: CouncilSaveAssert.AssertAll();
// ============================================================

public static class CouncilSaveAssert
{
    /// <summary>Run every council round-trip assertion. Prints a PASS/FAIL
    /// report to the Output panel and PushErrors on any failure. Returns true
    /// only if all structs survived the round-trip intact.</summary>
    public static bool AssertAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== COUNCIL SAVE ROUND-TRIP ASSERTIONS ===");

        bool ok = true;
        ok &= AssertHeraldReport(sb);
        ok &= AssertCourtState(sb);
        ok &= AssertImprisonedEnvoy(sb);
        ok &= AssertInformantState(sb);
        ok &= AssertConcordContract(sb);
        ok &= AssertCouncilEspionageFields(sb);
        ok &= AssertFavorPromise(sb);
        ok &= AssertEnvoyRules(sb);

        sb.AppendLine(ok
            ? "RESULT: ALL PASSED. Save-adjacent council structs round-trip clean."
            : "RESULT: FAILURES ABOVE. A field is being dropped or renamed.");
        GD.Print(sb.ToString());

        if (!ok)
        {
            GD.PushError("[CouncilSaveAssert] Round-trip assertion FAILED. See Output panel.");
        }
        return ok;
    }

    /// <summary>Serialize then deserialize through the real save options.
    /// The whole point is to catch drift between a struct and its persistence.</summary>
    private static T RoundTrip<T>(T obj)
    {
        string json = JsonSerializer.Serialize(obj, SaveManager.JsonOptions);
        return JsonSerializer.Deserialize<T>(json, SaveManager.JsonOptions);
    }

    private static bool Check(StringBuilder sb, string field, bool equal)
    {
        if (!equal)
        {
            sb.AppendLine($"    FAIL: {field} did not survive the round-trip.");
        }
        return equal;
    }

    private static bool AssertHeraldReport(StringBuilder sb)
    {
        var src = new HeraldReport
        {
            Lunation = 7,
            KingdomId = "kingdom_3",
            Text = "Word spread → an arrow & ünïcode line.",
        };
        var rt = RoundTrip(src);

        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "HeraldReport.Lunation", rt.Lunation == src.Lunation);
            ok &= Check(sb, "HeraldReport.KingdomId", rt.KingdomId == src.KingdomId);
            ok &= Check(sb, "HeraldReport.Text", rt.Text == src.Text);
        }
        else
        {
            sb.AppendLine("    FAIL: HeraldReport deserialized to null.");
        }

        sb.AppendLine(ok ? "  HeraldReport: PASS" : "  HeraldReport: FAIL");
        return ok;
    }

    private static bool AssertCourtState(StringBuilder sb)
    {
        var src = new CourtState
        {
            KingdomId = "kingdom_5",
            IsRegentCourt = true,
            RegentName = "Regent Vael",
            Exposure = 6,
            PatronCourtierIds = new System.Collections.Generic.List<string> { "courtier_2", "courtier_4" },
            CompactBrokered = true,
            HasContact = true,
            MissionFreezeLunations = 3,
            StandingPenalty = 7, // the emphasis: a non-zero lasting mark
        };
        src.Courtiers.Add(new CourtierState
        {
            Id = "courtier_2",
            DisplayName = "Lady Ash",
            Archetype = "Scholar",
            Office = CourtVocab.OfficeChancellor,
            Regard = 2,
            Influence = 3,
            SecretId = "secret_x",
            SecretKnown = true,
            IsCorruptedAgent = true,
            EstateProvinceId = "province:kingdom_x:3", // provinces PR14
        });

        var rt = RoundTrip(src);
        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "CourtState.KingdomId", rt.KingdomId == src.KingdomId);
            ok &= Check(sb, "CourtState.IsRegentCourt", rt.IsRegentCourt == src.IsRegentCourt);
            ok &= Check(sb, "CourtState.RegentName", rt.RegentName == src.RegentName);
            ok &= Check(sb, "CourtState.Exposure", rt.Exposure == src.Exposure);
            ok &= Check(sb, "CourtState.PatronCourtierIds", rt.PatronCourtierIds.Count == 2
                && rt.PatronCourtierIds[0] == "courtier_2" && rt.PatronCourtierIds[1] == "courtier_4");
            ok &= Check(sb, "CourtState.CompactBrokered", rt.CompactBrokered);

            // Legacy single patron migrates into the list; the legacy field reads empty after.
            var legacy = JsonSerializer.Deserialize<CourtState>(
                "{\"kingdomId\":\"k\",\"patronCourtierId\":\"courtier_9\"}", SaveManager.JsonOptions);
            ok &= Check(sb, "CourtState legacy patronCourtierId migrates", legacy != null
                && legacy.PatronCourtierIds.Count == 1 && legacy.PatronCourtierIds[0] == "courtier_9"
                && legacy.PatronCourtierId == "" && !legacy.CompactBrokered);
            ok &= Check(sb, "CourtState.HasContact", rt.HasContact == src.HasContact);
            ok &= Check(sb, "CourtState.MissionFreezeLunations",
                rt.MissionFreezeLunations == src.MissionFreezeLunations);
            ok &= Check(sb, "CourtState.StandingPenalty", rt.StandingPenalty == src.StandingPenalty);

            // Nested list must round-trip too, or StandingScore lies.
            ok &= Check(sb, "CourtState.Courtiers.Count", rt.Courtiers.Count == src.Courtiers.Count);
            if (rt.Courtiers.Count == 1)
            {
                var a = src.Courtiers[0];
                var b = rt.Courtiers[0];
                ok &= Check(sb, "CourtierState.Id", b.Id == a.Id);
                ok &= Check(sb, "CourtierState.DisplayName", b.DisplayName == a.DisplayName);
                ok &= Check(sb, "CourtierState.Archetype", b.Archetype == a.Archetype);
                ok &= Check(sb, "CourtierState.Office", b.Office == a.Office);
                ok &= Check(sb, "CourtierState.Regard", b.Regard == a.Regard);
                ok &= Check(sb, "CourtierState.Influence", b.Influence == a.Influence);
                ok &= Check(sb, "CourtierState.SecretId", b.SecretId == a.SecretId);
                ok &= Check(sb, "CourtierState.SecretKnown", b.SecretKnown == a.SecretKnown);
                ok &= Check(sb, "CourtierState.IsCorruptedAgent", b.IsCorruptedAgent == a.IsCorruptedAgent);
                ok &= Check(sb, "CourtierState.EstateProvinceId", b.EstateProvinceId == a.EstateProvinceId);
            }

            // Derived math must recompute identically post-round-trip. This is the
            // real StandingPenalty tell: score = (2*3) - 7 = -1; if the penalty
            // were dropped to 0 it would read +6 instead.
            ok &= Check(sb, "CourtState.StandingScore() (derived, penalty applied)",
                rt.StandingScore() == src.StandingScore() && rt.StandingScore() == -1);
        }
        else
        {
            sb.AppendLine("    FAIL: CourtState deserialized to null.");
        }

        sb.AppendLine(ok ? "  CourtState (+StandingPenalty): PASS" : "  CourtState (+StandingPenalty): FAIL");
        return ok;
    }

    /// <summary>A charter names the Chancellor alone and pays a Political favor. A Courtier's rank
    /// sets the price and the length, and a Master brings contact.</summary>
    private static bool AssertEnvoyRules(StringBuilder sb)
    {
        var court = new CourtState { KingdomId = "kingdom_3" };
        court.Courtiers.Add(new CourtierState { Id = "a", Office = "Chancellor", Regard = 1 });
        court.Courtiers.Add(new CourtierState { Id = "b", Office = "Marshal", Regard = 1 });
        var cycle = new CycleState { Gold = 100 };
        cycle.Council = new CouncilState();
        cycle.Council.Courts["kingdom_3"] = court;
        var envoy = new Companion { Id = "envoy", Vocation = Vocations.Courtier, VocationMoons = Vocations.Rank3Moons };
        cycle.Companions.Add(envoy);

        bool ok = Check(sb, "A petition may name either courtier",
            CouncilMissions.ValidTargets(court, CouncilMissions.PetitionMinor).Count == 2);
        var charter = CouncilMissions.ValidTargets(court, CouncilMissions.PetitionCharter);
        ok &= Check(sb, "A charter may name only the Chancellor", charter.Count == 1 && charter[0].Id == "a");
        ok &= Check(sb, "A petition of the Chancellor pays Passage, a charter Political",
            CouncilLedger.MintPetitionFavor(cycle, court, charter[0], "").Type == "Passage"
            && CouncilLedger.MintPetitionFavor(cycle, court, charter[0], "", charter: true).Type == "Political");

        var def = CouncilMissions.Get(CouncilMissions.GatherIntelligence);
        int full = CouncilMissions.GoldFor(null, def);
        int gold = CouncilMissions.GoldFor(null, def, envoy);
        int moons = CouncilMissions.MoonsFor(def, envoy);
        ok &= Check(sb, $"A Courtier pays a third ({gold} of {full}) and is a moon faster",
            gold == full / Vocations.CourtierGoldDivisor && moons == def.Lunations - 1
            && CouncilMissions.GoldFor(null, def, null) == full && CouncilMissions.MoonsFor(def, null) == def.Lunations);
        CouncilMissions.Dispatch(cycle, def, envoy.Id, court.KingdomId, "", gold, moons);
        ok &= Check(sb, "A Master Courtier brings contact", court.HasContact && cycle.Gold == 100 - gold);
        sb.AppendLine(ok ? "  Petitions and Courtier envoys: PASS" : "  Petitions and Courtier envoys: FAIL");
        return ok;
    }

    /// <summary>A promise rides the Favor class (negotiation_promises_v1). If a
    /// promise field drops, the promise reads as a plain debt and festers.</summary>
    private static bool AssertFavorPromise(StringBuilder sb)
    {
        var src = new Favor
        {
            Id = "promise_1",
            OwedToGuild = false,
            KingdomId = "kingdom_3",
            CourtierId = "courtier_2",
            Type = CouncilLedger.PromiseType,
            SourceDescription = "Promised to a captain: no deals with the factors.",
            LunationMinted = 4,
            PromiseKind = CouncilLedger.PromiseExclusivity,
            PromiseTarget = "cogwork_charter",
            PromiseTargetName = "the Verrick charter factors",
            PromiseAmount = 12,
            PromiseEndsLunation = 7,
        };

        var rt = RoundTrip(src);
        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "Favor.OwedToGuild", rt.OwedToGuild == src.OwedToGuild);
            ok &= Check(sb, "Favor.Type", rt.Type == src.Type);
            ok &= Check(sb, "Favor.LunationMinted", rt.LunationMinted == src.LunationMinted);
            ok &= Check(sb, "Favor.PromiseKind", rt.PromiseKind == src.PromiseKind);
            ok &= Check(sb, "Favor.PromiseTarget", rt.PromiseTarget == src.PromiseTarget);
            ok &= Check(sb, "Favor.PromiseTargetName", rt.PromiseTargetName == src.PromiseTargetName);
            ok &= Check(sb, "Favor.PromiseAmount", rt.PromiseAmount == src.PromiseAmount);
            ok &= Check(sb, "Favor.PromiseEndsLunation", rt.PromiseEndsLunation == src.PromiseEndsLunation);
            ok &= Check(sb, "Favor is still a promise after the round-trip", CouncilLedger.IsPromise(rt));

            // A favor saved before promises existed must load as a plain favor.
            var old = JsonSerializer.Deserialize<Favor>(
                "{\"id\":\"f\",\"owedToGuild\":false,\"type\":\"Economic\"}", SaveManager.JsonOptions);
            ok &= Check(sb, "Favor without promise fields loads as a plain favor",
                old != null && !CouncilLedger.IsPromise(old) && old.PromiseEndsLunation == 0);
        }
        else
        {
            sb.AppendLine("    FAIL: Favor deserialized to null.");
        }

        sb.AppendLine(ok ? "  Favor (+promise fields): PASS" : "  Favor (+promise fields): FAIL");
        return ok;
    }

    private static bool AssertImprisonedEnvoy(StringBuilder sb)
    {
        var src = new ImprisonedEnvoy
        {
            CompanionId = "comp_1",
            KingdomId = "kingdom_4",
            PrisonX = 37,
            PrisonY = 42,
            LunationImprisoned = 5,
        };
        var rt = RoundTrip(src);

        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "ImprisonedEnvoy.CompanionId", rt.CompanionId == src.CompanionId);
            ok &= Check(sb, "ImprisonedEnvoy.KingdomId", rt.KingdomId == src.KingdomId);
            ok &= Check(sb, "ImprisonedEnvoy.PrisonX", rt.PrisonX == src.PrisonX);
            ok &= Check(sb, "ImprisonedEnvoy.PrisonY", rt.PrisonY == src.PrisonY);
            ok &= Check(sb, "ImprisonedEnvoy.LunationImprisoned",
                rt.LunationImprisoned == src.LunationImprisoned);
        }
        else
        {
            sb.AppendLine("    FAIL: ImprisonedEnvoy deserialized to null.");
        }

        sb.AppendLine(ok ? "  ImprisonedEnvoy: PASS" : "  ImprisonedEnvoy: FAIL");
        return ok;
    }

    // ── Espionage layer (ShadowState.cs) ─────────────────────────────────

    private static bool AssertInformantState(StringBuilder sb)
    {
        var src = new InformantState
        {
            Id = "informant_1",
            KingdomId = "kingdom_2",
            CourtierId = "courtier_3",   // court-embedded; shares court Exposure
            WarfrontId = "",
            Role = ShadowVocab.RoleCutout,
            Cover = 7,
            Access = 2,
            HandlerCompanionId = "comp_9",
            LunationPlaced = 4,
        };
        var rt = RoundTrip(src);

        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "InformantState.Id", rt.Id == src.Id);
            ok &= Check(sb, "InformantState.KingdomId", rt.KingdomId == src.KingdomId);
            ok &= Check(sb, "InformantState.CourtierId", rt.CourtierId == src.CourtierId);
            ok &= Check(sb, "InformantState.WarfrontId", rt.WarfrontId == src.WarfrontId);
            ok &= Check(sb, "InformantState.Role", rt.Role == src.Role);
            ok &= Check(sb, "InformantState.Cover", rt.Cover == src.Cover);
            ok &= Check(sb, "InformantState.Access", rt.Access == src.Access);
            ok &= Check(sb, "InformantState.HandlerCompanionId",
                rt.HandlerCompanionId == src.HandlerCompanionId);
            ok &= Check(sb, "InformantState.LunationPlaced",
                rt.LunationPlaced == src.LunationPlaced);
        }
        else
        {
            sb.AppendLine("    FAIL: InformantState deserialized to null.");
        }

        sb.AppendLine(ok ? "  InformantState: PASS" : "  InformantState: FAIL");
        return ok;
    }

    private static bool AssertConcordContract(StringBuilder sb)
    {
        var src = new ConcordContract
        {
            Id = "contract_1",
            ContractType = ShadowVocab.ContractExtraction,
            TargetKingdomId = "kingdom_6",
            TargetId = "comp_2",
            LunationsRemaining = 2,
            FavorPaid = 40,
            AgainstPlayer = true,   // the outbid path; must survive intact
        };
        var rt = RoundTrip(src);

        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "ConcordContract.Id", rt.Id == src.Id);
            ok &= Check(sb, "ConcordContract.ContractType", rt.ContractType == src.ContractType);
            ok &= Check(sb, "ConcordContract.TargetKingdomId",
                rt.TargetKingdomId == src.TargetKingdomId);
            ok &= Check(sb, "ConcordContract.TargetId", rt.TargetId == src.TargetId);
            ok &= Check(sb, "ConcordContract.LunationsRemaining",
                rt.LunationsRemaining == src.LunationsRemaining);
            ok &= Check(sb, "ConcordContract.FavorPaid", rt.FavorPaid == src.FavorPaid);
            ok &= Check(sb, "ConcordContract.AgainstPlayer",
                rt.AgainstPlayer == src.AgainstPlayer);
        }
        else
        {
            sb.AppendLine("    FAIL: ConcordContract deserialized to null.");
        }

        sb.AppendLine(ok ? "  ConcordContract: PASS" : "  ConcordContract: FAIL");
        return ok;
    }

    /// <summary>The espionage fields on the CouncilState container round-trip,
    /// AND the derived Concord standing band recomputes identically from the
    /// persisted ConcordDealings driver: the derived-never-stored tell,
    /// same shape as the CourtState.StandingScore() check above.</summary>
    private static bool AssertCouncilEspionageFields(StringBuilder sb)
    {
        var src = new CouncilState
        {
            ConcordFavor = 55,
            Marked = 8,
            ConcordDealings = 5,        // -> Trusted band (>=4, <8)
            ConcordContacted = true,
        };
        src.Informants.Add(new InformantState
        {
            Id = "informant_2",
            KingdomId = "kingdom_1",
            Role = ShadowVocab.RoleSaboteur,
            Cover = 4,
            Access = 3,
            LunationPlaced = 2,
        });
        src.ConcordContracts.Add(new ConcordContract
        {
            Id = "contract_2",
            ContractType = ShadowVocab.ContractSabotage,
            TargetKingdomId = "kingdom_1",
            LunationsRemaining = 1,
            FavorPaid = 20,
        });

        var rt = RoundTrip(src);
        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "CouncilState.ConcordFavor", rt.ConcordFavor == src.ConcordFavor);
            ok &= Check(sb, "CouncilState.Marked", rt.Marked == src.Marked);
            ok &= Check(sb, "CouncilState.ConcordDealings",
                rt.ConcordDealings == src.ConcordDealings);
            ok &= Check(sb, "CouncilState.ConcordContacted",
                rt.ConcordContacted == src.ConcordContacted);
            ok &= Check(sb, "CouncilState.Informants.Count",
                rt.Informants.Count == src.Informants.Count);
            ok &= Check(sb, "CouncilState.ConcordContracts.Count",
                rt.ConcordContracts.Count == src.ConcordContracts.Count);

            if (rt.Informants.Count == 1)
            {
                ok &= Check(sb, "InformantState.Cover (nested)",
                    rt.Informants[0].Cover == src.Informants[0].Cover);
                ok &= Check(sb, "InformantState.Role (nested)",
                    rt.Informants[0].Role == src.Informants[0].Role);
            }

            // Derived band must recompute identically post-round-trip. If
            // ConcordDealings were dropped to 0 the band would read Unaware
            // instead of Trusted, the derived-never-stored tell.
            ok &= Check(sb, "ShadowVocab.StandingBand(ConcordDealings) == Trusted",
                ShadowVocab.StandingBand(rt.ConcordDealings) == ConcordStandingBand.Trusted
                && ShadowVocab.StandingBand(rt.ConcordDealings)
                   == ShadowVocab.StandingBand(src.ConcordDealings));
        }
        else
        {
            sb.AppendLine("    FAIL: CouncilState (espionage fields) deserialized to null.");
        }

        sb.AppendLine(ok
            ? "  CouncilState espionage fields (+derived band): PASS"
            : "  CouncilState espionage fields (+derived band): FAIL");
        return ok;
    }
}
