using System.Collections.Generic;

// ============================================================
// CycleState.cs
//
// Purpose:        Tier 2 of the three-tier save schema: every
//                 piece of state scoped to ONE timeline (one
//                 cycle / one loop). Dies and is replaced
//                 wholesale when a cycle ends, by any outcome.
//                 Serialized to user://saves/slot_N_cycle.json.
// Layer:          Data
// Collaborators:  GuildSaveData.cs (in-memory envelope + shims),
//                 EternalLedger.cs (tier 3 sibling),
//                 SaveManager.cs (dual-file IO),
//                 CalendarState.cs (owned field),
//                 CampaignState.cs (owned field)
// See:            open_world_refactor_v1.docx §10, Save Schema
// Tier rule:      If Kassian's next timeline would not contain
//                 it, it belongs here. If the loom remembers it,
//                 it belongs in EternalLedger.
// ============================================================

/// <summary>
/// All state for the current timeline. One cycle = one school,
/// one generated world, one corruption arc. Created fresh by
/// <see cref="SaveManager.NewGame"/> and
/// <see cref="SaveManager.BeginNewCycle"/>; never migrated across
/// cycles, only replaced.
/// </summary>
public class CycleState
{
    // ── Meta ────────────────────────────────────────────────────────────
    /// <summary>Schema version of the cycle file. Must match SaveManager.CURRENT_VERSION.</summary>
    public int SaveVersion = SaveManager.CURRENT_VERSION;

    /// <summary>Goes up by one with every write and is the same in both files of a save, so a
    /// crash between the two is noticed on load (SaveFiles). A save from before it reads 0.</summary>
    public long SaveSerial = 0;

    /// <summary>1-based index of this cycle within the guild's loop history.</summary>
    public int CycleNumber = 1;

    /// <summary>1-based year within THIS timeline. A fresh timeline starts at 1;
    /// SaveManager.ContinueCampaign increments it when the player holds the timeline
    /// past the Grand Conjunction instead of letting it unmake. See
    /// claude/progression_persistence_model_v1.md.</summary>
    public int CampaignYear = 1;

    /// <summary>Anchors spent in this timeline (TimelineAnchors.cs,
    /// docs/timeline_loss_anchors_v1.md). The maximum is derived from the ledger, so
    /// only what is spent is saved. A new timeline starts at 0; a new year keeps it.</summary>
    public int AnchorsSpent = 0;

    /// <summary>The wizard fell with no Anchor left: this timeline is over and only the
    /// campus's next reading follows. Saved, so a quit before the ritual cannot undo it.</summary>
    public bool TimelineLost = false;

    // ── The astrological calendar ────────────────────────────────────────
    /// <summary>Phase / lunation / conjunction clock for this timeline.</summary>
    public CalendarState Calendar = new();

    // ── Campaign state ───────────────────────────────────────────────────
    /// <summary>
    /// Archmage placements, dispositions, corruption levels, mentor state.
    /// Generated once at cycle start from the cycle seed.
    /// </summary>
    public CampaignState Campaign = new();

    /// <summary>The finale's progress for this timeline (schema v102). Phase −1 on
    /// every cycle that has not opened the Anchorhold, which is all of them until
    /// every seat is resolved. Dies with the timeline like the rest of this block;
    /// what survives a Convergence is the LoopRecord and the permanent flags.
    /// See docs/convergence_finale_spec_v1.md §2.</summary>
    public ConvergenceState Convergence = new();

    // ── Strategic world (the generated timeline) ─────────────────────────
    /// <summary>
    /// The authoritative Civ-scale world for this cycle: terrain, territories,
    /// corruption, discovery, POIs, staging points. Generated once at cycle start
    /// by WorldGenerator; read by the strategic view and the expedition window.
    /// Replaces the retired node-graph StrategicMapData.
    /// </summary>
    public WorldData World = new();
    public int WorldSeed;

    /// <summary>
    /// Dynamic per-territory state (faction control, stance, tier, stability,
    /// influence), keyed by kingdom id. Corruption is single-sourced in
    /// Campaign.CorruptionLevels; tile-level corruption lives in World.
    /// </summary>
    public Dictionary<string, KingdomState> Kingdoms = new();

