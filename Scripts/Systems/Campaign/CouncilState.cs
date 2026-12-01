using System.Collections.Generic;
using System.Text.Json.Serialization;

// ============================================================
// CouncilState.cs
//
// Purpose:        Tier 2 data model for the Court & Council
//                 system: courts, courtiers, the favor ledger,
//                 envoy missions, echoes in flight, and queued
//                 interjections. Owned by CycleState (dies with
//                 the timeline; courtiers regenerate each cycle
//                 from the cycle seed). Pure data + derived
//                 standing math; no simulation logic lives here.
//                 The lunation TICK that mutates this state is
//                 build phase C2+ and depends on the Phase 2
//                 world-sim tick.
// Layer:          Data
// Collaborators:  CycleState.cs (owns the Council field),
//                 CourtGenerator.cs (creates + seeds),
//                 KingdomState.cs (kingdom identity, sibling
//                 strategic state), CampaignState.cs (archmage
//                 disposition truth; Seat state is NOT
//                 duplicated here)
// See:            court_council_system_v1_1.docx §3, §4, §12
// Tier rule:      Kassian's next timeline contains none of these
//                 people. Cross-cycle renown annotations belong
//                 in EternalLedger (Hall of Records, phase C6).
// ============================================================

/// <summary>
/// Derived court standing band. NEVER stored, always computed from
/// courtier Regard × Influence via <see cref="CourtState.Band"/>.
/// Gates missions, asks, and the archmage disposition pipeline.
/// </summary>
public enum CourtStandingBand
{
    Unknown,   // no contact yet: only Attend Court may be dispatched
    Hostile,   // score <= -6: envoys refused, patrol pressure
    Received,  // -5 .. +2:   standard access
    Welcome,   // +3 .. +8:   Petition + intrigue unlock; Coerce path opens
    Favored,   // +9 .. +15:  passage purchasable; Expose the Agent
    Trusted,   // >= +16:     Broker the Compact; free intelligence
}

/// <summary>
/// Shared string vocabulary for the court layer. Strings (not enums)
/// so Archetype ids can match the negotiation system's archetype ids
/// verbatim and authored JSON (name pools, secrets, missions) can
/// reference them without mapping tables.
/// </summary>
public static class CourtVocab
{
    // IMPORTANT: these MUST match the negotiation system's NPC archetype
    // ids exactly; the court layer reuses its matchup semantics. If the
    // negotiation registry uses different casing, fix it HERE, once.
    public static readonly string[] Archetypes =
    {
        "Merchant", "Commander", "Scholar", "Idealist", "Opportunist", "Survivor",
    };

    public const string OfficeChancellor = "Chancellor";
    public const string OfficeMarshal = "Marshal";
    public const string OfficeSpymaster = "Spymaster";
    public const string OfficeCourtWizard = "CourtWizard";
    public const string OfficeSteward = "Steward";
    public const string OfficeFavorite = "Favorite";

    public static readonly string[] Offices =
    {
        OfficeChancellor, OfficeMarshal, OfficeSpymaster,
        OfficeCourtWizard, OfficeSteward, OfficeFavorite,
    };

    // Favor types (§4a). Office determines what a courtier's favor can do.
    public const string FavorMilitary = "Military";
    public const string FavorEconomic = "Economic";
    public const string FavorArcane = "Arcane";
    public const string FavorPolitical = "Political";
    public const string FavorPassage = "Passage";
    public const string FavorIntelligence = "Intelligence";

    // ── K5 (companion_item_systems v2.1 §6): trait → archetype matchup ──
    // One affinity and one friction row per PersonalityTrait, against the
    // NEGOTIATION archetype vocabulary above (casing verified 2026-08-13:
    // the canonical set is this file's Archetypes array; the "Soldier"
    // strings elsewhere are UNIT archetypes, a different system).
    // K5 STARTING VALUES: the v1-era table was never written; tune here.

