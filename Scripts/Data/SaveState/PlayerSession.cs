using System.Collections.Generic;

// ============================================================
// PlayerSession.cs
//
// Purpose:        Process-wide scratchpad holding the active
//                 wizard's school choice and debug-mode flags
//                 for the current run. Lives outside save data
//                 so toggles can be flipped without writing to
//                 disk.
// Layer:          Data
// Collaborators:  ClassSelectUi.cs / CampusScreen.cs (writers),
//                 CombatManager.cs, OverworldRunManager.cs (readers)
// See:            README §6 (Debug flags)
// ============================================================

/// <summary>
/// Per-process active-run scratchpad. Holds school selection, run-scoped
/// feature flags unlocked by campus buildings, debug-mode flags, and the
/// disenchant splinter bonus accumulated from building tiers.
/// Distinct from save data: nothing here persists to disk.
/// </summary>
public static class PlayerSession
{
    /// <summary>
    /// When starting a new game from the campus screen, store the selected slot
    /// here so the NewGameScreen can write the new save to the correct slot.
    /// </summary>
    public static int PendingNewGameSlot = -1;

    /// <summary>Founding scenario id chosen on the NewGameScreen, carried for the
    /// OnComplete host path (which creates the save itself). EnsureCycleWorld reads
    /// it as a fallback when the ledger's FoundingScenario is still unset. Empty
    /// otherwise; not run state, so ClearRunState leaves it alone.</summary>
    public static string PendingStartScenarioId = "";

    /// <summary>One-shot: set by CampusScreen when leaving the campus for the world,
    /// consumed by StrategicView to open the atlas framed on the home city and swoop
    /// out to the overview (Phase 2, Stage 2, the "ascend" transition). Not run
    /// state; a UI hand-off flag, so ClearRunState leaves it alone.</summary>
    public static bool ZoomFromHomeOnOpen = false;

    /// <summary>One-shot: open the strategic scene IN CITY VIEW (the hub state,
    /// 2026-08-19). Set on cold boot, on guild founding, and when a city-entered
    /// utility screen (deck editor / card library / upgrade) warps back; consumed
    /// by StrategicView.BuildAtlas3D, which snaps to the home tile and enters city
    /// mode instead of framing the world overview. Wins over ZoomFromHomeOnOpen
    /// when both are set. Not run state; ClearRunState leaves it alone.</summary>
    public static bool StartInCityOnOpen = false;

    /// <summary>True while the campus is open as an IN-WORLD OVERLAY hosted by the
    /// strategic scene (Phase 2, Stage 3, the single-scene merge): no scene swap, the
    /// atlas sits hidden beneath. The campus draws its own chrome, so the global HUD
    /// hides while this is set. Not run state.</summary>
    public static bool CampusOverlayOpen = false;

    /// <summary>True while the player is on an active expedition run.
    /// Gates deck editing in DeckEditorUi.</summary>
    public static bool IsOnExpedition = false;

    /// <summary>Scrying Chambers T3 "Portent" (scrying_chambers_spec_v1 §2): armed at
    /// run start when the Scrying Chambers is tier 3+, consumed to negate the first
    /// Ambush of the run. Per-run only: reset by ClearRunState, never persisted.</summary>
    public static bool ScryingPortentAvailable = false;
    /// <summary>Currently selected wizard school. Drives starting deck composition and school-specific systems.</summary>
    public static CardSchool SelectedSchool = CardSchool.Elementalist;
    public static bool DebugMode = false;
    public static int DeckSize = 10;

    /// <summary>Gold cost to slot one card into the active deck.
    /// Base 30, reduced by buildings. Never below 0.</summary>
    public static int CardSlotCost = 30;

    /// <summary>
    /// Extra Arcane Splinters added to every disenchant yield.
    /// Accumulated from Dissolution Chamber tiers by BuildingEffectApplier.
    /// Reset to 0 by ClearRunState().
    /// </summary>
    public static int DisenchantSplinterBonus = 0;