    // ── Court & Council (timeline politics) ──────────────────────────────
    /// <summary>
    /// Courts, courtiers, the favor ledger, envoy missions, and echoes in
    /// flight. Generated at cycle start beside Kingdoms by CourtGenerator;
    /// dies with the timeline; cross-cycle renown lives in EternalLedger.
    /// See court_council_system_v1_1.docx §12.
    /// </summary>
    public CouncilState Council = new();

    // ── Wizard (one cycle, one school) ───────────────────────────────────
    public string SelectedSchool = "Elementalist";
    public string WizardName = "Wizard";

    // ── Difficulty (stamped from the founding scenario each cycle) ───────
    /// <summary>Enemy stat multiplier for this timeline, copied from the guild's
    /// founding scenario at world generation. 1.0 = baseline. Consumed at combat
    /// spawn (CombatManager); pre-feature/legacy cycles default to 1.0.</summary>
    public float EnemyDifficultyMult = 1f;

    /// <summary>Corruption tile/territory spread-rate multiplier for this timeline,
    /// copied from the founding scenario. 1.0 = baseline. Consumed by
    /// CorruptionSpread.Tick; legacy cycles default to 1.0.</summary>
    public float CorruptionSpreadMult = 1f;

    // ── Corruption between moons (CorruptionSpread) ──────────────────────
    /// <summary>How far each kingdom's corruption has climbed, 0 to 3 in fractions, by kingdom
    /// id. The levels in Campaign.CorruptionLevels are its whole part. A moon adds about half a
    /// level, so a guild that was saved and closed every moon lost the fraction and corruption
    /// never advanced. Additive: a save from before it starts from the whole levels.</summary>
    public Dictionary<string, float> CorruptionPressure = new();

    /// <summary>Regions whose next corruption advance is held for one moon (sabotage). Emptied by
    /// the tick. Additive.</summary>
    public List<string> CorruptionDelays = new();

    // ── Timeline economy ─────────────────────────────────────────────────
    // Gold and materials are properties so that every loss, wherever it comes from, settles which
    // money it was (docs/eternal_academy_v1.md section 2). Spending takes restricted money first.
    private int _gold = 0;
    public int Gold
    {
        get => _gold;
        set
        {
            CampusFunds.NoteChange(_gold, value, ref RestrictedGold, ref FoundingGoldLeft);
            _gold = value;
        }
    }

    /// <summary>Building construction/upgrade cost's second resource, alongside Gold.
    /// Standard ratio is BuildingTier.StandardMaterialsPerGold. Same tier as Gold by
    /// design (dies with the timeline). Earned from fight salvage and held supply
    /// caches; a new guild is founded with SaveManager.FoundingMaterials, and a
    /// later timeline opens with SaveManager.LaterTimelineMaterials.</summary>
    public int BuildMaterials
    {
        get => _buildMaterials;
        set
        {
            CampusFunds.NoteChange(_buildMaterials, value, ref RestrictedMaterials, ref FoundingMaterialsLeft);
            _buildMaterials = value;
        }
    }
    private int _buildMaterials = 0;

    /// <summary>The part of the wallet that cannot pay for permanent construction: a later timeline's
    /// founding grant. Any other spending uses it first. Additive: 0 in an older save, whose funds
    /// all stay good for building.</summary>
    public int RestrictedGold = 0;
    public int RestrictedMaterials = 0;

    /// <summary>What is left unspent of the one founding grant that may pay for construction. The
    /// next timeline's grant is unrestricted up to this much and no further.</summary>
    public int FoundingGoldLeft = 0;
    public int FoundingMaterialsLeft = 0;

    // ── Campus projects in the field (docs/eternal_academy_v1.md section 5) ──
    /// <summary>Where each party's marked project site is, as "project|x|y", by party id. Set as a
    /// party sets out and dropped when it comes home.</summary>
    public Dictionary<string, string> ProjectLeads = new();

    /// <summary>Project proof a party is carrying, or is fighting for, as
    /// "party|project|route|state". Settled once, when that party comes home or is lost.</summary>
    public List<string> ProjectClaims = new();

    /// <summary>What a party has done that an open project asks for, as "party|event|detail|state"
    /// (CampusMilestones). Settled once, when that party comes home or is lost.</summary>
    public List<string> ProjectNotes = new();

    /// <summary>The Refectory's standing order, "lunch", "supper" or "" for none.</summary>
    public string MealPlan = "";

    /// <summary>The meal each party still carries, as "lunch:1" or "supper:2", by party id.</summary>
    public Dictionary<string, string> PartyMeals = new();