    /// <summary>Matchup term for an envoy's trait against a courtier's
    /// archetype: +1 affinity, -1 friction, 0 otherwise.</summary>
    public static int TraitArchetypeAffinity(string trait, string archetype)
        => (trait, archetype) switch
        {
            ("Cunning", "Opportunist") => +1,  // speaks their language
            ("Cunning", "Idealist") => -1,     // smells the angle
            ("Loyal", "Commander") => +1,      // soldiers trust the steadfast
            ("Loyal", "Opportunist") => -1,    // can't be bought, can't be read
            ("Curious", "Scholar") => +1,      // two open books
            ("Curious", "Survivor") => -1,     // questions feel like knives
            ("Stoic", "Survivor") => +1,       // both know what endurance costs
            ("Stoic", "Merchant") => -1,       // no flattery, no haggle, no sale
            ("Reckless", "Idealist") => +1,    // bold hearts recognize each other
            ("Reckless", "Scholar") => -1,     // carelessness offends the careful
            _ => 0,
        };
}

/// <summary>
/// One named courtier at one court. The atomic unit the entire court
/// game moves. Regard is personal stance toward the guild; Influence
/// is weight at court; both are mutated by missions, echoes, and
/// intrigue from phase C2 onward.
/// </summary>
public class CourtierState
{
    public string Id = "";
    public string DisplayName = "";

    /// <summary>Negotiation-system archetype id. Drives gift preferences,
    /// mission-roll matchups, and echo routing (§7).</summary>
    public string Archetype = "";

    /// <summary>Court office (CourtVocab.Offices). Determines what this
    /// courtier's favors can do. One per office per court.</summary>
    public string Office = "";

    /// <summary>Personal stance toward the guild, -3 .. +3.</summary>
    public int Regard = 0;

    /// <summary>Weight at court, 1 .. 3. Moves through intrigue.</summary>
    public int Influence = 2;

    /// <summary>Secret table id. Hidden until discovered via Gather
    /// Intelligence or a Spymaster favor (SecretKnown flips true).</summary>
    public string SecretId = "";
    public bool SecretKnown = false;

    /// <summary>The Astrologer's rival agent (§9). Never true at
    /// generation; manifests during play at kingdom corruption 2.</summary>
    public bool IsCorruptedAgent = false;

    /// <summary>The courtier's estate (provinces PR14,
    /// docs/provinces_v1_7g_deeds_and_courts.md): the Id of a province of
    /// their realm, where their Regard keeps the guild's influence from
    /// fading and their ill will halves its deeds. Empty until
    /// ProvinceInfluence.Sync gives it; given once and never moved.
    /// Additive: a court from before provinces gets its estates at the
    /// first sync.</summary>
    public string EstateProvinceId = "";
}

/// <summary>
/// One kingdom's court. The Seat (archmage or regent) is NOT stored
/// here; archmage disposition truth stays single-sourced in
/// CampaignState, mirroring the corruption single-sourcing rule in
/// KingdomState.
/// </summary>
public class CourtState : IJsonOnDeserialized
{
    public string KingdomId = "";

    /// <summary>True where no archmage was placed. Regent courts cannot
    /// produce alliance/shard outcomes but a Trusted regent court
    /// contributes a minor final-battle asset (v1.1 ruling).</summary>
    public bool IsRegentCourt = false;

    /// <summary>Display name of the mundane regent for regent courts.
    /// Empty for archmage courts (seat name comes from the archmage).</summary>
    public string RegentName = "";

    public List<CourtierState> Courtiers = new();

    /// <summary>Intrigue heat 0..10. Decays -1 per idle lunation.
    /// Thresholds 4 / 7 / 10 = Scandal / Expulsion / Imprisonment.</summary>
    public int Exposure = 0;