    // ── Debug flags (only active when DebugMode = true) ─────────────────
    public static bool NoFog = false;
    public static bool UnlimitedSteps = false;
    public static bool DebugGrantStagingArmed = false;
    public static bool GodModeHP = false;
    public static bool StartWithGold = false;
    public static bool StartWithSplinters = false;
    public static bool SkipDeployment = false;

    /// <summary>U3 "stop" (units doc §5): when set, every enemy trigger opens an
    /// interactive priority window even with no Reaction card in hand. The test
    /// lever for watching the stack pause; normal play leaves this off so
    /// auto-pass costs zero clicks.</summary>
    public static bool DebugStopOnTriggers = false;

    /// <summary>Debug launcher loadout block (2026-09-28): per companion id, an
    /// item definition id to field as the weapon this fight, and a stance id to
    /// open in. Applied at spawn, never written to the armory or the save. Read
    /// only while DebugCombat is set; cleared by the launcher on every launch.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, string> DebugWeaponOverride = new();
    public static readonly System.Collections.Generic.Dictionary<string, string> DebugStanceOverride = new();

    /// <summary>R22 damage-preview self-check: when set, every real player cast
    /// re-runs the CombatSim preview for that same cast and, after it resolves,
    /// logs whether the predicted per-enemy HP loss matched the actual delta.
    /// A "[PreviewSelfCheck] DESYNC …" line means the preview and the live
    /// resolver diverged. It is the maintenance guard that replaces a second test
    /// suite. Off in normal play (adds a sim run + a 0.5s deferred compare per
    /// cast). Reaction/trigger damage landing within that window can log a
    /// benign mismatch, so read DESYNC lines in that light.</summary>
    public static bool DebugPreviewSelfCheck = false;

    // ── Stack stops (combat_ui §7c, V3) ─────────────────────────────────
    // Per-trigger-type "stop" toggles set from the stack strip header. This is the
    // digital-card-game full-control pattern. A set stop opens an interactive
    // priority window for that category even with no Reflex card in hand.
    // Player-facing (NOT debug-gated); kept in settings.cfg by SettingsManager.
    public static bool StopOnStrikes = false;
    public static bool StopOnEnemyAbilities = false;
    public static bool StopOnItemProcs = false;

    /// <summary>Set by CombatDebugLauncher: this fight was launched standalone, so
    /// win/lose/forfeit returns to the campus instead of the (absent) overworld
    /// run. Reset on return. Prevents the blank-screen exit from a debug fight.</summary>
    public static bool DebugCombat = false;

    /// <summary>Debug launcher checkbox (stage C5): offer Withdraw in this debug
    /// fight, which is otherwise field-only. Read only while DebugCombat is set.
    /// Set by the launcher on every launch, cleared on return.</summary>
    public static bool DebugAllowWithdraw = false;

    /// <summary>Set by NegotiationDebugLauncher: this table was launched standalone
    /// from the hub. NegotiationManager reads NegotiationDebug overrides while it is
    /// set, records nothing to the Hall of Records, and returns to the hub on close.
    /// Reset on return.</summary>
    public static bool DebugNegotiation = false;

    // ── Battlefield debug injectors (set by CombatDebugLauncher) ─────────
    /// <summary>When non-empty, HexGridManager.ActiveMapEvents appends a synthetic
    /// MapEventDef of this kind (hazard_patch / hazard_spreads / ring_closes)
    /// so E4 map events can be exercised on ANY launched map, not just cauldron.
    /// Cleared on return to campus.</summary>
    public static string DebugMapEventKind = null;
    public static string DebugMapEventElement = "fire";

    /// <summary>battlefield_variety_spec_v1 §3: when non-empty, HexGridManager uses the
    /// recipe deployment with this id instead of rolling one (ForcedDeploymentId).
    /// Ids not on the launched recipe fall back to the roll with a warning.
    /// Cleared on return to campus.</summary>
    public static string DebugDeploymentId = null;