    // ── Restored landmarks and recovery (docs/eternal_academy_v1.md section 14) ──
    /// <summary>The moon the Infirmary, the recovery fight and the cleansing fight were last used in, 0
    /// for not yet. Cleared when the year turns (YearTurn).</summary>
    public int InfirmaryMoon = 0;
    public int RecoveryMoon = 0;
    public int CleansingMoon = 0;

    /// <summary>The faction chosen at the Observatory, by its id, or "" for none.</summary>
    public string StudiedFaction = "";

    /// <summary>The faction each party in the field can still read once, by party id.</summary>
    public Dictionary<string, string> PartyStudies = new();

    /// <summary>True once the Gatehouse has taken its hit, or the Library Wing has hurried a
    /// commission, this timeline.</summary>
    public bool GatehouseSpent = false;
    public bool LibraryWingSpent = false;

    /// <summary>The recovery or cleansing fight now being fought, as "kind|building", or "".</summary>
    public string CampusFight = "";

    // ── People and connections (docs/eternal_academy_v1.md section 16) ──
    /// <summary>The companion helping a campus project until the next new moon, as
    /// "companion|project|gold" or "companion|project|materials", or "" (CampusAppointments).</summary>
    public string Appointment = "";

    /// <summary>The campus connections in use this timeline, and the moon each was last used in. The moons
    /// are cleared when the year turns (YearTurn).</summary>
    public List<string> ActiveLinks = new();
    public Dictionary<string, int> LinkMoons = new();

    /// <summary>The moon in which the next spellglass costs less, 0 for none, and the fighter or ranger the
    /// Infirmary treated last, "" for none.</summary>
    public int GlassMoon = 0;
    public string TreatedMartial = "";

    // ── Charters (campus_building_upgrades_design_v1 §2b) ──────────────
    /// <summary>The doctrines this timeline has chartered at the Grand Hall, one
    /// entry per building. Per cycle on purpose: a new timeline starts with none,
    /// which is what makes the first charters of a cycle free. Additive save
    /// field; old cycles deserialize empty.</summary>
    public List<CharterEntry> Charters = new();

    /// <summary>How many charters this timeline has filled. The first Slots fills
    /// are free; every fill past that is a refit (Charters.RefitMaterials, in force
    /// from the next lunation). Unseating never refunds a fill, so clearing and
    /// refilling cannot dodge the refit.</summary>
    public int CharterFillsUsed = 0;

    /// <summary>Crucible of Storms T1 (Fronts): the element the weather favours
    /// this timeline, "Fire" / "Ice" / "Storm" / "Earth", or "" for none. Every
    /// Elementalist in the guild opens a fight with 1 attunement in it. Set at the
    /// School Seats panel. Additive; old cycles read "".</summary>
    public string CrucibleFront = "";

    /// <summary>What each other school seat was set to for this timeline: building id to choice
    /// (SchoolSeats.ChoicesAt). A seat that is missing here uses its first choice.</summary>
    public Dictionary<string, string> SeatChoices = new();

    /// <summary>What the Collegium lent each party in the field: party id to card left, card lent,
    /// companion, stance left and stance lent, with a bar between them (Collegium.Pack).</summary>
    public Dictionary<string, string> SeatLoans = new();

    // ── Portal strikes (TeleportSigil.cs) ──────────────────────────────
    /// <summary>Kingdom id → how much of the Teleport Sigil's pattern it has
    /// learned (0 to TeleportSigil.KnowledgeToStrike). Additive; old cycles
    /// read empty.</summary>
    public Dictionary<string, int> PortalKnowledge = new();

    /// <summary>A portal strike owed: the attacking kingdom, or "" for none.
    /// Mirrors PendingCastleAssaultKingdomId.</summary>
    public string PendingPortalStrikeKingdomId = "";

    /// <summary>True while the owed strike's fight is in progress, so a reload
    /// mid-combat leaves it owed rather than resolved.</summary>
    public bool PortalStrikeLaunched = false;

    /// <summary>
    /// Card upgrade currency. In-cycle power, so it dies with the timeline.
    /// </summary>
    public int ArcaneSplinters = 0;