    /// <summary>Sworn Patrons at this court, in the order they swore. One
    /// seat per court, two under the Embassy's Patronage doctrine
    /// (CouncilQueries.PatronSeatsPerCourt). Filled by Court a Courtier.</summary>
    public List<string> PatronCourtierIds = new();

    /// <summary>LEGACY (before 2026-09-29): the single patron. Read only to
    /// migrate old saves into PatronCourtierIds; always written empty.</summary>
    public string PatronCourtierId = "";

    /// <summary>True once Broker the Compact has resolved here: the court is
    /// bound to the guild by treaty for the rest of the timeline. Its armies
    /// answer Hold the Line postings under the Embassy's Concordat.</summary>
    public bool CompactBrokered = false;

    /// <summary>Migrate the legacy single patron into the list.</summary>
    public void OnDeserialized()
    {
        PatronCourtierIds ??= new List<string>();
        if (!string.IsNullOrEmpty(PatronCourtierId) && !PatronCourtierIds.Contains(PatronCourtierId))
        {
            PatronCourtierIds.Insert(0, PatronCourtierId);
        }
        PatronCourtierId = "";
    }

    public bool IsPatron(string courtierId)
        => !string.IsNullOrEmpty(courtierId) && PatronCourtierIds != null && PatronCourtierIds.Contains(courtierId);

    [JsonIgnore]
    public int PatronCount => PatronCourtierIds?.Count ?? 0;

    public void AddPatron(string courtierId)
    {
        PatronCourtierIds ??= new List<string>();
        if (!string.IsNullOrEmpty(courtierId) && !PatronCourtierIds.Contains(courtierId))
        {
            PatronCourtierIds.Add(courtierId);
        }
    }

    public bool RemovePatron(string courtierId) => PatronCourtierIds != null && PatronCourtierIds.Remove(courtierId);

    /// <summary>False until any mission completes here (the Unknown band).</summary>
    public bool HasContact = false;

    /// <summary>Expulsion lockout. While > 0 the court refuses missions
    /// and the standing band is capped at Received.</summary>
    public int MissionFreezeLunations = 0;

    /// <summary>Institutional standing damage from Scandal (§8), subtracted
    /// from StandingScore. Persists as a lasting mark, recovered only by
    /// out-earning it with courtier Regard. Save-adjacent; round-trip
    /// asserted. OPEN TUNING (unruled): whether it should decay over time.</summary>
    public int StandingPenalty = 0;

    // ── Derived standing (never serialized as truth) ─────────────────────

    /// <summary>Σ (Regard × Influence) over all courtiers.</summary>
    /// <summary>Shardfall H6c: standing the Oathhall pinnacle adds to this court for the whole
    /// timeline. Set when the world is generated. Additive, default 0.</summary>
    public int PinnacleStanding = 0;

    public int StandingScore()
    {
        int score = 0;
        foreach (var c in Courtiers)
        {
            score += c.Regard * c.Influence;
        }
        return score - StandingPenalty + PinnacleStanding;
    }

    /// <summary>Standing band per §3b, honoring the Unknown flag and the
    /// expulsion cap (band never exceeds Received while frozen).</summary>
    public CourtStandingBand Band()
    {
        if (!HasContact)
        {
            return CourtStandingBand.Unknown;
        }

        int score = StandingScore();
        CourtStandingBand band;
        if (score <= -6)
        {
            band = CourtStandingBand.Hostile;
        }
        else if (score <= 2)
        {
            band = CourtStandingBand.Received;
        }
        else if (score <= 8)
        {
            band = CourtStandingBand.Welcome;
        }
        else if (score <= 15)
        {
            band = CourtStandingBand.Favored;
        }
        else
        {
            band = CourtStandingBand.Trusted;
        }

        if (MissionFreezeLunations > 0 && band > CourtStandingBand.Received)
        {
            band = CourtStandingBand.Received;
        }
        return band;
    }

    public CourtierState GetCourtier(string courtierId)
    {
        foreach (var c in Courtiers)
        {
            if (c.Id == courtierId)
            {
                return c;
            }
        }
        return null;
    }
}