    /// <summary>Debug launcher: "barrier" forces a wall across the board, "none"
    /// forbids one, null rolls as a real fight does (stage C8). Read only while
    /// DebugCombat is set. Set by the launcher on every launch, cleared on return.</summary>
    public static string DebugObstruction = null;

    /// <summary>Debug launcher: an encounter template id forces that template,
    /// "(roll)" lets the director pick as a real fight would, null uses none
    /// (stage PC1). Read only while DebugCombat is set. Set by the launcher on
    /// every launch, cleared on return.</summary>
    public static string DebugTemplateId = null;

    /// <summary>Debug battlefield seed. Zero rolls a fresh map on launch.</summary>
    public static int DebugMapSeed;

    /// <summary>When set, HexGridManager.EnforceHazardCap is skipped so the
    /// guarantee-pass hazard trim can be A/B-compared against an uncapped map.</summary>
    public static bool DebugDisableHazardCap = false;

    /// <summary>CombatDebugLauncher: extra map objects to spawn near the arena centre
    /// for isolated E3 testing (each entry is a MapObjectCatalog kind). Cleared on return.</summary>
    public static List<string> DebugMapObjects = null;

    // Force a specific POI type for the next encounter (-1 = no override)
    public static int ForceNextEncounterType = -1;

    // ── Scripted fights (C4, docs/prologue_script_v1.md section 7, hook a) ──
    // Set by PrologueDirector.Launch before a prologue fight and cleared when it returns
    // (PrologueDirector.ClearScriptedSession). Session state, never saved.
    /// <summary>Card ids the wizard fights with instead of the save's deck, or null.</summary>
    public static List<string> ScriptedDeck = null;
    /// <summary>Card ids flagged Innate on one matching instance each, so the opening
    /// hand is exactly these.</summary>
    public static List<string> ScriptedInnate = null;
    /// <summary>The school the wizard plays for the fight, or null for the save's.</summary>
    public static CardSchool? ScriptedSchool = null;
    /// <summary>The wizard fights alone: no companions and no companion cards.</summary>
    public static bool ScriptedWizardOnly = false;

    // ── Feature flags ────────────────────────────────────────────────────
    // Populated by BuildingEffectApplier.CalculateRunBonuses() via SetFeature().
    // Also populated by BuildingEffectApplier.ApplyCampusEffects() so campus
    // screens (upgrade, deck editor) can read flags without starting a run.
    // Cleared by ClearRunState() before each new run.
    private static readonly HashSet<string> _activeFeatures = new();

    /// <summary>
    /// Activate a named feature flag. Called by BuildingEffectApplier when
    /// iterating UnlocksFeatures on each built building tier.
    /// </summary>
    public static void SetFeature(string feature)
    {
        if (!string.IsNullOrEmpty(feature))
            _activeFeatures.Add(feature);
    }

    /// <summary>Returns true if the named feature is currently active.</summary>
    public static bool HasFeature(string feature) => _activeFeatures.Contains(feature);

    /// <summary>
    /// Clear all run-scoped state. Call before BuildingEffectApplier runs
    /// at the start of each run so stale flags don't carry forward.
    /// </summary>
    public static void ClearRunState()
    {
        ClearBuildingBonuses();
        ForceNextEncounterType = -1;
        ScryingPortentAvailable = false;
    }

    /// <summary>
    /// Clear only what BuildingEffectApplier sets on campus, before it sets it again. A screen
    /// that recounts the buildings calls this one: it can be opened mid-run, where
    /// ClearRunState would also drop the forced next encounter and the scrying portent.
    /// </summary>
    public static void ClearBuildingBonuses()
    {
        _activeFeatures.Clear();
        DisenchantSplinterBonus = 0;
        CardSlotCost = 30;
    }