    /// <summary>Guild supply stores (docs/supply_cache_spec_v1), harvested each
    /// lunation from guild-controlled supply caches (SupplyCacheSystem.Tick,
    /// banked directly: strategic income is never expedition-carried), and
    /// bargained in negotiation deals (DealTerm.SuppliesDelta; deal GAINS ride
    /// with the expedition as SuppliesEarned and bank on extraction). Same tier
    /// as Gold; dies with the timeline.</summary>
    public int Supplies = 0;

    /// <summary>One-shot flag for the supply-cache fog migration (v1 seeded
    /// caches Discovered; v1.1 hides them until earned, see
    /// SupplyCacheSystem.MigrateFog). True on fresh v1.1+ seeds.</summary>
    public bool SupplyCacheFogApplied = false;

    // ── W3: emergency-extraction debt ────────────────────────────────────
    /// <summary>Lunations the party owes for straggling home from an emergency
    /// extraction (claude/expedition_window_sliding_v1 §2.3). Set by
    /// ExpeditionManager.EmergencyExtract; consumed (advanced on the calendar
    /// WITH the full per-lunation world tick) by StrategicView on the next
    /// return to the strategic map. Serialized so quitting between extraction
    /// and return can't dodge the time cost.</summary>
    public int PendingStraggleLunations = 0;

    /// <summary>Human-readable "since your last sortie" strategic news: siege /
    /// warfront outcomes appended by KingdomTickSimulation on each lunation tick.
    /// Rendered by StrategicView's HUD on return to the map, then cleared at the
    /// top of the next Deploy (the player has read them). Serialized so the news
    /// survives the deploy → expedition → return scene round-trip and a quit.</summary>
    public List<string> PendingSiegeReports = new();

    /// <summary>One line of map news, in <see cref="PendingSiegeReports"/>. The field keeps its first
    /// name for old saves' sake: it holds every kind of news now, not only sieges.</summary>
    public void AddNews(string line)
    {
        PendingSiegeReports ??= new List<string>();
        PendingSiegeReports.Add(line);
    }

    /// <summary>Active warfronts, the visible, intervenable form of a siege.
    /// Opened / advanced / resolved by KingdomTickSimulation on the lunation tick;
    /// rendered and deployed-into by StrategicView.</summary>
    public List<Warfront> Warfronts = new();

    /// <summary>Phase 3 explore: per-city district content + reveal/clear progress
    /// for NPC cities visited this cycle. Keyed by CityExploreState.CityId. Written
    /// by CityExploreService / WorldAtlas3D as the player scouts a city; read on
    /// re-entering the same city. Cycle-scoped (the world reseeds each cycle).
    /// Additive save field, no SaveManager version bump.</summary>
    public List<CityExploreState> CityExplore = new();

    /// <summary>K3 hiring halls: per-city candidate stock, lazily refreshed each
    /// lunation when the hall is opened (HiringHallService). Keyed by the same
    /// CityExploreService.CityId convention as CityExplore. Cycle-scoped (the
    /// world reseeds each cycle). Additive save field, no version bump.</summary>
    public List<HiringHallState> HiringHalls = new();

    /// <summary>Q4 city markets: per-city item stock, same lifecycle and key
    /// convention as HiringHalls (CityMarketService). Additive, no bump.</summary>
    public List<CityMarketState> CityMarkets = new();

    /// <summary>Deploy-flow streamline: consumable kinds (ItemDefinition ids) the
    /// player has UNCHECKED on the deploy drawer's loadout. Default empty = carry
    /// everything (today's behaviour); exclusions persist across sorties this
    /// cycle. Additive, no bump.</summary>
    public List<string> ExcludedConsumableIds = new();

    /// <summary>Phase 3 contracts boards: per-city posted contracts (the Quests
    /// service), same CityId + lazy-refresh convention as CityMarkets. Additive
    /// save field: no version bump.</summary>
    public List<CityContractBoardState> CityContractBoards = new();

    /// <summary>Phase 3 explore: a district FIGHT launched from a visited city
    /// round-trips through the combat scene; these record WHICH district so the
    /// strategic scene's return consume (StrategicView.ConsumeDistrictFightReturn)
    /// can clear it on victory and land the player back inside the same city.
    /// CityId follows the CityExploreService.CityId convention; empty = no fight
    /// pending. Serialized so the round-trip survives a mid-combat save; a stale
    /// pending id with no router return (mid-combat reload) is dropped harmlessly:
    /// the district simply stays live. Additive save fields, no version bump.</summary>
    public string PendingCityFightCityId = "";
    public int PendingCityFightDq = 0;
    public int PendingCityFightDr = 0;