/// <summary>
/// One discrete favor in the bidirectional ledger (§4). Owed favors
/// the guild fails to repay decay Regard from lunation
/// LunationMinted + 3 onward (phase C3).
/// </summary>
public class Favor
{
    public string Id = "";

    /// <summary>true = a courtier owes the guild; false = the guild owes
    /// the courtier (hospitality, easy negotiation branches, the Black
    /// Market Dealer's future-favor hidden terms land here).</summary>
    public bool OwedToGuild = true;

    public string KingdomId = "";
    public string CourtierId = "";

    /// <summary>CourtVocab favor type: Military, Economic, Arcane,
    /// Political, Passage, Intelligence.</summary>
    public string Type = "";

    public bool IsMajor = false;

    /// <summary>Ledger attribution line shown to the player; every favor
    /// must be traceable to its cause.</summary>
    public string SourceDescription = "";

    /// <summary>Absolute lunation index at minting; drives obligation decay.</summary>
    public int LunationMinted = 0;

    // ── Promise (docs/negotiation_promises_v1.md) ────────────────────────
    // Set only on a promise the guild signed at a table. A promise is owed
    // BY the guild (OwedToGuild false), lasts until PromiseEndsLunation, and
    // is then kept or broken. It never festers and is never called in.

    /// <summary>"" for a plain favor. Otherwise a CouncilLedger promise kind:
    /// "exclusivity" or "delivery".</summary>
    public string PromiseKind = "";

    /// <summary>Exclusivity: the faction id the guild may not sign with.</summary>
    public string PromiseTarget = "";

    /// <summary>Exclusivity: that faction's name as the player reads it.</summary>
    public string PromiseTargetName = "";

    /// <summary>Delivery: supplies that leave the guild's stores when it falls due.</summary>
    public int PromiseAmount = 0;

    /// <summary>Absolute lunation index the promise ends on (exclusivity) or
    /// falls due on (delivery).</summary>
    public int PromiseEndsLunation = 0;
}

/// <summary>One dispatched envoy mission. The companion referenced is
/// removed from the active party pool while this exists (phase C2).</summary>
public class EnvoyMission
{
    public string CompanionId = "";
    public string KingdomId = "";
    public string MissionType = "";
    public int LunationsRemaining = 0;

    /// <summary>Target for gifts, courtship, rumor. Empty where the
    /// mission targets the court as a whole.</summary>
    public string TargetCourtierId = "";

    /// <summary>True once recalled: the envoy is 1 lunation from home
    /// and the mission yields nothing.</summary>
    public bool Recalled = false;
}

/// <summary>A guild envoy imprisoned after Imprisonment (§8). The mission is
/// over; the companion is NOT in the active pool and NOT on a mission, held
/// until the rescue POI resolves. Save-adjacent (round-trip asserted).</summary>
public class ImprisonedEnvoy
{
    public string CompanionId = "";
    public string KingdomId = "";

    /// <summary>Stable world coordinates of the rescue Prison POI's tile,
    /// (-1,-1) until sited. Keyed on the tile position, NOT a WorldData.Pois
    /// list index, so the record survives any reordering or removal of that
    /// list. The gaol's tile never moves.</summary>
    public int PrisonX = -1;
    public int PrisonY = -1;
    public int LunationImprisoned = 0;
}

/// <summary>A deed's echo traveling toward a court (§7). Lands and
/// applies Regard on the lunation tick when LandsOnLunation is reached.</summary>
public class EchoEvent
{
    public string KingdomId = "";

    /// <summary>Deed tag. Drives archetype routing and the Herald's
    /// Report attribution line.</summary>
    public string DeedTag = "";

    /// <summary>+1 or -1.</summary>
    public int Valence = 1;

    public bool IsMajor = false;

