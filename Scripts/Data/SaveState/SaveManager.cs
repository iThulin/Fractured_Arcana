using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

// ============================================================
// SaveManager.cs
//
// Purpose:        Save / load engine for the three-tier schema.
//                 Owns the active save (the in-memory envelope),
//                 writes TWO files per slot:
//                   slot_N_ledger.json: EternalLedger (tier 3)
//                   slot_N_cycle.json:  CycleState (tier 2,
//                     replaced wholesale at cycle reset)
//                 SaveFiles.cs does the file work: the pair is
//                 written so a crash always leaves one readable, and
//                 a damaged save is told apart from an empty slot.
//                 v100 is a clean break: legacy slot_N.json saves
//                 are not migrated and are ignored (and removed
//                 by DeleteSlot).
//                 A rehearsal (Rehearse the Sundering, J7) plays on the
//                 active save without writing it: BeginRehearsal, and
//                 the next Load of a slot ends it (the save read back
//                 from disk drops what the rehearsal changed).
// Layer:          System
// Collaborators:  GuildSaveData.cs (envelope + shims),
//                 SaveFiles.cs (the files), SaveMigrations.cs,
//                 SessionReset.cs (what one guild must not hand the next),
//                 EternalLedger.cs, CycleState.cs (the tiers),
//                 StarterDeckLoader.cs (seeds PlayerDeck),
//                 CompanionRoster.cs, CampusScreen.cs (callers)
// See:            open_world_refactor_v1.docx §10, Save Schema;
//                 docs/save_and_session_v1.md (files, damage, quitting)
// ============================================================

/// <summary>
/// Process-wide save / load orchestrator for the three-tier schema.
/// Holds the active <see cref="GuildSaveData"/> envelope in memory and
/// persists its two halves to separate files per slot.
/// </summary>
public static partial class SaveManager
{
    private const string SAVE_DIR = "user://saves/";
    private const int MAX_SLOTS = 3;

    /// <summary>Build materials a new guild is founded with (see NewGame). Ruled 2026-12-30: less
    /// than any building costs, so the first one waits for an expedition. CampusProjectAssert holds
    /// it to that.</summary>
    public const int FoundingMaterials = 60;

    /// <summary>Build materials every later timeline opens with. They cannot pay for construction
    /// (CampusFunds), so they can stay enough to repair or rebuild with.</summary>
    public const int LaterTimelineMaterials = 150;

    /// <summary>Base gold a new guild is founded with (see NewGame). The founding
    /// scenario's StartingGold is applied on top, floored at 0: by NewGameScreen at the
    /// founding, and by <see cref="FoundingPurse"/> at every later reading.</summary>
    public const int FoundingGold = 200;

    /// <summary>The purse a reading opens with: the base founding gold plus the founding
    /// scenario's adjustment, floored at 0. U18, docs/standing_orders_first_reading_v1.md:
    /// gold and materials are timeline state, struck through with the reading they were
    /// earned in, but a new reading must not open with nothing.</summary>
    public static int FoundingPurse(StartScenario scenario) =>
        Math.Max(0, FoundingGold + (scenario?.StartingGold ?? 0));

    /// <summary>
    /// Schema version for BOTH tier files. v100 marks the three-tier era.
    /// Referenced by CycleState and EternalLedger field initializers. Raise it
    /// only with a step in SaveMigrations: a new field with a safe default
    /// needs neither.
    /// </summary>
    // v102 (2026-08-06): + CycleState.Convergence (ConvergenceState), the finale
    // progress block. Deliberately NO migration from 101 and before (ruling
    // 2026-08-06). From 102 on, saves are brought forward (SaveMigrations).
    public const int CURRENT_VERSION = 102;