    /// <summary>Mobile Fortress §4 (Chronomancer / Hourglass Redoubt): moves left
    /// this sortie that burn a flat cost. Set ONLY on a fresh deploy (from the castle
    /// def), NOT reset on a combat return, so the quirk survives round-trips. Hence
    /// it is deliberately NOT cleared in ClearRunState (which runs on every deploy).
    /// Decremented at the charge site.</summary>
    public static int ChronoFlatMovesLeft = 0;

    /// <summary>The Third Eye's portent was spent this sortie. Reset on a fresh
    /// deploy only (like ChronoFlatMovesLeft), so returning from a fight does not
    /// re-arm it: the portent is once per expedition, as its text says.</summary>
    public static bool ScryingPortentSpentThisSortie = false;

    // ── Wizard expedition HP carry (K2.5 symmetry, 2026-07-29) ───────────

    /// <summary>The wizard's in-combat HP carried between fights of the same
    /// expedition, mirroring <c>Companion.ExpeditionHP</c>. The playtest
    /// asymmetry was that companions carried battle damage while the wizard
    /// reset to full every fight. −1 = not carrying (next fight fields at
    /// full). Written on combat victory, applied at wizard spawn, reset on a
    /// fresh deploy, quarter-healed by rest sites, cleared (full) by outposts.
    /// Deliberately NOT reset in ClearRunState, which runs on every
    /// ExpeditionManager._Ready including combat returns, which would defeat
    /// the carry.</summary>
    public static int WizardExpeditionHP = -1;

    /// <summary>castle_defense_v1: rounds shaved off the wizard's waystone arrival in
    /// an ambush defence, from the Wardroom crew station. Set at deploy by
    /// ExpeditionManager; 0 outside a sortie.</summary>
    public static int AmbushWizardDelayReduction = 0;

    /// <summary>MaxHealth recorded alongside <see cref="WizardExpeditionHP"/> so
    /// overworld rest sites can heal a fraction without reaching into combat
    /// data.</summary>
    public static int WizardExpeditionMaxHP = 20;

    // ── Expedition deploy handoff (strategic view → expedition scene) ────

    /// <summary>Offset column of the staging point the next expedition launches from.</summary>
    public static int ExpeditionStagingCol = -1;

    /// <summary>Offset row of the staging point the next expedition launches from.</summary>
    public static int ExpeditionStagingRow = -1;

    /// <summary>Window radius for the next expedition (0 = use ExpeditionManager default).</summary>
    public static int ExpeditionWindowRadius = 0;

    /// <summary>Which force the next run drives. Expedition v2 splits the two:
    /// the fortress sorties to explore and relocate, and a FIELD PARTY travels
    /// to a known anchor and walks the POIs around it.
    ///
    /// <para>A handoff static rather than a save field on purpose. It is read
    /// once in ExpeditionManager._Ready and never referenced again, exactly like
    /// ExpeditionStagingCol beside it; putting it in the save would make a
    /// transient scene-change argument look like durable state.</para>
    ///
    /// <para>Deliberately NOT reset by ClearRunState: that runs AFTER the deploy
    /// handoff is read, so clearing it there would be harmless but misleading.
    /// StrategicView.Deploy sets it explicitly on BOTH paths instead, so a stale
    /// Field cannot leak into the next castle sortie.</para></summary>
    public static ExpeditionRunKind ExpeditionRunKind = ExpeditionRunKind.Castle;

    /// <summary>Which field party is out, when ExpeditionRunKind is Field. Empty
    /// on a castle sortie. Named rather than assumed, because MaxFieldParties is
    /// a campus upgrade and the turn loop already iterates the list.</summary>
    public static string ExpeditionFieldPartyId = "";

    /// <summary>Field Party v1 (2026-09-24), "Seek audience": a negotiation
    /// encounter id the expedition scene should open at once on a fresh field
    /// deploy, before the party takes a step. Set by StrategicView from a seat
    /// or a contacted city; consumed and cleared by ExpeditionManager. A scene
    /// argument, not save state, so it lives here beside the run kind.</summary>
    public static string AudienceEncounterId = "";