    /// <summary>Warfront the player is currently deployed to intervene in (empty =
    /// none). Set when an intervention deploy launches; consumed by StrategicView
    /// on return, applying the expedition outcome to the front. Serialized so the
    /// intervention survives the deploy → expedition → return round-trip.</summary>
    public string PendingWarfrontId = "";

    /// <summary>Which side the pending intervention is fighting for.</summary>
    public WarfrontSide PendingWarfrontSide = WarfrontSide.Defend;

    /// <summary>The province the pending intervention went to defend or take (provinces
    /// PV3a, Warfront.ProvinceId), so a front that has moved on to another province by the
    /// party's return is not swung. Empty for a cache siege, and for a front opened before
    /// fronts walked. Additive save field, no version bump.</summary>
    public string PendingWarfrontProvinceId = "";

    /// <summary>Set by ExpeditionManager once the besieging stronghold is broken
    /// (a combat won during a warfront-intervention run). The intervention counts
    /// as a success only if the stronghold was cleared AND the party extracted.
    /// Read + reset by StrategicView on return. Serialized so it survives the
    /// combat-scene round-trips within the expedition.</summary>
    public bool WarfrontStrongholdCleared = false;

    /// <summary>How the intervention's outing ended, for a guild closed before the map read it: 1 came
    /// home, 2 did not, 0 not ended. The live hand-off is RunResultData, which is memory only. Additive.</summary>
    public int PendingWarfrontRun = 0;

    // ── Run stats (this cycle only) ──────────────────────────────────────
    // Lifetime totals are derived from EternalLedger.LoopHistory + this.
    public int TotalRuns = 0;
    public int RunsWon = 0;
    public int RunsLost = 0;
    public int TotalGoldEarned = 0;
    public int TotalEncountersWon = 0;

    // ── Companions (timeline people) ─────────────────────────────────────
    // Roster is tier 2: they are inhabitants of this timeline. Their arc
    // MILESTONES anchor into EternalLedger.RenownAnchors / MetaFlags so the
    // loom remembers them even when the timeline forgets.
    public List<Companion> Companions = new();
    public List<string> ActivePartyCompanionIds = new();
    public int MaxPartySize = 2;

    // ── Expedition v2: the split forces (2026-09-21 ruling) ──────────────
    // The castle parks and becomes a mobile anchor; a separate field party
    // travels to known anchors (cities, shard zones, built waypoints, the
    // parked castle) and dives the POIs around them. Every field below is
    // additive with a safe default, so pre-feature saves load clean and are
    // backfilled lazily by ExpeditionAnchors.BackfillPostings. No SaveManager
    // version bump. See docs/expedition_bastion_and_field_party_handoff_v1.md.

    /// <summary>Where the fortress is parked on the world, or -1,-1 before it
    /// has taken the field this cycle. A parked castle is a supply anchor and
    /// a field-party destination, which is what gives parking its weight.</summary>
    public int CastleX = -1;
    public int CastleY = -1;

    /// <summary>Absolute day the castle is next free to be ordered. A sortie
    /// costs days in proportion to the fuel it burned, charged when it ends
    /// (WorldClock.SortieDays); until then the fortress is "still out there".
    /// 0 means free.</summary>
    public int CastleBusyUntilDay = 0;

    /// <summary>RETIRED 2026-09-29, when the resupply began counting days
    /// directly; kept so old saves load and always written 0.
    /// Was: days accrued toward the next resupply lunation while parked.
    /// CastleRepairLunations stays the number every reader knows; this is how
    /// it ticks under the day clock: one lunation per DaysPerLunation days,
    /// counted from the day the camp was made rather than from the next new
    /// moon.</summary>
    public int CastleRepairDayAccum = 0;

    /// <summary>True while the fortress is parked in the field rather than at
    /// dock. Ruled 2026-09-21: running the furnace dry parks the castle where it
    /// stands, it becomes a waypoint there, and it refuels on the next sortie.
    /// A parked castle also owns a StagingPoint with Source "Castle", which is
    /// what makes the whole existing deploy, marker and supply-anchor machinery
    /// treat it as a launch point without a parallel system.</summary>
    public bool CastleParked = false;

    /// <summary>Lunation the castle parked on, for the run log and the HUD.</summary>
    public int CastleParkedLunation = 0;