    /// <summary>Canonical save serialization options, the single path every
    /// persisted structure travels. Public so round-trip assertions
    /// (CouncilSaveAssert, save-file-paranoia rule) exercise the REAL options,
    /// not a stand-in that could drift from these.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,   // a cycle file is most of a whole world: indenting it more than doubled it
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        IncludeFields = true,
    };

    // ── The active save (loaded into memory) ────────────────────────────
    public static GuildSaveData ActiveSave { get; private set; }
    public static int ActiveSlot { get; private set; } = -1;

    // ═══════════════════════════════════════════════════════════════════════
    // Save
    // ═══════════════════════════════════════════════════════════════════════
    private static bool _isDirty = false;

    public static void MarkDirty()
    {
        _isDirty = true;
        _dirtyRevision++;
    }

    /// <summary>Something changed since the last write, or the last write failed.</summary>
    public static bool IsDirty => _isDirty;

    /// <summary>Raised just before the active save is written, so a scene that holds part of the game's
    /// state itself (the field map's run) puts it into the save first. Unsubscribe in _ExitTree.</summary>
    public static event Action Saving;

    // ── A rehearsal (PrologueDirector.RehearseSundering, J7) ─────────────
    /// <summary>The save a rehearsal plays on. While it is the active save it is never written; loading a slot
    /// ends that.</summary>
    private static GuildSaveData _rehearsed;

    /// <summary>True while a rehearsal plays on the active save: it is not written.</summary>
    public static bool Rehearsing => _rehearsed != null && object.ReferenceEquals(ActiveSave, _rehearsed);

    /// <summary>The active save is not written from now on, until a slot is loaded. The caller writes it
    /// first, so the slot holds the save as it was before the rehearsal.</summary>
    public static void BeginRehearsal()
    {
        _rehearsed = ActiveSave;
        _isDirty = false;
    }

    /// <summary>
    /// Save the active data to the active slot.
    /// Call this after every run completion and campus change.
    /// </summary>
    public static bool Save()
    {
        if (ActiveSave == null || ActiveSlot < 0)
        {
            GD.PrintErr("SaveManager: No active save to write.");
            return false;
        }
        if (Rehearsing)
        {
            _isDirty = false;
            GD.Print($"SaveManager: A rehearsal is running, so slot {ActiveSlot} is not written.");
            return true;
        }

        PrepareActiveSave();
        bool written = SaveToSlot(ActiveSlot, ActiveSave);
        if (written)
        {
            _isDirty = false;   // a failed write is still owed, and the next save tries again
            SceneMoments.Restamp();
        }
        return written;
    }

    private static void PrepareActiveSave()
    {
        Saving?.Invoke();

        // Settle any outstanding permanent progression (SchoolMastery, Regalia)
        // BEFORE the write, so grants are persisted in the same atomic save.
        // Deliberately a reconciliation sweep rather than ~8 scattered award
        // calls: it cannot be missed, it self-heals after a crash, and it pays
        // retroactively on saves that predate the system. Cheap and non-throwing.
        // See docs/progression_card_acquisition_v1.md §4, §6d.
        ProgressionSweep.Run(ActiveSave);

        ActiveSave.Ledger.LastPlayedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public static void SaveIfDirty()
    {
        if (_isDirty)
            Save();
    }

    /// <summary>
    /// Write both tier files for a slot as one save (SaveFiles.Write). On the
    /// first write of a new moon the save it replaces is kept as the moon backup.
    /// </summary>
    public static bool SaveToSlot(int slot, GuildSaveData data)
    {
        if (_rehearsed != null && object.ReferenceEquals(data, _rehearsed))
        {
            GD.Print($"SaveManager: A rehearsal is running, so slot {slot} is not written.");
            return true;
        }
        if (slot < 0 || slot >= MAX_SLOTS)
        {
            GD.PrintErr($"SaveManager: Invalid slot {slot}");
            return false;
        }

        if (slot == ActiveSlot) _slotRevision++;
        EnsureSaveDirectory();

        // Both files carry the same version and the same serial.
        long serial = Math.Max(data.Ledger.SaveSerial, data.Cycle.SaveSerial) + 1;
        data.Ledger.SaveVersion = data.Cycle.SaveVersion = CURRENT_VERSION;
        data.Ledger.SaveSerial = data.Cycle.SaveSerial = serial;

        SaveSlotFiles files = Files(slot);
        string ledgerJson = JsonSerializer.Serialize(data.Ledger, JsonOptions);
        string cycleJson = JsonSerializer.Serialize(data.Cycle, JsonOptions);
        SlotInfo info = SlotInfo.Of(slot, data);

        KeepPreviousMoon(files, info);

        if (!SaveFiles.Write(files, ledgerJson, cycleJson))
        {
            GD.PrintErr($"SaveManager: Save to slot {slot} failed. The last good save still loads.");
            return false;
        }
        WriteInfo(files, info);
        GD.Print($"SaveManager: Saved slot {slot} (save {serial}, " +
                 $"ledger {ledgerJson.Length} chars, cycle {cycleJson.Length} chars)");
        return true;
    }

    // ── The slot's summary file ─────────────────────────────────────────
    // The slot list needs six values. Without this it read and built every guild's
    // whole world to show them.

    /// <summary>The slot's summary, or null unless it was written for the very files that are there now.</summary>
    private static SlotInfo ReadInfo(SaveSlotFiles files)
    {
        if (!FileAccess.FileExists(files.Info))
            return null;
        try
        {
            var info = JsonSerializer.Deserialize<SlotInfo>(SaveFiles.ReadText(files.Info), JsonOptions);
            return info != null && info.Version == CURRENT_VERSION
                   && info.LedgerSize == SaveFiles.Size(files.Ledger) && info.CycleSize == SaveFiles.Size(files.Cycle)
                ? info : null;
        }
        catch (Exception)
        {
            return null;   // the summary is a copy: without it the slot's own files are read
        }
    }

    private static void KeepPreviousMoon(SaveSlotFiles files, SlotInfo info)
    {
        SlotInfo before = ReadInfo(files);
        if (before != null && before.Moon != info.Moon)
            SaveFiles.KeepMoonBackup(files);
    }

    private static void WriteInfo(SaveSlotFiles files, SlotInfo info)
    {
        info.Version = CURRENT_VERSION;
        info.LedgerSize = SaveFiles.Size(files.Ledger);
        info.CycleSize = SaveFiles.Size(files.Cycle);
        using var file = FileAccess.Open(files.Info, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(info, JsonOptions));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Load
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Load a save slot into ActiveSave. Returns true if successful.
    /// </summary>
    public static bool Load(int slot)
    {
        var data = LoadFromSlot(slot);
        if (data == null)
            return false;

        // What the last guild left in memory goes first, so nothing below reads it.
        SessionReset.Run();

        ActiveSave = data;
        ActiveSlot = slot;
        _isDirty = false;
        _rehearsed = null;   // a rehearsal ends when its save is read back (or any other is loaded)
        EchoSeeder.RebuildSubstitutions(data);

        // Draft-pool breadth on load. SeedUnlockedPool otherwise only runs from
        // SeedStarterDeck, i.e. on new game and on a new cycle, so a save loaded
        // and played normally would draft from whatever UnlockedCardBlueprintIds
        // happened to accumulate, which on a pre-gate save is only the handful of
        // cards that were previously drafted. Idempotent, so this costs nothing
        // on a save that already has its pool.
        StarterDeckLoader.SeedUnlockedPool(data);

        // A guild that was already studying a discipline before the faculty gate
        // existed keeps it, permanently, not just for as long as it stays in it.
        DeclarationService.GrandfatherCurrentSchool(data);

        // Knowledge that used to die with the timeline, reconciled onto the loom.
        // Both are grandfather-first: an existing save's spells and per-copy card
        // mastery are absorbed BEFORE anything reseeds, so nothing accumulated
        // under the old rules is lost. Both are idempotent.
        SpellKnowledgeService.Sync(data);
        CardMasteryService.AbsorbOwnedCopies(data);

        // Settle any permanent progression the save is owed. Retroactive by
        // design: a guild that allied three archmagi before this system existed
        // gets paid the moment it loads.
        ProgressionSweep.Run(data);

        // Self-heal any research commission that finished but lost its settlement
        // to a crash between the lunation tick and the save (§8 pity-timer). The
        // tick is the normal settle path; this only pays a completed-but-unsettled
        // one. Idempotent, a no-op on the common case.
        CardCommissionService.Reconcile(data);

        // A campus project the guild's own records already prove (a sworn Patron).
        CampusMilestones.ReadRecords(data);
        CampusHonors.Sweep(data, loading: true);

        SceneMoments.Find();   // the fight or the table the game was closed in, if it was

        GD.Print($"SaveManager: Loaded slot {slot} " +
                 $"(v{data.Ledger.SaveVersion}, guild: {data.Ledger.GuildName}, " +
                 $"cycle {data.Cycle.CycleNumber})");
        return true;
    }

    /// <summary>True when ANY slot holds save files: the title screen's Continue
    /// visibility check. Scans without loading (2026-08-21 title screen).</summary>
    public static bool AnySaveExists()
    {
        for (int i = 0; i < MAX_SLOTS; i++)
            if (SaveFiles.AnyFile(Files(i)))
                return true;
        return false;
    }

    /// <summary>Load the most-recently-saved slot into ActiveSave when none is active,
    /// so the game and the combat debugger always have a save to work with. No-op if a
    /// save is already loaded; a slot the player explicitly picked always wins.</summary>
    public static bool AutoLoadLast()
    {
        if (ActiveSave != null && !Rehearsing)   // a rehearsal's save is not the guild's: read it back
            return true;

        int best = -1;
        ulong bestTime = 0;
        for (int i = 0; i < MAX_SLOTS; i++)
        {
            ulong t = 0;
            string ledger = Files(i).Ledger;
            string cycle = Files(i).Cycle;
            if (FileAccess.FileExists(ledger))
                t = System.Math.Max(t, FileAccess.GetModifiedTime(ledger));
            if (FileAccess.FileExists(cycle))
                t = System.Math.Max(t, FileAccess.GetModifiedTime(cycle));
            if (t > 0 && (best < 0 || t > bestTime))
            { best = i; bestTime = t; }
        }

        if (best < 0)
        {
            GD.Print("SaveManager: AutoLoadLast found no saves.");
            return false;
        }
        bool ok = Load(best);
        GD.Print($"SaveManager: AutoLoadLast → slot {best} ({(ok ? "loaded" : "failed")}).");
        return ok;
    }

    /// <summary>
    /// Assemble a GuildSaveData envelope from a slot's two files.
    /// The ledger is required. A slot that never had a cycle file is
    /// between cycles; a fresh CycleState is created (school selection
    /// happens at cycle start, not here). A cycle file that is there and
    /// cannot be read is damage, and the load fails.
    /// </summary>
    public static GuildSaveData LoadFromSlot(int slot)
    {
        if (slot < 0 || slot >= MAX_SLOTS)
            return null;

        SaveReadResult read = SaveFiles.Read(Files(slot));
        if (read.Condition != SlotCondition.Ok)
        {
            if (read.Condition != SlotCondition.Empty)
            {
                GD.PrintErr($"SaveManager: Slot {slot} was not loaded ({read.Condition}): {read.Detail}.");
                SaveFiles.Delete(Files(slot).Info);   // the slot list must read the files again and say so
            }
            return null;
        }
        if (read.Recovered)
            GD.PrintErr($"SaveManager: Slot {slot}'s newest files did not read. Loaded {read.Detail}.");

        // ── Tier 3: the ledger ──────────────────────────────────────────
        EternalLedger ledger = read.Ledger;

        // ── Lazy migration: v100 saves made before CampusMap existed load with
        // an empty Tiles list (the JSON simply has no campusMap key). Treat that
        // the same way a missing cycle file is treated above: backfill rather
        // than fail the load. Never runs again once a real layout is saved.
        if (ledger.CampusMap == null || ledger.CampusMap.Tiles.Count == 0)
        {
            GD.Print($"SaveManager: Slot {slot} ledger predates the campus map. " +
                     "Generating a default layout.");
            ledger.CampusMap = CampusMapSaveData.GenerateDefault();
        }
        else if (ledger.CampusMap.Districts == null || ledger.CampusMap.Districts.Count == 0)
        {
            // District-campus migration (Phase 2, Stage 3): a pre-district save has Tiles
            // (a solid disc) but no Districts. Regenerate as districts and UNPLACE buildings
            // (their old disc coords don't map to the flower layout) so the player re-sites
            // them on the new grounds. Dev saves only.
            GD.Print($"SaveManager: Slot {slot} campus predates districts. Regenerating as " +
                     "districts; existing buildings are unplaced.");
            ledger.CampusMap = CampusMapSaveData.GenerateDefault();
            if (ledger.Buildings != null)
                foreach (var b in ledger.Buildings)
                    if (b != null)
                        b.IsPlaced = false;
        }
        else if (ledger.CampusMap.LatticeVersion < 3)
        {
            // Flower-lattice migration (Phase 2): districts ARE strategic map tiles; the
            // fine lattice is the 1/3-scale unrotated cut (whole 7-flower per district,
            // vertex cells as 3-way bonus corners; 3-district founding). Regenerate the map
            // (preserving the resolved dock type), then unplace only the buildings stranded
            // off the new grid.
            GD.Print($"SaveManager: Slot {slot} campus predates the /3 district lattice. " +
                     "Regenerating; stranded buildings are unplaced.");
            string dock = ledger.CampusMap.EntryDockType;
            ledger.CampusMap = CampusMapSaveData.GenerateDefault();
            ledger.CampusMap.EntryDockType = dock;
            var validTiles = new System.Collections.Generic.HashSet<(int, int)>();
            foreach (var t in ledger.CampusMap.Tiles)
                validTiles.Add((t.Q, t.R));
            if (ledger.Buildings != null)
                foreach (var b in ledger.Buildings)
                    if (b != null && b.IsPlaced && !validTiles.Contains((b.Q, b.R)))
                        b.IsPlaced = false;
        }

        // ── Lazy migration: saves founded before start-scenarios existed have no
        // FoundingScenario. Backfill the Standard default so difficulty reads
        // identically to shipping (all levers 1.0, no start hint). Same additive,
        // no-version-bump pattern as the CampusMap backfill above.
        if (ledger.FoundingScenario == null)
            ledger.FoundingScenario = StartScenarioLoader.Default();

        // ── Tier 2: the cycle (optional; between-cycles is valid) ───────
        CycleState cycle = read.Cycle;
        if (cycle == null)
        {
            GD.Print($"SaveManager: Slot {slot} has no cycle file, so it is between cycles. " +
                     "Creating a fresh CycleState (school unselected).");
            // SelectedSchool is set EXPLICITLY: CycleState's field initializer is
            // "Elementalist", which made this 'school unselected' state silently
            // Elementalist, and DeclarationService's grandfather clause then
            // reported Elementalist as a declared discipline on any between-cycles
            // load. Adept is the honest value: it is where every guild stands
            // when no discipline is in play (A1), and it is always declared anyway.
            cycle = new CycleState
            {
                CycleNumber = ledger.LoopHistory.Count + 1,
                SelectedSchool = DeclarationService.StartingSchool,
            };
        }

        return new GuildSaveData { Ledger = ledger, Cycle = cycle };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // New game / new cycle
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a fresh guild (new ledger AND first cycle) in the given slot
    /// and make it active. <paramref name="school"/> is required so the
    /// starter deck can be seeded immediately.
    /// </summary>
    public static GuildSaveData NewGame(int slot, string guildName = "New Guild",
                                        string school = "Elementalist")
    {
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        var data = new GuildSaveData
        {
            Ledger = new EternalLedger
            {
                GuildName = guildName,
                CreatedAt = now,
                LastPlayedAt = now,
                CampusMap = CampusMapSaveData.GenerateDefault(),
            },
            Cycle = new CycleState
            {
                CycleNumber = 1,
                SelectedSchool = school,
                // Base founding gold. The founding scenario's StartingGold is applied
                // as a delta on top (NewGameScreen.OnConfirmPressed), floored at 0,
                // so a positive base lets negative scenario deltas actually bite
                // (e.g. Brutal −200 → 0 cushion) instead of being inert. Tune freely.
                Gold = FoundingGold,
                // Founding materials (2026-09-29), replacing the 10,000 placeholder
                // now that fights and held caches pay materials: one waystone, or most
                // of a first building.
                BuildMaterials = FoundingMaterials,
                // The first timeline's whole grant may pay for construction (CampusFunds).
                FoundingGoldLeft = FoundingGold,
                FoundingMaterialsLeft = FoundingMaterials,
            },
        };

        // C4: a save founded from here plays the prologue (a save without the marker
        // predates it and reads the full skip's recap instead).
        data.Ledger.MetaNarrativeFlags.Add(PrologueDirector.BegunFlag);

        SeedDeckForSchool(data, school);

        SessionReset.Run();
        // Whatever the slot held is not this guild's: a leftover backup must never be read as its.
        DeleteFiles(slot);

        ActiveSave = data;
        ActiveSlot = slot;
        _isDirty = false;
        _rehearsed = null;
        SaveToSlot(slot, data);

        GD.Print($"SaveManager: New guild in slot {slot} (school: {school})");
        return data;
    }

    /// <summary>
    /// End the current cycle and begin the next timeline. Archives a
    /// LoopRecord into the eternal ledger, replaces the CycleState
    /// wholesale, and seeds the new school's starter deck.
    /// Phase 5 expands this (trace-back eclipse scheduling on losses,
    /// renown anchoring prompts, Kassian adaptation inputs).
    /// </summary>
    /// <param name="school">School for the new cycle (one cycle, one school).</param>
    /// <param name="outcome">"Victory", "ConvergenceDefeat", "WizardFallen", or "Abandoned".</param>
    /// <param name="resolutionPath">"Restoration", "Harness", "Synthesis", or "" for non-victories.</param>
    public static GuildSaveData BeginNewCycle(string school, string outcome,
                                              string resolutionPath = "")
    {
        if (ActiveSave == null || ActiveSlot < 0)
        {
            GD.PrintErr("SaveManager: No active save; cannot begin a new cycle.");
            return null;
        }

        var old = ActiveSave.Cycle;

        // ── Settle progression BEFORE the timeline is unmade ─────────────
        // ProgressionSweep reads Cycle.Campaign.Dispositions and Cycle.Companions,
        // both of which are destroyed by the CycleState swap below. The Save() at
        // the end of this method would sweep an already-empty cycle, so an
        // archmage allied (or a companion arc finished) in the final lunation,
        // with no intervening save, would never be paid. Sweep here instead.
        ProgressionSweep.Run(ActiveSave);

        // Capture this timeline's knowledge BEFORE it is unmade. Both of these read
        // cycle state the swap below destroys: the deck's per-copy cast counts and
        // upgrade tiers, and the Grimoire's spell list. Miss this and a player loses
        // everything they learned in the cycle they learned it in.
        CardMasteryService.AbsorbOwnedCopies(ActiveSave);
        SpellKnowledgeService.Sync(ActiveSave);

        // Completing a cycle is the single largest SchoolMastery award, and this
        // is the only place a cycle ends. Awarded here rather than in the sweep
        // because it is an event, not a reconcilable state; LoopHistory already
        // records it and re-deriving it from there would double-pay on every save.
        // Outcome-blind by design: a lost timeline still taught you the school.
        //
        // Guarded by a paid flag anyway. The picker's school buttons stay live
        // for the rest of the frame after they fire (QueueFree and the scene
        // change are both deferred), so a double-click can re-enter this method;
        // and the TODO below plans to route more callers through it. Keyed to the
        // ENDING cycle number so it also clears with the prog_paid_ debug sweep.
        string paidCycleFlag = $"prog_paid_cycle_{old.CycleNumber}";
        if (!ActiveSave.Ledger.MetaNarrativeFlags.Contains(paidCycleFlag))
        {
            SchoolMasteryService.Award(ActiveSave, old.SelectedSchool,
                SchoolMasteryService.PointsCycleCompleted,
                $"cycle {old.CycleNumber} completed ({outcome})");
            ActiveSave.Ledger.MetaNarrativeFlags.Add(paidCycleFlag);
        }

        CampusHonors.Sweep(ActiveSave);   // a court won over since the last moon still gives its pennant

        // ── Archive the ended timeline into the loom ────────────────────
        var record = new LoopRecord
        {
            CycleNumber = old.CycleNumber,
            School = old.SelectedSchool,
            Outcome = outcome,
            ResolutionPath = resolutionPath,
            LunationsElapsed = old.Calendar.CurrentLunation,
            RunsCompleted = old.TotalRuns,
        };
        foreach (var kvp in old.Campaign.Dispositions)
            record.FinalDispositions[kvp.Key] = kvp.Value.ToString();

        ActiveSave.Ledger.LoopHistory.Add(record);

        // ── Archive unfinished timeline quests (quest spec §7) ─────────
        // Before the CycleState is replaced, snapshot every Timeline quest
        // that was active (unlocked, not complete) into UnfinishedBusiness.
        // This is the "cost of every reset, itemized." Skipped on Continue
        // (ContinueCampaign never calls this method).
        ArchiveUnfinishedQuests(old);

        // Shardfall H4 (S6): half the best excavation carries, before this world is gone.
        Shardfall.StoreCarry(ActiveSave, old);

        // ── A new timeline ──────────────────────────────────────────────
        ActiveSave.Cycle = new CycleState
        {
            CycleNumber = old.CycleNumber + 1,
            SelectedSchool = school,
            // The wizard keeps their name from reading to reading (docs/story_wiring_v1.md,
            // found item 1): every {wizard_name} read "Wizard" from the second reading on.
            WizardName = old.WizardName,
            // U18: every reading opens with the founding's purse, as the first one did.
            // Shardfall H6c: the Pattern Foundry enlarges the purse every timeline opens with.
            Gold = Pinnacles.FoundingAmount(ActiveSave, FoundingPurse(ActiveSave.Ledger?.FoundingScenario)),
            BuildMaterials = Pinnacles.FoundingAmount(ActiveSave, LaterTimelineMaterials),
        };
        CampusFunds.RestrictGrant(old, ActiveSave.Cycle);

        Pinnacles.ApplyToFreshCalendar(ActiveSave, ActiveSave.Cycle.Calendar);   // shardfall H6c
        // Shardfall H6d: the pact. No screen chooses it yet, so the lightest that meets the floor.
        ActiveSave.Cycle.AscensionRules = Ascension.DefaultPact(ActiveSave);
        string pactLine = Ascension.PactLine(ActiveSave.Cycle);
        if (pactLine.Length > 0)
        {
            ActiveSave.Cycle.AddNews(pactLine);
            GD.Print($"[Ascension] {pactLine}");
        }

        // C1: companions met in the ending reading are known to the next, and a chronicle
        // panel still waiting on an Eternal beat carries over (its once flag is written).
        ChronicleScheduler.CloseReading(old, ActiveSave.Cycle);

        SeedDeckForSchool(ActiveSave, school);

        RegisterManager.Fire("cycle.first_unmaking");   // shown on the campus that follows
        Save();
        GD.Print($"SaveManager: Cycle {old.CycleNumber} archived ({outcome}). " +
                 $"Cycle {ActiveSave.Cycle.CycleNumber} begun (school: {school}).");
        return ActiveSave;
    }

    /// <summary>
    /// CANONICAL: claude/progression_persistence_model_v1.md §4, the "Continue"
    /// (press-your-luck) transition. Unlike <see cref="BeginNewCycle"/>, which
    /// unmakes the timeline for a fresh gen-1 world, this KEEPS the current timeline
    /// (world, corruption, staging, deck, items, companions) and pushes it into the
    /// next CampaignYear: the calendar clock resets and the world hardens (one
    /// escalation pass). Nothing is archived and the deck is NOT reseeded. Defeat
    /// and Bank both route through BeginNewCycle; Continue is the only path that
    /// preserves the timeline.
    /// </summary>
    // Victory-gating: RESOLVED by R-F2 (docs/convergence_finale_spec_v1.md §0, §3),
    // implemented in I1 as a HYBRID, and gated by the CALLER rather than here:
    //   • while seats remain unresolved, the Conjunction is a pure deadline and
    //     surviving to it still earns Continue (StrategicView's unresolved branch);
    //   • once every seat is resolved, the Conjunction IS the Convergence, and
    //     Continue is offered from exactly one place: the post-VICTORY beat
    //     (StrategicView.ShowConvergenceOutcome). A defeat has no Continue button
    //     and routes to the campus, where BeginNextCycle archives
    //     "ConvergenceDefeat" and BeginNewCycle unmakes the timeline.
    // This method stays outcome-agnostic on purpose: it is the "keep the timeline"
    // mechanic, not the adjudicator of who has earned it.
    public static GuildSaveData ContinueCampaign()
    {
        if (ActiveSave == null || ActiveSlot < 0)
        {
            GD.PrintErr("SaveManager: No active save; cannot continue the campaign.");
            return null;
        }

        var cycle = ActiveSave.Cycle;

        // The timeline persists. Advance the year and reset only the clock.
        int endedOnMoon = cycle.Calendar?.CurrentLunation ?? 1;
        cycle.CampaignYear += 1;
        cycle.Calendar = new CalendarState();   // lunation 1, phase 0, no eclipses
        YearTurn.Rebase(cycle, endedOnMoon);    // every saved moon number moves with it

        // The new year ends in its own finale. A kept victory would win it unfought, and
        // would archive the timeline as a Victory even if the player then gave it up.
        cycle.Convergence = new ConvergenceState();
        Pinnacles.ApplyToFreshCalendar(ActiveSave, cycle.Calendar);   // shardfall H6c: the Stilled Hour
        cycle.PendingStraggleLunations = 0;     // a new year owes no straggle debt

        // H4 (2026-11-11): the calendar began again at day 1, so a day number from the old
        // year is not a wait. A force that was resting or out is free as the year turns.
        cycle.CastleBusyUntilDay = 0;
        if (cycle.FieldParties != null)
        {
            foreach (var p in cycle.FieldParties)
            {
                if (p != null)
                {
                    p.BusyUntilDay = 0;
                }
            }
        }

        // The world hardens (the forcing clock, progression doc §6).
        CampaignEscalation.Apply(cycle);

        // C1: on_continue, once the year has turned (Part I, the world hardens).
        ChronicleScheduler.RaiseQueued("on_continue");

        Save();
        GD.Print($"SaveManager: Timeline held into Year {cycle.CampaignYear} " +
                 $"(cycle {cycle.CycleNumber}). The world hardens.");
        return ActiveSave;
    }

    /// <summary>Archive active Timeline quests into UnfinishedBusiness before
    /// the CycleState is replaced. Called only from <see cref="BeginNewCycle"/>;
    /// <see cref="ContinueCampaign"/> skips this because the timeline persists.</summary>
    private static void ArchiveUnfinishedQuests(CycleState endingCycle)
    {
        if (ActiveSave?.Ledger == null || endingCycle == null)
            return;

        var quests = QuestLoader.LoadAll();
        foreach (var q in quests)
        {
            // Only archive Timeline quests (Eternal quests survive the wipe)
            if (q.EffectiveLayer != "Timeline")
                continue;

            var status = QuestTracker.StatusOf(q, ActiveSave);
            if (status != QuestStatus.Active)
                continue; // skip locked and completed

            int objDone = 0, objTotal = q.Objectives?.Count ?? 0;
            if (q.Objectives != null)
                foreach (var o in q.Objectives)
                    if (QuestTracker.ObjectiveDone(o, ActiveSave))
                        objDone++;

            ActiveSave.Ledger.UnfinishedBusiness.Add(new UnfinishedQuestRecord
            {
                QuestId = q.Id,
                Title = q.Title,
                Summary = q.Summary,
                ObjectivesDone = objDone,
                ObjectivesTotal = objTotal,
                CycleNumber = endingCycle.CycleNumber,
                CampaignYear = endingCycle.CampaignYear,
                School = endingCycle.SelectedSchool ?? "",
            });
        }
    }

    private static void SeedDeckForSchool(GuildSaveData data, string school)
    {
        // CardDatabase must be loaded before this is called.
        if (Enum.TryParse<CardSchool>(school, ignoreCase: true, out var cardSchool))
            StarterDeckLoader.SeedStarterDeck(data, cardSchool);
        else
            GD.PrintErr($"SaveManager: Unknown school '{school}'. PlayerDeck not seeded.");

        // Regalia ride ON TOP of the 10-card starter floor, never in place of it,
        // so this must run after SeedStarterDeck, which bails early if the deck is
        // already populated. The ONE sanctioned exception to the reseed
        // (docs/progression_card_acquisition_v1.md §6; amends
        // progression_persistence_model_v1.md §5).
        RegaliaService.SeedCarriedIntoDeck(data);

        // Re-seed the fresh Grimoire from the loom. A new timeline no longer starts
        // knowing nothing. Knowledge crossed with you; only preparation, scrolls
        // and Essence reset. Runs here because the new CycleState (and its empty
        // Grimoire) exists by this point.
        SpellKnowledgeService.Sync(data);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Slot info (for the slot selection UI)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Get summary info for all save slots. Used by the campus/menu UI.
    /// </summary>
    public static List<SlotInfo> GetAllSlotInfo()
    {
        var slots = new List<SlotInfo>();

        for (int i = 0; i < MAX_SLOTS; i++)
        {
            slots.Add(DescribeSlot(i));
        }

        return slots;
    }

    /// <summary>One slot's line: from its summary when that still matches the files, else by reading them.</summary>
    private static SlotInfo DescribeSlot(int slot)
    {
        SaveSlotFiles files = Files(slot);
        SlotInfo info = ReadInfo(files);
        if (info != null)
        {
            info.Slot = slot;
            info.Condition = SlotCondition.Ok;
            return info;
        }
        SaveReadResult read = SaveFiles.Read(files);
        if (read.Condition != SlotCondition.Ok)
        {
            return new SlotInfo
            {
                Slot = slot,
                Condition = read.Condition,
                CanRestore = read.Condition == SlotCondition.Damaged && SaveFiles.HasMoonBackup(files),
            };
        }
        var data = new GuildSaveData { Ledger = read.Ledger, Cycle = read.Cycle ?? new CycleState() };
        info = SlotInfo.Of(slot, data);
        if (!read.Recovered && read.Cycle != null)
            WriteInfo(files, info);
        return info;
    }

    /// <summary>Put a damaged slot's moon backup back: the last save of the moon before. The damaged
    /// files are kept beside it until the slot is deleted.</summary>
    public static bool RestoreMoonBackup(int slot)
    {
        if (slot == ActiveSlot) _slotRevision++;
        return SaveFiles.RestoreMoonBackup(Files(slot));
    }

    /// <summary>
    /// Delete a save slot: both tier files, their backups/temps, and any
    /// legacy pre-v100 single-file save occupying the slot name.
    /// </summary>
    public static void DeleteSlot(int slot)
    {
        DeleteFiles(slot);

        GD.Print($"SaveManager: Deleted slot {slot}");

        if (ActiveSlot == slot)
        {
            SessionReset.Run();
            ActiveSave = null;
            ActiveSlot = -1;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════════════

    private static SaveSlotFiles Files(int slot) => new(SAVE_DIR, slot);

    /// <summary>The files of the guild in play.</summary>
    public static SaveSlotFiles ActiveFiles => Files(ActiveSlot);

    private static void DeleteFiles(int slot)
    {
        if (slot == ActiveSlot) _slotRevision++;
        foreach (string path in Files(slot).All())
            SaveFiles.Delete(path);
    }

    private static void EnsureSaveDirectory()
    {
        if (!DirAccess.DirExistsAbsolute(ProjectSettings.GlobalizePath(SAVE_DIR)))
        {
            DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(SAVE_DIR));
        }
    }
}

/// <summary>
/// Summary info for displaying save slots in the UI. Also written beside a slot's files
/// (slot_N_info.json) with the sizes they had, so the list need not read whole saves.
/// </summary>
public class SlotInfo
{
    public int Slot;
    [JsonIgnore] public SlotCondition Condition = SlotCondition.Ok;
    /// <summary>The slot is damaged and holds a moon backup that reads.</summary>
    [JsonIgnore] public bool CanRestore;
    [JsonIgnore] public bool IsEmpty => Condition == SlotCondition.Empty;

    public int Version;
    public long LedgerSize;
    public long CycleSize;
    /// <summary>The moon the save stands in, so the first save of the next one is recognised.</summary>
    public string Moon = "";

    public string GuildName = "";
    public string School = "";
    public int Gold;
    public int TotalRuns;
    public int CycleNumber;
    public string LastPlayed = "";

    public static SlotInfo Of(int slot, GuildSaveData data) => new()
    {
        Slot = slot,
        GuildName = data.Ledger.GuildName,
        School = data.Cycle.SelectedSchool,
        Gold = data.Cycle.Gold,
        TotalRuns = data.Cycle.TotalRuns,
        CycleNumber = data.Cycle.CycleNumber,
        LastPlayed = data.Ledger.LastPlayedAt,
        Moon = $"{data.Cycle.CycleNumber}.{data.Cycle.CampaignYear}.{data.Cycle.Calendar?.CurrentLunation ?? 0}",
    };
}