    /// <summary>The kingdom whose court the audience is with; becomes
    /// NegotiationContext.OriginKingdomId so standing and echoes route.</summary>
    public static string AudienceKingdomId = "";

    /// <summary>Set when the expedition scene is being reloaded because the
    /// SCRYING TABLE was aimed at a different force, rather than because a new
    /// expedition is launching.
    ///
    /// <para>The distinction matters at exactly one place: a fresh deploy resets
    /// carried HP, opens a run journal and rolls fresh weather, and a force the
    /// table is returning to must get none of that. It is the same fork the
    /// combat round-trip makes with EncounterRouter.HasPendingReturn, and it is
    /// a separate flag because the two can be true for different forces.</para>
    ///
    /// <para>Consumed and cleared by ExpeditionManager._Ready.</para></summary>
    public static bool ExpeditionTableSwitch = false;

    /// <summary>Player-facing view preference: when true, an expedition run opens
    /// directly into the 3D expedition-window view and the in-run 2D/3D toggle
    /// starts in 3D. NOT debug-gated: it is a real setting that persists for the
    /// session. Because this is a static scratchpad it survives the scene change
    /// into the overworld and across combat returns, so the choice made by the
    /// HUD toggle carries to the next deploy. Read at run start in
    /// ExpeditionManager._Ready; flipped by the HUD toggle. Default 3D
    /// (2026-08-13 ruling: every deploy lands in the 3D window; the HUD
    /// "Switch to 2D" remains as the escape hatch until the 2D expedition
    /// scene is formally retired).
    /// Deliberately NOT reset in ClearRunState: it is a view preference, not run state.</summary>
    public static bool ExpeditionView3D = true;

    /// <summary>Set true when the Grand Conjunction ends a cycle. The campus reads
    /// this on entry and begins the next cycle (with school reselection) instead of
    /// resuming the dead one. Reset to false once the new cycle is begun.</summary>
    public static bool CycleEndedByConjunction = false;

    /// <summary>Debug: when true, the strategic view charts the ENTIRE map (all tiles
    /// visible, all POIs discovered) so corruption spread and the whole world can be
    /// inspected during testing. Does not write to the save; it is purely a view override.</summary>
    public static bool DebugRevealStrategicMap = false;

    /// <summary>Debug: suppress enemy-initiated combat on expeditions (patrol ambushes / warfront
    /// interceptions), so the map can be walked freely, e.g. to reach a distant enemy capital
    /// while testing. Does not affect player-initiated combat (walking into a combat POI).</summary>
    public static bool DebugNoAmbush = false;

    /// <summary>Debug A/B switch for the 2026-10-30 exploration information slice
    /// (claude/exploration_information_gap_2026-10-30.md). When true, a sortie plays
    /// as it did before the slice: frontier lures draw as ordinary markers in the 3D
    /// view, a stride does not stop on a sighting, and high ground adds no sight. It
    /// exists so the decision audit can compare the two in one build. Not saved.</summary>
    public static bool DebugClassicExploration = false;

    /// <summary>Debug (the campus debug panel's Unlock All Classes): the founding screen opens every
    /// school, and a guild founded with it sits its stated intention's practical in the prologue, so
    /// the practical and the Sundering play that school's folio. The founding writes it onto the save
    /// (PrologueDirector.DebugAllClassesFlag), so the save keeps it after a quit. The guild still
    /// founds as an Adept.</summary>
    public static bool DebugUnlockAllClasses = false;

    /// <summary>Debug (the campus debug panel's Walk the Arc, Standing Orders O2): a guild founded with it
    /// walks the arc, chapter I in the Grand Hall instead of the founding and the interval from the gate.
    /// The founding writes it onto the save (Interval.ArcFlag), so the save keeps it after a quit.</summary>
    public static bool DebugWalkArc = false;
}