    /// <summary>DAYS of resupply still owed before the fortress can sortie
    /// again (ruled 2026-09-29; it counted lunations before, and the name is
    /// kept so saves load: an old save's 1 to 6 reads as that many days). Set on parking from how badly the hull was damaged: a pristine
    /// castle is ready next lunation, a battered one sits while work crews
    /// teleport in and rebuild it.
    ///
    /// <para>This is the cost of pushing past a dry furnace, and the reason the
    /// player cannot simply force-march the castle wherever they like. While it
    /// is above zero the castle is EXPOSED: its staging point is unavailable, the
    /// crews are in the open, and the resupply is a target.</para></summary>
    public int CastleRepairLunations = 0;

    /// <summary>True while work crews are teleporting in to refuel, restock,
    /// repair and carry the hold home. The vulnerable window.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool CastleExposed => CastleParked && CastleRepairLunations > 0;

    /// <summary>Kingdom whose soldiers fell on the camp and are owed a tactical
    /// castle defence, or empty. The assault's strategic cost is applied the
    /// moment it lands, so leaving this unanswered sets the player back rather
    /// than letting them off; this only records that a FIGHT is still owed.
    /// See CastleThreats.</summary>
    public string PendingCastleAssaultKingdomId = "";

    /// <summary>True between launching a castle defence and landing back on the
    /// strategic map. Distinguishes "a fight is owed" from "a fight is being
    /// fought", so a mid-combat reload cannot be mistaken for a resolved one.
    /// Serialized for exactly that reason.</summary>
    public bool CastleDefenseLaunched = false;

    /// <summary>Fuel in the furnace between sorties. Needed because a march is
    /// ordered from the strategic map, where no ExpeditionManager exists to own
    /// StepsRemaining. Written when the castle parks, refilled when the resupply
    /// completes, and spent by CastleMarch.</summary>
    public int CastleFuel = 0;

    /// <summary>Tank capacity as of the last sortie, including castle type, crew
    /// and module bonuses. Stored rather than recomputed so the strategic map can
    /// show a truthful gauge without standing up the whole expedition rig.</summary>
    public int CastleMaxFuel = 0;

    /// <summary>Spoils the fortress carries but has not banked. Filled by
    /// parking, emptied by a recall (and later by a field party courier run).</summary>
    public CastleHold CastleHold = new();

    /// <summary>The fortress's frozen run, when it is in the field and the
    /// scrying table is watching something else. Additive save field with a safe
    /// default, like the rest of the split-forces block: a pre-feature save
    /// deserializes to "not in the field", which is correct.</summary>
    public SortieState CastleSortie = new();

    /// <summary>Everything that has reached the wizard at the stone this cycle.
    /// Notes wait here unread; messengers and sendings are logged here read, so
    /// the desk can show what was said after the moment has passed.</summary>
    public List<ScryMessage> ScryInbox = new();

    /// <summary>Rumours about places this reading: the knowledge ladder's Rumored stage
    /// (docs/knowledge_ladder_spec_v1.md, section 3). A lead goes once its place is
    /// Sighted (LeadService.Prune). Additive: a save from before the ladder reads as
    /// no leads.</summary>
    public List<Lead> Leads = new();

    /// <summary>Knowledge ladder L4b1 (spec section 14, D218): each rumor source's record
    /// for the reading (a kingdom's talk) and each settlement's last talk (the once-a-
    /// lunation rule). Additive: a save from before L4b reads as no records.</summary>
    public List<LeadRecord> LeadRecords = new();

    /// <summary>The interval between the Sundering and the first new moon (Standing
    /// Orders, docs/standing_orders_o1_interval_rules_v1.md): whether it is being walked,
    /// its route, and whether the door is set. Additive: a save from before the interval
    /// reads as not walking.</summary>
    public IntervalState Interval = new();

    /// <summary>Field parties operating away from the castle. Iterated by the
    /// turn loop from day one even while MaxFieldParties is 1, so unlocking
    /// another party is a data change rather than a refactor.</summary>
    public List<FieldParty> FieldParties = new();

    /// <summary>The party whose outing the player is in, or "" on the strategic map. A load with this set
    /// goes back to the field instead of the map (SortieResume). Additive.</summary>
    public string PlayingPartyId = "";

    /// <summary>How many field parties may be fielded at once. Baseline 1;
    /// the Grand Hall raises it (BuildingEffectApplier).</summary>
    public int MaxFieldParties = 1;