    /// <summary>Absolute lunation index at which the echo lands.</summary>
    public int LandsOnLunation = 0;

    /// <summary>Set by a Political favor call-in: the Chancellor buries
    /// the story before it lands.</summary>
    public bool Cancelled = false;
}

/// <summary>A queued Tier B interjection, a single-scene choice card.
/// Presented at extraction, at campus, or at the lunation summary;
/// never mid-combat.</summary>
public class InterjectionEvent
{
    public string Id = "";
    public string KingdomId = "";
    public string CompanionId = "";

    /// <summary>Authored event id from the interjection table (phase C2).</summary>
    public string EventId = "";

    /// <summary>Absolute lunation index at which it was raised.</summary>
    public int LunationRaised = 0;
}

/// <summary>
/// Root container for the entire court layer, owned by CycleState.
/// Everything here is timeline-scoped and regenerates each cycle.
/// </summary>
public class CouncilState
{
    /// <summary>Courts keyed by kingdom id. The convergence territory has
    /// no court; every other kingdom has exactly one.</summary>
    public Dictionary<string, CourtState> Courts = new();

    /// <summary>The bidirectional favor ledger (§4). Cleared at cycle end.</summary>
    public List<Favor> Ledger = new();

    /// <summary>Live envoy missions, ticked at lunation boundaries.</summary>
    public List<EnvoyMission> ActiveMissions = new();

    /// <summary>Echoes traveling toward courts (§7).</summary>
    public List<EchoEvent> EchoesInFlight = new();

    /// <summary>FIFO queue of Tier B interjections awaiting presentation.
    /// List rather than Queue for clean System.Text.Json round-trips;
    /// consume from index 0.</summary>
    public List<InterjectionEvent> PendingInterjections = new();

    /// <summary>Envoys held captive after Imprisonment, awaiting rescue.</summary>
    public List<ImprisonedEnvoy> Imprisoned = new();

    /// <summary>Persisted Herald's Report, newest last. Structured so lines carry
    /// KingdomId (court-card echo history queries on it) and Lunation (display
    /// grouping) instead of parsing interpolated prose. Cycle-tier: BeginNewCycle
    /// replaces CycleState wholesale, correctly wiping the report with the timeline.</summary>
    public List<HeraldReport> Reports = new();

    // ── Espionage layer (ShadowState.cs) ─────────────────────────────────
    // The third tick tenant. Two new struct types (InformantState,
    // ConcordContract); the rest are scalars/lists on this container.
    // See espionage_veiled_concord_spec_v1.md §7. All save-adjacent;
    // round-trip asserted in CouncilSaveAssert.

    /// <summary>Standing informant assets: turned NPCs, not companions.
    /// Yield on the tick; hunted by counter-intelligence (E2+).</summary>
    public List<InformantState> Informants = new();

    /// <summary>Live Veiled Concord contracts, guild-bought or (at Marked 9)
    /// Astrologer-commissioned against the guild (E3+).</summary>
    public List<ConcordContract> ConcordContracts = new();

    /// <summary>The espionage currency, earned by fencing the network's
    /// product to the Concord, spent on contracts and the outbid (§3b/§3e).</summary>
    public int ConcordFavor = 0;

    /// <summary>0..10, the shadow-world's memory of the guild. Raised by
    /// contracts and traced sells; decays -1 per idle lunation, like Exposure.
    /// Thresholds 3/6/9 = Noticed / Sold Out / Contracted Against (§3d).</summary>
    public int Marked = 0;

    /// <summary>Lifetime completed dealings (contracts + traced sells). The
    /// DERIVED-standing driver: ConcordStandingBand is computed from this via
    /// ShadowVocab.StandingBand, never stored, so it cannot drift.</summary>
    public int ConcordDealings = 0;

    /// <summary>False until the guild first reaches a Concord node, the
    /// Unaware band gate, mirroring CourtState.HasContact.</summary>
    public bool ConcordContacted = false;
}