    /// <summary>Built waypoints: the consumable access the castle conjures
    /// over a discovered POI. Permanent anchors are NOT stored here; they come
    /// from World.StagingPoints and World.ShardZones through
    /// ExpeditionAnchors.All.</summary>
    public List<Waypoint> Waypoints = new();

    /// <summary>Field Party v1 (2026-09-24): the lunation each kingdom last
    /// granted an audience (Seek audience), keyed by kingdom id. One table per
    /// court per moon; a court that saw you yesterday does not sit again today.</summary>
    public Dictionary<string, int> LastAudienceLunation = new();

    /// <summary>Recruitment through the field (2026-09-27): the sites and
    /// courts that have already made their one offer ("militia:<zone>",
    /// "retainer:<kingdom>"), so a garrison held forever does not raise a
    /// militia every third moon.</summary>
    public List<string> FieldOffersMade = new();

    /// <summary>A fight owed at a posting (2026-09-28): soldiers came for a
    /// posted force in hostile country. Offered on the strategic map as
    /// stand or yield, the castle defence's shape. One at a time.</summary>
    public string PendingPostingAssaultForceId = "";
    public string PendingPostingAssaultKingdomId = "";
    public bool PostingDefenseLaunched = false;

    /// <summary>This lunation's expedition budget: one castle move plus K
    /// field dives (ruling 2026-09-21). Keeps map reveal on the 12-lunation
    /// clock while holding POI throughput near a radius-12 sortie's.</summary>
    public ExpeditionTurnState ExpeditionTurn = new();

    // ── Equipment armory ─────────────────────────────────────────────────
    /// <summary>
    /// Items are timeline loot; they die with the cycle. (Future option:
    /// named relics that can be essence-anchored into the ledger.)
    /// </summary>
    public ArmoryData Armory = new();

    /// <summary>castle_defense_v1 (mobile fortress F5/F6): installed castle module ids in station
    /// order. Backfilled by CastleLoadout when empty. Additive: until 2026-12 it sat on the
    /// envelope, which is never written, so a chosen loadout was lost on every load.</summary>
    public List<string> CastleModules = new();

    // ── Constructed deck (in-cycle power) ────────────────────────────────
    /// <summary>
    /// Owned card copies, upgrades, grafts, and the active-deck loadout.
    /// Rebuilt each cycle from the unlocked pool (which lives in the
    /// ledger). Seeded by StarterDeckLoader at cycle start.
    /// </summary>
    public PlayerDeckSave PlayerDeck = new();

    /// <summary>Minimum cards that must remain in the deck.</summary>
    public int MinDeckSize = 10;

    // ── Faction signature spells (handoff section 4.6) ──────────────────
    /// <summary>The faction library: a bounded, curated set of blueprints
    /// drawn from the collection, carrying POOL-LEVEL upgrade tiers so an
    /// upgrade propagates to every wizard referencing the spell. Deliberately
    /// a third tier rather than an alias of PlayerDeck: per-copy OwnedCard
    /// tiers cannot express propagation, and aliasing would make every card
    /// added for an ally bloat the player's own draws. See SignaturePool.cs
    /// and the pressure test, finding 4.</summary>
    public SignaturePoolState SignaturePool = new();

    /// <summary>Signature slots the player has granted to allied wizards, one
    /// entry per companion who has any. Bounded by slot count and a rarity
    /// point budget (ruling 3, 2026-09-21).</summary>
    public List<WizardSignatureSlots> SignatureGrants = new();

    /// <summary>
    /// Which Regalia the player chose to bring into THIS cycle. Ownership is
    /// permanent and lives on EternalLedger.RegaliaBlueprintIds; this is only
    /// the loadout decision, so it is wiped with the timeline and re-made at
    /// the start of every cycle. Bounded by RegaliaService.MaxCarry (K), which
    /// scales with shards collected. See docs/progression_card_acquisition_v1.md §6c.
    /// </summary>
    public List<string> CarriedRegaliaIds = new();

    /// <summary>
    /// Cards minted from the Arcane Library this cycle. The per-cycle cap is what
    /// stops minting from trivialising the draft and flattening the reseed: you can
    /// rebuild your core, not your whole deck. Resets with the timeline, because the
    /// budget is a timeline resource; the KNOWLEDGE that makes minting possible is
    /// what persists. See docs/progression_card_acquisition_v1_2.md.
    /// </summary>
    public int MintsThisCycle = 0;

    /// <summary>Cards the Scriptorum's Refinement doctrine has perfected this
    /// timeline (design §15; one allowed). Additive save field.</summary>
    public int RefinementsUsed = 0;

    // ── Overworld magic (S1) ─────────────────────────────────────────────
    /// <summary>Known/prepared overworld spells, Essence pool, scrolls,
    /// beacons. Spell knowledge is timeline knowledge; it dies with the cycle.
    /// See overworld_spell_system_v1_1 §5/§13 and GrimoireState.cs.</summary>
    public GrimoireState Grimoire = new();

    /// <summary>The castle's maneuvers (docs/provinces_v1_9_bastion.md, PV4): the font's
    /// Essence, what is armed for the next march or camp, the last march, the fronts a
    /// spell holds still and the forward camp. Additive: a save from before PV4 reads as
    /// a full font with nothing armed.</summary>
    public CastleManeuverState Maneuvers = new();

    /// <summary>The Keeper who hunts the castle (docs/provinces_v1_10_keeper.md, PV6):
    /// awake or not, where it stands, where it believes the castle is, its next card.
    /// Additive: a save from before PV6 reads as a Keeper still asleep.</summary>
    public KeeperState Keeper = new();

    /// <summary>The guild's army (docs/provinces_v1_12_troops.md, PV7): the troop lines it has
    /// raised, with where each was raised, its strength, its battles and its doctrine.
    /// Additive: a save from before PV7 reads as an army of no lines.</summary>
    public ArmyState Army = new();

    // ── Faction reputation (the timeline forgets) ────────────────────────
    public Dictionary<string, int> FactionReputation = new();

    // ── Narrative state (timeline-scoped) ────────────────────────────────
    /// <summary>
    /// One-shot narrative events completed in THIS timeline. Cross-loop
    /// story lives in EternalLedger.MetaNarrativeFlags instead.
    /// </summary>
    public List<string> CompletedEvents = new();

    /// <summary>Story/chain flags set by encounter choices in THIS timeline
    /// (EncounterChoice.SetFlags routes here). Kept separate from
    /// CompletedEvents so an encounter id can never collide with a flag and
    /// wrongly filter the pool. Read by choice gating (RequiredFlag).
    /// Cross-loop story still lives in EternalLedger.MetaNarrativeFlags.</summary>
    public HashSet<string> WorldFlags = new();

    /// <summary>True if the given timeline flag is set (null/empty = false).</summary>
    public bool HasFlag(string flag) =>
        !string.IsNullOrEmpty(flag) && WorldFlags.Contains(flag);

    /// <summary>Set a timeline flag (idempotent). Returns true if newly added.</summary>
    public bool SetFlag(string flag) =>
        !string.IsNullOrEmpty(flag) && WorldFlags.Add(flag);

    // ── The chronicle (wire items C1 and C5, docs/story_wiring_v1.md) ────
    /// <summary>Chronicle panels waiting for a quiet moment (C1 rule 6), oldest first. A beat
    /// writes its flags when it fires and its panel waits here, so a crash or a scene change
    /// cannot lose it. Drained one at a time by ChronicleScheduler.DrainIfQuiet. Dies with the
    /// timeline, except panels from Eternal beats, which SaveManager.BeginNewCycle carries
    /// over. Additive save field, no version bump.</summary>
    public List<ChronicleQueued> ChronicleQueue = new();

    /// <summary>This reading's deed tally (C5): "field", "table" and "road", counted by
    /// ChronicleScheduler.RaiseDeed. The seat arcs read the two least-done deeds. New each
    /// reading by construction. Additive save field, no version bump.</summary>
    public Dictionary<string, int> ReadingDeeds = new();

    // ── Phase 3+ stubs (carried over; all timeline-scoped) ───────────────
    /// <summary>Shardfall H6d: the world rules this timeline is played under (fragment keys).
    /// Chosen as the timeline begins, kept through every year of it. Additive.</summary>
    public List<string> AscensionRules = new();

    /// <summary>Shardfall H6d (axiom): realms owed an extra turn at the next new moon, one for
    /// each overworld spell the guild cast this moon. Additive.</summary>
    public int AscensionAnswers = 0;

    public int SeasonalThreatLevel = 0;
}
